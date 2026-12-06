using System;
using System.Collections.Generic;

namespace IUHCampus.Guardian.FountainFishing
{
    public enum FishingPhase
    {
        Idle,
        WaitingBite,
        Reeling,
        Result
    }

    public enum CatchZone
    {
        Green,
        Orange,
        Red
    }

    public enum CatchCategory
    {
        Miss,
        Fish,
        TrashEco,
        MysteryBox,
        RareFish
    }

    public readonly struct FishingItemDef
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly CatchCategory Category;
        public readonly int GoldReward;

        public FishingItemDef(string id, string displayName, CatchCategory category, int goldReward)
        {
            Id = id;
            DisplayName = displayName;
            Category = category;
            GoldReward = goldReward;
        }
    }

    public readonly struct FishingCatchResult
    {
        public readonly CatchZone Zone;
        public readonly bool Caught;
        public readonly FishingItemDef Item;

        public FishingCatchResult(CatchZone zone, bool caught, FishingItemDef item)
        {
            Zone = zone;
            Caught = caught;
            Item = item;
        }
    }

    /// <summary>
    /// Pure rules and collection catalog for the Fountain Fishing / Eco-Cleanup minigame.
    /// </summary>
    public static class FishingRules
    {
        public const float BarSweepSpeed = 1.25f;
        public const float GreenHalfWidth = 0.12f;
        public const float OrangeHalfWidth = 0.30f;

        public static readonly FishingItemDef[] Catalog =
        {
            new FishingItemDef("koi_gold", "Cá Koi Vàng", CatchCategory.Fish, 8),
            new FishingItemDef("carp_silver", "Cá Chép Bạc", CatchCategory.Fish, 8),
            new FishingItemDef("neon_iuh", "Cá Neon IUH", CatchCategory.Fish, 10),
            new FishingItemDef("mini_turtle", "Rùa Hồ Mini", CatchCategory.Fish, 12),
            new FishingItemDef("spotted_squid", "Mực Đốm Hồ", CatchCategory.Fish, 16),
            new FishingItemDef("crab_red", "Cua Đỏ IUH", CatchCategory.Fish, 18),
            new FishingItemDef("plastic_bottle", "Chai Nhựa (Dọn Hồ)", CatchCategory.TrashEco, 14),
            new FishingItemDef("nylon_bag", "Túi Nilon (Dọn Hồ)", CatchCategory.TrashEco, 12),
            new FishingItemDef("jade_dragon", "Cá Rồng Ngọc (Hiếm)", CatchCategory.RareFish, 25),
            new FishingItemDef("mystery_box", "Hộp Quà Bí Ẩn", CatchCategory.MysteryBox, 30)
        };

        public static int TotalCollectionCount => Catalog.Length;

        public static float Cursor(float seconds, float speed = BarSweepSpeed)
        {
            if (seconds < 0f) seconds = 0f;
            double phase = seconds * speed;
            float f = (float)(phase - Math.Floor(phase));
            return f < 0.5f ? f * 2f : 2f - f * 2f;
        }

        public static CatchZone ZoneAt(float cursorT)
        {
            float dist = Math.Abs(cursorT - 0.5f);
            if (dist <= GreenHalfWidth) return CatchZone.Green;
            return dist <= OrangeHalfWidth ? CatchZone.Orange : CatchZone.Red;
        }

        public static FishingCatchResult EvaluateCatch(float cursorT, int rollSeed)
        {
            var zone = ZoneAt(cursorT);
            if (zone == CatchZone.Red)
            {
                return new FishingCatchResult(zone, false, default);
            }

            int absSeed = Math.Abs(rollSeed);
            if (zone == CatchZone.Green)
            {
                // Green zone yields RareFish, MysteryBox, or TrashEco
                int[] greenPool = { 6, 7, 4, 2, 3 };
                int idx = greenPool[absSeed % greenPool.Length];
                return new FishingCatchResult(zone, true, Catalog[idx]);
            }

            // Orange zone yields common fish or eco trash
            int[] orangePool = { 0, 1, 2, 3, 4, 5 };
            int oIdx = orangePool[absSeed % orangePool.Length];
            return new FishingCatchResult(zone, true, Catalog[oIdx]);
        }

        public static HashSet<string> DeserializeCollection(string raw)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(raw)) return set;
            var parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string id = parts[i].Trim();
                if (!string.IsNullOrEmpty(id)) set.Add(id);
            }
            return set;
        }

        public static string SerializeCollection(IEnumerable<string> ids)
        {
            if (ids == null) return string.Empty;
            var list = new List<string>(ids);
            list.Sort(StringComparer.Ordinal);
            return string.Join(",", list);
        }
    }
}
