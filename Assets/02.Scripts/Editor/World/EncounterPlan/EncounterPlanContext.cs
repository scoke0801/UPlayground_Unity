using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Balance;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.World;
using UPlayGround.Editor.Quest;

namespace UPlayGround.Editor.World.EncounterPlan
{
    /// <summary>자리 찾기에 쓰는 기존 배치·제외 지점·액터 크기. 계획을 적용하기 전 한 번 모은다.</summary>
    public sealed class EncounterPlanContext
    {
        public readonly struct ActorShape
        {
            public readonly float Radius;
            public readonly float Height;
            public readonly MonsterActorGrade Grade;

            public ActorShape(float radius, float height, MonsterActorGrade grade)
            {
                Radius = radius;
                Height = height;
                Grade = grade;
            }
        }

        public readonly struct ExistingCell
        {
            public readonly string RegionId;
            public readonly Vector2 Position;

            public ExistingCell(string regionId, Vector2 position)
            {
                RegionId = regionId;
                Position = position;
            }
        }

        public readonly EncounterPlanData Plan;
        public readonly RegionProgressionProfileSO Profile;
        public readonly List<WorldPlacementDataSO> PlacementAssets = new();
        public readonly List<Vector3> ExistingPoints = new();
        public readonly List<ExistingCell> ExistingCells = new();
        public readonly List<Vector2> OpeningPoints = new();
        public readonly List<Vector2> BossPoints = new();
        public readonly List<Vector2> SettlementPoints = new();
        public readonly List<Vector3> InteriorAnchors = new();
        public readonly Dictionary<string, ActorShape> Actors = new(StringComparer.Ordinal);

        public EncounterPlanContext(EncounterPlanData plan)
        {
            Plan = plan;
            Profile = AssetDatabase.LoadAssetAtPath<RegionProgressionProfileSO>(plan.regionProfilePath)
                      ?? throw new InvalidOperationException($"권역 프로필을 찾지 못했습니다: {plan.regionProfilePath}");

            foreach (WorldPlacementDataSO data in Profile.placementData)
            {
                if (data != null)
                    PlacementAssets.Add(data);
            }

            LoadActors();
            CollectExistingPlacements();
            CollectSettlements();
        }

        public bool IsPlanRecord(WorldPlacementRecord record) => record != null && record.groupPresetId == Plan.planId;

        public PlanBand FindBand(string regionId)
        {
            foreach (PlanBand band in Plan.bands)
            {
                if (band.region == regionId)
                    return band;
            }

            throw new InvalidOperationException($"권역 '{regionId}'의 레벨 구간이 계획에 없습니다.");
        }

        public ActorShape RequireActor(string actorId)
            => Actors.TryGetValue(actorId, out ActorShape shape)
                ? shape
                : throw new InvalidOperationException($"액터 정의를 찾지 못했습니다: {actorId}");

        private void LoadActors()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ActorDefinitionSO"))
            {
                var definition = AssetDatabase.LoadAssetAtPath<ActorDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (definition == null || string.IsNullOrEmpty(definition.actorId) || Actors.ContainsKey(definition.actorId))
                    continue;

                float radius = 0.5f, height = 2f;
                CapsuleCollider capsule = definition.prefab != null ? definition.prefab.GetComponentInChildren<CapsuleCollider>(true) : null;
                if (capsule != null)
                {
                    Vector3 scale = capsule.transform.lossyScale;
                    radius = Mathf.Max(0.3f, capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)));
                    height = Mathf.Max(radius * 2f, capsule.height * Mathf.Abs(scale.y));
                }

                Actors.Add(definition.actorId, new ActorShape(radius, height, definition.EffectiveGrade));
            }
        }

        private void CollectExistingPlacements()
        {
            foreach (WorldPlacementDataSO data in PlacementAssets)
            {
                bool isOpening = AssetDatabase.GetAssetPath(data) == Plan.openingAssetPath;
                bool isInterior = AssetDatabase.GetAssetPath(data) == Plan.interiorAssetPath;
                foreach (WorldPlacementRecord record in data.Records)
                {
                    if (record == null || IsPlanRecord(record) || string.IsNullOrEmpty(record.actorId))
                        continue;

                    var xz = new Vector2(record.position.x, record.position.z);
                    ExistingPoints.Add(record.position);
                    if (isOpening)
                        OpeningPoints.Add(xz);
                    if (Actors.TryGetValue(record.actorId, out ActorShape shape) && shape.Grade == MonsterActorGrade.Boss)
                        BossPoints.Add(xz);
                    if (isInterior)
                        InteriorAnchors.Add(record.position);
                    if (!string.IsNullOrEmpty(record.cellId))
                    {
                        RegionProgressionRegion region = RegionProgressionSimulator.AssignRegion(Profile, record.cellId, record.position.x, record.position.z);
                        if (region != null)
                            ExistingCells.Add(new ExistingCell(region.regionId, xz));
                    }
                }
            }
        }

        /// <summary>마을·NPC·상호작용 품목·퀘스트 목표 지점. 몬스터가 이 근처에 서면 진행과 생활 연출을 방해한다.</summary>
        private void CollectSettlements()
        {
            var records = new List<WorldPlacementRecord>();
            foreach (WorldPlacementDataSO data in PlacementAssets)
                records.AddRange(data.Records);

            foreach (var sceneObject in StoryMapSceneObjectCollector.Collect(records))
                SettlementPoints.Add(new Vector2(sceneObject.Position.x, sceneObject.Position.z));
            foreach (Vector3 marker in QuestMarkerLocationIndex.Build(records).Values)
                SettlementPoints.Add(new Vector2(marker.x, marker.z));
        }
    }
}
