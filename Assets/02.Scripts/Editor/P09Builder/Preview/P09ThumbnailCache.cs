using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>
    /// 구워 둔 썸네일을 읽고 쓴다. 다시 만들 수 있는 개인 작업용 결과라서 Git과 에셋 임포트 대상이 아닌 Library에 둔다.
    /// </summary>
    internal sealed class P09ThumbnailCache : IDisposable
    {
        public const int Width = 112;
        public const int Height = 140;
        private const string Folder = "Library/P09BuilderThumbnails";
        private const int MaxLoadedImages = 600;

        private readonly Dictionary<string, Texture2D> _images = new();
        private readonly Queue<string> _loadOrder = new();

        /// <summary>구워 둔 이미지가 없으면 null을 반환하며 여기서 새로 그리지 않는다.</summary>
        public Texture2D Load(string key)
        {
            if (_images.TryGetValue(key, out var loaded)) return loaded;
            string path = GetImagePath(key);
            if (!File.Exists(path)) return null;

            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            if (!image.LoadImage(File.ReadAllBytes(path), true))
            {
                UnityEngine.Object.DestroyImmediate(image);
                return null;
            }
            if (_images.Count >= MaxLoadedImages) Unload(_loadOrder.Dequeue());
            _images.Add(key, image);
            _loadOrder.Enqueue(key);
            return image;
        }

        public bool IsUpToDate(string key, string sourceStamp)
        {
            string stampPath = GetStampPath(key);
            return File.Exists(GetImagePath(key)) && File.Exists(stampPath) && File.ReadAllText(stampPath) == sourceStamp;
        }

        public void Save(string key, Texture2D image, string sourceStamp)
        {
            Directory.CreateDirectory(Folder);
            // 저장 도중 멈춰도 오래된 이미지를 최신으로 판단하지 않도록 표식을 마지막에 쓴다.
            File.Delete(GetStampPath(key));
            File.WriteAllBytes(GetImagePath(key), image.EncodeToPNG());
            File.WriteAllText(GetStampPath(key), sourceStamp);
            if (!_images.ContainsKey(key)) return;
            Dispose();
        }

        /// <summary>메모리의 이미지만 비운다. 구워 둔 파일은 유지한다.</summary>
        public void Dispose()
        {
            foreach (var image in _images.Values) UnityEngine.Object.DestroyImmediate(image);
            _images.Clear();
            _loadOrder.Clear();
        }

        private void Unload(string key)
        {
            UnityEngine.Object.DestroyImmediate(_images[key]);
            _images.Remove(key);
        }

        private static string GetImagePath(string key) => $"{Folder}/{key}.png";
        private static string GetStampPath(string key) => $"{Folder}/{key}.txt";
    }
}
