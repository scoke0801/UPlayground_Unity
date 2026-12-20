using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 파티 편성 화면의 전투 슬롯 엔트리 — BattleOrder에 배치된 캐릭터만 표시.
    /// </summary>
    public class UIPartyBattleEntry : MonoBehaviour, ISelectHandler
    {
        [SerializeField] private Image              _characterIcon;
        [SerializeField] private TextMeshProUGUI    _characterNameText;
        [SerializeField] private TextMeshProUGUI    _characterLevelText;
        [SerializeField] private GameObject         _partyOrderRoot;
        [SerializeField] private GameObject         _activeBadge;
        [SerializeField] private TextMeshProUGUI    _partyOrderText;

        [SerializeField] private GameObject _selectedImage;
        [SerializeField] private Button     _slotButton;

        [Header("HP")]
        [SerializeField] private TextMeshProUGUI _hpText;
        [SerializeField] private GameObject      _deadText;   // "전투 불능"

        [Header("상태")]
        [SerializeField] private GameObject _contentRoot;   // 편성된 캐릭터 내용
        [SerializeField] private GameObject _emptyRoot;     // 빈 슬롯 플레이스홀더

        /// <summary> 슬롯 클릭 시 해당 캐릭터를 상세 표시 대상으로 선택 요청. </summary>
        public event Action<CharacterActorType> OnSelectRequested;

        private CharacterActorType _boundType = CharacterActorType.None;

        public CharacterActorType BoundType => _boundType;
        public Selectable Selectable => _slotButton;

        private void Awake()
        {
            _slotButton?.onClick.AddListener(OnSlotButtonClicked);
        }

        public void Bind(CharacterActorType type, PartyMemberDataSO memberData, int slotIndex, bool selected)
        {
            _boundType = type;

            if (_characterIcon != null)
            {
                _characterIcon.sprite = memberData?.GetFullBodySprite(type);
                _characterIcon.enabled = _characterIcon.sprite != null;
            }

            if (_characterNameText != null && memberData != null)
                _characterNameText.text = memberData.GetName(type);

            RefreshLevelText();

            if (_partyOrderRoot != null) _partyOrderRoot.SetActive(true);
            if (_partyOrderText != null) _partyOrderText.text = (slotIndex + 1).ToString();

            // 붉은 번호는 조작 중인 동료, 밑줄은 현재 상세를 보고 있는 동료다.
            if (_activeBadge != null) _activeBadge.SetActive(UISvc.Party?.ActiveCharacterType == type);
            if (_selectedImage != null) _selectedImage.SetActive(selected);

            RefreshHp();

            if (_slotButton != null) _slotButton.interactable = true;

            if (_contentRoot != null) _contentRoot.SetActive(true);
            if (_emptyRoot != null)   _emptyRoot.SetActive(false);

            gameObject.SetActive(true);
        }

        private void RefreshHp()
        {
            var player = UISvc.Actors?.Player;
            float cur = player != null ? player.GetHealthForCharacter(_boundType)    : 0f;
            float max = player != null ? player.GetMaxHealthForCharacter(_boundType) : 0f;

            bool defeated = max > 0f && cur <= 0f;
            if (_hpText != null)
            {
                _hpText.gameObject.SetActive(!defeated);
                _hpText.text = max > 0f ? $"체력  {Mathf.RoundToInt(cur):N0} / {Mathf.RoundToInt(max):N0}" : "체력  -";
            }
            if (_deadText != null) _deadText.SetActive(defeated);
        }

        public void Unbind()
        {
            _boundType = CharacterActorType.None;

            // 빈자리도 편성 폭은 유지하지만 포커스와 클릭은 받지 않는다.
            if (_slotButton != null) _slotButton.interactable = false;
            if (_contentRoot != null) _contentRoot.SetActive(false);
            if (_emptyRoot != null)   _emptyRoot.SetActive(true);
            gameObject.SetActive(true);
        }

        private void RefreshLevelText()
        {
            if (_characterLevelText == null) return;

            int level = UISvc.Party?.GetLevel(_boundType) ?? 1;
            _characterLevelText.text = $"Lv. {Mathf.Max(1, level)}";
        }

        private void OnSlotButtonClicked()
        {
            if (_boundType != CharacterActorType.None)
                OnSelectRequested?.Invoke(_boundType);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (_boundType != CharacterActorType.None)
                OnSelectRequested?.Invoke(_boundType);
        }
    }
}
