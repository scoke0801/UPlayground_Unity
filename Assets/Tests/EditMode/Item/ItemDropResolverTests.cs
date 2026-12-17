using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UPlayGround.Data.Item;

namespace UPlayGround.Item.Tests
{
    public class ItemDropResolverTests
    {
        private readonly List<ItemSO> _createdItems = new();

        [TearDown]
        public void TearDown()
        {
            foreach (ItemSO item in _createdItems)
                Object.DestroyImmediate(item);
            _createdItems.Clear();
        }

        [Test]
        public void 독립드랍_0퍼센트는제외하고_100퍼센트는항상포함한다()
        {
            ItemSO zero = CreateItem(1);
            ItemSO guaranteed = CreateItem(2);
            var drops = new List<ItemDropList>
            {
                new() { itemData = zero, rate = 0f },
                new() { itemData = guaranteed, rate = 100f },
            };

            List<ItemInstance> result = ItemDropResolver.Resolve(
                drops,
                null,
                new FakeRandom());

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].data, Is.SameAs(guaranteed));
        }

        [Test]
        public void 독립드랍_최대수량을포함해서추첨한다()
        {
            ItemSO item = CreateItem(1);
            var drops = new List<ItemDropList>
            {
                new()
                {
                    itemData = item,
                    rate = 100f,
                    minimumDropCount = 2,
                    maximumDropCount = 4,
                },
            };

            List<ItemInstance> result = ItemDropResolver.Resolve(
                drops,
                null,
                new FakeRandom(returnMaximum: true));

            Assert.That(result[0].count, Is.EqualTo(4));
        }

        [Test]
        public void 시스템난수_정수최대값도포함범위로안전하게추첨한다()
        {
            var random = new SystemItemDropRandom(new System.Random(1234));

            int result = random.RangeInclusive(1, int.MaxValue);

            Assert.That(result, Is.InRange(1, int.MaxValue));
        }

        [Test]
        public void 가중그룹_중복비허용이면각후보를한번만선택한다()
        {
            ItemSO first = CreateItem(1);
            ItemSO second = CreateItem(2);
            var groups = new List<WeightedItemDropGroup>
            {
                new()
                {
                    groupId = "equipment",
                    rolls = 5,
                    allowDuplicateItems = false,
                    entries = new List<WeightedItemDropEntry>
                    {
                        new() { itemData = first, weight = 1f },
                        new() { itemData = second, weight = 1f },
                    },
                },
            };

            List<ItemInstance> result = ItemDropResolver.Resolve(
                null,
                groups,
                new FakeRandom(0.0, 0.0, 0.0));

            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result[0].data, Is.Not.SameAs(result[1].data));
        }

        [Test]
        public void 가중그룹_미드랍가중치영역이면아이템을주지않는다()
        {
            ItemSO item = CreateItem(1);
            var groups = new List<WeightedItemDropGroup>
            {
                new()
                {
                    groupId = "equipment",
                    noDropWeight = 9f,
                    entries = new List<WeightedItemDropEntry>
                    {
                        new() { itemData = item, weight = 1f },
                    },
                },
            };

            List<ItemInstance> result = ItemDropResolver.Resolve(
                null,
                groups,
                new FakeRandom(0.5));

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void 드랍배율_독립드랍확률을줄이고_1이면기존과같다()
        {
            ItemSO item = CreateItem(1);
            var drops = new List<ItemDropList> { new() { itemData = item, rate = 100f } };

            Assert.That(ItemDropResolver.Resolve(drops, null, new FakeRandom(0.6), 1f), Has.Count.EqualTo(1));
            Assert.That(ItemDropResolver.Resolve(drops, null, new FakeRandom(0.6), 0.5f), Is.Empty, "확률 50%에서 난수 60은 실패");
            Assert.That(ItemDropResolver.Resolve(drops, null, new FakeRandom(0.4), 0.5f), Has.Count.EqualTo(1));
            Assert.That(ItemDropResolver.Resolve(drops, null, new FakeRandom(0.0), 0f), Is.Empty, "배율 0은 드랍 없음");
        }

        [Test]
        public void 드랍배율_가중그룹의드랍확률을배율만큼줄인다()
        {
            ItemSO item = CreateItem(1);
            var groups = new List<WeightedItemDropGroup>
            {
                new()
                {
                    groupId = "equipment",
                    noDropWeight = 1f,
                    entries = new List<WeightedItemDropEntry> { new() { itemData = item, weight = 1f } },
                },
            };

            // 기본 확률 50%: 난수 0.5는 드랍. 배율 0.5면 확률 25%(없음 가중치 3)라 난수 0.5는 실패, 0.8은 드랍.
            Assert.That(ItemDropResolver.Resolve(null, groups, new FakeRandom(0.5), 1f), Has.Count.EqualTo(1));
            Assert.That(ItemDropResolver.Resolve(null, groups, new FakeRandom(0.5), 0.5f), Is.Empty);
            Assert.That(ItemDropResolver.Resolve(null, groups, new FakeRandom(0.8), 0.5f), Has.Count.EqualTo(1));
        }

        private ItemSO CreateItem(int id)
        {
            ItemSO item = ScriptableObject.CreateInstance<ItemSO>();
            item.itemId = id;
            _createdItems.Add(item);
            return item;
        }

        private sealed class FakeRandom : IItemDropRandom
        {
            private readonly Queue<double> _values;
            private readonly bool _returnMaximum;

            public FakeRandom(params double[] values)
                : this(false, values)
            {
            }

            public FakeRandom(bool returnMaximum, params double[] values)
            {
                _returnMaximum = returnMaximum;
                _values = new Queue<double>(values);
            }

            public double NextUnit() => _values.Count > 0 ? _values.Dequeue() : 0.0;

            public int RangeInclusive(int minimum, int maximum) =>
                _returnMaximum ? maximum : minimum;
        }
    }
}
