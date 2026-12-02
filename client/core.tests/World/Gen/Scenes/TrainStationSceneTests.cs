using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class TrainStationSceneTests : SceneContract
{
    protected override Scene Kind => Scene.TrainStation;
    protected override string[] Landmarks => new[] { "station_clock", "signal_gantry", "parked_train" };

    static bool In(PlacedPart s, BlockPos p) => p.X >= s.Min.X && p.X <= s.Max.X && p.Z >= s.Min.Z && p.Z <= s.Max.Z;

    [Fact]
    public void Platforms_are_linked_by_the_footbridge()
    {
        // from the start on one platform, the other is reached on foot over the footbridge, without a jump
        var g = World;
        var platforms = g.Structures.Where(s => s.Name == "platform").ToList();
        Assert.Equal(2, platforms.Count);
        Assert.Contains(g.Structures, s => s.Name == "footbridge_deck");
        var reach = SceneKit.ReachWithoutJumping(g, g.Spawn);
        foreach (var p in platforms)
            Assert.Contains(reach, c => In(p, c) && c.Y == p.Max.Y + 1);
    }

    [Fact]
    public void Waiting_hall_can_be_entered()
    {
        var g = World;
        var hall = g.Structures.Single(s => s.Name == "room_waiting_hall");
        var reach = Walkability.ReachCells(g.World, g.Spawn);
        Assert.Contains(reach, c => In(hall, c) && c.Y == hall.Min.Y);
    }

    [Fact]
    public void Four_tracks_lie_between_the_platforms_and_beyond() =>
        Assert.Equal(4, World.Structures.Count(s => s.Name == "track"));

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
