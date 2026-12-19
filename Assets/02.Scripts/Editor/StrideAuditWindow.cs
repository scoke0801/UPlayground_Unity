using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UPlayGround.EditorTools;
using Set = UPlayGround.Data.Actor.Animation.ActorAnimationMotionSet;

namespace UPlayGround.Animation.Editor
{
    /// <summary>프리팹 조사, 보정 계획 검토, 선택 적용 및 원본 대비 재생을 한 창에서 실행한다.</summary>
    public sealed class StrideAuditWindow : EditorWindow
    {
        readonly HashSet<string> _selected = new();
        readonly HashSet<string> _expanded = new();
        readonly Dictionary<string, Set> _assets = new();
        StrideCalibration.Entry[] _plan;
        string _filter = "";
        string _message = "프리팹을 복제하여 조사합니다. 결과와 적용 계획은 output/stride에 저장합니다.";
        bool _availableOnly, _busy, _includeSurface;
        Vector2 _scroll;

        [UPlaygroundTool("UPlayGround/게임플레이/전투/이동 보폭 검사")]
        public static void Open() => GetWindow<StrideAuditWindow>("이동 보폭 검사");

        public static string Scan() => StrideMotionSurvey.Export();
        public static int Apply(string[] guids) => StrideCalibration.Apply(StrideCalibration.DefaultPath, guids);

        void OnGUI()
        {
            using var block = new EditorGUI.DisabledScope(_busy || EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || EditorApplication.isUpdating);
            EditorGUILayout.HelpBox(_message, MessageType.Info);
            if (GUILayout.Button("전체 방향·장비별 발 궤적 내보내기"))
            {
                Clear();
                _includeSurface = false;
                _message = Scan();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("다족·특수 리그 스킨 끝점 검사"))
                {
                    _message = StrideSurfaceSurvey.Export();
                    _includeSurface = true;
                }
                if (GUILayout.Button("보정 계획 생성 (uv · Python · rg)")) Generate();
            }
            if (GUILayout.Button("야생동물 지상 이동 궤적 내보내기"))
                _message = StrideMotionSurvey.ExportWildlife();
            if (GUILayout.Button("장비별 보정 계획 열기 (plan.json)")) Read();
            if (GUILayout.Button("적용 후 30·60·120 fps 지지 구간 재생 검사"))
                _message = StridePlaybackValidation.Run();
            if (_plan == null) return;
            EditorGUILayout.HelpBox("기존 설정·미저장·저신뢰 항목은 보호됩니다. 첫 적용은 대표 셋부터 확인하세요. 선택한 변경은 하나의 Undo로 되돌립니다.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                _filter = EditorGUILayout.TextField("경로 또는 GUID", _filter);
                _availableOnly = GUILayout.Toggle(_availableOnly, "적용 후보만", GUILayout.Width(105));
            }
            var available = new HashSet<string>();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var e in _plan)
            {
                var path = AssetDatabase.GUIDToAssetPath(e.guid);
                _assets.TryGetValue(e.guid, out var set);
                bool safe = set && path == e.path && !EditorUtility.IsDirty(set) &&
                    !StrideCalibration.HasSettings(set, e.faceTravel) && e.enabled;
                if (!safe) _selected.Remove(e.guid);
                if ((_availableOnly && !safe) || (!string.IsNullOrEmpty(_filter) &&
                    e.path.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                    !e.guid.StartsWith(_filter, StringComparison.OrdinalIgnoreCase))) continue;
                if (!set || path != e.path)
                {
                    EditorGUILayout.LabelField("다시 검사할 셋 " + e.path);
                    continue;
                }
                if (safe) available.Add(e.guid);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(!safe))
                        Toggle(_selected, e.guid, EditorGUILayout.Toggle(_selected.Contains(e.guid), GUILayout.Width(20)));
                    string status = EditorUtility.IsDirty(set) ? "저장하지 않음" :
                        StrideCalibration.HasSettings(set, e.faceTravel) ? "기존 설정 보존" : e.reason;
                    Toggle(_expanded, e.guid, EditorGUILayout.Foldout(_expanded.Contains(e.guid),
                        $"{set.name}    {status}", true));
                    if (GUILayout.Button("선택", GUILayout.Width(50))) EditorGUIUtility.PingObject(set);
                }
                if (!_expanded.Contains(e.guid)) continue;
                EditorGUILayout.SelectableLabel(e.path, EditorStyles.miniLabel, GUILayout.Height(18));
                EditorGUILayout.LabelField($"상한 {set.maxStrideRate:F2} → {e.rate:F2}배   수평 한도 {set.maxPlantCorrection:F3} → {e.limit:F3}m");
                foreach (var s in e.slots ?? Array.Empty<StrideCalibration.Slot>())
                    EditorGUILayout.LabelField($"   {s.tag}   {s.speed:F2} m/s   좌 {s.l:F2}+{s.dl:F2}   우 {s.r:F2}+{s.dr:F2}   {s.cycles}주기");
                if (e.forwardOnly && !EditorUtility.IsDirty(set) && !StrideCalibration.HasSettings(set) &&
                    GUILayout.Button("지상 전진 전용 확인 후 진행 방향 회전만 적용"))
                {
                    try
                    {
                        _message = StrideCalibration.ApplyFacing(StrideCalibration.DefaultPath, new[] { e.guid }) > 0
                            ? "진행 방향 회전 적용. 기존 이동 속도와 보폭은 유지됩니다." : "기존 설정과 지원 슬롯 확인 필요";
                    }
                    catch (Exception ex) { _message = ex.Message; }
                }
                if (!(e.rigs?.Length > 0)) continue;
                EditorGUILayout.LabelField($"   아바타별 양발 {set.rigStrides?.Length ?? 0} → {e.rigs.Length}건");
                foreach (var s in e.rigs)
                    EditorGUILayout.LabelField($"   {s.tag}   {s.avatar}   {s.speed:F2} m/s   좌 {s.l:F2}+{s.dl:F2}   우 {s.r:F2}+{s.dr:F2}");
                if (set.maxStrideRate > 0f && set.referenceLegLength > 0f && e.rate > 0f &&
                    !(set.rigStrides?.Length > 0) && !EditorUtility.IsDirty(set) &&
                    GUILayout.Button("이 셋의 빈 접지 구간에 아바타별 측정 추가 (기존 설정 유지)"))
                {
                    try
                    {
                        _message = StrideCalibration.AddRigContacts(StrideCalibration.DefaultPath, e.guid) > 0
                            ? "아바타별 접지 추가 완료" : "수동 설정 또는 적용 조건 확인 필요";
                    }
                    catch (Exception ex) { _message = ex.Message; }
                }
            }
            EditorGUILayout.EndScrollView();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("표시된 적용 후보 선택")) _selected.UnionWith(available);
                if (GUILayout.Button("모두 해제")) _selected.Clear();
                using var disable = new EditorGUI.DisabledScope(_selected.Count == 0);
                if (GUILayout.Button($"총 {_selected.Count}개 보정"))
                {
                    _message = $"{Apply(_selected.ToArray())}개 셋을 저장했습니다.";
                    _selected.Clear();
                }
            }
        }

        static void Toggle(HashSet<string> ids, string id, bool on)
        {
            if (on) ids.Add(id);
            else ids.Remove(id);
        }

        void Clear()
        {
            _selected.Clear();
            _expanded.Clear();
            _assets.Clear();
            _plan = null;
        }

        void Read()
        {
            Clear();
            _plan = StrideCalibration.Read();
            foreach (var e in _plan)
                _assets[e.guid] = AssetDatabase.LoadAssetAtPath<Set>(AssetDatabase.GUIDToAssetPath(e.guid));
            _message = $"전체 {_plan.Length}개 중 자동 적용 후보 {_plan.Count(e => e.enabled)}개. 클립과 지지 시점을 확인하세요.";
        }

        // 자동 실행하지 않는다. 외부 분석기는 표본을 읽고 작업 폴더에 계획만 쓴다.
        async void Generate()
        {
            Clear();
            _busy = true;
            _message = "액터 연결과 보행 표본을 대조하고 있습니다.";
            try
            {
                using var process = new System.Diagnostics.Process
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        WorkingDirectory = Path.GetDirectoryName(Application.dataPath),
                        FileName = "uv",
                        Arguments = "run --offline --no-project python -X utf8 -B Tools/Locomotion/analyze.py" + (_includeSurface ? " --surface" : ""),
                        UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
                        RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                    }
                };
                process.Start();
                var output = process.StandardOutput.ReadToEndAsync();
                var errors = process.StandardError.ReadToEndAsync();
                await Task.WhenAll(output, errors);
                process.WaitForExit();
                if (process.ExitCode != 0) throw new InvalidOperationException(errors.Result);
                if (this) Read();
            }
            catch (Exception e)
            {
                _message = "분석 실패. uv와 rg 설치, 표본 완료 여부를 확인하세요. " + e.Message;
                Debug.LogException(e);
            }
            finally
            {
                _busy = false;
                if (this) Repaint();
            }
        }
    }
}
