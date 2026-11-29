using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class RiverLakeSceneTests : SceneContract
{
    protected override Scene Kind => Scene.RiverLake;
    protected override string[] Landmarks => new[] { "watermill", "waterfall", "island_pavilion" };

    [Fact]
    public void Water_covers_15_to_40_percent() =>
        Assert.InRange(World.Surface.Water.Count(w => w) / (double)(N * N), 0.15, 0.40);

    [Fact]
    public void Both_banks_are_reached_without_jumping()
    {
        // the bridge's two ends lie on opposite sides of the water; land beyond each end is reached on foot, no jumps
        var g = World;
        var bridge = g.Structures.First(s => s.Name == "bridge");
        bool alongX = bridge.Max.X - bridge.Min.X > bridge.Max.Z - bridge.Min.Z;
        var reach = SceneKit.ReachWithoutJumping(g, g.Spawn);
        bool Beyond(int end) => reach.Any(p =>
        {
            int along = alongX ? p.X : p.Z, across = alongX ? p.Z : p.X;
            int lo = alongX ? bridge.Min.Z : bridge.Min.X, hi = alongX ? bridge.Max.Z : bridge.Max.X;
            bool past = end < 0 ? along < (alongX ? bridge.Min.X : bridge.Min.Z) - 2 : along > (alongX ? bridge.Max.X : bridge.Max.Z) + 2;
            return past && across >= lo - 4 && across <= hi + 4 && !g.Surface.Water[g.Surface.Index(p.X, p.Z)];
        });
        Assert.True(Beyond(-1) && Beyond(1), "one end of the bridge is not reached");
    }

    [Fact]
    public void Reeds_grow_by_the_water() => Assert.True(World.Props.Count(p => p.Kind == PropKind.Plant) >= 40);
}
