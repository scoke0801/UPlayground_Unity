using System.Collections;
using UnityEngine;
using UPlayGround.Gameplay.Encounter;
using UPlayGround.Manager;
using UPlayGround.UI.HUD.Notification;
using Command = UPlayGround.Gameplay.World.SealHallControl.Action;

namespace UPlayGround.Gameplay.World
{
    /// <summary>네 진입로가 공유하는 봉인과 각 전이문이 전달한 빛을 저장한다.</summary>
    [DisallowMultipleComponent]
    public sealed class SealHallTrial : MonoBehaviour
    {
        public const string Prefix = "river_basin.stone_maze.";
        public const string Mage = Prefix + "vow.mage";
        public const string Knight = Prefix + "vow.knight";
        public const string Archer = Prefix + "vow.archer";
        public const string North = Prefix + "light.north";
        public const string South = Prefix + "light.south";
        public const string Archive = Prefix + "archive";
        public const string Crypt = Prefix + "crypt";
        public const string Gallery = Prefix + "gallery";
        public const string NorthCourt = Prefix + "passage.north";
        public const string WestCourt = Prefix + "passage.west";
        public const string Unlocked = Prefix + "unlocked";
        public const string Defeated = Prefix + "guardian";
        private const string Migrated = Prefix + "fourDoors";
        private static readonly string[] Trials = { Mage, Knight, Archer };

        [SerializeField] private SealHallSettingsSO _settings;
        [SerializeField] private GameObject[] _gates;
        [SerializeField] private GameObject[] _lights;
        [SerializeField] private GameObject[] _flames;
        [SerializeField] private Transform[] _shields;
        [SerializeField] private Transform[] _rings;
        [SerializeField] private Transform _spellCenter;
        [SerializeField] private GameObject[] _letters;
        [SerializeField] private GameObject _bridge;
        [SerializeField] private GameObject _bridgeBarrier;
        [SerializeField] private GameObject _treasure;
        [SerializeField] private GameObject _shot;
        [SerializeField] private GameObject[] _portalLights;

        private IGlobalFlagService _flags;
        private int _step, _mask, _horizontal, _vertical;
        private bool _syncing;
        private Vector3 _rest;
        private Coroutine _drop;

        private DungeonBossEncounter[] _encounters;

        private void Awake()
        {
            _rest = _treasure.transform.localPosition;
            _encounters = GetComponentsInChildren<DungeonBossEncounter>(true);
        }
        private void OnEnable() => StartCoroutine(Bind());

        private IEnumerator Bind()
        {
            while (!Services.TryGet(out _flags)) yield return null;
            _flags.OnFlagsReloaded += Restore;
            _flags.OnFlagChanged += Changed;
            Restore();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _drop = null;
            if (_flags == null) return;
            _flags.OnFlagsReloaded -= Restore;
            _flags.OnFlagChanged -= Changed;
            _flags = null;
        }

        private bool Has(string key) => _flags.GetFlag(key);
        private void Mark(string key)
        {
            if (!Has(key)) _flags.SetFlag(key, true);
        }

        private void Restore()
        {
            if (_drop != null) StopCoroutine(_drop);
            _drop = null;
            _treasure.transform.localPosition = _rest;
            _step = 0;
            _mask = _settings.initialShields;
            _horizontal = -1;
            _vertical = 1;
            _syncing = true;
            try
            {
                // 구 보물실이 열린 저장에서는 아직 받지 않은 상자도 그대로 남긴다.
                if (!Has(Migrated))
                {
                    if (Has(Prefix + "chest_opened") || Has(Prefix + "chest_reward_claimed")
                        || (Has(Mage) && Has(Knight) && Has(Archer)))
                    {
                        foreach (string key in Trials) Mark(key);
                        Mark(Defeated);
                    }
                    if (Has(Mage)) { Mark(Archive); Mark(North); }
                    if (Has(Knight)) { Mark(Crypt); Mark(South); }
                    if (Has(Archer)) Mark(Gallery);
                    Mark(Migrated);
                }
            }
            finally { _syncing = false; }
            Sync();
            _treasure.SetActive(Has(Defeated));
        }

        private void Changed(string key, bool value)
        {
            if (_syncing || !key.StartsWith(Prefix, System.StringComparison.Ordinal)) return;
            Sync();
            if (key == Defeated && value && _drop == null)
                _drop = StartCoroutine(DropReward());
            if (key == North || key == South)
                Tell(Has(North) && Has(South) ? "두 빛이 모였다. 술사들이 수호자를 지키고 있다."
                    : Has(North) ? "남쪽 석관실에서 불꽃을 가져오자." : "북쪽 기록실에서 별빛을 가져오자.");
        }

        private void Sync()
        {
            _syncing = true;
            try
            {
                CheckRoom(Archive, true);
                CheckRoom(Crypt, Has(Knight));
                CheckRoom(Gallery, Has(North) && Has(South));
                // 안뜰의 전투는 그곳의 보급함만 연다. 대홀과 전이문은 기존 조건을 유지한다.
                CheckRoom(NorthCourt, true);
                CheckRoom(WestCourt, true);
                if (Has(Mage) && Has(Knight) && Has(Archer)) Mark(Unlocked);
                foreach (var gate in _gates) gate.SetActive(!Has(Unlocked));
                for (int i = 0; i < _lights.Length; i++) _lights[i].SetActive(Has(Trials[i % 3]));
                _bridge.SetActive(Has(Knight));
                _bridgeBarrier.SetActive(!Has(Knight));
                _portalLights[0].SetActive(Has(Mage));
                _portalLights[1].SetActive(Has(Crypt));
                Draw();
            }
            finally { _syncing = false; }
        }

        private void CheckRoom(string room, bool ready)
        {
            if (!ready || Has(room)) return;
            Mark(room + ".ready");
            // 저작 원본의 편집 중에도 실제 배치된 적만 처치 조건으로 센다.
            string prefix = room + ".kill.";
            bool found = false;
            foreach (var enemy in _encounters)
            {
                if (!enemy.DefeatedFlag.StartsWith(prefix, System.StringComparison.Ordinal)) continue;
                found = true;
                if (!Has(enemy.DefeatedFlag)) return;
            }
            if (found) Mark(room);
        }

        private IEnumerator DropReward()
        {
            _treasure.transform.localPosition = _rest + Vector3.up * _settings.dropHeight;
            _treasure.SetActive(true);
            for (float t = 0; t < 1; t += Time.deltaTime / _settings.dropSeconds)
            {
                _treasure.transform.localPosition = _rest + Vector3.up * (_settings.dropHeight * (1 - t * t));
                yield return null;
            }
            _treasure.transform.localPosition = _rest;
            _settings.feedback.Latch(_treasure.transform.position);
            Tell("수호자가 남긴 상자가 대홀 중앙에 떨어졌다.");
            _drop = null;
        }

        public bool Available(Command action)
        {
            if (_flags == null || !isActiveAndEnabled) return false;
            if (action == Command.Inspect) return true;
            if (action <= Command.Sun) return !Has(Mage);
            if (action <= Command.Test) return !Has(Knight);
            return !Has(Archer);
        }

        public void Use(Command action, PlayerActor player, string inscription)
        {
            if (!Available(action)) return;
            if (action == Command.Inspect)
            {
                Tell(Has(Unlocked) ? "대홀로 통하는 네 문이 열렸다." : inscription);
                return;
            }
            if (action <= Command.Sun && !Has(Archive)) { Tell("먼저 서가의 파수꾼들을 쓰러뜨리자."); return; }
            if (action >= Command.Horizontal && !Has(Gallery))
            {
                Tell(!Has(North) ? "기록실에서 별빛이 깃든 문을 지나자." :
                    !Has(South) ? "석관실에서 금빛이 깃든 문을 지나자." : "양쪽 술사를 먼저 쓰러뜨리자.");
                return;
            }
            _settings.feedback.Engage(player.transform.position);
            if (action <= Command.Sun) Cast(action, player);
            else if (action <= Command.Test) Guard(action);
            else Aim(action);
            Draw();
        }

        private void Cast(Command action, PlayerActor player)
        {
            if (player.IsRecoveringFromFall || player.PlayerController?.Motor == null) return;
            player.TeleportTo(_spellCenter.position, _spellCenter.rotation);
            player.PlayerController.Motor.BaseVelocity = Vector3.zero;
            player.PlayerController.ResetFallTracking();
            if (_settings.spell[_step] != action) { Tell("글자가 흐려졌다. 서가의 두 기록을 다시 살펴보자."); return; }
            if (++_step == _settings.spell.Length) Solve(Mage, "별빛이 동쪽 문에 깃들었다. 그 문을 지나자.");
            else Tell($"주문이 새겨졌다.  {_step} / {_settings.spell.Length}");
        }

        private void Guard(Command action)
        {
            if (action == Command.Reset) _mask = _settings.initialShields;
            else if (action == Command.Test)
            {
                if (_mask == 7) Solve(Knight, "세 불꽃이 살아남았다. 다리 너머의 파수꾼들을 쓰러뜨리자.");
                else Tell("바람이 불꽃을 꺼뜨렸다. 방패 세 개를 모두 내리자.");
                return;
            }
            else _mask ^= _settings.linkedShields[(int)action - (int)Command.Left];
            Tell(_mask == 7 ? "모든 불이 가려졌다. 기사 앞에서 바람을 불러 보자." : "사슬이 이어진 방패가 함께 움직였다.");
        }

        private void Aim(Command action)
        {
            if (action == Command.Horizontal) _horizontal = Next(_horizontal);
            else if (action == Command.Vertical) _vertical = Next(_vertical);
            else if (_horizontal == 0 && _vertical == 0)
            {
                Solve(Archer, "빛이 두 고리를 꿰뚫었다.");
                return;
            }
            Tell(_horizontal != 0 ? "북쪽 원판으로 별빛 고리를 좌우로 옮기자." :
                _vertical != 0 ? "남쪽 원판으로 금빛 고리의 높이를 맞추자." : "과녁이 보인다. 궁수 앞에서 시위를 놓자.");
        }

        private static int Next(int value) => value == 1 ? -1 : value + 1;

        private void Solve(string key, string message)
        {
            Mark(key);
            _settings.feedback.Latch(transform.position);
            Tell(Has(Unlocked) ? "세 봉인이 풀렸다. 어느 문으로든 대홀에 들어갈 수 있다." : message);
        }

        private void Draw()
        {
            for (int i = 0; i < _letters.Length; i++) _letters[i].SetActive(Has(Mage) || i < _step);
            for (int i = 0; i < _shields.Length; i++)
            {
                bool lowered = Has(Knight) || (_mask & (1 << i)) != 0;
                _shields[i].localPosition = lowered ? Vector3.zero : Vector3.up * _settings.shieldTravel;
                _flames[i].SetActive(lowered);
            }
            _rings[0].gameObject.SetActive(Has(North));
            _rings[1].gameObject.SetActive(Has(South));
            _rings[0].localPosition = Has(Archer) ? Vector3.zero : Vector3.forward * (_horizontal * _settings.sightStep);
            _rings[1].localPosition = Has(Archer) ? Vector3.zero : Vector3.up * (_vertical * _settings.sightStep);
            _shot.SetActive(Has(Archer));
        }

        private static void Tell(string text) => UI_Scene_Notification.ShowSystemMessage("세 수호자의 빛", text);
    }
}
