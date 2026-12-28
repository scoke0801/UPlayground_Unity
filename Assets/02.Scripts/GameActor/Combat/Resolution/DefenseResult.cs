namespace UPlayGround.Combat
{
    /// <summary>단일 피격에서 확정되는 상호 배타적인 최종 방어 결과.</summary>
    public enum DefenseOutcome
    {
        None = 0,
        Block = 1,
        PerfectGuard = 2,
        GuardBreak = 3,
        AttackClash = 4,
        PerfectDodge = 5,
        Invincible = 6,
        UnblockableHit = 7,
        Ward = 8,
    }

    /// <summary>최종 방어 결과와 피해 계산 진행 여부를 함께 전달한다.</summary>
    public readonly struct DefenseResult
    {
        public readonly DefenseOutcome Outcome;
        public readonly bool ShouldApplyDamage;
        public readonly ProjectileDefenseSource ProjectileSource;
        public readonly ulong DefenseActionId;
        public readonly ProjectileResponse ProjectileResponse;
        public readonly float WardAbsorbed;

        public DefenseResult(DefenseOutcome outcome, bool shouldApplyDamage,
            ProjectileDefenseSource projectileSource = ProjectileDefenseSource.None,
            ulong defenseActionId = 0, ProjectileResponse projectileResponse = ProjectileResponse.None,
            float wardAbsorbed = 0f)
        {
            Outcome = outcome;
            ShouldApplyDamage = shouldApplyDamage;
            ProjectileSource = projectileSource;
            DefenseActionId = defenseActionId;
            ProjectileResponse = projectileResponse;
            WardAbsorbed = wardAbsorbed;
        }

        // 피해가 남은 경우에만 방어 입력이나 반사를 살린다. 접촉 확정 전에는 방벽을 소모하지 않는다.
        public DefenseResult WithWard(float damage, float capacity)
        {
            if (capacity <= 0f || damage <= 0f) return this;
            if (capacity >= damage) return new DefenseResult(DefenseOutcome.Ward, false, wardAbsorbed: damage);
            return new DefenseResult(Outcome, ShouldApplyDamage, ProjectileSource, DefenseActionId, ProjectileResponse, capacity);
        }

        public static DefenseResult None => new DefenseResult(DefenseOutcome.None, true);
    }
}
