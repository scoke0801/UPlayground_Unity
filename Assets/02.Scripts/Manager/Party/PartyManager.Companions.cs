using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;
using UPlayGround.InputDefine;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Manager
{
    public partial class PartyManager
    {
        private static readonly ProfilerMarker CompanionTick = new("Party.CompanionTick");
        private static readonly ProfilerMarker CompanionPrepare = new("Party.CompanionPrepare");
        private static readonly ProfilerMarker CompanionFollow = new("Party.CompanionFollow");
        private static readonly ProfilerMarker CompanionRecovery = new("Party.CompanionRecovery");
        private readonly Dictionary<CharacterActorType, CompanionActor> _companions = new();
        private readonly List<CharacterActorType> _departed = new();
        private readonly Dictionary<CharacterActorType, Pose> _handoffs = new();

        private void RefreshCompanionHealth() => OnPartyHealthRefreshed?.Invoke();

        /// <summary>플레이어가 열어 준 기회만 사용한다. 공격 명령은 BT의 구조·회피 판단 뒤에 실행된다.</summary>
        private void OnPartyBreak(MonsterActor target, GameActor source, ulong sequence)
        {
            if (_player == null || source != _player || target == null || !target.IsAlive()
                || target.BreakGauge == null || _companions.Count == 0) return;
            CompanionActor nearest = null;
            float best = float.PositiveInfinity;
            foreach (var ally in _companions.Values)
            {
                if (ally == null || !ally.CanAnswerBreak(target, out float distance)) continue;
                if (distance > best || (distance == best && nearest != null
                    && (int)ally.CharacterType >= (int)nearest.CharacterType)) continue;
                nearest = ally;
                best = distance;
            }
            if (nearest != null && target.BreakGauge.TryClaimCompanionResponse(sequence))
                nearest.AnswerBreak(target, sequence);
        }

        private readonly Dictionary<CharacterActorType, float> _recovery = new();
        private int _medicine = -1;

        /// <summary>현재 구조 또는 자가 회복 입력으로 가속 중인 파티원.</summary>
        public CharacterActorType RecoveryBoostTarget { get; private set; } = CharacterActorType.None;

        /// <summary>출전 슬롯 순서와 무관하게 해당 인원의 실제 회복량을 읽는다.</summary>
        public bool TryGetRecovery(CharacterActorType member, out float progress) =>
            _recovery.TryGetValue(member, out progress);

        private void ResetRecovery()
        {
            _medicine = -1;
            _recovery.Clear();
            RecoveryBoostTarget = CharacterActorType.None;
            if (_player == null) return;
            _player.PartyDefeated = false;
            _player.DownCount = 0;
            _player.RescueAvailable = false;
            _player.CrisisRemaining = 1;
        }

        private void Revive(CharacterActorType type)
        {
            float fraction = _config.companions.reviveFraction;
            _recovery.Remove(type);
            if (type == _player.CharacterType)
                _player.Respawn(_player.transform.position, _player.transform.rotation, fraction);
            else
                _player.SetCompanionHealth(type, _player.GetMaxHealthForCharacter(type) * fraction);
            RefreshCompanionHealth();
        }

        private bool WithinReach(Vector3 from, Vector3 to)
        {
            var rules = _config.companions;
            return (from - to).sqrMagnitude <= rules.rescueRange * rules.rescueRange
                && !Physics.Linecast(from + Vector3.up, to + Vector3.up, rules.ground, QueryTriggerInteraction.Ignore);
        }

        private void UpdateRecovery()
        {
            using var sample = CompanionRecovery.Auto();
            if (_player == null || !_isPlayerPreparationReady || _config?.companions == null ||
                Time.deltaTime <= 0 || _storyProtagonistPresentationHolds > 0) return;
            var rules = _config.companions;
            _player.SetContextActionRules(_config.contextActions);
            if (_medicine < 0) _medicine = rules.medicine;
            bool alive = _player.IsAlive();
            if (_player.PartyDefeated)
            {
                if (!alive) return;
                foreach (var member in _battleOrder)
                    if (_player.GetHealthForCharacter(member) <= 0) Revive(member);
                ResetRecovery();
                return;
            }
            Transform player = _player.transform;
            if (alive && _player.ActorController?.Motor?.GroundingStatus.IsStableOnGround == true &&
                _player.PlayerController?.CurrentState?.StateId != UPlayGround.State.ActorStateId.Swim)
                _player.SafeFooting = new Pose(player.position, player.rotation);

            var input = InputManager.Instance;
            bool enabled = input != null && !input.IsPlayerActionInputSuppressed;
            string action = alive ? PlayerAction.Interact : PlayerAction.Attack;
            bool held = enabled && input.GetAction(InputMapNames.PlayerAction, action)?.IsPressed() == true;
            if (!alive) input?.InputBuffer?.ConsumeInput(PlayerAction.Attack);
            bool drink = !alive && enabled && _medicine > 0 &&
                input.GetAction(InputMapNames.PlayerAction, PlayerAction.HeavyAttack)?.WasPressedThisFrame() == true;
            int down = 0;
            _player.RescueAvailable = false;
            RecoveryBoostTarget = CharacterActorType.None;
            bool rescueSelected = _player.ContextAction == UPlayGround.Core.Input.ContextActionKind.Revive;
            foreach (var member in _battleOrder)
            {
                if (_player.GetHealthForCharacter(member) > 0)
                {
                    _recovery.Remove(member);
                    continue;
                }
                bool self = member == ActiveCharacterType;
                if (!self && !_companions.ContainsKey(member)) continue;
                Transform victim = self ? player : _companions[member].transform;
                int helpers = 0;
                foreach (var ally in _companions.Values)
                    if (ally.isActiveAndEnabled && ally.IsAlive() && ally.RescueTarget == victim &&
                        WithinReach(ally.transform.position, victim.position)) helpers++;

                bool nearby = alive && !_player.RescueAvailable && WithinReach(player.position, victim.position);
                if (nearby)
                {
                    _player.RescueAvailable = true;
                    if (rescueSelected)
                    {
                        input?.InputBuffer?.ConsumeInput(PlayerAction.Interact);
                        if (held) helpers++;
                    }
                }
                _recovery.TryGetValue(member, out float progress);
                progress += Time.deltaTime * rules.RecoveryRate(helpers, self && held);
                if (self && drink)
                {
                    _medicine--;
                    progress = 1;
                }
                if (progress >= 1)
                {
                    if (nearby) _player.RescueAvailable = false;
                    Revive(member);
                    continue;
                }
                down++;
                _recovery[member] = progress;
                if (held && (self || (nearby && rescueSelected))) RecoveryBoostTarget = member;
            }
            _player.DownCount = down;
            _player.RecoveryMedicine = _medicine;
            if (down == 0 && !_player.IsInCombat) _player.CrisisRemaining = 1;
            _player.CrisisRemaining = Mathf.Max(0, _player.CrisisRemaining - rules.CrisisRate(down) * Time.deltaTime);
            if (_player.CrisisRemaining <= 0) _player.DefeatParty();
        }

        private readonly CompanionTrail _trail = new();

        private void UpdateCompanions()
        {
            using var sample = CompanionTick.Auto();
            if (_player == null || !_isPlayerPreparationReady || _config?.companions == null)
            {
                if (_companions.Count > 0) ClearCompanions();
                return;
            }
            _departed.Clear();
            foreach (var pair in _companions)
                if (pair.Value == null || pair.Key == ActiveCharacterType || !_battleOrder.Contains(pair.Key))
                    _departed.Add(pair.Key);
            foreach (var type in _departed) ReleaseCompanion(type);

            var rules = _config.companions;
            _trail.Sample(_player.transform.position, _player.transform.forward, Time.deltaTime, rules);
            // 같은 프레임의 위치와 속도로 먼저 판단해 갱신 순서에 따라 양보 순서가 바뀌지 않게 한다.
            if (_trail.JustPaused)
                foreach (var ally in _companions.Values) ally.PlanArrival();
            bool confined = !_player.IsInCombat && Physics.Raycast(_player.transform.position + Vector3.up,
                Vector3.up, Mathf.Max(0, rules.indoorClearance - 1f), rules.ground, QueryTriggerInteraction.Ignore);
            int index = 0;
            bool transferring = _chainPhase == ChainPhase.Finale && _finaleBlasted &&
                _finaleClock + Time.unscaledDeltaTime >= FinaleBlastTime(rules) + rules.finaleRecover;
            for (int i = 0; i < _battleOrder.Count && index < _maxBattleSize - 1; i++)
            {
                var type = _battleOrder[i];
                if (type == ActiveCharacterType || !_residentPlayerModels.TryGetValue(type, out var resident)
                    || resident.ModelData == null || resident.AssetLease?.Asset == null) continue;
                if (!_companions.TryGetValue(type, out var actor))
                {
                    actor = PrepareCompanion(type, resident);
                }
                using var follow = CompanionFollow.Auto();
                actor.SetParty(_companions);
                // 조작권을 받을 동료가 같은 프레임에 AI 이동까지 한 번 더 하지 않도록 한다.
                if (!transferring || type != _ultimateOrder[0])
                    actor.Follow(index, Time.deltaTime, confined, _trail);
                index++;
            }
        }

        private CompanionActor PrepareCompanion(CharacterActorType type, ResidentPlayerModel resident)
        {
            using var prepare = CompanionPrepare.Auto();
            var root = new GameObject($"Companion_{type}");
            root.SetActive(false);
            bool placed = _handoffs.Remove(type, out var pose);
            if (!placed) pose = new Pose(_player.transform.position, _player.transform.rotation);
            root.transform.SetPositionAndRotation(pose.position, pose.rotation);
            var actor = root.AddComponent<CompanionActor>();
            actor.Prepare(_player, resident.ModelData.Definition, resident.AssetLease.Asset, _config.companions);
            if (placed) actor.TakePlace(pose);
            actor.HealthChanged += RefreshCompanionHealth;
            _companions.Add(type, actor);
            return actor;
        }

        private void ReleaseCompanion(CharacterActorType type)
        {
            if (!_companions.Remove(type, out var actor) || actor == null) return;
            actor.HealthChanged -= RefreshCompanionHealth;
            actor.gameObject.SetActive(false);
            Object.Destroy(actor.gameObject);
        }

        private void ClearCompanions()
        {
            _departed.Clear();
            _trail.Clear();
            _handoffs.Clear();
            _departed.AddRange(_companions.Keys);
            foreach (var type in _departed) ReleaseCompanion(type);
        }
    }
}
