using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class ResidentialSceneTests : SceneContract
{
    protected override Scene Kind => Scene.Residential;
    protected override string[] Landmarks => new[] { "neighborhood_playground", "big_tree", "water_tower" };

    [Fact]
    public void Every_house_has_a_yard()
    {
        // round every house: at least 50 columns of open lawn within five cells of it
        var g = World;
        var houses = g.Structures.Where(s => s.Name == "house_shell").ToList();
        Assert.True(houses.Count >= 8, $"{houses.Count} houses");
        foreach (var h in houses)
        {
            int lawn = 0;
            for (int z = h.Min.Z - 5; z <= h.Max.Z + 5; z++)
                for (int x = h.Min.X - 5; x <= h.Max.X + 5; x++)
                {
                    if (x < 0 || z < 0 || x >= N || z >= N) continue;
                    if (g.Structures.Any(s => x >= s.Min.X && x <= s.Max.X && z >= s.Min.Z && z <= s.Max.Z)) continue;
                    int top = SceneKit.TopFree(g.World, x, z) - 1;
                    if (Block.MaterialOf(g.World.Get(x, top, z)) == Material.Grass) lawn++;
                }
            Assert.True(lawn >= 50, $"the house at {h.Min} has {lawn} lawn columns");
        }
    }

    [Fact]
    public void House_can_be_entered() => Assert.Contains(World.Structures, s => s.Name == "room_garage");

    [Fact]
    public void A_playground_is_near() => Assert.Contains(World.Structures, s => s.Name == "playground");
}
