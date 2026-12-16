#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Balance;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Tool.Editor.Balance
{
    /// <summary>
    /// 권역 성장 곡선 시뮬레이션 창. 배치 레벨·처치 경험치·레벨 곡선으로 경로별 도착 레벨을 계산하고,
    /// 보상 모델 3종의 최종 레벨 비교, 권역별 난이도 판정, 인접 조우 레벨 급등, 데이터 경고를 보여 준다. 읽기 전용이다.
    /// </summary>
    public sealed class RegionProgressionWindow : EditorWindow
    {
        private static readonly RegionExpRewardModel[] AllModels =
        {
            RegionExpRewardModel.DefinitionFlat,
            RegionExpRewardModel.PlacementLevelScaled,
            RegionExpRewardModel.LevelCurve,
        };

        private RegionProgressionProfileSO _profile;
        private RegionExpRewardModel _model;
        private RegionProgressionDataLoader _loader;
        private readonly Dictionary<RegionExpRewardModel, RegionSimulationReport> _reports = new();
        private int _selectedRoute;
        private Vector2 _scroll;
        private bool _showWarnings;

        [UPlayGround.EditorTools.UPlaygroundTool("UPlayGround/게임플레이/밸런스/권역 성장 시뮬레이션", priority = UPlaygroundMenuPriority.GameplayBalance + 5)]
        public static void Open()
        {
            var window = GetWindow<RegionProgressionWindow>();
            window.titleContent = new GUIContent("Region Progression");
            window.minSize = new Vector2(900f, 560f);
            window.Show();
        }

        /// <summary>창 없이 보고서를 만든다. 자동 검사와 상태 문서 갱신에 쓴다.</summary>
        public static string BuildReportMarkdown(RegionProgressionProfileSO profile)
        {
            RegionProgressionDataLoader loader = RegionProgressionDataLoader.Load(profile);
            var reports = new Dictionary<RegionExpRewardModel, RegionSimulationReport>();
            foreach (RegionExpRewardModel model in AllModels)
                reports[model] = RegionProgressionSimulator.Run(profile, loader.Encounters, loader.GetRequiredExp, model, RegionProgressionSimulator.DefaultLevelCap, loader.GetCombatModel(profile), loader.GetLevelGapMultiplier);
            return BuildMarkdown(profile, loader, reports, profile.rewardModel);
        }

        private void OnEnable()
        {
            if (_profile == null)
                _profile = FindFirstProfile();
            if (_profile != null)
                _model = _profile.rewardModel;
        }

        private void OnGUI()
        {
            DrawToolbar();
            if (_profile == null)
            {
                EditorGUILayout.HelpBox("RegionProgressionProfileSO를 지정하세요. (UPlayGround/도구/Region Progression Profile)", MessageType.Info);
                return;
            }

            if (_reports.Count == 0)
            {
                EditorGUILayout.HelpBox("[실행]을 누르면 배치 데이터와 레벨 곡선으로 경로별 도착 레벨을 계산합니다. 에셋은 바꾸지 않습니다.", MessageType.None);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawModelComparison();
            DrawRouteSteps();
            DrawAdjacency();
            DrawSpecies();
            DrawWarnings();
            EditorGUILayout.EndScrollView();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _profile = (RegionProgressionProfileSO)EditorGUILayout.ObjectField(_profile, typeof(RegionProgressionProfileSO), false, GUILayout.Width(280f));
                GUILayout.Label("상세 보상 모델", GUILayout.Width(80f));
                _model = (RegionExpRewardModel)EditorGUILayout.EnumPopup(_model, EditorStyles.toolbarDropDown, GUILayout.Width(150f));
                using (new EditorGUI.DisabledScope(_profile == null))
                {
                    if (GUILayout.Button("실행", EditorStyles.toolbarButton, GUILayout.Width(48f)))
                        RunAll();
                    if (GUILayout.Button("Markdown 복사", EditorStyles.toolbarButton, GUILayout.Width(100f)) && _reports.Count > 0)
                        EditorGUIUtility.systemCopyBuffer = BuildMarkdown(_profile, _loader, _reports, _model);
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void RunAll()
        {
            _loader = RegionProgressionDataLoader.Load(_profile);
            _reports.Clear();
            foreach (RegionExpRewardModel model in AllModels)
                _reports[model] = RegionProgressionSimulator.Run(_profile, _loader.Encounters, _loader.GetRequiredExp, model, RegionProgressionSimulator.DefaultLevelCap, _loader.GetCombatModel(_profile), _loader.GetLevelGapMultiplier);
            _selectedRoute = Mathf.Clamp(_selectedRoute, 0, Mathf.Max(0, _reports[_model].Routes.Count - 1));
        }

        private void DrawModelComparison()
        {
            EditorGUILayout.LabelField($"보상 모델별 최종 레벨 (조우 {_loader.Encounters.Count}개체, 곡선 {(_loader.LevelCurve != null ? _loader.LevelCurve.name : "폴백 100·L^1.5")})", EditorStyles.boldLabel);
            RegionSimulationReport baseline = _reports[RegionExpRewardModel.DefinitionFlat];
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("경로 / 성향", EditorStyles.miniBoldLabel, GUILayout.Width(260f));
                foreach (RegionExpRewardModel model in AllModels)
                    GUILayout.Label(model.ToString(), EditorStyles.miniBoldLabel, GUILayout.Width(150f));
            }

            for (int i = 0; i < baseline.Routes.Count; i++)
            {
                RegionRouteResult route = baseline.Routes[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool selected = i == _selectedRoute;
                    if (GUILayout.Toggle(selected, $"{route.Route.routeName} / {route.Style.styleName}", EditorStyles.miniButtonLeft, GUILayout.Width(260f)) && !selected)
                        _selectedRoute = i;
                    foreach (RegionExpRewardModel model in AllModels)
                    {
                        RegionRouteResult modelRoute = _reports[model].Routes[i];
                        int target = GetLastTargetMin(modelRoute);
                        string mark = modelRoute.FinalLevel < target ? " ▼" : string.Empty;
                        GUILayout.Label($"Lv.{modelRoute.FinalLevel} (목표 {target}+){mark}", GUILayout.Width(150f));
                    }
                }
            }

            EditorGUILayout.Space(6f);
        }

        private void DrawRouteSteps()
        {
            RegionSimulationReport report = _reports[_model];
            if (report.Routes.Count == 0)
                return;

            RegionRouteResult route = report.Routes[Mathf.Clamp(_selectedRoute, 0, report.Routes.Count - 1)];
            EditorGUILayout.LabelField($"{route.Route.routeName} / {route.Style.styleName} — {_model}", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                Header("권역", 150f);
                Header("목표", 60f);
                Header("도착→이탈", 80f);
                Header("배치 최소/중앙/최대", 120f);
                Header("중앙 차", 56f);
                Header("최대 차", 56f);
                Header("획득 EXP", 80f);
                Header("동료 레벨", 120f);
                Header("처치 시간 단독(파티) · 위험도", 300f);
                Header("톱니·동료격차·재생성·드랍", 330f);
                Header("판정", 90f);
            }

            foreach (RegionStepResult step in route.Steps)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label($"{step.Region.displayName} ({step.Region.regionId}·T{step.Region.tier})", GUILayout.Width(150f));
                    GUILayout.Label($"{step.Region.targetLevelMin}–{step.Region.targetLevelMax}", GUILayout.Width(60f));
                    GUILayout.Label($"{step.ArrivalLevel}→{step.ExitLevel}", GUILayout.Width(80f));
                    GUILayout.Label(step.EncounterCount > 0 ? $"{step.MinLevel}/{step.MedianLevel}/{step.MaxLevel}" : "-", GUILayout.Width(120f));
                    GUILayout.Label(step.EncounterCount > 0 ? $"{step.MedianGap:+0;-0;0}" : "-", GUILayout.Width(56f));
                    GUILayout.Label(step.EncounterCount > 0 ? $"{step.MaxGap:+0;-0;0}" : "-", GUILayout.Width(56f));
                    GUILayout.Label(step.ExpGained.ToString("N0"), GUILayout.Width(80f));
                    GUILayout.Label(FormatMembers(step), GUILayout.Width(120f));
                    GUILayout.Label(FormatCombat(step), GUILayout.Width(300f));
                    GUILayout.Label(FormatExtras(step, _profile), GUILayout.Width(330f));
                    DrawVerdict(step.Verdict, 90f);
                }
            }

            EditorGUILayout.Space(6f);
        }

        private void DrawAdjacency()
        {
            List<RegionAdjacencyFinding> findings = _reports[_model].Adjacency;
            EditorGUILayout.LabelField($"인접 조우 레벨 급등 ({_profile.adjacencyRadius:F0}m 안, {_profile.adjacencyLevelGap}레벨 이상): {findings.Count}건", EditorStyles.boldLabel);
            foreach (RegionAdjacencyFinding finding in findings)
            {
                EditorGUILayout.LabelField(
                    $"Δ{finding.LevelGap}  {finding.GroupA}(Lv.{finding.LevelA}·{finding.RegionA}) ↔ {finding.GroupB}(Lv.{finding.LevelB}·{finding.RegionB})  {finding.Distance:F0}m",
                    EditorStyles.miniLabel);
            }

            EditorGUILayout.Space(6f);
        }

        private void DrawSpecies()
        {
            List<RegionSpeciesFinding> findings = _reports[_model].Species;
            EditorGUILayout.LabelField($"종 구성 문제: {findings.Count}건", EditorStyles.boldLabel);
            foreach (RegionSpeciesFinding finding in findings)
                EditorGUILayout.LabelField(FormatSpecies(finding), EditorStyles.miniLabel);
            EditorGUILayout.Space(6f);
        }

        private static string FormatSpecies(RegionSpeciesFinding finding)
        {
            string reason = finding.OutsideAllowedRegion ? "허용 권역 밖" : "한 계열 과다";
            return $"{finding.RegionId}: {finding.Family} {finding.Count}/{finding.RegionTotal} ({reason}) — {string.Join(", ", finding.Groups)}";
        }

        private void DrawWarnings()
        {
            List<string> warnings = new(_loader.LoadWarnings);
            warnings.AddRange(_reports[_model].Warnings);
            _showWarnings = EditorGUILayout.Foldout(_showWarnings, $"데이터 경고 {warnings.Count}건", true);
            if (!_showWarnings)
                return;
            foreach (string warning in warnings)
                EditorGUILayout.LabelField(warning, EditorStyles.miniLabel);
        }

        /// <summary>동료(조작 캐릭터 제외)의 도착 레벨. 벤치는 괄호.</summary>
        private static string FormatMembers(RegionStepResult step)
        {
            if (step.Members.Count <= 1)
                return "-";
            var sb = new StringBuilder();
            for (int i = 1; i < step.Members.Count; i++)
            {
                RegionMemberLevel member = step.Members[i];
                if (sb.Length > 0)
                    sb.Append(' ');
                sb.Append(member.BattleMember ? $"{member.Arrival}" : $"({member.Arrival})");
            }

            return sb.ToString();
        }

        /// <summary>등급별 파티 처치 시간 중앙값(목표 밖이면 !)과 위험도 중앙값·최대.</summary>
        private static string FormatCombat(RegionStepResult step)
        {
            RegionCombatSummary combat = step.Combat;
            if (combat == null || combat.Grades.Count == 0)
                return "-";
            var sb = new StringBuilder();
            foreach (RegionGradeCombat grade in combat.Grades)
            {
                string format = grade.MedianSoloTtk >= 20f ? "0" : "0.0";
                sb.Append(GradeLabel(grade.Grade)).Append(' ')
                  .Append(grade.MedianSoloTtk.ToString(format)).Append('s');
                if (!grade.TtkWithinTarget)
                    sb.Append('!');
                sb.Append('(').Append(grade.MedianPartyTtk.ToString(format)).Append(")  ");
            }

            sb.Append($"위험 {combat.MedianDanger:0.00}/{combat.MaxDanger:0.00}");
            if (!combat.DangerWithinTarget)
                sb.Append('!');
            return sb.ToString();
        }

        /// <summary>말미 톱니(○/×), 등급별 동료 격차(한도 초과 !), 재생성 효율(상한 초과 !), 첫 처치 드랍 기대값.</summary>
        private static string FormatExtras(RegionStepResult step, RegionProgressionProfileSO profile)
        {
            var sb = new StringBuilder();
            sb.Append(step.ExitCombat == null ? "톱니 -" : step.SawtoothHolds ? "톱니 ○" : "톱니 ×");
            if (step.Combat != null)
            {
                foreach (RegionGradeCombat grade in step.Combat.Grades)
                {
                    sb.Append("  ").Append(GradeLabel(grade.Grade)).Append(" 동료×").Append(grade.CompanionRatio.ToString("0.00"));
                    if (!grade.CompanionGapWithinLimit)
                        sb.Append('!');
                }
            }

            sb.Append($"  재생 {step.RespawnExpRatio:0.00}");
            if (step.RespawnExpRatio > profile.respawnEfficiencyMax)
                sb.Append('!');
            sb.Append($"  재료 {step.ExpectedMaterials:0.#}/장비 {step.ExpectedEquipment:0.#}");
            if (step.HasPowerShare)
                sb.Append($"  기여 스킬{step.SkillShare * 100f:0}/장비{step.EquipmentShare * 100f:0}/동료{step.CompanionShare * 100f:0}%");
            if (step.SetChainSessions > 0f)
                sb.Append($"  세트사슬 {step.SetChainSessions:0.0}회[설계]");
            return sb.ToString();
        }

        private static string GradeLabel(MonsterActorGrade grade) => grade switch
        {
            MonsterActorGrade.Weak => "약",
            MonsterActorGrade.Elite => "정",
            MonsterActorGrade.Boss => "보",
            _ => "일",
        };

        private static void DrawVerdict(RegionDifficultyVerdict verdict, float width)
        {
            Color previous = GUI.color;
            GUI.color = verdict switch
            {
                RegionDifficultyVerdict.Wall => new Color(1f, 0.45f, 0.4f),
                RegionDifficultyVerdict.Hard => new Color(1f, 0.8f, 0.35f),
                RegionDifficultyVerdict.Trivial => new Color(0.6f, 0.75f, 1f),
                _ => previous,
            };
            GUILayout.Label(ToKorean(verdict), EditorStyles.boldLabel, GUILayout.Width(width));
            GUI.color = previous;
        }

        private static string BuildMarkdown(
            RegionProgressionProfileSO profile,
            RegionProgressionDataLoader loader,
            Dictionary<RegionExpRewardModel, RegionSimulationReport> reports,
            RegionExpRewardModel detailModel)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"## 권역 성장 시뮬레이션 — {profile.name}");
            sb.AppendLine();
            sb.AppendLine($"조우 {loader.Encounters.Count}개체, 곡선 {(loader.LevelCurve != null ? loader.LevelCurve.name : "폴백 100·L^1.5")}, 출전 경험치 비율 {profile.battleMemberExpRate:F2}.");
            sb.AppendLine();
            sb.Append("| 경로 / 성향 |");
            foreach (RegionExpRewardModel model in AllModels)
                sb.Append($" {model} |");
            sb.AppendLine();
            sb.Append("|---|");
            foreach (RegionExpRewardModel _ in AllModels)
                sb.Append("---|");
            sb.AppendLine();

            RegionSimulationReport baseline = reports[RegionExpRewardModel.DefinitionFlat];
            for (int i = 0; i < baseline.Routes.Count; i++)
            {
                sb.Append($"| {baseline.Routes[i].Route.routeName} / {baseline.Routes[i].Style.styleName} |");
                foreach (RegionExpRewardModel model in AllModels)
                {
                    RegionRouteResult route = reports[model].Routes[i];
                    sb.Append($" Lv.{route.FinalLevel} (목표 {GetLastTargetMin(route)}+) |");
                }
                sb.AppendLine();
            }

            RegionSimulationReport detail = reports[detailModel];
            foreach (RegionRouteResult route in detail.Routes)
            {
                sb.AppendLine();
                sb.AppendLine($"### {route.Route.routeName} / {route.Style.styleName} — {detailModel}");
                sb.AppendLine();
                sb.AppendLine("| 권역 | 목표 | 도착→이탈 | 배치 최소/중앙/최대 | 중앙 차 | 최대 차 | 획득 EXP | 동료 레벨 | 처치 시간 단독(파티)·위험도 중앙/최대 | 톱니·동료격차·재생성·드랍 | 판정 |");
                sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
                foreach (RegionStepResult step in route.Steps)
                {
                    string levels = step.EncounterCount > 0 ? $"{step.MinLevel}/{step.MedianLevel}/{step.MaxLevel}" : "-";
                    string median = step.EncounterCount > 0 ? $"{step.MedianGap:+0;-0;0}" : "-";
                    string max = step.EncounterCount > 0 ? $"{step.MaxGap:+0;-0;0}" : "-";
                    sb.AppendLine($"| {step.Region.displayName} ({step.Region.regionId}) | {step.Region.targetLevelMin}–{step.Region.targetLevelMax} | {step.ArrivalLevel}→{step.ExitLevel} | {levels} | {median} | {max} | {step.ExpGained:N0} | {FormatMembers(step)} | {FormatCombat(step)} | {FormatExtras(step, profile)} | {ToKorean(step.Verdict)} |");
                }
            }

            sb.AppendLine();
            sb.AppendLine($"### 인접 조우 레벨 급등 ({profile.adjacencyRadius:F0}m, {profile.adjacencyLevelGap}레벨 이상)");
            sb.AppendLine();
            foreach (RegionAdjacencyFinding finding in detail.Adjacency)
                sb.AppendLine($"- Δ{finding.LevelGap}: {finding.GroupA}(Lv.{finding.LevelA}·{finding.RegionA}) ↔ {finding.GroupB}(Lv.{finding.LevelB}·{finding.RegionB}), {finding.Distance:F0}m");

            sb.AppendLine();
            sb.AppendLine("### 종 구성");
            sb.AppendLine();
            foreach (RegionSpeciesFinding finding in detail.Species)
                sb.AppendLine($"- {FormatSpecies(finding)}");

            sb.AppendLine();
            sb.AppendLine("### 데이터 경고");
            sb.AppendLine();
            foreach (string warning in loader.LoadWarnings)
                sb.AppendLine($"- {warning}");
            foreach (string warning in detail.Warnings)
                sb.AppendLine($"- {warning}");
            return sb.ToString();
        }

        private static int GetLastTargetMin(RegionRouteResult route)
            => route.Steps.Count > 0 ? route.Steps[route.Steps.Count - 1].Region.targetLevelMin : 1;

        private static string ToKorean(RegionDifficultyVerdict verdict) => verdict switch
        {
            RegionDifficultyVerdict.Comfortable => "적정",
            RegionDifficultyVerdict.Hard => "어려움",
            RegionDifficultyVerdict.Wall => "벽",
            RegionDifficultyVerdict.Trivial => "너무 쉬움",
            _ => "조우 없음",
        };

        private static void Header(string text, float width)
            => GUILayout.Label(text, EditorStyles.miniBoldLabel, GUILayout.Width(width));

        private static RegionProgressionProfileSO FindFirstProfile()
        {
            string[] guids = AssetDatabase.FindAssets("t:RegionProgressionProfileSO");
            if (guids.Length == 0)
                return null;
            Array.Sort(guids, StringComparer.Ordinal);
            return AssetDatabase.LoadAssetAtPath<RegionProgressionProfileSO>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }
}
#endif
