using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;

namespace UPlayGround.UI
{
    /// <summary>장비를 볼 동료를 초상과 이름으로 고르는 버튼.</summary>
    public sealed class UIPartyEquipSelectorEntry : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _portrait;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private GameObject _activeBadge;
        [SerializeField] private GameObject _selectedHighlight;
        private Action<CharacterActorType> _onClick;
        public CharacterActorType Type { get; private set; }
        public Button Button => _button;

        private void Awake() => _button.onClick.AddListener(() => _onClick?.Invoke(Type));

        public void Bind(CharacterActorType type, Sprite portrait, string displayName,
            bool active, Action<CharacterActorType> onClick)
        {
            Type = type;
            _onClick = onClick;
            _portrait.sprite = portrait;
            _portrait.enabled = portrait != null;
            _nameText.text = displayName;
            _activeBadge.SetActive(active);
        }

        public void SetSelected(bool selected) => _selectedHighlight.SetActive(selected);
    }
}
