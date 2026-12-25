using System.Collections.Generic;
using NUnit.Framework;
using UPlayGround.Core.ReactiveEnvironment;

namespace UPlayGround.Core.Tests
{
    public sealed class SettledDebrisTests
    {
        [Test]
        public void StreamedChunksReleaseOnlyTheirOwnDebrisOnce()
        {
            var removed = new List<string>();
            var debris = new SettledDebris<string>(removed.Add);
            debris.Add("a", 1, null, 2, 4);
            debris.Add("b", 2, null, 2, 4);
            Assert.IsFalse(debris.NeedsPlayerCell);
            debris.MoveTo((100, 100));
            debris.Unload(1);
            debris.Unload(1);
            CollectionAssert.AreEqual(new[] { "a" }, removed);
            debris.Clear();
            CollectionAssert.AreEqual(new[] { "a", "b" }, removed);
        }

        [Test]
        public void GridKeepsDiagonalNeighborsAndChecksLateLandings()
        {
            var removed = new List<string>();
            var debris = new SettledDebris<string>(removed.Add);
            debris.Add("chunk", 2, null, 2, 4);
            debris.Add("near", 1, (-1, -1), 2, 4);
            debris.MoveTo((0, 0));
            Assert.IsEmpty(removed);
            debris.Add("far", 1, (0, 2), 2, 4);
            debris.MoveTo((0, 0));
            debris.MoveTo((1, 0));
            CollectionAssert.AreEqual(new[] { "far", "near" }, removed);
            Assert.IsFalse(debris.NeedsPlayerCell);
            Assert.AreEqual(1, debris.Count);
        }

        [Test]
        public void SectionThenWorldEvictOldestAndIgnoreDuplicates()
        {
            var removed = new List<string>();
            var debris = new SettledDebris<string>(removed.Add);
            debris.Add("a", 1, (0, 1), 2, 3);
            debris.Add("b", 1, (0, 0), 2, 3);
            debris.Add("c", 1, (0, 0), 2, 3);
            debris.Add("b", 1, (0, 0), 1, 1);
            debris.Add("d", 1, (0, 0), 2, 3);
            debris.Add("e", 2, null, 2, 3);
            CollectionAssert.AreEqual(new[] { "b", "a" }, removed);
            Assert.AreEqual(3, debris.Count);
        }

        [Test]
        public void DisabledOwnerAndResetDoNotReleaseTwice()
        {
            var removed = new List<string>();
            var debris = new SettledDebris<string>(removed.Add);
            debris.Add("a", 1, (0, 0), 1, 2);
            debris.Forget("a");
            debris.Add("b", 1, (0, 0), 1, 2);
            debris.Clear();
            debris.Clear();
            Assert.IsFalse(debris.NeedsPlayerCell);
            CollectionAssert.AreEqual(new[] { "b" }, removed);
        }
    }
}
