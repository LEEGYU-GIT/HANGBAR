using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

/// <summary>
/// The extra checks every indoor part-2 scene keeps (cafe, shop, office, stations): the floor of every room is
/// reached from the start, and rooms stand under a real 10–12 block ceiling. Room floors are the bottom layer of
/// the room_* structures the interior builder records.
/// </summary>
public abstract class IndoorContract : SceneContract
{
    protected List<BlockPos> RoomFloor()
    {
        var g = World;
        var cells = new HashSet<BlockPos>();
        foreach (var r in g.Structures.Where(s => s.Name.StartsWith("room_")))
            for (int z = r.Min.Z; z <= r.Max.Z; z++)
                for (int x = r.Min.X; x <= r.Max.X; x++)
                    if (Walkability.IsStandable(g.World, x, r.Min.Y, z)) cells.Add(new BlockPos(x, r.Min.Y, z));
        return cells.ToList();
    }

    [Fact]
    public void Every_room_can_be_reached()
    {
        var g = World;
        var reach = Walkability.ReachCells(g.World, g.Spawn);
        var cells = RoomFloor();
        int reached = cells.Count(reach.Contains);
        Assert.True(cells.Count >= 600, $"{cells.Count} indoor floor cells");
        Assert.True(reached >= 0.95 * cells.Count, $"{reached}/{cells.Count} indoor floor cells reached");
    }

    [Fact]
    public void Rooms_have_real_ceilings()
    {
        var g = World;
        var cells = RoomFloor();
        int real = cells.Count(p =>
        {
            int up = 1;
            while (up <= 30 && !Block.IsSolid(g.World.Get(p.X, p.Y + up, p.Z))) up++;
            return up is >= 10 and <= 12;
        });
        Assert.True(real >= 0.95 * cells.Count, $"{real}/{cells.Count} under a 10-12 block ceiling");
    }
}
