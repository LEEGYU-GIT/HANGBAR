using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class CafeSceneTests : IndoorContract
{
    protected override Scene Kind => Scene.Cafe;
    protected override string[] Landmarks => new[] { "big_window", "sign", "terrace_parasols" };

    [Fact]
    public void Tables_have_chairs()
    {
        var g = World;
        var tables = g.Structures.Where(s => s.Name == "dining_table").ToList();
        var chairs = g.Structures.Where(s => s.Name == "chair").ToList();
        Assert.True(tables.Count >= 3, $"{tables.Count} tables");
        foreach (var t in tables)
        {
            int near = chairs.Count(c => c.Min.Y == t.Min.Y && c.Max.X >= t.Min.X - 4 && c.Min.X <= t.Max.X + 4 && c.Max.Z >= t.Min.Z - 4 && c.Min.Z <= t.Max.Z + 4);
            Assert.True(near >= 2, $"the table at {t.Min} has {near} chairs");
        }
    }

    [Fact]
    public void Spawn_is_inside_the_hall()
    {
        var hall = World.Structures.Single(s => s.Name == "room_hall");
        var p = World.Spawn;
        Assert.True(p.X >= hall.Min.X && p.X <= hall.Max.X && p.Z >= hall.Min.Z && p.Z <= hall.Max.Z && p.Y == hall.Min.Y);
    }
}
