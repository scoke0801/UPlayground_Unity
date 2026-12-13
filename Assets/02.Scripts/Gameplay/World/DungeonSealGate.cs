using System.Collections;
using UPlayGround.Manager;
using UPlayGround.UI.HUD.Notification;
using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>석상에 남긴 봉헌을 복원하고 모든 봉인이 풀리면 통로를 연다.</summary>
    [DisallowMultipleComponent]
    public sealed class DungeonSealGate : MonoBehaviour
    {
        [SerializeField] private DungeonSealInteractable[] _seals;
        [SerializeField] private GameObject _barrier;
        [SerializeField] private GameObject _treasure;
        [SerializeField] private GameObject[] _litMarkers;
        [SerializeField] private string _legacyFlag;
        [SerializeField] private string _title;
        [SerializeField] private string _hint;
        [SerializeField] private string _completion;

        private IGlobalFlagService _flags;
        private int _cleared;

        private void OnEnable() => StartCoroutine(Bind());

        private IEnumerator Bind()
        {
            while (!Services.TryGet(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += Restore;
            _flags.OnFlagChanged += OnFlagChanged;
            Restore();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_flags == null) return;
            _flags.OnFlagsReloaded -= Restore;
            _flags.OnFlagChanged -= OnFlagChanged;
            _flags = null;
        }

        private void OnFlagChanged(string key, bool value)
        {
            if (key == _legacyFlag)
            {
                Restore();
                return;
            }

            foreach (var seal in _seals)
            {
                if (seal.ClearedFlag != key) continue;
                Restore();
                return;
            }
        }

        private void Restore()
        {
            bool legacy = !string.IsNullOrEmpty(_legacyFlag) && _flags.GetFlag(_legacyFlag);
            _cleared = 0;
            for (int i = 0; i < _seals.Length; i++)
            {
                bool lit = legacy || _flags.GetFlag(_seals[i].ClearedFlag);
                _litMarkers[i].SetActive(lit);
                if (lit) _cleared++;
            }

            bool open = _cleared == _seals.Length;
            _barrier.SetActive(!open);
            _treasure.SetActive(open);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_flags == null || _cleared == _seals.Length) return;
            if (other.GetComponentInParent<PlayerActor>() != null)
                ShowProgress(_hint);
        }

        /// <summary>봉헌 수와 다음 목적지를 알려 준다.</summary>
        public void ShowProgress(string message)
        {
            if (_flags == null) return;
            UI_Scene_Notification.ShowSystemMessage(_title,
                _cleared == _seals.Length ? _completion : $"{message}  ({_cleared}/{_seals.Length})");
        }
    }
}
