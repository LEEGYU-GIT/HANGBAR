using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class ForestSceneTests : SceneContract
{
    protected override Scene Kind => Scene.Forest;
    protected override string[] Landmarks => new[] { "giant_tree", "ruined_cabin", "moss_tower" };

    [Fact]
    public void Trees_are_dense()
    {
        int trees = World.Props.Count(p => p.Kind == PropKind.Tree);
        Assert.True(trees >= 400, $"{trees} trees");
    }

    [Fact]
    public void Forest_path_needs_no_jumping()
    {
        // the path runs the length of the map; its far stretch is reached on foot from the start
        var g = World;
        var reach = SceneKit.ReachWithoutJumping(g, g.Spawn);
        double far = reach.Where(p => g.Stairs[p.Z * N + p.X])
            .Select(p => Math.Sqrt((p.X - g.Spawn.X) * (p.X - g.Spawn.X) + (p.Z - g.Spawn.Z) * (p.Z - g.Spawn.Z)))
            .DefaultIfEmpty(0).Max();
        Assert.True(far >= 120, $"the path is walked only {far:F0} cells from the start");
    }

    [Fact]
    public void A_camp_stands_by_the_path() => Assert.Contains(World.Structures, s => s.Name == "tent");
}
