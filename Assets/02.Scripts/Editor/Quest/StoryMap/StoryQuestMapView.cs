using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UPlayGround.Data.Quest.StoryMap;
using UPlayGround.Data.UI;

namespace UPlayGround.Editor.Quest
{
    /// <summary>지도에 그릴 표식 종류. 범례 토글과 색이 이 값을 따른다.</summary>
    public enum StoryMapMarkerLayer
    {
        ImplementedQuest = 0,
        PlannedQuest = 1,
        DeferredQuest = 2,
        BossWired = 3,
        BossPlacedOnly = 4,
    }

    /// <summary>표식 모양. 몬스터 등급은 색이 아니라 모양과 크기로 구분해 난이도 구간 색과 겹치지 않게 한다.</summary>
    public enum StoryMapMarkerShape
    {
        Circle = 0,
        Diamond = 1,
        Triangle = 2,
        Square = 3,
    }

    /// <summary>
    /// 미니맵 배경 위에 진행 지도 표식을 그리고 확대·이동·선택을 처리한다.
    /// 표식은 개별 요소 대신 한 번의 벡터 그리기로 처리해 항목이 늘어도 레이아웃 비용이 늘지 않는다.
    /// </summary>
    public sealed class StoryQuestMapView : VisualElement
    {
        public readonly struct Marker
        {
            public readonly object Source;
            public readonly StoryMapMarkerLayer Layer;
            public readonly Vector2 WorldXZ;
            public readonly int Segment;
            public readonly string Label;
            public readonly StoryMapMarkerShape Shape;
            public readonly Color Fill;
            public readonly float Size;
            public readonly bool IsHollow;
            /// <summary>알파가 0이면 강조 테두리를 그리지 않는다.</summary>
            public readonly Color Ring;

            public Marker(object source, StoryMapMarkerLayer layer, Vector2 worldXZ, int segment, string label)
            {
                Source = source;
                Layer = layer;
                WorldXZ = worldXZ;
                Segment = segment;
                Label = label;
                bool isBoss = layer is StoryMapMarkerLayer.BossWired or StoryMapMarkerLayer.BossPlacedOnly;
                Shape = isBoss ? StoryMapMarkerShape.Diamond : StoryMapMarkerShape.Circle;
                Fill = LayerColor(layer);
                Size = isBoss ? 1.2f : 1f;
                IsHollow = layer is StoryMapMarkerLayer.PlannedQuest or StoryMapMarkerLayer.DeferredQuest;
                Ring = Color.clear;
            }

            public Marker(object source, Vector2 worldXZ, string label, StoryMapMarkerShape shape, Color fill, float size, Color ring)
            {
                Source = source;
                Layer = StoryMapMarkerLayer.ImplementedQuest;
                WorldXZ = worldXZ;
                Segment = 0;
                Label = label;
                Shape = shape;
                Fill = fill;
                Size = size;
                IsHollow = false;
                Ring = ring;
            }
        }

        private const float MarkerRadius = 7f;
        private const float MinZoom = 0.5f;
        private const float MaxZoom = 12f;
        private const float ClickTolerance = 4f;

        private readonly VisualElement _content;
        private readonly Image _background;
        private readonly VisualElement _overlay;
        private readonly Label _selectedLabel;

        private readonly List<Marker> _markers = new();
        private readonly List<(Vector2 From, Vector2 To, StoryMapMarkerLayer Layer)> _links = new();
        private readonly List<Vector2> _selectedPath = new();

        private MinimapIconConfigSO _minimap;
        private float _zoom = 1f;
        private Vector2 _pan;
        private Vector2 _contentOrigin;
        private bool _isDragging;
        private Vector2 _dragStart;
        private Vector2 _panAtDragStart;
        private object _selected;

        public event Action<object> SelectionChanged;

        public Func<Marker, bool> Filter { get; set; } = _ => true;

        public StoryQuestMapView()
        {
            style.flexGrow = 1f;
            style.overflow = Overflow.Hidden;
            style.backgroundColor = new Color(0.05f, 0.07f, 0.09f);

            _content = new VisualElement { pickingMode = PickingMode.Ignore };
            _content.style.position = Position.Absolute;
            Add(_content);

            _background = new Image { scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            _background.style.position = Position.Absolute;
            _background.style.left = 0f;
            _background.style.top = 0f;
            _background.style.right = 0f;
            _background.style.bottom = 0f;
            _content.Add(_background);

            _overlay = new VisualElement { pickingMode = PickingMode.Ignore };
            _overlay.style.position = Position.Absolute;
            _overlay.style.left = 0f;
            _overlay.style.top = 0f;
            _overlay.style.right = 0f;
            _overlay.style.bottom = 0f;
            _overlay.generateVisualContent += DrawOverlay;
            _content.Add(_overlay);

            _selectedLabel = new Label { pickingMode = PickingMode.Ignore };
            _selectedLabel.style.position = Position.Absolute;
            _selectedLabel.style.color = Color.white;
            _selectedLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _selectedLabel.style.backgroundColor = new Color(0f, 0f, 0f, 0.65f);
            _selectedLabel.style.paddingLeft = 4f;
            _selectedLabel.style.paddingRight = 4f;
            _selectedLabel.style.display = DisplayStyle.None;
            _content.Add(_selectedLabel);

            RegisterCallback<WheelEvent>(OnWheel);
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<GeometryChangedEvent>(_ => ApplyTransform());
        }

        public static Color LayerColor(StoryMapMarkerLayer layer) => layer switch
        {
            StoryMapMarkerLayer.ImplementedQuest => new Color(0.20f, 0.83f, 0.60f),
            StoryMapMarkerLayer.PlannedQuest => new Color(0.98f, 0.75f, 0.14f),
            StoryMapMarkerLayer.DeferredQuest => new Color(0.58f, 0.64f, 0.72f),
            StoryMapMarkerLayer.BossWired => new Color(0.38f, 0.65f, 0.98f),
            StoryMapMarkerLayer.BossPlacedOnly => new Color(0.97f, 0.44f, 0.44f),
            _ => Color.white,
        };

        public void SetMap(MinimapIconConfigSO minimap)
        {
            _minimap = minimap;
            _background.image = minimap != null && minimap.backgroundSprite != null ? minimap.backgroundSprite.texture : null;
            ApplyTransform();
        }

        public void SetData(IEnumerable<Marker> markers, IEnumerable<(Vector2 From, Vector2 To, StoryMapMarkerLayer Layer)> links)
        {
            _markers.Clear();
            _markers.AddRange(markers);
            _links.Clear();
            _links.AddRange(links);
            Redraw();
        }

        /// <summary>선택한 항목을 강조하고, 여러 목표 지점이 있으면 순서대로 잇는다.</summary>
        public void SetSelection(object source, IReadOnlyList<Vector2> pathXZ, bool focus)
        {
            _selected = source;
            _selectedPath.Clear();
            if (pathXZ != null)
                _selectedPath.AddRange(pathXZ);

            if (focus && TryFindMarker(source, out Marker marker))
                CenterOn(marker.WorldXZ);
            Redraw();
        }

        public void ResetView()
        {
            _zoom = 1f;
            _pan = Vector2.zero;
            ApplyTransform();
        }

        public void Redraw()
        {
            _overlay.MarkDirtyRepaint();
            UpdateSelectedLabel();
        }

        private float BaseSize => Mathf.Max(64f, Mathf.Min(contentRect.width, contentRect.height));

        private Vector2 ContentSize
        {
            get
            {
                float aspect = _minimap != null ? _minimap.GetBackgroundAspect() : 1f;
                float height = BaseSize * _zoom;
                return new Vector2(height * aspect, height);
            }
        }

        private Vector2 WorldToContent(Vector2 worldXZ)
        {
            if (_minimap == null)
                return Vector2.zero;

            Vector2 normalized = _minimap.WorldToMapImagePos(new Vector3(worldXZ.x, 0f, worldXZ.y), Vector2.one);
            Vector2 size = ContentSize;
            return new Vector2((normalized.x + 0.5f) * size.x, (0.5f - normalized.y) * size.y);
        }

        private void ApplyTransform()
        {
            Vector2 size = ContentSize;
            Vector2 offset = new Vector2((contentRect.width - size.x) * 0.5f, (contentRect.height - size.y) * 0.5f) + _pan;
            _contentOrigin = offset;
            _content.style.left = offset.x;
            _content.style.top = offset.y;
            _content.style.width = size.x;
            _content.style.height = size.y;
            Redraw();
        }

        private void CenterOn(Vector2 worldXZ)
        {
            _zoom = Mathf.Max(_zoom, 3f);
            Vector2 size = ContentSize;
            Vector2 point = WorldToContent(worldXZ);
            _pan = new Vector2(size.x * 0.5f - point.x, size.y * 0.5f - point.y);
            ApplyTransform();
        }

        private void DrawOverlay(MeshGenerationContext context)
        {
            if (_minimap == null)
                return;

            Painter2D painter = context.painter2D;
            painter.lineWidth = 2f;
            foreach (var link in _links)
            {
                painter.strokeColor = WithAlpha(LayerColor(link.Layer), 0.7f);
                painter.BeginPath();
                painter.MoveTo(WorldToContent(link.From));
                painter.LineTo(WorldToContent(link.To));
                painter.Stroke();
            }

            if (_selectedPath.Count > 1)
            {
                painter.lineWidth = 3f;
                painter.strokeColor = Color.white;
                painter.BeginPath();
                painter.MoveTo(WorldToContent(_selectedPath[0]));
                for (int i = 1; i < _selectedPath.Count; i++)
                    painter.LineTo(WorldToContent(_selectedPath[i]));
                painter.Stroke();
            }

            foreach (Marker marker in _markers)
            {
                if (Filter(marker))
                    DrawMarker(painter, marker, ReferenceEquals(marker.Source, _selected));
            }
        }

        private void DrawMarker(Painter2D painter, Marker marker, bool isSelected)
        {
            Vector2 center = WorldToContent(marker.WorldXZ);
            float radius = (isSelected ? MarkerRadius * 1.5f : MarkerRadius) * marker.Size;
            Color color = marker.Fill;
            bool isHollow = marker.IsHollow;

            TraceShape(painter, marker.Shape, center, radius);
            painter.fillColor = isHollow ? new Color(0.04f, 0.06f, 0.08f, 0.75f) : color;
            painter.Fill();
            painter.lineWidth = isHollow ? 3f : 1.5f;
            painter.strokeColor = isHollow ? color : new Color(0.02f, 0.03f, 0.04f);
            painter.Stroke();

            if (marker.Ring.a > 0f)
            {
                painter.lineWidth = 2f;
                painter.strokeColor = marker.Ring;
                painter.BeginPath();
                painter.Arc(center, radius + 3f, 0f, 360f);
                painter.Stroke();
            }

            if (isSelected)
            {
                painter.lineWidth = 2f;
                painter.strokeColor = Color.white;
                painter.BeginPath();
                painter.Arc(center, radius + 4f, 0f, 360f);
                painter.Stroke();
            }
        }

        private static void TraceShape(Painter2D painter, StoryMapMarkerShape shape, Vector2 center, float radius)
        {
            painter.BeginPath();
            switch (shape)
            {
                case StoryMapMarkerShape.Diamond:
                    painter.MoveTo(center + new Vector2(0f, -radius * 1.2f));
                    painter.LineTo(center + new Vector2(radius * 1.2f, 0f));
                    painter.LineTo(center + new Vector2(0f, radius * 1.2f));
                    painter.LineTo(center + new Vector2(-radius * 1.2f, 0f));
                    painter.ClosePath();
                    break;
                case StoryMapMarkerShape.Triangle:
                    painter.MoveTo(center + new Vector2(0f, -radius * 1.15f));
                    painter.LineTo(center + new Vector2(radius * 1.05f, radius * 0.75f));
                    painter.LineTo(center + new Vector2(-radius * 1.05f, radius * 0.75f));
                    painter.ClosePath();
                    break;
                case StoryMapMarkerShape.Square:
                    painter.MoveTo(center + new Vector2(-radius * 0.85f, -radius * 0.85f));
                    painter.LineTo(center + new Vector2(radius * 0.85f, -radius * 0.85f));
                    painter.LineTo(center + new Vector2(radius * 0.85f, radius * 0.85f));
                    painter.LineTo(center + new Vector2(-radius * 0.85f, radius * 0.85f));
                    painter.ClosePath();
                    break;
                default:
                    painter.Arc(center, radius, 0f, 360f);
                    break;
            }
        }

        private void UpdateSelectedLabel()
        {
            if (!TryFindMarker(_selected, out Marker marker) || !Filter(marker))
            {
                _selectedLabel.style.display = DisplayStyle.None;
                return;
            }

            Vector2 point = WorldToContent(marker.WorldXZ);
            _selectedLabel.text = marker.Label;
            _selectedLabel.style.left = point.x + MarkerRadius * 2f;
            _selectedLabel.style.top = point.y - 9f;
            _selectedLabel.style.display = DisplayStyle.Flex;
        }

        private bool TryFindMarker(object source, out Marker found)
        {
            if (source != null)
            {
                foreach (Marker marker in _markers)
                {
                    if (ReferenceEquals(marker.Source, source))
                    {
                        found = marker;
                        return true;
                    }
                }
            }

            found = default;
            return false;
        }

        private void OnWheel(WheelEvent evt)
        {
            Vector2 local = evt.localMousePosition;
            Vector2 contentOrigin = _contentOrigin;
            Vector2 oldSize = ContentSize;
            Vector2 fraction = new(
                (local.x - contentOrigin.x) / Mathf.Max(oldSize.x, 1f),
                (local.y - contentOrigin.y) / Mathf.Max(oldSize.y, 1f));

            _zoom = Mathf.Clamp(_zoom * (evt.delta.y > 0f ? 1f / 1.2f : 1.2f), MinZoom, MaxZoom);

            // 커서 아래 지점이 확대 뒤에도 같은 화면 위치에 남도록 이동량을 다시 계산한다.
            Vector2 size = ContentSize;
            Vector2 centeredOrigin = new((contentRect.width - size.x) * 0.5f, (contentRect.height - size.y) * 0.5f);
            _pan = local - Vector2.Scale(fraction, size) - centeredOrigin;
            ApplyTransform();
            evt.StopPropagation();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0)
                return;

            _isDragging = true;
            _dragStart = evt.localPosition;
            _panAtDragStart = _pan;
            this.CapturePointer(evt.pointerId);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!_isDragging)
                return;

            _pan = _panAtDragStart + ((Vector2)evt.localPosition - _dragStart);
            ApplyTransform();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!_isDragging)
                return;

            _isDragging = false;
            this.ReleasePointer(evt.pointerId);
            if (((Vector2)evt.localPosition - _dragStart).magnitude <= ClickTolerance)
                PickAt(evt.localPosition);
        }

        private void PickAt(Vector2 localPosition)
        {
            Vector2 point = localPosition - _contentOrigin;
            float bestDistance = MarkerRadius * 2f;
            object best = null;
            foreach (Marker marker in _markers)
            {
                if (!Filter(marker))
                    continue;
                float distance = Vector2.Distance(point, WorldToContent(marker.WorldXZ));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = marker.Source;
                }
            }

            if (best != null)
                SelectionChanged?.Invoke(best);
        }

        private static Color WithAlpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);
    }
}
