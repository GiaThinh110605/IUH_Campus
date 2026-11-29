using System;
using UnityEngine;

namespace IUHCampus.Guardian
{
    public enum ItemIconKind
    {
        Potion,
        Crystal,
        DataCore,
        EnergyCore,
        Badge
    }

    [CreateAssetMenu(fileName = "IUHIconSet", menuName = "IUH Campus/UI Icon Set")]
    public sealed class IUHIconSet : ScriptableObject
    {
        private const string ResourcePath = "Guardian/UI/IUHIconSet";
        private static IUHIconSet s_Cached;

        [Header("Combat & Upgrades")]
        public Sprite sword;
        public Sprite shield;
        public Sprite energy;
        public Sprite heal;
        public Sprite purify;
        public Sprite skill;

        [Header("Shop & Inventory")]
        public Sprite coin;
        public Sprite potion;
        public Sprite crystal;
        public Sprite dataCore;
        public Sprite energyCore;
        public Sprite badge;

        public static IUHIconSet Load()
        {
            if (s_Cached == null)
                s_Cached = Resources.Load<IUHIconSet>(ResourcePath);
            return s_Cached;
        }

        public static ItemIconKind KindFor(string itemName)
        {
            if (string.IsNullOrEmpty(itemName))
                return ItemIconKind.Crystal;

            if (ContainsIgnoreCase(itemName, "Huy Hiệu"))
                return ItemIconKind.Badge;
            if (ContainsIgnoreCase(itemName, "Lõi Dữ Liệu"))
                return ItemIconKind.DataCore;
            if (ContainsIgnoreCase(itemName, "Năng Lượng"))
                return ItemIconKind.EnergyCore;
            if (ContainsIgnoreCase(itemName, "Bình")
                || ContainsIgnoreCase(itemName, "Dược")
                || ContainsIgnoreCase(itemName, "HP)"))
                return ItemIconKind.Potion;
            if (ContainsIgnoreCase(itemName, "Tinh Thể")
                || ContainsIgnoreCase(itemName, "Mảnh"))
                return ItemIconKind.Crystal;

            return ItemIconKind.Crystal;
        }

        public Sprite ItemSprite(string itemName)
        {
            switch (KindFor(itemName))
            {
                case ItemIconKind.Potion:     return potion != null ? potion : crystal;
                case ItemIconKind.DataCore:   return dataCore != null ? dataCore : crystal;
                case ItemIconKind.EnergyCore: return energyCore != null ? energyCore : crystal;
                case ItemIconKind.Badge:      return badge != null ? badge : crystal;
                case ItemIconKind.Crystal:
                default:                      return crystal;
            }
        }

        public static Color TintFor(ItemIconKind kind)
        {
            switch (kind)
            {
                case ItemIconKind.Potion:     return new Color(0.973f, 0.443f, 0.443f, 1f); // #F87171
                case ItemIconKind.Crystal:    return new Color(0.404f, 0.910f, 0.976f, 1f); // #67E8F9
                case ItemIconKind.DataCore:   return new Color(0.655f, 0.545f, 0.980f, 1f); // #A78BFA
                case ItemIconKind.EnergyCore: return new Color(0.980f, 0.800f, 0.082f, 1f); // #FACC15
                case ItemIconKind.Badge:      return new Color(0.992f, 0.729f, 0.455f, 1f); // #FDBA74
                default:                      return Color.white;
            }
        }

        private static bool ContainsIgnoreCase(string source, string value)
        {
            return source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}

