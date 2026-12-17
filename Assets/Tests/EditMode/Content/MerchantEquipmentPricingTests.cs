using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UPlayGround.Data.Item;
using UPlayGround.Data.Merchant;

namespace UPlayGround.Content.Tests
{
    /// <summary>오퍼가 없는 장비를 기준가와 확정 옵션 랭크로 사들이는 규칙을 검사한다.</summary>
    public sealed class MerchantEquipmentPricingTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);
            _created.Clear();
        }

        [Test]
        public void 기준가에_옵션랭크합과_매입비율을_반영한다()
        {
            ItemInstance sword = Equipment(itemId: 1, vendorValue: 100, ranks: new[] { 1, 2 });

            Assert.That(MerchantEquipmentPricing.TryGetSellPrice(sword, 1f, 0.08f, out int price), Is.True);
            Assert.That(price, Is.EqualTo(124), "100 × (1 + 0.08 × 3)");
            Assert.That(MerchantEquipmentPricing.TryGetSellPrice(sword, 0.5f, 0.08f, out int half), Is.True);
            Assert.That(half, Is.EqualTo(62));
        }

        [Test]
        public void 기준가가_0이거나_장비가_아니면_사들이지_않는다()
        {
            Assert.That(MerchantEquipmentPricing.TryGetSellPrice(Equipment(2, 0, null), 1f, 0.08f, out _), Is.False);

            var material = new ItemInstance { data = Create<ItemSO>(3), count = 1 };
            material.data.vendorValue = 50;
            Assert.That(MerchantEquipmentPricing.TryGetSellPrice(material, 1f, 0.08f, out _), Is.False, "장비만 매입");
            Assert.That(MerchantEquipmentPricing.TryGetSellPrice(Equipment(4, 100, null), 0f, 0.08f, out _), Is.False, "비율 0");
        }

        [Test]
        public void 매입가는_최소_1골드다()
        {
            Assert.That(MerchantEquipmentPricing.TryGetSellPrice(Equipment(5, 1, null), 0.1f, 0f, out int price), Is.True);
            Assert.That(price, Is.EqualTo(1));
        }

        [Test]
        public void 상인은_장비매입이_꺼져있으면_오퍼없는_장비를_사지_않고_켜면_가격을_준다()
        {
            ItemInstance sword = Equipment(6, 100, new[] { 3 });
            MerchantCatalogSO catalog = Create<MerchantCatalogSO>(0);

            Assert.That(catalog.TryGetSellUnitPrice(sword, out _), Is.False);

            SetField(catalog, "_buysEquipment", true);
            Assert.That(catalog.TryGetSellUnitPrice(sword, out int price), Is.True);
            Assert.That(price, Is.EqualTo(124), "100 × (1 + 0.08 × 3)");
        }

        [Test]
        public void 오퍼가_있으면_오퍼_매입가를_따르고_매입가_0이면_장비매입이_켜져도_팔_수_없다()
        {
            ItemInstance sword = Equipment(7, 100, null);
            MerchantCatalogSO catalog = Create<MerchantCatalogSO>(0);
            SetField(catalog, "_buysEquipment", true);

            SetField(catalog, "_offers", new List<MerchantOffer> { Offer(sword.data, sellPrice: 40) });
            Assert.That(catalog.TryGetSellUnitPrice(sword, out int price), Is.True);
            Assert.That(price, Is.EqualTo(40), "오퍼 가격이 우선");

            SetField(catalog, "_offers", new List<MerchantOffer> { Offer(sword.data, sellPrice: 0) });
            Assert.That(catalog.TryGetSellUnitPrice(sword, out _), Is.False, "명시적 매입 불가");
        }

        private ItemInstance Equipment(int itemId, int vendorValue, int[] ranks)
        {
            var data = Create<EquipmentSO>(itemId);
            data.vendorValue = vendorValue;
            var instance = new ItemInstance { data = data, count = 1 };
            if (ranks != null)
            {
                foreach (int rank in ranks)
                    instance.growthAttributeRolls.Add(new EquipmentGrowthAttributeRoll { attributeId = "test", rank = rank });
            }

            return instance;
        }

        private T Create<T>(int itemId) where T : ScriptableObject
        {
            T created = ScriptableObject.CreateInstance<T>();
            if (created is ItemSO item)
                item.itemId = itemId;
            _created.Add(created);
            return created;
        }

        private static MerchantOffer Offer(ItemSO item, int sellPrice)
        {
            var offer = new MerchantOffer();
            SetField(offer, "_item", item);
            SetField(offer, "_sellPrice", sellPrice);
            return offer;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
