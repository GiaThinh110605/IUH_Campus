using System;
using System.Collections.Generic;

namespace IUHCampus.Guardian.Story
{
    public static class StoryCheckpoints
    {
        public static int CheckpointCount(int chapterCount) => Math.Max(0, chapterCount) + 4;

        public static StoryProgress CreateAtCheckpoint(int checkpoint, int checkInCount, IReadOnlyList<StoryChapterDef> chapters)
        {
            var progress = new StoryProgress(checkInCount, chapters);
            int clamped = Clamp(checkpoint, chapters.Count);
            if (clamped == 0)
                return progress;

            for (int i = 0; i < checkInCount; i++)
                progress.CompleteCheckIn(i);
            if (clamped == 1)
                return progress;

            progress.FinishIncident();
            int chaptersToClear = Math.Min(clamped - 2, chapters.Count);
            for (int c = 0; c < chaptersToClear; c++)
            {
                foreach (var encounterId in chapters[c].EncounterIds)
                    progress.MarkEncounterDefeated(encounterId);
            }

            if (clamped >= chapters.Count + 3)
                progress.FinishEnding();
            return progress;
        }

        public static int CheckpointOf(StoryProgress progress, int chapterCount)
        {
            if (progress == null)
                return 0;
            switch (progress.Phase)
            {
                case StoryPhase.Prologue: return 0;
                case StoryPhase.Incident: return 1;
                case StoryPhase.Chapter: return 2 + progress.ChapterIndex;
                case StoryPhase.Ending: return 2 + chapterCount;
                case StoryPhase.Completed: return 3 + chapterCount;
                default: return 0;
            }
        }

        public static string CheckpointLabel(int checkpoint, int chapterCount, IReadOnlyList<string> chapterTitles = null)
        {
            int clamped = Clamp(checkpoint, chapterCount);
            if (clamped == 0) return "Mở đầu";
            if (clamped == 1) return "Biến cố";
            if (clamped == chapterCount + 2) return "Kết thúc";
            if (clamped == chapterCount + 3) return "Tự do";

            int chapterIndex = clamped - 2;
            if (chapterTitles != null && chapterIndex < chapterTitles.Count && !string.IsNullOrWhiteSpace(chapterTitles[chapterIndex]))
                return chapterTitles[chapterIndex];
            return $"Chương {chapterIndex + 1}";
        }

        static int Clamp(int checkpoint, int chapterCount)
        {
            int max = CheckpointCount(chapterCount) - 1;
            if (checkpoint < 0) return 0;
            if (checkpoint > max) return max;
            return checkpoint;
        }
    }
}

