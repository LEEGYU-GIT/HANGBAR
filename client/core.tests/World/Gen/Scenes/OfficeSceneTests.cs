using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class OfficeSceneTests : IndoorContract
{
    protected override Scene Kind => Scene.Office;
    protected override string[] Landmarks => new[] { "screen", "blackboard" };

    [Fact]
    public void Desks_stand_in_rows()
    {
        // at least two rows of three or more desks sharing a line
        var desks = World.Structures.Where(s => s.Name is "desk" or "school_desk").ToList();
        int byZ = desks.GroupBy(d => (d.Min.Y, d.Min.Z)).Count(g => g.Count() >= 3);
        int byX = desks.GroupBy(d => (d.Min.Y, d.Min.X)).Count(g => g.Count() >= 3);
        Assert.True(Math.Max(byZ, byX) >= 2, $"{desks.Count} desks, rows of three or more: {byZ} along x, {byX} along z");
    }

    [Fact]
    public void Every_floor_can_be_reached_without_jumping()
    {
        // ground floor, upstairs and the roof: only the stairs lift you without a jump
        var g = World;
        var building = g.Structures.Single(s => s.Name == "office_ground");
        var reach = SceneKit.ReachWithoutJumping(g, g.Spawn)
            .Where(p => p.X >= building.Min.X && p.X <= building.Max.X && p.Z >= building.Min.Z && p.Z <= building.Max.Z).ToList();
        int ground = g.Spawn.Y;
        Assert.Contains(reach, p => p.Y == ground + 12);
        Assert.Contains(reach, p => p.Y == ground + 24);
    }

    [Fact]
    public void Both_layouts_keep_their_rows_and_stairs()
    {
        // seed 7 shows one layout; the office and the classroom both keep rows of desks and a way to the roof
        var seen = new HashSet<string>();
        for (ulong seed = 1; seed <= 6; seed++)
        {
            var g = SceneKit.Make(Kind, seed);
            seen.Add(g.Landmark.Name);
            var desks = g.Structures.Where(s => s.Name is "desk" or "school_desk").ToList();
            Assert.True(desks.GroupBy(d => (d.Min.Y, d.Min.Z)).Count(r => r.Count() >= 3) >= 2
                        || desks.GroupBy(d => (d.Min.Y, d.Min.X)).Count(r => r.Count() >= 3) >= 2, $"seed {seed}: no rows of desks");
            var reach = SceneKit.ReachWithoutJumping(g, g.Spawn);
            Assert.True(reach.Any(p => p.Y == g.Spawn.Y + 24), $"seed {seed}: the roof is not reached without jumping");
        }
        Assert.Equal(2, seen.Count);
    }
}
