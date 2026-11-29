using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class DowntownSceneTests : SceneContract
{
    protected override Scene Kind => Scene.Downtown;
    protected override string[] Landmarks => new[] { "glass_tower", "plaza_clock", "sculpture" };

    [Fact]
    public void Towers_are_tall()
    {
        int tallest = World.Structures.Where(s => s.Name == "facade").Max(s => s.Max.Y - s.Min.Y);
        Assert.True(tallest >= 60, $"the tallest building is {tallest} blocks");
    }

    [Fact]
    public void Plaza_is_open()
    {
        // round the landmark, the plaza is paving and nothing else: no block stands above the start's level
        var g = World;
        var c = g.Landmark.Center;
        for (int z = c.Z - 13; z <= c.Z + 13; z++)
            for (int x = c.X - 13; x <= c.X + 13; x++)
            {
                if (Math.Max(Math.Abs(x - c.X), Math.Abs(z - c.Z)) < 8) continue;
                Assert.True(SceneKit.TopFree(g.World, x, z) <= g.Spawn.Y, $"something stands on the plaza at {x},{z}");
            }
    }

    [Fact]
    public void Lobby_can_be_entered() => Assert.Contains(World.Structures, s => s.Name == "room_lobby");
}
