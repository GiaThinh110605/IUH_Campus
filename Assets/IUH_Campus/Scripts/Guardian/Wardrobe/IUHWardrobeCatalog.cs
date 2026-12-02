using System;
using System.Collections.Generic;
using UnityEngine;

namespace IUHCampus.Guardian.Wardrobe
{
    /// <summary>Outfits sold in the wardrobe. The first one is the free default (the scene player's own model).</summary>
    [CreateAssetMenu(menuName = "IUH/Wardrobe Catalog")]
    public sealed class IUHWardrobeCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Outfit
        {
            public string id;
            public string displayName;
            public int price;
            public GameObject prefab;
        }

        public Outfit[] outfits = Array.Empty<Outfit>();

        public List<OutfitEntry> ToEntries()
        {
            var list = new List<OutfitEntry>();
            foreach (var o in outfits) list.Add(new OutfitEntry(o.id, o.displayName, o.price));
            return list;
        }
    }
}
