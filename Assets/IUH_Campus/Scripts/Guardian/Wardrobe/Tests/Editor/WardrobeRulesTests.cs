using IUHCampus.Guardian.Wardrobe;
using NUnit.Framework;

public sealed class WardrobeRulesTests
{
    static WardrobeState Make() => new WardrobeState(new[]
    {
        new OutfitEntry("default", "Đồng phục", 0),
        new OutfitEntry("shop1", "Bộ 1", 80),
        new OutfitEntry("shop2", "Bộ 2", 120),
    });

    [Test] public void Fresh_OwnsAndWearsOnlyTheDefault()
    {
        var s = Make();
        Assert.That(s.Worn, Is.EqualTo("default"));
        Assert.That(s.Owns("default"), Is.True);
        Assert.That(s.Owns("shop1"), Is.False);
    }

    [Test] public void Button_FollowsOwnershipGoldAndWorn()
    {
        var s = Make();
        Assert.That(s.ButtonFor("default", 0), Is.EqualTo(OutfitButton.Wearing));
        Assert.That(s.ButtonFor("shop1", 80), Is.EqualTo(OutfitButton.Buy));
        Assert.That(s.ButtonFor("shop1", 79), Is.EqualTo(OutfitButton.CannotAfford));
        Assert.That(s.TryBuy("shop1", 100, out _), Is.True);
        Assert.That(s.ButtonFor("default", 0), Is.EqualTo(OutfitButton.Wear));
        Assert.That(s.ButtonFor("shop1", 0), Is.EqualTo(OutfitButton.Wearing));
    }

    [Test] public void TryBuy_NeedsEnoughGold_AndWearsTheOutfit()
    {
        var s = Make();
        Assert.That(s.TryBuy("shop2", 119, out int cost), Is.False);
        Assert.That(s.Owns("shop2"), Is.False);
        Assert.That(s.TryBuy("shop2", 120, out cost), Is.True);
        Assert.That(cost, Is.EqualTo(120));
        Assert.That(s.Owns("shop2") && s.Worn == "shop2", Is.True);
        Assert.That(s.TryBuy("shop2", 999, out _), Is.False, "cannot buy twice");
        Assert.That(s.TryBuy("nope", 999, out _), Is.False);
    }

    [Test] public void Wear_RefusesOutfitsNotOwned()
    {
        var s = Make();
        Assert.That(s.Wear("shop1"), Is.False);
        Assert.That(s.Worn, Is.EqualTo("default"));
        s.TryBuy("shop1", 80, out _);
        Assert.That(s.Wear("default"), Is.True);
        Assert.That(s.Worn, Is.EqualTo("default"));
    }

    [Test] public void SaveAndLoad_RoundTrip()
    {
        var s = Make();
        s.TryBuy("shop2", 200, out _);
        var t = Make();
        t.Load(s.SerializeOwned(), s.Worn);
        Assert.That(t.Owns("shop2") && t.Worn == "shop2" && !t.Owns("shop1"), Is.True);
    }

    [TestCase(null, null)]
    [TestCase("", "")]
    [TestCase("garbage,,shop9", "shop9")]
    [TestCase("shop1", "shop2")]
    public void Load_BadData_FallsBackSafely(string owned, string worn)
    {
        var s = Make();
        s.Load(owned, worn);
        Assert.That(s.Owns("default"), Is.True);
        Assert.That(s.Owns("shop9"), Is.False);
        Assert.That(s.Worn, Is.EqualTo("default"));
        Assert.That(s.Owns("shop2"), Is.False);
    }
}
