using UnityEngine;
using UnityEngine.UIElements;
using UPlayGround.Data.Quest.StoryMap;

namespace UPlayGround.Editor.Quest
{
    /// <summary>범례·카드에 쓰는 작은 표식 견본. 지도 표식과 같은 모양을 그린다.</summary>
    public sealed class ShapeSwatch : VisualElement
    {
        private readonly StoryMapMarkerShape _shape;
        private readonly Color _color;

        public ShapeSwatch(StoryMapMarkerShape shape, Color color)
        {
            _shape = shape;
            _color = color;
            style.width = 12f;
            style.height = 12f;
            style.marginLeft = 4f;
            style.marginRight = 6f;
            style.flexShrink = 0f;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Vector2 center = contentRect.center;
            float radius = Mathf.Min(contentRect.width, contentRect.height) * 0.42f;
            painter.BeginPath();
            switch (_shape)
            {
                case StoryMapMarkerShape.Diamond:
                    painter.MoveTo(center + new Vector2(0f, -radius));
                    painter.LineTo(center + new Vector2(radius, 0f));
                    painter.LineTo(center + new Vector2(0f, radius));
                    painter.LineTo(center + new Vector2(-radius, 0f));
                    painter.ClosePath();
                    break;
                case StoryMapMarkerShape.Triangle:
                    painter.MoveTo(center + new Vector2(0f, -radius));
                    painter.LineTo(center + new Vector2(radius, radius * 0.8f));
                    painter.LineTo(center + new Vector2(-radius, radius * 0.8f));
                    painter.ClosePath();
                    break;
                case StoryMapMarkerShape.Square:
                    painter.MoveTo(center + new Vector2(-radius * 0.8f, -radius * 0.8f));
                    painter.LineTo(center + new Vector2(radius * 0.8f, -radius * 0.8f));
                    painter.LineTo(center + new Vector2(radius * 0.8f, radius * 0.8f));
                    painter.LineTo(center + new Vector2(-radius * 0.8f, radius * 0.8f));
                    painter.ClosePath();
                    break;
                default:
                    painter.Arc(center, radius, 0f, 360f);
                    break;
            }

            painter.fillColor = _color;
            painter.Fill();
        }
    }

    /// <summary>
    /// 권역 한 줄: 이름과 같은 레벨 눈금 위의 목표 레벨 띠(옅은 면)와 실제 배치 레벨 범위(진한 막대).
    /// 막대가 띠를 벗어나면 그 권역 배치가 목표와 어긋났다는 뜻이다.
    /// </summary>
    public sealed class RegionLevelRow : VisualElement
    {
        private readonly StoryMapRegionSummary _region;
        private readonly Color _color;
        private readonly int _maxLevel;

        public RegionLevelRow(StoryMapRegionSummary region, Color color, int maxLevel)
        {
            _region = region;
            _color = color;
            _maxLevel = Mathf.Max(1, maxLevel);
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.marginTop = 2f;
            tooltip = $"목표 Lv.{region.TargetLevelMin}–{region.TargetLevelMax} · 몬스터 {region.MonsterCount}"
                      + (region.LeveledCount > 0 ? $" · 배치 Lv.{region.PlacedLevelMin}–{region.PlacedLevelMax}" : string.Empty)
                      + (region.OutsideBand > 0 ? $" · 목표 밖 {region.OutsideBand}" : string.Empty)
                      + (region.LevelUnset > 0 ? $" · 레벨 미지정 {region.LevelUnset}" : string.Empty);

            var name = new Label(region.DisplayName);
            name.style.width = 72f;
            name.style.fontSize = 10f;
            name.style.overflow = Overflow.Hidden;
            name.style.color = new Color(0.78f, 0.82f, 0.87f);
            Add(name);

            var bar = new VisualElement();
            bar.style.flexGrow = 1f;
            bar.style.height = 10f;
            bar.generateVisualContent += DrawBar;
            Add(bar);
        }

        private void DrawBar(MeshGenerationContext context)
        {
            Rect rect = context.visualElement.contentRect;
            Painter2D painter = context.painter2D;
            float ToX(int level) => rect.xMin + rect.width * Mathf.Clamp01((level - 1f) / Mathf.Max(1f, _maxLevel - 1f));

            FillRect(painter, new Rect(rect.xMin, rect.center.y - 0.5f, rect.width, 1f), new Color(1f, 1f, 1f, 0.12f));
            float bandStart = ToX(_region.TargetLevelMin);
            float bandEnd = Mathf.Max(bandStart + 2f, ToX(_region.TargetLevelMax));
            FillRect(painter, new Rect(bandStart, rect.yMin + 1f, bandEnd - bandStart, rect.height - 2f), new Color(_color.r, _color.g, _color.b, 0.28f));

            if (_region.LeveledCount == 0)
                return;

            float placedStart = ToX(_region.PlacedLevelMin);
            float placedEnd = Mathf.Max(placedStart + 3f, ToX(_region.PlacedLevelMax));
            Color placed = _region.OutsideBand > 0 ? StoryQuestMapPresentation.OutsideBandColor : _color;
            FillRect(painter, new Rect(placedStart, rect.center.y - 2f, placedEnd - placedStart, 4f), placed);
        }

        private static void FillRect(Painter2D painter, Rect rect, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(rect.xMin, rect.yMin));
            painter.LineTo(new Vector2(rect.xMax, rect.yMin));
            painter.LineTo(new Vector2(rect.xMax, rect.yMax));
            painter.LineTo(new Vector2(rect.xMin, rect.yMax));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
