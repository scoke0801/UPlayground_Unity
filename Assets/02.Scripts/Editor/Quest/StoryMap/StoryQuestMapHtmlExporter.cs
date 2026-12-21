using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Quest.StoryMap;
using UPlayGround.Data.UI;

namespace UPlayGround.Editor.Quest
{
    /// <summary>
    /// 진행 지도 모델을 공유용 단일 HTML로 저장한다. 창과 같은 모델을 쓰므로 지점 목록을 따로 관리하지 않는다.
    /// 저장소에 큰 파일 변경이 매번 생기지 않도록 자동 저장하지 않고 사용자가 누를 때만 쓴다.
    /// </summary>
    public static class StoryQuestMapHtmlExporter
    {
        private const string TemplateName = "StoryQuestMapTemplate";
        private const int ImageSize = 2048;
        private const int JpegQuality = 82;

        // 틀의 SVG viewBox 한 변. 배경을 정사각으로 줄여 넣으므로 이 좌표계에 표식을 놓는다.
        private const float CanvasSize = 4096f;

        public static bool TryExport(StoryQuestMapProfileSO profile, StoryQuestMapModel model, out string outputPath, out string error)
        {
            outputPath = null;
            if (profile == null || string.IsNullOrWhiteSpace(profile.htmlExportPath))
            {
                error = "프로필의 HTML 저장 경로가 비어 있습니다.";
                return false;
            }

            if (!TryLoadTemplate(out string template, out error))
                return false;
            if (!TryEncodeBackground(profile, out string imageBase64, out error))
                return false;

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            outputPath = Path.GetFullPath(Path.Combine(projectRoot, profile.htmlExportPath));
            string outputDirectory = Path.GetDirectoryName(outputPath);

            string json = BuildJson(profile, model, projectRoot, outputDirectory);
            string title = $"{profile.mapId} 스토리·퀘스트 진행 지도";
            string html = template
                .Replace("__TITLE__", title)
                .Replace("__MAP__", imageBase64)
                .Replace("__DATA__", json);
            Directory.CreateDirectory(outputDirectory);
            File.WriteAllText(outputPath, html, new UTF8Encoding(false));
            return true;
        }

        private static bool TryLoadTemplate(out string template, out string error)
        {
            foreach (string guid in AssetDatabase.FindAssets(TemplateName))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
                {
                    template = File.ReadAllText(path, Encoding.UTF8);
                    error = null;
                    return true;
                }
            }

            template = null;
            error = $"{TemplateName}.html 틀을 찾지 못했습니다.";
            return false;
        }

        /// <summary>임포트 설정과 무관하게 원본 PNG를 읽어 줄인다. 4096 원본을 그대로 넣으면 HTML이 수 MB가 된다.</summary>
        private static bool TryEncodeBackground(StoryQuestMapProfileSO profile, out string base64, out string error)
        {
            base64 = null;
            Sprite sprite = profile.minimap != null ? profile.minimap.backgroundSprite : null;
            string path = sprite != null ? AssetDatabase.GetAssetPath(sprite) : null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                error = "미니맵 배경 이미지를 찾지 못했습니다.";
                return false;
            }

            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            RenderTexture target = RenderTexture.GetTemporary(ImageSize, ImageSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            var resized = new Texture2D(ImageSize, ImageSize, TextureFormat.RGB24, false);
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(path)))
                {
                    error = $"이미지를 읽지 못했습니다: {path}";
                    return false;
                }

                Graphics.Blit(source, target);
                RenderTexture.active = target;
                resized.ReadPixels(new Rect(0, 0, ImageSize, ImageSize), 0, 0);
                resized.Apply();
                base64 = Convert.ToBase64String(resized.EncodeToJPG(JpegQuality));
                error = null;
                return true;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(source);
                UnityEngine.Object.DestroyImmediate(resized);
            }
        }

        private static string BuildJson(StoryQuestMapProfileSO profile, StoryQuestMapModel model, string projectRoot, string outputDirectory)
        {
            var json = new StringBuilder(32 * 1024);
            json.Append("{\"points\":[");
            bool first = true;
            MinimapIconConfigSO minimap = profile.minimap;
            foreach (StoryMapQuestPoint point in model.Quests)
            {
                if (point.TryGetRepresentativeXZ(out Vector2 xz))
                    AppendQuest(json, minimap, point, xz, projectRoot, outputDirectory, ref first);
            }

            foreach (StoryMapBossPoint boss in model.Bosses)
                AppendBoss(json, minimap, boss, ref first);

            json.Append("],\"segs\":[");
            for (int i = 0; i < model.Segments.Count; i++)
            {
                StoryMapSegmentSummary summary = model.Segments[i];
                if (i > 0)
                    json.Append(',');
                json.Append("{\"n\":").Append(summary.Number)
                    .Append(",\"name\":").Append(Quote($"{StoryQuestMapPresentation.SegmentLabel(summary.Number)} {summary.Title}"))
                    .Append(",\"where\":").Append(Quote(summary.Regions))
                    .Append(",\"tone\":").Append(Quote(summary.ImplementedQuests > 0 ? "impl" : summary.PlannedQuestsWithoutData > 0 ? "main" : "todo"))
                    .Append(",\"count\":").Append(Quote(StoryQuestMapPresentation.SegmentCountLine(summary)))
                    .Append('}');
            }

            json.Append("],\"pending\":[");
            for (int i = 0; i < profile.pendingDecisions.Count; i++)
            {
                if (i > 0)
                    json.Append(',');
                json.Append(Quote(profile.pendingDecisions[i]));
            }

            json.Append("],\"issues\":[");
            for (int i = 0; i < model.Issues.Count; i++)
            {
                if (i > 0)
                    json.Append(',');
                json.Append(Quote(model.Issues[i].Message));
            }

            json.Append(']');
            AppendPlacements(json, minimap, model);
            AppendTiers(json, minimap, model);
            json.Append(",\"generated\":").Append(Quote(DateTime.Now.ToString("yyyy-MM-dd HH:mm")));
            json.Append('}');
            return json.ToString();
        }

        private static void AppendQuest(
            StringBuilder json,
            MinimapIconConfigSO minimap,
            StoryMapQuestPoint point,
            Vector2 xz,
            string projectRoot,
            string outputDirectory,
            ref bool first)
        {
            StoryMapMarkerLayer layer = StoryQuestMapPresentation.LayerOf(point);
            var notes = new List<string>();
            if (point.Plan != null)
            {
                notes.Add($"설계 {StoryQuestMapPresentation.DesignLabel(point.Plan.design)} · 검증(수동 기록) {StoryQuestMapPresentation.VerificationLabel(point.Plan.verification)}");
                if (!string.IsNullOrWhiteSpace(point.Plan.note))
                    notes.Add(point.Plan.note);
            }
            if (point.UnresolvedLocationIds.Count > 0)
                notes.Add($"위치 없음: {string.Join(", ", point.UnresolvedLocationIds)}");

            string status = point.IsImplemented
                ? $"퀘스트 데이터 있음 · 목표 지점 {point.Locations.Count}곳. {point.Quest.questDescription}"
                : "퀘스트 데이터 없음 · 지역 기준점에 표시";

            BeginPoint(json, ref first);
            json.Append("\"id\":").Append(Quote(point.QuestId))
                .Append(",\"layer\":").Append(Quote(layer switch
                {
                    StoryMapMarkerLayer.ImplementedQuest => "impl",
                    StoryMapMarkerLayer.PlannedQuest => "draft",
                    _ => "todo",
                }))
                .Append(",\"ev\":").Append(Quote(point.Plan != null && point.Plan.verification >= StoryMapVerification.IsolatedPlay ? "iso" : "static"))
                .Append(",\"seg\":").Append(point.Segment)
                .Append(",\"kind\":").Append(Quote(StoryQuestMapPresentation.KindLabel(point)))
                .Append(",\"title\":").Append(Quote(StoryQuestMapPresentation.QuestTitle(point)))
                .Append(",\"x\":").Append(Mathf.RoundToInt(xz.x))
                .Append(",\"z\":").Append(Mathf.RoundToInt(xz.y));
            AppendCanvasPosition(json, minimap, xz);
            json.Append(",\"status\":").Append(Quote(status))
                .Append(",\"note\":").Append(Quote(string.Join(" / ", notes)))
                .Append(",\"quest\":").Append(Quote(point.QuestId))
                .Append(",\"links\":[");
            if (point.Plan != null && !string.IsNullOrWhiteSpace(point.Plan.docPath))
            {
                string relative = Path.GetRelativePath(outputDirectory, Path.Combine(projectRoot, point.Plan.docPath)).Replace('\\', '/');
                json.Append("[\"근거 문서\",").Append(Quote(relative)).Append(']');
            }
            json.Append(']');

            List<Vector2> path = StoryQuestMapPresentation.PathOf(point);
            if (path.Count > 1)
                AppendLine(json, minimap, path);
            json.Append('}');
        }

        private static void AppendBoss(StringBuilder json, MinimapIconConfigSO minimap, StoryMapBossPoint boss, ref bool first)
        {
            var planned = new List<string>();
            foreach (StoryMapPlanEntry entry in boss.PlannedBy)
                planned.Add($"{entry.title}({Vector2.Distance(entry.anchorXZ, new Vector2(boss.Position.x, boss.Position.z)):0}m)");

            BeginPoint(json, ref first);
            json.Append("\"id\":").Append(Quote($"boss:{boss.ActorId}:{boss.CellId}"))
                .Append(",\"layer\":\"boss\",\"ev\":\"static\"")
                .Append(",\"seg\":").Append(boss.Segment)
                .Append(",\"kind\":").Append(Quote(boss.IsQuestWired ? "보스 · 퀘스트 연결" : "보스 · 배치만"))
                .Append(",\"title\":").Append(Quote(StoryQuestMapPresentation.BossTitle(boss)))
                .Append(",\"x\":").Append(Mathf.RoundToInt(boss.Position.x))
                .Append(",\"z\":").Append(Mathf.RoundToInt(boss.Position.z));
            AppendCanvasPosition(json, minimap, new Vector2(boss.Position.x, boss.Position.z));
            json.Append(",\"status\":").Append(Quote(boss.IsQuestWired
                    ? $"처치가 '{boss.WiredQuestId}' 진행으로 이어진다."
                    : "배치만 있고 처치를 세는 퀘스트 목표가 없다."))
                .Append(",\"note\":").Append(Quote(planned.Count > 0 ? "계획: " + string.Join(", ", planned) : string.Empty))
                .Append(",\"quest\":null,\"links\":[]");

            if (boss.PlannedBy.Count > 0 && boss.PlannedBy[0].anchorXZ != Vector2.zero)
                AppendLine(json, minimap, new List<Vector2> { boss.PlannedBy[0].anchorXZ, new(boss.Position.x, boss.Position.z) });
            json.Append('}');
        }

        /// <summary>배치 점. 키는 짧게 둔다(몬스터 수백 개가 들어가도 HTML이 커지지 않게).</summary>
        private static void AppendPlacements(StringBuilder json, MinimapIconConfigSO minimap, StoryQuestMapModel model)
        {
            json.Append(",\"pl\":[");
            for (int i = 0; i < model.Placements.Count; i++)
            {
                StoryMapPlacementPoint point = model.Placements[i];
                if (i > 0)
                    json.Append(',');
                string kind = point.Kind switch
                {
                    StoryMapPlacementKind.Monster => "m",
                    StoryMapPlacementKind.Npc => "n",
                    _ => "i",
                };
                json.Append("{\"id\":").Append(Quote(point.Key))
                    .Append(",\"k\":\"").Append(kind).Append('"')
                    .Append(",\"g\":").Append(Quote(point.Kind == StoryMapPlacementKind.Monster ? StoryQuestMapPresentation.GradeKey(point.Grade) : string.Empty))
                    .Append(",\"cat\":").Append(Quote(point.Category))
                    .Append(",\"catL\":").Append(Quote(StoryQuestMapPresentation.KindLabel(point)))
                    .Append(",\"name\":").Append(Quote(string.IsNullOrWhiteSpace(point.Name) ? point.ActorId : point.Name))
                    .Append(",\"aid\":").Append(Quote(point.ActorId))
                    .Append(",\"cell\":").Append(Quote(point.CellId))
                    .Append(",\"lv\":").Append(point.Kind == StoryMapPlacementKind.Monster ? point.Level : 0)
                    .Append(",\"lf\":").Append(point.IsLevelFallback ? 1 : 0)
                    .Append(",\"t\":").Append(point.Tier)
                    .Append(",\"reg\":").Append(Quote(point.RegionId))
                    .Append(",\"regN\":").Append(Quote(point.RegionName))
                    .Append(",\"tmin\":").Append(point.TargetLevelMin)
                    .Append(",\"tmax\":").Append(point.TargetLevelMax)
                    .Append(",\"out\":").Append(point.IsOutsideTargetBand ? 1 : 0)
                    .Append(",\"story\":").Append(point.IsStoryEncounter ? 1 : 0)
                    .Append(",\"src\":").Append(Quote(point.Source))
                    .Append(",\"x\":").Append(Mathf.RoundToInt(point.Position.x))
                    .Append(",\"z\":").Append(Mathf.RoundToInt(point.Position.z));
                AppendCanvasPosition(json, minimap, new Vector2(point.Position.x, point.Position.z));
                json.Append('}');
            }

            json.Append(']');
        }

        private static void AppendTiers(StringBuilder json, MinimapIconConfigSO minimap, StoryQuestMapModel model)
        {
            json.Append(",\"tiers\":[");
            for (int i = 0; i < model.Tiers.Count; i++)
            {
                StoryMapTierSummary tier = model.Tiers[i];
                if (i > 0)
                    json.Append(',');
                json.Append("{\"t\":").Append(tier.Tier)
                    .Append(",\"color\":").Append(Quote(StoryQuestMapPresentation.TierColorHex(tier.Tier)))
                    .Append(",\"min\":").Append(tier.TargetLevelMin)
                    .Append(",\"max\":").Append(tier.TargetLevelMax)
                    .Append(",\"unset\":").Append(tier.LevelUnset)
                    .Append(",\"out\":").Append(tier.OutsideBand)
                    .Append(",\"grades\":{");
                for (int g = 0; g < StoryQuestMapPresentation.GradeOrder.Length; g++)
                {
                    var grade = StoryQuestMapPresentation.GradeOrder[g];
                    if (g > 0)
                        json.Append(',');
                    json.Append('"').Append(StoryQuestMapPresentation.GradeKey(grade)).Append("\":").Append(tier.MonstersByGrade[(int)grade]);
                }

                json.Append("},\"regions\":[");
                for (int r = 0; r < tier.Regions.Count; r++)
                {
                    StoryMapRegionSummary region = tier.Regions[r];
                    if (r > 0)
                        json.Append(',');
                    json.Append("{\"id\":").Append(Quote(region.RegionId))
                        .Append(",\"name\":").Append(Quote(region.DisplayName))
                        .Append(",\"min\":").Append(region.TargetLevelMin)
                        .Append(",\"max\":").Append(region.TargetLevelMax)
                        .Append(",\"n\":").Append(region.MonsterCount)
                        .Append(",\"ln\":").Append(region.LeveledCount)
                        .Append(",\"unset\":").Append(region.LevelUnset)
                        .Append(",\"pmin\":").Append(region.PlacedLevelMin)
                        .Append(",\"pmax\":").Append(region.PlacedLevelMax)
                        .Append(",\"out\":").Append(region.OutsideBand);
                    if (region.AnchorXZ != Vector2.zero)
                        AppendCanvasPosition(json, minimap, region.AnchorXZ);
                    json.Append('}');
                }

                json.Append("]}");
            }

            json.Append(']');
        }

        private static Vector2 ToCanvas(MinimapIconConfigSO minimap, Vector2 worldXZ)
        {
            Vector2 normalized = minimap.WorldToMapImagePos(new Vector3(worldXZ.x, 0f, worldXZ.y), Vector2.one);
            return new Vector2((normalized.x + 0.5f) * CanvasSize, (0.5f - normalized.y) * CanvasSize);
        }

        private static void AppendCanvasPosition(StringBuilder json, MinimapIconConfigSO minimap, Vector2 worldXZ)
        {
            Vector2 canvas = ToCanvas(minimap, worldXZ);
            json.Append(",\"px\":").Append(Mathf.RoundToInt(canvas.x))
                .Append(",\"py\":").Append(Mathf.RoundToInt(canvas.y));
        }

        private static void BeginPoint(StringBuilder json, ref bool first)
        {
            if (!first)
                json.Append(',');
            first = false;
            json.Append('{');
        }

        private static void AppendLine(StringBuilder json, MinimapIconConfigSO minimap, List<Vector2> worldPath)
        {
            json.Append(",\"line\":[");
            for (int i = 0; i < worldPath.Count; i++)
            {
                if (i > 0)
                    json.Append(',');
                Vector2 canvas = ToCanvas(minimap, worldPath[i]);
                json.Append('[').Append(Mathf.RoundToInt(canvas.x)).Append(',').Append(Mathf.RoundToInt(canvas.y)).Append(']');
            }
            json.Append(']');
        }

        private static string Quote(string value)
        {
            if (value == null)
                return "\"\"";

            var builder = new StringBuilder(value.Length + 2);
            builder.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': break;
                    case '\t': builder.Append("\\t"); break;
                    // </script>로 문서가 끊기지 않도록 꺾쇠를 이스케이프한다.
                    case '<': builder.Append("\\u003c"); break;
                    case '>': builder.Append("\\u003e"); break;
                    default:
                        if (c < 0x20)
                            builder.Append("\\u").Append(((int)c).ToString("x4"));
                        else
                            builder.Append(c);
                        break;
                }
            }
            builder.Append('"');
            return builder.ToString();
        }
    }
}
