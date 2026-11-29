using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class IUHIconSetPlayModeTests
{
    // Playtest 29/11: the game-icons tiles were too busy on the board; combat keeps the team's own
    // gem sprites (serialized on Match3BoardView), only the shop/inventory use IUHIconSet.
    [UnityTest]
    public IEnumerator Match3BoardView_UsesItsOwnGemSpritesForEachTileType()
    {
        var boardViewType = Type.GetType("IUHCampus.Guardian.Match3.Match3BoardView, Assembly-CSharp", true);
        var tileTypeEnum = Type.GetType("IUHCampus.Guardian.Match3.TileType, IUHCampus.Guardian.Match3.Core", true);
        var getSprite = boardViewType.GetMethod("GetSpriteForType", BindingFlags.Public | BindingFlags.Instance);
        Assert.That(getSprite, Is.Not.Null);

        var go = new GameObject("BoardViewIconTest");
        go.SetActive(false);
        var gems = new System.Collections.Generic.List<Texture2D>();
        try
        {
            var boardView = go.AddComponent(boardViewType);
            foreach (var (enumName, fieldName) in new[]
            {
                ("Sword", "m_SpriteSword"), ("Shield", "m_SpriteShield"), ("Energy", "m_SpriteEnergy"),
                ("Heal", "m_SpriteHeal"), ("Purify", "m_SpritePurify")
            })
            {
                var tex = new Texture2D(4, 4); gems.Add(tex);
                var gem = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
                gem.name = "gem_" + enumName;
                boardViewType.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(boardView, gem);
                var actual = getSprite.Invoke(boardView, new[] { Enum.Parse(tileTypeEnum, enumName) }) as Sprite;
                Assert.That(actual, Is.SameAs(gem), $"GetSpriteForType({enumName}) should return the board's own gem sprite.");
            }
            yield return null;
        }
        finally
        {
            Object.DestroyImmediate(go);
            foreach (var t in gems) Object.DestroyImmediate(t);
        }
    }

    [UnityTest]
    public IEnumerator InventoryTab_CreatesItemRowsWithExpectedIcons()
    {
        const BindingFlags nonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
        var iconSetType = Type.GetType("IUHCampus.Guardian.IUHIconSet, Assembly-CSharp", false);
        Assert.That(iconSetType, Is.Not.Null, "IUHIconSet must exist.");
        object iconSet = iconSetType.GetMethod("Load", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
        Assert.That(iconSet, Is.Not.Null, "IUHIconSet.Load() must not return null.");
        var itemSpriteMethod = iconSetType.GetMethod("ItemSprite", BindingFlags.Public | BindingFlags.Instance);

        var shopType = Type.GetType("IUHCampus.Guardian.IUHUpgradeShopUI, Assembly-CSharp", true);
        var invType = Type.GetType("IUHCampus.Guardian.IUHGuardianInventory, Assembly-CSharp", true);
        var imageType = Type.GetType("UnityEngine.UI.Image, UnityEngine.UI", true);
        var spriteProp = imageType.GetProperty("sprite");

        const string prefKey = "IUH_Guardian_Inventory";
        bool hadPref = PlayerPrefs.HasKey(prefKey);
        string savedPref = hadPref ? PlayerPrefs.GetString(prefKey) : null;

        CursorLockMode lockMode = Cursor.lockState;
        bool cursorVisible = Cursor.visible;

        var root = new GameObject("InventoryIconTestRoot");
        root.SetActive(false);
        GameObject invGo = null;
        try
        {
            var invInstanceProp = invType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            object inv = invInstanceProp.GetValue(null);
            if (inv == null)
            {
                invGo = new GameObject("TempInventory");
                inv = invGo.AddComponent(invType);
            }

            var addItem = invType.GetMethod("AddItem", new[] { typeof(string), typeof(int) });
            string[] testItems =
            {
                "Bình Dược Liệu Nano (+50 HP)",
                "Lõi Dữ Liệu Tinh Khiết",
                "Huy Hiệu: Khởi Đầu Tương Lai"
            };
            foreach (string itemName in testItems)
                addItem.Invoke(inv, new object[] { itemName, 1 });

            var shop = root.AddComponent(shopType);
            var panel = NewChild(root.transform, "ShopPanel");
            var upgrades = NewChild(panel.transform, "Upgrades");
            var inventory = NewChild(panel.transform, "Inventory");
            var container = NewChild(inventory.transform, "ItemsList");

            shopType.GetField("m_ShopPanel", nonPublic).SetValue(shop, panel);
            shopType.GetField("m_TabUpgradesContent", nonPublic).SetValue(shop, upgrades);
            shopType.GetField("m_TabInventoryContent", nonPublic).SetValue(shop, inventory);
            shopType.GetField("m_ItemsContainer", nonPublic).SetValue(shop, container.transform);

            root.SetActive(true);
            yield return null;

            shopType.GetMethod("OpenShop", new[] { typeof(int) }).Invoke(shop, new object[] { 1 });
            yield return null;

            Assert.That(container.transform.childCount, Is.GreaterThanOrEqualTo(testItems.Length),
                "Inventory container should contain rows for added items.");

            for (int i = 0; i < container.transform.childCount; i++)
            {
                Transform row = container.transform.GetChild(i);
                Transform iconTransform = row.Find("ItemIcon");
                Assert.That(iconTransform, Is.Not.Null, $"Row '{row.name}' should contain child 'ItemIcon'.");
                var img = iconTransform.GetComponent(imageType);
                Assert.That(img, Is.Not.Null, $"Row '{row.name}' ItemIcon must have an Image component.");
                var sprite = spriteProp.GetValue(img) as Sprite;
                Assert.That(sprite, Is.Not.Null, $"Row '{row.name}' ItemIcon sprite must not be null.");

                // Match against text in row to verify expected sprite
                var textComp = row.GetComponentInChildren(Type.GetType("UnityEngine.UI.Text, UnityEngine.UI", true));
                if (textComp != null)
                {
                    string rowText = (string)textComp.GetType().GetProperty("text").GetValue(textComp);
                    foreach (string expectedName in testItems)
                    {
                        if (rowText.Contains(expectedName))
                        {
                            var expectedSprite = itemSpriteMethod.Invoke(iconSet, new object[] { expectedName }) as Sprite;
                            Assert.That(sprite, Is.SameAs(expectedSprite),
                                $"Row for '{expectedName}' should use expected sprite from IUHIconSet.");
                        }
                    }
                }
            }
        }
        finally
        {
            Object.DestroyImmediate(root);
            if (invGo != null) Object.DestroyImmediate(invGo);
            if (hadPref) PlayerPrefs.SetString(prefKey, savedPref);
            else PlayerPrefs.DeleteKey(prefKey);
            PlayerPrefs.Save();
            Cursor.lockState = lockMode;
            Cursor.visible = cursorVisible;
        }
    }

    private static GameObject NewChild(Transform parent, string name)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child;
    }
}

