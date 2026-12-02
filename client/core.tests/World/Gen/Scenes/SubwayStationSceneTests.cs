using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class SubwayStationSceneTests : SceneContract
{
    protected override Scene Kind => Scene.SubwayStation;
    protected override string[] Landmarks => new[] { "island_platform", "side_platforms" };

    [Fact]
    public void Spawn_is_underground()
    {
        // the start stands on the platform, under at least 16 blocks of ceiling and rock
        var g = World;
        Assert.True(SceneKit.TopFree(g.World, g.Spawn.X, g.Spawn.Z) - g.Spawn.Y >= 16, "the start is not underground");
    }

    [Fact]
    public void Street_is_reached_without_jumping()
    {
        var g = World;
        int street = SceneKit.TopFree(g.World, g.Spawn.X, g.Spawn.Z);
        var reach = SceneKit.ReachWithoutJumping(g, g.Spawn);
        Assert.Contains(reach, p => p.Y >= street);
    }

    [Fact]
    public void Platform_has_tracks_on_its_side()
    {
        // every track lies beside a platform, below its edge, with rails in it
        var g = World;
        var platforms = g.Structures.Where(s => s.Name == "platform").ToList();
        var tracks = g.Structures.Where(s => s.Name == "track").ToList();
        Assert.NotEmpty(platforms);
        Assert.Equal(2, tracks.Count);
        foreach (var t in tracks)
        {
            Assert.Contains(platforms, p =>
                p.Min.Y > t.Max.Y &&
                ((p.Min.X <= t.Max.X && t.Min.X <= p.Max.X && (p.Min.Z == t.Max.Z + 1 || t.Min.Z == p.Max.Z + 1)) ||
                 (p.Min.Z <= t.Max.Z && t.Min.Z <= p.Max.Z && (p.Min.X == t.Max.X + 1 || t.Min.X == p.Max.X + 1))));
            int rails = 0;
            for (int z = t.Min.Z; z <= t.Max.Z; z++)
                for (int x = t.Min.X; x <= t.Max.X; x++)
                    for (int y = t.Min.Y; y <= t.Max.Y; y++)
                        if (Block.MaterialOf(g.World.Get(x, y, z)) == Material.Metal) rails++;
            Assert.True(rails >= 100, $"the track at {t.Min} has {rails} rail blocks");
        }
    }

    [Fact]
    public void Different_seeds_give_different_stations()
    {
        // every pair of eight seeds differs by the contract's measure, not just seeds 7 and 8
        var worlds = Enumerable.Range(1, 8).Select(s => SceneKit.Make(Kind, (ulong)s)).ToList();
        var same = new List<string>();
        for (int i = 0; i < worlds.Count; i++)
            for (int j = i + 1; j < worlds.Count; j++)
                if (!SceneKit.Differ(worlds[i], worlds[j])) same.Add($"{i + 1}-{j + 1}");
        Assert.True(same.Count == 0, $"too alike: {string.Join(" ", same)}");
    }
}
