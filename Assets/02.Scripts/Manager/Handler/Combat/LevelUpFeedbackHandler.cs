using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager.Handler;
using UPlayGround.UI;
using UPlayGround.Data.Sound;

namespace UPlayGround.Manager.Combat
{
    /// <summary>
    /// 레벨업 순간의 연출과 획득한 성장 포인트 안내를 담당한다.
    /// PartyManager.OnLevelUp을 구독하며, 활성 캐릭터만 전신 연출을 재생한다.
    /// 포스트프로세스/타임스케일 슬로우는 사용하지 않는다(전투 흐름 유지).
    /// </summary>
    public sealed class LevelUpFeedbackHandler : GameHandlerBase
    {
        // FX DB의 성장 연출 키. 회복 효과와 별도로 등록한다.
        private const string LevelUpFxKey = "LevelUp";
        private const float  FxDuration   = 3f;
        private const float  HeadOffsetY  = 2.2f;

        // 다단/동시 레벨업 연출 디바운스: 연출은 1회로 합치고 표기는 항상 최종 레벨을 읽는다.
        private const float MinInterval = 0.35f;
        private float _lastPlayTime = -999f;
        private bool  _subscribed;

        // OnLevelUp은 AddExp 루프 내부에서 발화하므로 이 시점의 _levels는 아직 커밋 전이다.
        // 플래그만 세우고, 다음 Update에서 커밋된 최종 레벨로 1회 연출한다(같은 프레임 다단/다캐릭터 자동 합산).
        private bool _pendingActiveFx;
        private int _pendingSkillPoints;

        public override void AfterInit() => TrySubscribe();

        // PartyManager가 AfterInit 시점에 아직 준비되지 않았을 수 있어 지연 구독을 보장한다.
        public override void Update()
        {
            if (!_subscribed) TrySubscribe();
            if (!_pendingActiveFx) return;

            float now = Time.unscaledTime;
            if (now - _lastPlayTime < MinInterval) return;   // 버스트 스로틀

            _pendingActiveFx = false;
            _lastPlayTime = now;
            int grantedSkillPoints = _pendingSkillPoints;
            _pendingSkillPoints = 0;
            PlayActiveCharacterFx(PartyManager.Instance, grantedSkillPoints);
        }

        private void TrySubscribe()
        {
            var pm = PartyManager.Instance;
            if (pm == null) return;
            pm.OnLevelUp += OnLevelUp;
            _subscribed = true;
        }

        public override void Dispose()
        {
            if (PartyManager.Instance != null)
                PartyManager.Instance.OnLevelUp -= OnLevelUp;
            _subscribed = false;
        }

        public override void OnSceneChanged(string sceneType)
        {
            _lastPlayTime = -999f;
            _pendingActiveFx = false;
            _pendingSkillPoints = 0;
        }

        private void OnLevelUp(CharacterActorType type, int newLevel)
        {
            var pm = PartyManager.Instance;
            if (pm == null || type != pm.ActiveCharacterType) return;
            _pendingActiveFx = true;   // 커밋 후(다음 Update) 최종 레벨로 연출
            _pendingSkillPoints += pm.GetSkillPointsGrantedAtLevel(newLevel);
        }

        private void PlayActiveCharacterFx(
            PartyManager pm,
            int grantedSkillPoints)
        {
            if (pm == null) return;
            var player = pm.ActiveCharacter;
            if (player == null) return;

            // 다운된 활성 캐릭터 위에는 레벨업 연출을 띄우지 않는다(부활 미발생과 일관).
            if (!player.IsAlive()) return;

            int     level   = pm.GetLevel(pm.ActiveCharacterType); // 커밋된 최종 레벨
            Vector3 basePos = player.transform.position;

            // 이동과 전투를 멈추지 않고 활성 캐릭터를 따라간다.
            GameObjectManager.Instance?.ShowFX(
                LevelUpFxKey, basePos, Quaternion.identity, player.transform, FxDuration);

            string label = grantedSkillPoints > 0
                ? $"레벨 {level}\n스킬 포인트 +{grantedSkillPoints}"
                : $"레벨 {level}";
            var growth = pm.GetGrowthData(pm.ActiveCharacterType);
            int points = pm.GetSkillPointsGrantedAtLevel(level);
            if (growth != null && points > 0 && grantedSkillPoints > 0)
            {
                int steps = grantedSkillPoints / points;
                label += $"\n체력 +{steps * growth.healthPerLevel:0.##}  공격 +{steps * growth.attackPerLevel:0.###}";
            }
            UIManager.Instance?.ShowDamageFloaterLabel(
                basePos + Vector3.up * HeadOffsetY,
                label,
                FloatStyle.Critical);

            SoundManager.Instance?.PlayUi(GameSoundKey.LevelUp);
        }
    }
}
