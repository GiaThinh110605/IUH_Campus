using System;
using System.Collections.Generic;

namespace IUHCampus.Guardian.Wardrobe
{
    public enum OutfitButton { Buy, CannotAfford, Wear, Wearing }

    public sealed class OutfitEntry
    {
        public readonly string Id, Name;
        public readonly int Price;
        public OutfitEntry(string id, string name, int price) { Id = id; Name = name; Price = price; }
    }

    /// <summary>Which outfits the player owns and wears. The first entry is the free default outfit.</summary>
    public sealed class WardrobeState
    {
        readonly IReadOnlyList<OutfitEntry> m_Entries;
        readonly HashSet<string> m_Owned = new HashSet<string>(StringComparer.Ordinal);

        public string DefaultId => m_Entries[0].Id;
        public string Worn { get; private set; }
        public IReadOnlyList<OutfitEntry> Entries => m_Entries;

        public WardrobeState(IReadOnlyList<OutfitEntry> entries)
        {
            if (entries == null || entries.Count == 0) throw new ArgumentException("Outfits required", nameof(entries));
            m_Entries = entries;
            Reset();
        }

        void Reset()
        {
            m_Owned.Clear();
            m_Owned.Add(DefaultId);
            Worn = DefaultId;
        }

        public OutfitEntry Find(string id)
        {
            foreach (var e in m_Entries) if (e.Id == id) return e;
            return null;
        }

        public int IndexOf(string id)
        {
            for (int i = 0; i < m_Entries.Count; i++) if (m_Entries[i].Id == id) return i;
            return -1;
        }

        public bool Owns(string id) => id != null && m_Owned.Contains(id);

        public OutfitButton ButtonFor(string id, int gold)
        {
            if (id == Worn) return OutfitButton.Wearing;
            if (Owns(id)) return OutfitButton.Wear;
            var e = Find(id);
            return e != null && gold >= e.Price ? OutfitButton.Buy : OutfitButton.CannotAfford;
        }

        /// <summary>Marks the outfit owned and worn. The caller spends <paramref name="cost"/> gold first.</summary>
        public bool TryBuy(string id, int gold, out int cost)
        {
            cost = 0;
            var e = Find(id);
            if (e == null || Owns(id) || gold < e.Price) return false;
            cost = e.Price;
            m_Owned.Add(id);
            Worn = id;
            return true;
        }

        public bool Wear(string id)
        {
            if (!Owns(id)) return false;
            Worn = id;
            return true;
        }

        public string SerializeOwned()
        {
            var ids = new List<string>();
            foreach (var e in m_Entries) if (Owns(e.Id)) ids.Add(e.Id);
            return string.Join(",", ids);
        }

        /// <summary>Unknown ids are dropped; a worn outfit that is not owned falls back to the default.</summary>
        public void Load(string owned, string worn)
        {
            Reset();
            if (!string.IsNullOrEmpty(owned))
                foreach (var id in owned.Split(','))
                    if (Find(id) != null) m_Owned.Add(id);
            if (Owns(worn)) Worn = worn;
        }
    }
}
