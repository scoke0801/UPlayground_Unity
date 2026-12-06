using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Item;

namespace UPlayGround.EditorTools.Tests
{
    /// <summary>행글라이더 지급 규칙(씬 직접 실행·새 게임·장착 보호)을 인벤토리 관리자에서 확인한다.</summary>
    public sealed class GliderGrantRuleTests
    {
        private static EquipmentSO LoadGlider(int grade) => AssetDatabase.LoadAssetAtPath<EquipmentSO>(
            "Assets/10.Datas/Item/Equipment/Glider_00" + grade + ".asset");

        [Test]
        public void 씬직접실행은_한번만지급하고_새게임은_맵데이터가_없으면_지급하지않는다()
        {
            EquipmentSO third = LoadGlider(3);
            var starting = AssetDatabase.LoadAssetAtPath<StartingInventorySO>(
                "Assets/10.Datas/Item/StartingInventory.asset");
            var root = new GameObject("행글라이더 지급 검사");
            root.SetActive(false);
            try
            {
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var inventory = root.AddComponent<UPlayGround.Manager.InventoryManager>();
                var type = typeof(UPlayGround.Manager.InventoryManager);
                type.GetField("_startingInventory", flags).SetValue(inventory, starting);
                var grant = type.GetMethod("TryGrantFallbackGlider", flags);

                grant.Invoke(inventory, null);
                grant.Invoke(inventory, null);
                Assert.That(inventory.EquippedGliderProfile, Is.SameAs(third.gliderProfile));
                Assert.That(inventory.GetItemCount(third.itemId), Is.EqualTo(1));
                Assert.That(inventory.TryDropItem(third.itemId), Is.EqualTo(
                    UPlayGround.Data.Item.InventoryActionResult.EquippedItem), "장착 중에는 버릴 수 없다.");

                inventory.ResetForNewGame();
                grant.Invoke(inventory, null);
                inventory.PrepareNewGameStartingGlider(null);
                Assert.That(inventory.EquippedGliderProfile, Is.Null);
                Assert.That(inventory.GetItemCount(third.itemId), Is.Zero);
                var save = new UPlayGround.Data.Save.GameSaveData();
                inventory.ExportSaveData(save);
                Assert.That(save.inventory.gliderGrantResolved, Is.True);
                Assert.That(save.inventory.partyGliderSlotKey, Is.EqualTo(-1));

                inventory.PrepareNewGameStartingGlider(third);
                Assert.That(inventory.EquippedGliderProfile, Is.SameAs(third.gliderProfile));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
