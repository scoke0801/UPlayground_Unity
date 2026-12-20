using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Item;
using UPlayGround.Manager;

namespace UPlayGround.EditorTools.Tests
{
    public sealed class InventoryDropSelectionTests
    {
        [Test]
        public void 같은_종류_중_지정한_장비만_사라지고_착용_중인_글라이더는_보호된다()
        {
            var go = new GameObject("장비 버리기 검사");
            go.SetActive(false);
            try
            {
                var inventory = go.AddComponent<InventoryManager>();
                var vest = AssetDatabase.LoadAssetAtPath<EquipmentSO>("Assets/10.Datas/Item/Equipment/Chest_001.asset");
                // 수집 알림은 런타임의 퀘스트·제작 매니저를 요구한다. 검사할 두 칸만 복원한다.
                inventory.RestoreItemInstances(new[]
                {
                    new ItemInstance { inventorySlotKey = 101, count = 1, data = vest, enhancementLevel = 6 },
                    new ItemInstance { inventorySlotKey = 102, count = 1, data = vest }
                });
                var slots = inventory.ItemDict.Values.Where(item => item.data == vest).ToArray();
                Assert.That(slots, Has.Length.EqualTo(2));
                var enhanced = slots.Single(item => item.enhancementLevel == 6);
                int selected = slots.Single(item => item.enhancementLevel == 0).inventorySlotKey;
                Assert.That(inventory.TryDropInventorySlot(selected), Is.EqualTo(InventoryActionResult.Success));
                Assert.That(inventory.GetInventoryItemBySlotKey(selected), Is.Null);
                Assert.That(inventory.GetInventoryItemBySlotKey(enhanced.inventorySlotKey), Is.SameAs(enhanced));
                Assert.That(enhanced.enhancementLevel, Is.EqualTo(6));
                Assert.That(inventory.TryDropInventorySlot(selected), Is.EqualTo(InventoryActionResult.InvalidItem));
                var glider = AssetDatabase.LoadAssetAtPath<EquipmentSO>("Assets/10.Datas/Item/Equipment/Glider_003.asset");
                inventory.PrepareNewGameStartingGlider(glider);
                int key = inventory.ItemDict.Values.Single(item => item.data == glider).inventorySlotKey;
                Assert.That(inventory.TryDropInventorySlot(key), Is.EqualTo(InventoryActionResult.EquippedItem));
                Assert.That(inventory.EquippedGliderProfile, Is.SameAs(glider.gliderProfile));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void 소모품은_한_개만_버리고_퀘스트_물품은_수량을_유지한다()
        {
            var go = new GameObject("물품 수량 검사");
            go.SetActive(false);
            var item = ScriptableObject.CreateInstance<ItemSO>();
            try
            {
                var inventory = go.AddComponent<InventoryManager>();
                item.itemId = 31415;
                item.itemType = Data.EnumType.ItemType.CONSUMABLE;
                inventory.RestoreItemInstances(new[]
                {
                    new ItemInstance { inventorySlotKey = item.itemId, count = 3, data = item }
                });
                Assert.That(inventory.TryDropInventorySlot(item.itemId), Is.EqualTo(InventoryActionResult.Success));
                Assert.That(inventory.GetItemCount(item.itemId), Is.EqualTo(2));
                item.itemType = Data.EnumType.ItemType.QUEST;
                Assert.That(inventory.TryDropInventorySlot(item.itemId), Is.EqualTo(InventoryActionResult.NotDroppable));
                Assert.That(inventory.GetItemCount(item.itemId), Is.EqualTo(2));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(item);
            }
        }
    }
}
