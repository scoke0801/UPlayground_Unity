using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Quest;
using UPlayGround.Data.Quest.StoryMap;

namespace UPlayGround.Editor.Quest
{
    /// <summary>진행 지도 창과 HTML 내보내기가 같은 표식·문구를 쓰도록 모델을 표시용 값으로 바꾼다.</summary>
    public static class StoryQuestMapPresentation
    {
        public static StoryMapMarkerLayer LayerOf(StoryMapQuestPoint point)
        {
            if (point.IsImplemented)
                return StoryMapMarkerLayer.ImplementedQuest;
            return point.Plan.design is StoryMapDesignState.Deferred or StoryMapDesignState.NotStarted
                ? StoryMapMarkerLayer.DeferredQuest
                : StoryMapMarkerLayer.PlannedQuest;
        }

        public static StoryMapMarkerLayer LayerOf(StoryMapBossPoint boss)
            => boss.IsQuestWired ? StoryMapMarkerLayer.BossWired : StoryMapMarkerLayer.BossPlacedOnly;

        public static string LayerLabel(StoryMapMarkerLayer layer) => layer switch
        {
            StoryMapMarkerLayer.ImplementedQuest => "퀘스트 데이터 있음",
            StoryMapMarkerLayer.PlannedQuest => "계획 (데이터 없음)",
            StoryMapMarkerLayer.DeferredQuest => "보류 · 시작 전",
            StoryMapMarkerLayer.BossWired => "보스 · 퀘스트 연결",
            StoryMapMarkerLayer.BossPlacedOnly => "보스 · 배치만",
            _ => layer.ToString(),
        };

        public static string KindLabel(StoryMapQuestPoint point)
        {
            if (point.Plan != null)
            {
                return point.Plan.kind switch
                {
                    StoryMapEntryKind.Main => "본선",
                    StoryMapEntryKind.Companion => "합류",
                    _ => "선택",
                };
            }

            return point.Quest != null && point.Quest.questType == QuestType.Main ? "본선" : "선택";
        }

        public static string DesignLabel(StoryMapDesignState state) => state switch
        {
            StoryMapDesignState.NotStarted => "시작 전",
            StoryMapDesignState.Outline => "줄기만",
            StoryMapDesignState.SceneDraft => "장면 초안",
            StoryMapDesignState.Confirmed => "확정",
            StoryMapDesignState.Deferred => "보류",
            _ => state.ToString(),
        };

        public static string VerificationLabel(StoryMapVerification verification) => verification switch
        {
            StoryMapVerification.AutomatedCheck => "자동·정적 검사까지",
            StoryMapVerification.IsolatedPlay => "격리 Play(보조 포함)까지",
            StoryMapVerification.UserConfirmed => "사용자 확인",
            _ => "기록 없음",
        };

        public static string SegmentLabel(int segment)
        {
            const string circled = "①②③④⑤⑥⑦⑧⑨";
            if (segment <= 0)
                return "미분류";
            return segment <= circled.Length ? circled[segment - 1].ToString() : segment.ToString();
        }

        public static string BossTitle(StoryMapBossPoint boss)
            => $"{boss.DisplayName} · {boss.CellId} Lv.{boss.Level}";

        public static string QuestTitle(StoryMapQuestPoint point)
            => string.IsNullOrWhiteSpace(point.Title) ? point.QuestId : point.Title;

        /// <summary>목표 지점을 순서대로 잇는 경로. 같은 지점을 연달아 가리키면 한 번만 넣는다.</summary>
        public static List<Vector2> PathOf(StoryMapQuestPoint point)
        {
            var path = new List<Vector2>(point.Locations.Count);
            foreach (StoryMapObjectiveLocation location in point.Locations)
            {
                var xz = new Vector2(location.Position.x, location.Position.z);
                if (path.Count == 0 || path[^1] != xz)
                    path.Add(xz);
            }

            return path;
        }

        public static string SegmentCountLine(StoryMapSegmentSummary summary)
            => $"퀘스트 데이터 {summary.ImplementedQuests} · 계획만 {summary.PlannedQuestsWithoutData} · "
               + $"보스 배치 {summary.BossesPlaced}(연결 {summary.BossesWired})";

        // ── 배치·난이도 구간 ──────────────────────────────────────
        // 난이도 구간은 한 색상의 명도 단계(주황 계열, 어두운 배경 기준 검증)로, 몬스터 등급은 모양과 크기로 나타낸다.
        // NPC·상호작용은 구간 색과 다른 색상(파랑·청록)을 써서 지도 위 모든 쌍이 구분되게 한다.

        public static readonly string[] TierHex = { "#fed7aa", "#fb923c", "#ea580c", "#b45309" };
        public const string UnknownTierHex = "#94a3b8";
        public const string NpcHex = "#338ced";
        public const string InteractionHex = "#00a888";
        public const string OutsideBandHex = "#dc3c3d";

        /// <summary>등급 표시 순서. 위협이 큰 것부터.</summary>
        public static readonly MonsterActorGrade[] GradeOrder =
        {
            MonsterActorGrade.Boss, MonsterActorGrade.Elite, MonsterActorGrade.Normal, MonsterActorGrade.Weak,
        };

        public static string TierColorHex(int tier)
            => tier < 0 ? UnknownTierHex : TierHex[Mathf.Min(tier, TierHex.Length - 1)];

        public static Color TierColor(int tier) => ParseHex(TierColorHex(tier));
        public static Color NpcColor => ParseHex(NpcHex);
        public static Color InteractionColor => ParseHex(InteractionHex);
        public static Color OutsideBandColor => ParseHex(OutsideBandHex);

        public static string TierLabel(int tier) => tier < 0 ? "구간 밖" : $"T{tier}";

        public static string TierTitle(StoryMapTierSummary tier)
            => $"{TierLabel(tier.Tier)} · 목표 Lv.{tier.TargetLevelMin}–{tier.TargetLevelMax}";

        public static string GradeLabel(MonsterActorGrade grade) => grade switch
        {
            MonsterActorGrade.Boss => "보스",
            MonsterActorGrade.Elite => "정예",
            MonsterActorGrade.Weak => "약체",
            _ => "일반",
        };

        public static string GradeKey(MonsterActorGrade grade) => grade switch
        {
            MonsterActorGrade.Boss => "boss",
            MonsterActorGrade.Elite => "elite",
            MonsterActorGrade.Weak => "weak",
            _ => "normal",
        };

        public static StoryMapMarkerShape ShapeOf(StoryMapPlacementPoint point) => point.Kind switch
        {
            StoryMapPlacementKind.Interaction => StoryMapMarkerShape.Square,
            StoryMapPlacementKind.Npc => StoryMapMarkerShape.Circle,
            _ => point.Grade switch
            {
                MonsterActorGrade.Boss => StoryMapMarkerShape.Diamond,
                MonsterActorGrade.Elite => StoryMapMarkerShape.Triangle,
                _ => StoryMapMarkerShape.Circle,
            },
        };

        public static float SizeOf(StoryMapPlacementPoint point) => point.Kind switch
        {
            StoryMapPlacementKind.Monster => point.Grade switch
            {
                MonsterActorGrade.Boss => 1.4f,
                MonsterActorGrade.Elite => 1.05f,
                MonsterActorGrade.Weak => 0.5f,
                _ => 0.75f,
            },
            _ => 0.7f,
        };

        public static Color ColorOf(StoryMapPlacementPoint point) => point.Kind switch
        {
            StoryMapPlacementKind.Npc => NpcColor,
            StoryMapPlacementKind.Interaction => InteractionColor,
            _ => TierColor(point.Tier),
        };

        /// <summary>그리기 순서. 큰 표식이 작은 표식을 가리지 않도록 위협이 낮은 것부터 그린다.</summary>
        public static int DrawOrder(StoryMapPlacementPoint point) => point.Kind switch
        {
            StoryMapPlacementKind.Monster => point.Grade switch
            {
                MonsterActorGrade.Boss => 5,
                MonsterActorGrade.Elite => 4,
                MonsterActorGrade.Normal => 3,
                _ => 2,
            },
            _ => 1,
        };

        public static string KindLabel(StoryMapPlacementPoint point) => point.Kind switch
        {
            StoryMapPlacementKind.Monster => $"{GradeLabel(point.Grade)} 몬스터",
            _ => string.IsNullOrWhiteSpace(point.CategoryLabel) ? "상호작용" : point.CategoryLabel,
        };

        public static string PlacementTitle(StoryMapPlacementPoint point)
        {
            string name = string.IsNullOrWhiteSpace(point.Name) ? point.ActorId ?? point.Key : point.Name;
            return point.Kind == StoryMapPlacementKind.Monster ? $"{name} Lv.{point.Level}" : name;
        }

        public static string RegionLine(StoryMapPlacementPoint point)
            => point.Kind != StoryMapPlacementKind.Monster
                ? "난이도 구간은 몬스터만 셉니다(씬 대상은 권역을 정할 cellId가 없음)."
                : point.HasTier
                ? $"{TierLabel(point.Tier)} {point.RegionName}({point.RegionId}) · 목표 Lv.{point.TargetLevelMin}–{point.TargetLevelMax}"
                : "권역 없음";

        public static string GradeCountLine(StoryMapTierSummary tier)
        {
            var parts = new List<string>(GradeOrder.Length);
            foreach (MonsterActorGrade grade in GradeOrder)
                parts.Add($"{GradeLabel(grade)} {tier.MonstersByGrade[(int)grade]}");
            return string.Join(" · ", parts);
        }

        private static Color ParseHex(string hex)
            => ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.white;
    }
}
