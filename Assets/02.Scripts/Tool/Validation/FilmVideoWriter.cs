#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace UPlayGround.Tool
{
    /// <summary>화면을 비동기로 읽고 촬영 순서대로 FFmpeg 표준 입력에 보낸다.</summary>
    internal sealed class FilmVideoWriter : IDisposable
    {
        private const int Capacity = 4;
        private const int TimeoutMs = 60000;
        private const string Nvenc = "h264_nvenc -preset p4 -rc vbr -cq 17 -b:v 0";
        private const string Software = "libx264 -preset veryfast -crf 15";

        private sealed class Frame
        {
            internal readonly byte[] Pixels;
            internal readonly Action<AsyncGPUReadbackRequest> Callback;
            internal readonly ManualResetEventSlim Written = new(true);
            internal AsyncGPUReadbackRequest Request;
            internal bool Ready;
            internal Exception Error;

            internal Frame(byte[] pixels)
            {
                Pixels = pixels;
                Callback = Complete;
            }

            private void Complete(AsyncGPUReadbackRequest request)
            {
                try
                {
                    if (request.hasError) throw new IOException("촬영 화면 GPU 읽기 실패");
                    request.GetData<byte>().CopyTo(Pixels);
                }
                catch (Exception error) { Error = error; }
                Ready = true;
            }
        }

        private readonly Frame[] _frames = new Frame[Capacity];
        private readonly BlockingCollection<Frame> _queue = new(Capacity);
        private readonly Thread _worker;
        private readonly Process _process;
        private readonly RenderTexture _target;
        private readonly Texture2D _fallback;
        private volatile Exception _failure;
        private int _submitted, _queued, _written;
        private bool _closed;

        private static ProcessStartInfo StartInfo(string exe, string args) => new()
        {
            FileName = exe, UseShellExecute = false, CreateNoWindow = true,
            Arguments = "-nostdin -loglevel error " + args
        };

        // 목록에 있는 인코더도 드라이버나 세션 제한 때문에 초기화되지 않을 수 있다.
        internal static string SelectCodec(string exe, int width, int height, int fps)
        {
            var info = StartInfo(exe, $"-f lavfi -i color=size={width}x{height}:rate={fps} -frames:v 1 -c:v {Nvenc} -f null -");
            using var test = Process.Start(info);
            if (!test.WaitForExit(10000)) test.Kill();
            else if (test.ExitCode == 0) return Nvenc;
            Debug.LogWarning("[Film] NVENC 시험 인코딩 실패, libx264 사용");
            return Software;
        }

        internal static byte[][] AllocateBuffers(int width, int height)
        {
            var buffers = new byte[Capacity][];
            for (int i = 0; i < Capacity; i++) buffers[i] = new byte[checked(width * height * 4)];
            return buffers;
        }

        internal FilmVideoWriter(string exe, string codec, string folder, int width, int height, int fps, byte[][] buffers)
        {
            for (int i = 0; i < Capacity; i++) _frames[i] = new Frame(buffers[i]);
            _worker = new Thread(WriteLoop) { IsBackground = true, Name = "Film FFmpeg" };
            try
            {
                if (SystemInfo.supportsAsyncGPUReadback)
                {
                    _target = new RenderTexture(width, height, 0, GraphicsFormat.R8G8B8A8_UNorm);
                    if (!_target.Create()) throw new IOException("촬영용 렌더 텍스처 생성 실패");
                }
                else _fallback = new Texture2D(width, height, TextureFormat.RGBA32, false);

                var info = StartInfo(exe, $"-n -f rawvideo -pixel_format rgba -video_size {width}x{height} -framerate {fps} -i pipe:0 -vf vflip -c:v {codec} -pix_fmt yuv420p video.mp4");
                info.WorkingDirectory = folder;
                info.RedirectStandardInput = true;
                _process = Process.Start(info);
                _worker.Start();
            }
            catch
            {
                ReleaseResources();
                throw;
            }
        }

        internal void Capture()
        {
            // 가장 오래된 슬롯을 다시 쓸 때만 GPU 또는 파이프를 기다린다.
            QueueReady(_submitted - _queued == Capacity);
            Frame frame = _frames[_submitted % Capacity];
            if (!frame.Written.Wait(TimeoutMs)) throw new IOException("FFmpeg 입력 시간 초과");
            CheckWorker();
            frame.Ready = false;
            if (_target)
            {
                ScreenCapture.CaptureScreenshotIntoRenderTexture(_target);
                frame.Request = AsyncGPUReadback.Request(_target, 0, frame.Callback);
            }
            else
            {
                _fallback.ReadPixels(new Rect(0, 0, _fallback.width, _fallback.height), 0, 0, false);
                _fallback.GetRawTextureData<byte>().CopyTo(frame.Pixels);
                frame.Ready = true;
            }
            _submitted++;
            QueueReady(false);
        }

        private void QueueReady(bool wait)
        {
            CheckWorker();
            while (_queued < _submitted)
            {
                Frame frame = _frames[_queued % Capacity];
                if (!frame.Ready)
                {
                    if (!wait) break;
                    frame.Request.WaitForCompletion();
                    if (!frame.Ready) throw new IOException("GPU 화면 복사 미완료");
                }
                if (frame.Error != null) throw new IOException("화면 복사 실패", frame.Error);
                frame.Written.Reset();
                _queue.Add(frame);
                _queued++;
                wait = false;
            }
        }

        private void WriteLoop()
        {
            try
            {
                Stream pipe = _process.StandardInput.BaseStream;
                foreach (Frame frame in _queue.GetConsumingEnumerable())
                {
                    pipe.Write(frame.Pixels, 0, frame.Pixels.Length);
                    _written++;
                    frame.Written.Set();
                }
            }
            catch (Exception error)
            {
                _failure = error;
                foreach (Frame frame in _frames) frame.Written.Set();
            }
        }

        private void CheckWorker()
        {
            if (_failure != null) throw new IOException("FFmpeg 입력 실패", _failure);
        }

        /// <summary>마지막 화면까지 전송하고 인코더가 파일을 닫은 뒤 결과를 확인한다.</summary>
        public void Dispose()
        {
            if (_closed) return;
            _closed = true;
            try
            {
                while (_queued < _submitted) QueueReady(true);
                _queue.CompleteAdding();
                if (!_worker.Join(TimeoutMs)) throw new IOException("FFmpeg 전송 시간 초과");
                CheckWorker();
                _process.StandardInput.Close();
                if (!_process.WaitForExit(TimeoutMs)) throw new IOException("FFmpeg 종료 시간 초과");
                if (_process.ExitCode != 0 || _written != _submitted)
                    throw new IOException($"FFmpeg 오류 {_process.ExitCode}, 전송 {_written}/{_submitted}");
            }
            finally { ReleaseResources(); }
        }

        private void ReleaseResources()
        {
            for (int i = _queued; i < _submitted; i++)
            {
                Frame frame = _frames[i % Capacity];
                if (!frame.Ready) frame.Request.WaitForCompletion();
            }
            if (_target) { _target.Release(); UnityEngine.Object.Destroy(_target); }
            if (_fallback) UnityEngine.Object.Destroy(_fallback);
            _queue.CompleteAdding();
            if (_process != null && !_process.HasExited) _process.Kill();
            if (_worker.IsAlive) _worker.Join();
            _process?.Dispose();
            _queue.Dispose();
            foreach (Frame frame in _frames) frame.Written.Dispose();
        }
    }
}
#endif
