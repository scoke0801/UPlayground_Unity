using NUnit.Framework;
using UPlayGround.Core.Party;

namespace UPlayGround.Core.Tests
{
    public class PartyRosterServiceTests
    {
        private enum Character
        {
            A,
            B,
            C,
            D,
            E,
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void 다섯_명_저장에서도_조작_캐릭터를_포함한_네_명만_출전한다(int active)
        {
            var service = new PartyRosterService<Character>();
            var order = new[] { Character.A, Character.B, Character.C, Character.D, Character.E };
            foreach (var member in order) service.AddToRoster(member);
            service.SetBattleOrder(order, 5);
            int index = service.NormalizeLoadedOrder(active, 4);
            Assert.That(service.BattleOrder[index], Is.EqualTo(order[active]));
            Assert.That(service.BattleOrder, Is.EqualTo(new[] { Character.A, Character.B,
                Character.C, active == 4 ? Character.E : Character.D }));
            Assert.That(service.Roster, Is.EqualTo(order));
            Assert.IsFalse(service.AddToBattle(active == 4 ? Character.D : Character.E, 4));
        }

        [Test]
        public void AddToBattle_보유하지_않은_캐릭터는_거부한다()
        {
            var service = new PartyRosterService<Character>();

            Assert.That(service.AddToBattle(Character.A, 4), Is.False);
        }

        [Test]
        public void SetBattleOrder_중복과_상한을_정규화한다()
        {
            var service = new PartyRosterService<Character>();
            service.AddToRoster(Character.A);
            service.AddToRoster(Character.B);
            service.AddToRoster(Character.C);

            bool changed = service.SetBattleOrder(
                new[] { Character.A, Character.A, Character.B, Character.C },
                maxBattleSize: 2);

            Assert.That(changed, Is.True);
            Assert.That(service.BattleOrder, Is.EqualTo(new[] { Character.A, Character.B }));
        }

        [Test]
        public void ReplaceBattleSlot_이미_출전_중이면_두_슬롯을_교환한다()
        {
            var service = new PartyRosterService<Character>();
            service.AddToRoster(Character.A);
            service.AddToRoster(Character.B);
            service.AddToBattle(Character.A, 4);
            service.AddToBattle(Character.B, 4);

            bool changed = service.ReplaceBattleSlot(0, Character.B, out int existingIndex);

            Assert.That(changed, Is.True);
            Assert.That(existingIndex, Is.EqualTo(1));
            Assert.That(service.BattleOrder, Is.EqualTo(new[] { Character.B, Character.A }));
        }
    }
}
