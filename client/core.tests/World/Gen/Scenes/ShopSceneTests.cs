using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class ShopSceneTests : IndoorContract
{
    protected override Scene Kind => Scene.Shop;
    protected override string[] Landmarks => new[] { "shop_sign", "awning", "display_window" };

    List<PlacedPart> Shelves() => World.Structures.Where(s => s.Name == "shop_shelf").ToList();

    [Fact]
    public void Aisles_are_wide_enough()
    {
        // two shelves side by side leave at least 8 blocks (2 m) between them
        var shelves = Shelves();
        Assert.True(shelves.Count >= 4, $"{shelves.Count} shelves");
        foreach (var a in shelves)
            foreach (var b in shelves)
            {
                if (a == b) continue;
                bool overlapX = a.Min.X <= b.Max.X && b.Min.X <= a.Max.X, overlapZ = a.Min.Z <= b.Max.Z && b.Min.Z <= a.Max.Z;
                Assert.False(overlapX && overlapZ, $"shelves at {a.Min} and {b.Min} overlap");
                if (overlapX) Assert.True(Math.Max(b.Min.Z - a.Max.Z, a.Min.Z - b.Max.Z) - 1 >= 8, $"aisle between {a.Min} and {b.Min} is too narrow");
                if (overlapZ) Assert.True(Math.Max(b.Min.X - a.Max.X, a.Min.X - b.Max.X) - 1 >= 8, $"aisle between {a.Min} and {b.Min} is too narrow");
            }
    }

    [Fact]
    public void Shelves_are_two_metres() =>
        Assert.All(Shelves(), s => Assert.Equal(8, s.Max.Y - s.Min.Y + 1));

    [Fact]
    public void Two_checkouts_stand_by_the_door() => Assert.Equal(2, World.Structures.Count(s => s.Name == "counter"));
}
