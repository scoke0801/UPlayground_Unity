using UnityEngine;
using UPlayGround.Data.Item;
using UPlayGround.Manager;

namespace UPlayGround.Dialogue
{
    /// <summary>행글라이더가 없는 플레이어에게만 하나를 건넨다. 이미 가졌으면 아무 일도 하지 않는다.</summary>
    [CreateAssetMenu(menuName = "UPlayGround/대화/액션/Grant Glider If None", fileName = "Action_GrantGlider_")]
    public sealed class GrantGliderIfNoneDialogueActionSO : DialogueActionSO
    {
        [SerializeField] private EquipmentSO _glider;

        public override void Execute() => Svc.Inventory?.TryGrantGliderIfNone(_glider);
    }
}
