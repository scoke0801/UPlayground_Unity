using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>에셋 후보를 창 안에서 검색하고 썸네일 또는 목록으로 고르는 화면.</summary>
    internal sealed class AssetGallery : VisualElement
    {
        private const string AllGroups = "전체 폴더";
        private const long ThumbnailIntervalMs = 30;
        private const double LoadBudgetSeconds = 0.008d;
        private static readonly Color CardColor = new(0.2f, 0.21f, 0.24f);
        private static readonly Color SelectedColor = new(0.18f, 0.43f, 0.62f);

        private readonly ToolbarSearchField _search = new();
        private readonly DropdownField _group = new();
        private readonly Label _count = new();
        private readonly ScrollView _scroll = new() { style = { flexGrow = 1f } };
        private readonly List<Card> _cards = new();
        private IReadOnlyList<AssetChoice> _choices = Array.Empty<AssetChoice>();
        private UnityEngine.Object _current;
        private Func<AssetChoice, Texture2D> _loadThumbnail;

        public event Action<AssetChoice> Chosen;

        /// <summary>가려진 탭에서 썸네일을 읽지 않도록 창이 표시 여부를 알려준다.</summary>
        public bool IsShown { get; set; }

        private sealed class Card
        {
            public AssetChoice Choice;
            public VisualElement Root;
            public Image Image;
            public Label Placeholder;
            public bool IsMissing;
        }

        public AssetGallery()
        {
            style.flexGrow = 1f;
            var filters = new VisualElement { style = { flexDirection = FlexDirection.Row, flexShrink = 0f, marginBottom = 4f } };
            _search.style.flexGrow = 1f;
            _search.style.flexShrink = 1f;
            _search.tooltip = "이름이나 폴더 일부를 입력하세요. 띄어쓰기로 여러 단어를 함께 찾습니다.";
            _search.RegisterValueChangedCallback(_ => RebuildCards());
            _group.style.width = 150f;
            _group.RegisterValueChangedCallback(_ => RebuildCards());
            _count.style.unityTextAlign = TextAnchor.MiddleRight;
            _count.style.minWidth = 48f;
            filters.Add(_search);
            filters.Add(_group);
            filters.Add(_count);
            Add(filters);
            _scroll.contentContainer.style.flexDirection = FlexDirection.Row;
            _scroll.contentContainer.style.flexWrap = Wrap.Wrap;
            Add(_scroll);
            schedule.Execute(LoadVisibleThumbnails).Every(ThumbnailIntervalMs);
        }

        /// <summary>썸네일 함수가 없으면 이름과 폴더만 있는 목록으로 보여준다.</summary>
        public void Show(IReadOnlyList<AssetChoice> choices, UnityEngine.Object current, Func<AssetChoice, Texture2D> loadThumbnail)
        {
            _choices = choices;
            _current = current;
            _loadThumbnail = loadThumbnail;
            var groups = choices.Select(choice => choice.Group).Where(group => group.Length > 0).Distinct()
                .OrderBy(group => group, StringComparer.OrdinalIgnoreCase).ToList();
            groups.Insert(0, AllGroups);
            _group.choices = groups;
            if (!groups.Contains(_group.value)) _group.SetValueWithoutNotify(AllGroups);
            _group.style.display = groups.Count > 2 ? DisplayStyle.Flex : DisplayStyle.None;
            RebuildCards();
        }

        public void ClearFilter()
        {
            _search.SetValueWithoutNotify(string.Empty);
            _group.SetValueWithoutNotify(AllGroups);
        }

        public void SetCurrent(UnityEngine.Object current)
        {
            _current = current;
            foreach (var card in _cards) ApplySelectionColor(card);
        }

        /// <summary>전신·얼굴을 전환했을 때 다른 이미지를 읽는다.</summary>
        public void ReloadThumbnails()
        {
            foreach (var card in _cards)
                if (card.Image != null) card.Image.image = null;
            RetryMissingThumbnails();
        }

        /// <summary>베이크로 새 이미지가 생겼을 때 비어 있던 카드를 다시 확인한다.</summary>
        public void RetryMissingThumbnails()
        {
            foreach (var card in _cards) card.IsMissing = false;
        }

        private void RebuildCards()
        {
            _scroll.Clear();
            _cards.Clear();
            string[] words = (_search.value ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var choice in _choices)
            {
                if (_group.value != AllGroups && choice.Group != _group.value) continue;
                if (!choice.MatchesSearch(words)) continue;
                var card = _loadThumbnail != null ? CreateThumbnailCard(choice) : CreateListRow(choice);
                card.Root.tooltip = choice.AssetPath;
                card.Root.RegisterCallback<ClickEvent>(_ => Chosen?.Invoke(choice));
                ApplySelectionColor(card);
                _cards.Add(card);
                _scroll.Add(card.Root);
            }
            _count.text = $"{_cards.Count}개";
            if (_cards.Count == 0) _scroll.Add(new Label("조건에 맞는 항목이 없습니다.") { style = { marginTop = 12f, marginLeft = 8f } });
        }

        private static Card CreateThumbnailCard(AssetChoice choice)
        {
            var root = new VisualElement
            {
                style = { width = P09ThumbnailCache.Width + 8f, marginRight = 5f, marginBottom = 5f, paddingLeft = 4f, paddingTop = 4f, paddingBottom = 4f }
            };
            var image = new Image { scaleMode = ScaleMode.ScaleToFit, style = { width = P09ThumbnailCache.Width, height = P09ThumbnailCache.Height } };
            var placeholder = new Label() { style = { flexGrow = 1f, unityTextAlign = TextAnchor.MiddleCenter, whiteSpace = WhiteSpace.Normal } };
            image.Add(placeholder);
            root.Add(image);
            root.Add(new Label(choice.Title)
            {
                style = { width = P09ThumbnailCache.Width, unityFontStyleAndWeight = FontStyle.Bold, whiteSpace = WhiteSpace.Normal, marginTop = 3f }
            });
            if (choice.Group.Length > 0) root.Add(CreateGroupLabel(choice, P09ThumbnailCache.Width));
            return new Card { Choice = choice, Root = root, Image = image, Placeholder = placeholder };
        }

        private static Card CreateListRow(AssetChoice choice)
        {
            var root = new VisualElement
            {
                style = { width = Length.Percent(100f), marginBottom = 2f, paddingLeft = 8f, paddingTop = 4f, paddingBottom = 4f }
            };
            root.Add(new Label(choice.Title));
            if (choice.Group.Length > 0) root.Add(CreateGroupLabel(choice, StyleKeyword.Auto));
            return new Card { Choice = choice, Root = root };
        }

        private static Label CreateGroupLabel(AssetChoice choice, StyleLength width) => new(choice.Group)
        {
            style =
            {
                width = width, fontSize = 10f, color = new Color(0.62f, 0.66f, 0.7f),
                overflow = Overflow.Hidden, textOverflow = TextOverflow.Ellipsis, whiteSpace = WhiteSpace.NoWrap
            }
        };

        private void ApplySelectionColor(Card card) =>
            card.Root.style.backgroundColor = card.Choice.Represents(_current) ? SelectedColor : CardColor;

        private void LoadVisibleThumbnails()
        {
            if (_loadThumbnail == null || panel == null || !IsShown) return;
            Rect viewport = _scroll.contentViewport.worldBound;
            if (!(viewport.height > 1f)) return;
            double deadline = EditorApplication.timeSinceStartup + LoadBudgetSeconds;
            foreach (var card in _cards)
            {
                // 보관 상한을 넘어 지워진 이미지도 다시 보이면 읽는다.
                if (card.IsMissing || card.Image.image != null || !card.Root.worldBound.Overlaps(viewport)) continue;
                card.Image.image = _loadThumbnail(card.Choice);
                card.IsMissing = card.Image.image == null;
                card.Placeholder.text = card.IsMissing ? "베이크 필요" : string.Empty;
                if (EditorApplication.timeSinceStartup > deadline) return;
            }
        }
    }
}
