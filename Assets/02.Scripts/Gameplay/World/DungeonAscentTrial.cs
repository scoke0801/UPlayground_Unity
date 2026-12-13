using System.Collections;
using UPlayGround.Manager;
using UPlayGround.UI.HUD.Notification;
using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>주변 발판 또는 처치 기록으로 통로를 열며 기존 거점의 진행도는 변경하지 않는다.</summary>
    [DisallowMultipleComponent]
    public sealed class DungeonAscentTrial : MonoBehaviour
    {
        private enum Kind { Crossing, Balance, Lanterns, Battle, Echo, Race, Hold, Leap, Sight }

        [SerializeField] private Kind _kind;
        [SerializeField] private DungeonMechanismFeedbackSO _feedback;
        [SerializeField] private Transform _star;
        private float _clock;
        private bool _preview;
        private Camera _camera;

        private bool HasEnemies => _kind == Kind.Battle || _kind == Kind.Hold;
        [SerializeField] private string _title;
        [SerializeField] private string _hint;
        [SerializeField] private string _solved;
        [SerializeField] private string[] _legacy;
        [SerializeField] private GameObject[] _bars;
        [SerializeField] private Transform[] _pads;
        [SerializeField] private GameObject[] _lights;
        [SerializeField] private int[] _values;
        [SerializeField] private int _initial;
        [SerializeField] private int _target;
        [SerializeField] private GameObject _encounters;
        [SerializeField] private string[] _kills;
        [SerializeField] private BoxCollider _room;

        private IGlobalFlagService _flags;
        private int _state;
        private int _last;
        private bool _inside;
        private bool _open;

        private void OnEnable() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            while (!Services.TryGet(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += Restore;
            _flags.OnFlagChanged += Changed;
            Restore();
            var wait = new WaitForSeconds(.1f);
            while (isActiveAndEnabled)
            {
                if (!_open)
                {
                    var player = Svc.ActorQuery?.Player;
                    if (player != null && player.IsAlive)
                        Visit(player.Transform.position);
                }
                yield return wait;
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_flags == null) return;
            _flags.OnFlagsReloaded -= Restore;
            _flags.OnFlagChanged -= Changed;
            _flags = null;
        }

        private void Changed(string key, bool value)
        {
            if (key == _solved && value)
            {
                // 마지막 적의 사망 연출과 보상 처리를 중단하지 않는다.
                _open = true;
                foreach (var bar in _bars) bar.SetActive(false);
                RefreshLights();
            }
            else if (key == _solved || (!_open && System.Array.IndexOf(_legacy, key) >= 0))
                Restore();
            else if (!_open && HasEnemies && System.Array.IndexOf(_kills, key) >= 0)
                CheckBattle();
        }

        private void CheckBattle()
        {
            foreach (string key in _kills)
                if (!_flags.GetFlag(key)) return;
            Complete();
        }

        private void Restore()
        {
            _inside = false;
            _last = -1;
            _state = _initial;
            _clock = 0f;
            _preview = false;
            _open = _flags.GetFlag(_solved);
            foreach (string key in _legacy)
                _open |= _flags.GetFlag(key);
            // 과거 저장에서도 새로 연결한 천구의의 사용 조건이 충족되어야 한다.
            if (_open && !_flags.GetFlag(_solved))
            {
                _flags.SetFlag(_solved, true);
            }
            foreach (var bar in _bars)
                bar.SetActive(!_open);
            RefreshLights();
            if (!HasEnemies) return;
            _encounters.SetActive(!_open);
            if (!_open) CheckBattle();
        }

        private void Visit(Vector3 position)
        {
            bool inside = _room.bounds.Contains(position) && _room.ClosestPoint(position) == position;
            if (!inside)
            {
                if (_inside && _kind == Kind.Hold) _clock = 0f;
                _inside = false;
                _last = -1;
                return;
            }
            if (!_inside)
            {
                _inside = true;
                if (_kind == Kind.Echo) Replay();
                if (_kind == Kind.Sight) _camera = Camera.main;
                if (HasEnemies)
                    _flags.SetFlag(_solved + ".Entered", true);
                UI_Scene_Notification.ShowSystemMessage(_title, _hint);
            }
            if (_kind == Kind.Battle) return;
            int pad = -1;
            for (int i = 0; i < _pads.Length; i++)
            {
                Vector3 delta = _pads[i].InverseTransformPoint(position);
                if (Mathf.Abs(delta.x) > 1 || Mathf.Abs(delta.z) > 1 || Mathf.Abs(delta.y) > 1.6f) continue;
                pad = i;
                break;
            }
            if ((int)_kind >= (int)Kind.Echo)
            {
                Challenge(position, pad);
                _last = pad;
                return;
            }
            if (_last == pad) return;
            _last = pad;
            if (pad >= 0) Step(pad);
        }

        private void Replay()
        {
            _state = 0;
            _preview = true;
            _clock = Time.time;
        }

        private void Challenge(Vector3 position, int pad)
        {
            switch (_kind)
            {
                case Kind.Echo:
                    if (_preview)
                    {
                        float beat = (Time.time - _clock) / _feedback.echoBeat;
                        int index = Mathf.FloorToInt(beat);
                        bool playing = index < _values.Length;
                        for (int i = 0; i < _lights.Length; i++)
                            _lights[i].SetActive(playing && _values[index] == i && beat - index < .75f);
                        if (!playing)
                        {
                            _preview = false;
                            UI_Scene_Notification.ShowSystemMessage(_title, "이제 순서대로 밟아 보자.");
                        }
                    }
                    else if (pad >= 0 && pad != _last)
                    {
                        if (pad != _values[_state])
                        {
                            Replay();
                            return;
                        }
                        _lights[pad].SetActive(true);
                        if (++_state == _values.Length) Complete();
                    }
                    break;
                case Kind.Race:
                    if (_clock > 0f && Time.time > _clock)
                    {
                        _clock = 0f;
                        RefreshLights();
                        UI_Scene_Notification.ShowSystemMessage(_title, "첫 돌로 돌아가 다시 시작하자.");
                    }
                    if (pad == 0 && pad != _last)
                    {
                        _clock = Time.time + _feedback.raceSeconds;
                        _lights[0].SetActive(false);
                        _lights[1].SetActive(true);
                    }
                    if (pad == 1 && _clock > 0f) Complete();
                    break;
                case Kind.Hold:
                case Kind.Sight:
                    bool valid = pad == 0;
                    if (_kind == Kind.Sight)
                    {
                        if (_camera == null) break;
                        Vector3 point = _camera.WorldToViewportPoint(_star.position);
                        valid &= point.z > 0 && Mathf.Abs(point.x - .5f) < .1f && Mathf.Abs(point.y - .5f) < .1f;
                    }
                    float duration = _kind == Kind.Hold ? _feedback.holdSeconds : _feedback.sightSeconds;
                    if (!valid) _clock = 0f;
                    else if (_clock <= 0f) _clock = Time.time;
                    else if (Time.time - _clock >= duration)
                    {
                        Complete();
                        return;
                    }
                    _lights[0].SetActive(!valid || ((int)((Time.time - _clock) * 6) & 1) == 0);
                    break;
                case Kind.Leap:
                    Vector3 delta = position - _pads[0].position;
                    if (delta.y >= _feedback.leapHeight && delta.x * delta.x + delta.z * delta.z < 1.44f)
                        Complete();
                    break;
            }
        }

        private void Step(int index)
        {
            if (_kind == Kind.Crossing)
            {
                if (index / 2 != _state) return;
                if (index % 2 != _values[_state])
                {
                    UI_Scene_Notification.ShowSystemMessage(_title, "반대편 돌을 밟아 보자.");
                    return;
                }
                _bars[_state++].SetActive(false);
                if (_state == _bars.Length) Complete();
                else RefreshLights();
                return;
            }

            _state ^= _kind == Kind.Balance ? 1 << index : _values[index];
            RefreshLights();
            int sum = 0;
            for (int i = 0; i < _lights.Length; i++)
                if ((_state & (1 << i)) != 0)
                    sum += _kind == Kind.Balance ? _values[i] : 1;
            if (sum == _target) Complete();
            else UI_Scene_Notification.ShowSystemMessage(_title,
                _kind == Kind.Balance ? $"무게  {sum} / {_target}" : $"켜진 등불  {sum} / {_target}");
        }

        private void RefreshLights()
        {
            if (_star != null) _star.gameObject.SetActive(!_open);
            for (int i = 0; i < _lights.Length; i++)
            {
                bool lit = _kind == Kind.Crossing
                    ? i / 2 == _state && i % 2 == _values[_state]
                    : (_state & (1 << i)) != 0;
                _lights[i].SetActive(_open || lit || (_kind == Kind.Race && i == 0)
                    || _kind is Kind.Hold or Kind.Leap or Kind.Sight);
            }
        }

        private void Complete()
        {
            bool announce = _inside;
            _flags.SetFlag(_solved, true);
            if (_kind == Kind.Hold && _clock > 0f && Time.time - _clock >= _feedback.holdSeconds)
                _encounters.SetActive(false);
            if (announce && _bars.Length > 0) UI_Scene_Notification.ShowSystemMessage(_title, "길이 열렸다.");
        }
    }
}
