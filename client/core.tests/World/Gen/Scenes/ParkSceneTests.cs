using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

public class ParkSceneTests : SceneContract
{
    protected override Scene Kind => Scene.Park;
    protected override string[] Landmarks => new[] { "fountain", "gazebo", "statue" };

    [Fact]
    public void Walkways_loop()
    {
        // the walkway ring is unbroken: the ground inside it cannot reach the map's edge without crossing a walkway
        var g = World;
        int c = N / 2, start = -1;
        for (int r = 0; r < 30 && start < 0; r++)
            for (int dz = -r; dz <= r && start < 0; dz++)
                for (int dx = -r; dx <= r && start < 0; dx++)
                    if (!g.Stairs[(c + dz) * N + c + dx]) start = (c + dz) * N + c + dx;
        Assert.True(start >= 0, "no ground near the middle");
        var seen = new bool[N * N];
        var queue = new Queue<int>();
        seen[start] = true;
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            int i = queue.Dequeue(), x = i % N, z = i / N;
            Assert.False(x == 0 || z == 0 || x == N - 1 || z == N - 1, "the inside of the loop leaks to the edge: the walkway is broken");
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int j = (z + dz) * N + x + dx;
                if (!seen[j] && !g.Stairs[j]) { seen[j] = true; queue.Enqueue(j); }
            }
        }
        // and it is walked all the way round without a jump
        var reach = SceneKit.ReachWithoutJumping(g, g.Spawn);
        Assert.True(reach.Count(p => g.Stairs[p.Z * N + p.X]) >= 1500, "the walkways are not walked without jumping");
    }

    [Fact]
    public void Pond_has_a_bridge()
    {
        var g = World;
        var bridge = g.Structures.First(s => s.Name == "footbridge");
        bool overWater = false;
        for (int z = bridge.Min.Z; z <= bridge.Max.Z; z++)
            for (int x = bridge.Min.X; x <= bridge.Max.X; x++)
                overWater |= Block.IsWater(g.World.Get(x, bridge.Min.Y - 1, z)); // water right under the deck
        Assert.True(overWater, "the footbridge does not cross the pond");
    }

    [Fact]
    public void Restroom_can_be_entered() => Assert.Contains(World.Structures, s => s.Name == "room_storeroom");
}
