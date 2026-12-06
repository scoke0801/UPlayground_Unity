using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;

namespace UPlayGround.Dialogue
{
    /// <summary>해당 인물을 이미 보유했는지 확인한다. 합류 경로와 주인공 선택에 관계없이 같은 결과를 낸다.</summary>
    [CreateAssetMenu(menuName = "UPlayGround/대화/조건/Companion Unlocked", fileName = "Cond_Companion_")]
    public sealed class CompanionUnlockedConditionSO : ConditionSO
    {
        [SerializeField] private CharacterActorType _companion = CharacterActorType.Lili;

        public override bool Evaluate() => Svc.Party?.IsCharacterUnlocked(_companion) == true;
    }
}
