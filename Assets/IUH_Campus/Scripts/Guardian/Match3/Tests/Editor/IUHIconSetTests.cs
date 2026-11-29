using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace IUHCampus.Guardian.Match3.Tests
{
    public sealed class IUHIconSetTests
    {
        private static Type GetIconSetType()
        {
            var type = Type.GetType("IUHCampus.Guardian.IUHIconSet, Assembly-CSharp", false);
            Assert.That(type, Is.Not.Null, "IUHCampus.Guardian.IUHIconSet must exist in Assembly-CSharp.");
            return type;
        }

        [TestCase("Bình Dược Liệu Nano (+50 HP)", "Potion")]
        [TestCase("Mảnh Tinh Thể Dữ Liệu Lam", "Crystal")]
        [TestCase("Huy Hiệu: Khởi Đầu Tương Lai", "Badge")]
        [TestCase("Lõi Năng Lượng Bay", "EnergyCore")]
        [TestCase("Tinh Thể Dữ Liệu", "Crystal")]
        [TestCase("Lõi Dữ Liệu Tinh Khiết", "DataCore")]
        [TestCase("Lõi Dữ Liệu Hoàng Kim Tối Thượng (+100 HP)", "DataCore")]
        [TestCase("Vật Phẩm Bí Ẩn Không Rõ", "Crystal")]
        [TestCase("huy hiệu thử nghiệm", "Badge")]
        [TestCase("", "Crystal")]
        [TestCase(null, "Crystal")]
        public void KindFor_MapsRealItemNamesByPriority(string itemName, string expectedKind)
        {
            Type iconSetType = GetIconSetType();
            MethodInfo kindFor = iconSetType.GetMethod("KindFor", BindingFlags.Public | BindingFlags.Static);
            Assert.That(kindFor, Is.Not.Null, "IUHIconSet.KindFor(string) must exist.");

            object result = kindFor.Invoke(null, new object[] { itemName });
            Assert.That(result?.ToString(), Is.EqualTo(expectedKind),
                $"KindFor(\"{itemName}\") should return {expectedKind}.");
        }

        [Test]
        public void Load_ReturnsAssetWithAll10SpritesAssigned()
        {
            Type iconSetType = GetIconSetType();
            MethodInfo loadMethod = iconSetType.GetMethod("Load", BindingFlags.Public | BindingFlags.Static);
            Assert.That(loadMethod, Is.Not.Null, "IUHIconSet.Load() must exist.");

            object iconSet = loadMethod.Invoke(null, null);
            Assert.That(iconSet, Is.Not.Null, "IUHIconSet.Load() must load Resources/Guardian/UI/IUHIconSet.asset.");

            string[] spriteFields =
            {
                "sword", "shield", "heal", "skill",
                "coin", "potion", "crystal", "dataCore", "energyCore", "badge"
            };

            foreach (string fieldName in spriteFields)
            {
                FieldInfo field = iconSetType.GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
                Assert.That(field, Is.Not.Null, $"Field '{fieldName}' must exist on IUHIconSet.");
                var sprite = field.GetValue(iconSet) as Sprite;
                Assert.That(sprite, Is.Not.Null, $"Sprite field '{fieldName}' on IUHIconSet must not be null.");
            }

            // Combat tiles use the team's gem sprites (29/11), so the unused game-icons tiles were removed.
            foreach (string removed in new[] { "energy", "purify" })
                Assert.That(iconSetType.GetField(removed, BindingFlags.Public | BindingFlags.Instance), Is.Null, $"'{removed}' is no longer part of IUHIconSet.");
        }
    }
}

