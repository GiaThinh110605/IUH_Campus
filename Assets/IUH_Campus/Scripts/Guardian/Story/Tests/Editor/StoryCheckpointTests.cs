using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace IUHCampus.Guardian.Story.Tests
{
    public class StoryCheckpointTests
    {
        static IReadOnlyList<StoryChapterDef> Chapters()
        {
            return new[]
            {
                new StoryChapterDef("building_e", new[] { "E1", "E2" }),
                new StoryChapterDef("canteen_garden", new[] { "C1", "C2" }),
                new StoryChapterDef("main_plaza", new[] { "P1", "P2" }),
                new StoryChapterDef("boss", new[] { "BOSS" }),
            };
        }

        [Test]
        public void CheckpointCount_MatchesFourChapters()
        {
            Assert.AreEqual(8, StoryCheckpoints.CheckpointCount(4));
        }

        [Test]
        public void CreateAtCheckpoint_AllEightCheckpoints_HaveExpectedStateAndDefeatedIds()
        {
            var chapters = Chapters();

            var p0 = StoryCheckpoints.CreateAtCheckpoint(0, 3, chapters);
            Assert.AreEqual(StoryPhase.Prologue, p0.Phase);
            Assert.AreEqual(0, p0.ChapterIndex);
            Assert.AreEqual(0, p0.CheckInsDone);
            Assert.IsEmpty(p0.DefeatedIds);

            var p1 = StoryCheckpoints.CreateAtCheckpoint(1, 3, chapters);
            Assert.AreEqual(StoryPhase.Incident, p1.Phase);
            Assert.AreEqual(0, p1.ChapterIndex);
            Assert.AreEqual(3, p1.CheckInsDone);
            Assert.IsEmpty(p1.DefeatedIds);

            for (int c = 0; c < chapters.Count; c++)
            {
                var pc = StoryCheckpoints.CreateAtCheckpoint(2 + c, 3, chapters);
                Assert.AreEqual(StoryPhase.Chapter, pc.Phase);
                Assert.AreEqual(c, pc.ChapterIndex);
                Assert.AreEqual(3, pc.CheckInsDone);
                var expectedDefeated = chapters.Take(c).SelectMany(ch => ch.EncounterIds).ToArray();
                CollectionAssert.AreEquivalent(expectedDefeated, pc.DefeatedIds);
            }

            var pEnd = StoryCheckpoints.CreateAtCheckpoint(6, 3, chapters);
            Assert.AreEqual(StoryPhase.Ending, pEnd.Phase);
            Assert.AreEqual(3, pEnd.ChapterIndex);
            Assert.AreEqual(3, pEnd.CheckInsDone);
            CollectionAssert.AreEquivalent(chapters.SelectMany(ch => ch.EncounterIds).ToArray(), pEnd.DefeatedIds);

            var pDone = StoryCheckpoints.CreateAtCheckpoint(7, 3, chapters);
            Assert.AreEqual(StoryPhase.Completed, pDone.Phase);
            Assert.AreEqual(3, pDone.ChapterIndex);
            Assert.AreEqual(3, pDone.CheckInsDone);
            CollectionAssert.AreEquivalent(chapters.SelectMany(ch => ch.EncounterIds).ToArray(), pDone.DefeatedIds);
        }

        [Test]
        public void CheckpointOf_RoundTripsForAllCheckpoints()
        {
            var chapters = Chapters();
            int count = StoryCheckpoints.CheckpointCount(chapters.Count);
            for (int k = 0; k < count; k++)
            {
                var p = StoryCheckpoints.CreateAtCheckpoint(k, 3, chapters);
                Assert.AreEqual(k, StoryCheckpoints.CheckpointOf(p, chapters.Count));
            }
        }

        [Test]
        public void SerializeDeserialize_PreservesPhaseAndChapterForAllCheckpoints()
        {
            var chapters = Chapters();
            int count = StoryCheckpoints.CheckpointCount(chapters.Count);
            for (int k = 0; k < count; k++)
            {
                var original = StoryCheckpoints.CreateAtCheckpoint(k, 3, chapters);
                var restored = StoryProgress.Deserialize(original.Serialize(), 3, chapters);
                Assert.AreEqual(original.Phase, restored.Phase, $"k={k}");
                Assert.AreEqual(original.ChapterIndex, restored.ChapterIndex, $"k={k}");
                Assert.AreEqual(original.CheckInsDone, restored.CheckInsDone, $"k={k}");
                CollectionAssert.AreEquivalent(original.DefeatedIds, restored.DefeatedIds, $"k={k}");
            }
        }

        [Test]
        public void OutOfRangeCheckpoints_AreClamped()
        {
            var chapters = Chapters();
            var low = StoryCheckpoints.CreateAtCheckpoint(-5, 3, chapters);
            Assert.AreEqual(StoryPhase.Prologue, low.Phase);
            Assert.AreEqual(0, low.CheckInsDone);

            var high = StoryCheckpoints.CreateAtCheckpoint(99, 3, chapters);
            Assert.AreEqual(StoryPhase.Completed, high.Phase);
            Assert.AreEqual(3, high.ChapterIndex);
        }

        [Test]
        public void CheckpointOf_MidChapterWithPartialDefeats_ReturnsChapterCheckpoint()
        {
            var chapters = Chapters();
            var p = StoryCheckpoints.CreateAtCheckpoint(3, 3, chapters); // Chapter 1 (Canteen & Garden)
            Assert.IsFalse(p.MarkEncounterDefeated("C1"));
            Assert.AreEqual(StoryPhase.Chapter, p.Phase);
            Assert.AreEqual(1, p.ChapterIndex);
            Assert.AreEqual(3, StoryCheckpoints.CheckpointOf(p, chapters.Count));
        }

        [Test]
        public void CheckpointLabel_UsesTitlesOrFallback()
        {
            var titles = new[] { "Chương 1 — Nhà E", "Chương 2 — Canteen", "Chương 3 — Sân chính", "Chương cuối — GLITCH" };
            Assert.AreEqual("Mở đầu", StoryCheckpoints.CheckpointLabel(0, 4, titles));
            Assert.AreEqual("Biến cố", StoryCheckpoints.CheckpointLabel(1, 4, titles));
            Assert.AreEqual("Chương 1 — Nhà E", StoryCheckpoints.CheckpointLabel(2, 4, titles));
            Assert.AreEqual("Chương cuối — GLITCH", StoryCheckpoints.CheckpointLabel(5, 4, titles));
            Assert.AreEqual("Kết thúc", StoryCheckpoints.CheckpointLabel(6, 4, titles));
            Assert.AreEqual("Tự do", StoryCheckpoints.CheckpointLabel(7, 4, titles));

            Assert.AreEqual("Chương 1", StoryCheckpoints.CheckpointLabel(2, 4));
            Assert.AreEqual("Chương 4", StoryCheckpoints.CheckpointLabel(5, 4));
            Assert.AreEqual("Mở đầu", StoryCheckpoints.CheckpointLabel(-1, 4, titles));
            Assert.AreEqual("Tự do", StoryCheckpoints.CheckpointLabel(99, 4, titles));
        }
    }
}

