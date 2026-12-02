using System.Diagnostics;
using Hangbar.Core.World;
using Hangbar.Core.World.Gen;

namespace Hangbar.Core.Tests.World.Gen.SceneChecks;

/// <summary>Checks every v2 scene shares: walking, props, triangle budget, mural rules, variety, speed.</summary>
public static class SceneKit
{
    public const int N = SceneContext.Size;
    public const int TriangleBudget = 450_000;

    public static GeneratedWorld Make(Scene s, ulong seed, PixelImage? photo = null)
    {
        var p = photo ?? WorldGeneratorTests.Photo;
        return WorldGenerator.Generate(s, Palette.Extract(p), WorldGeneratorTests.Calm, p, seed, Horizon.Estimate(p));
    }

    public static double WalkableShare(GeneratedWorld g) =>
        Walkability.ReachColumns(g.World, g.Spawn).Count(b => b) / (double)(N * N);

    /// <summary>Every prop stands on a solid block with its own cell free (a float may stand on water).</summary>
    public static void PropsStandOnSomething(GeneratedWorld g)
    {
        foreach (var p in g.Props)
        {
            int y = p.Y >= 0 ? p.Y : TopFree(g.World, p.X, p.Z);
            uint below = g.World.Get(p.X, y - 1, p.Z), at = g.World.Get(p.X, y, p.Z);
            bool floatOnWater = p.Kind == PropKind.Float && Block.IsWater(below);
            Assert.True(Block.IsSolid(below) || floatOnWater, $"{p.Kind} at {p.X},{y},{p.Z} has nothing under it");
            Assert.False(Block.IsSolid(at), $"{p.Kind} at {p.X},{y},{p.Z} is inside a block");
        }
    }

    /// <summary>First free cell above the highest solid block of a column.</summary>
    public static int TopFree(VoxelWorld w, int x, int z)
    {
        for (int y = w.SizeY - 1; y >= 0; y--)
            if (Block.IsSolid(w.Get(x, y, z))) return y + 1;
        return 0;
    }

    public static int Triangles(VoxelWorld w)
    {
        int tris = 0;
        for (int cy = 0; cy < w.ChunksY; cy++)
            for (int cz = 0; cz < w.ChunksZ; cz++)
                for (int cx = 0; cx < w.ChunksX; cx++)
                {
                    var m = ChunkMesher.Build(w, cx, cy, cz);
                    tris += m.Opaque.TriangleCount + m.Glass.TriangleCount + m.Water.TriangleCount;
                }
        return tris;
    }

    public static void MuralRulesHold(Scene s, int seeds = 10)
    {
        for (ulong seed = 1; seed <= (ulong)seeds; seed++)
        {
            var g = Make(s, seed);
            Assert.True(HiddenMural.IsHidden(g.World, g.Spawn, g.Mural), $"seed {seed}: mural visible from the spawn");
            Assert.True(HiddenMural.Distance(g.Spawn, g.Mural) >= HiddenMural.MinDistance, $"seed {seed}: mural too close");
            Assert.True(HiddenMural.IsReachable(Walkability.ReachCells(g.World, g.Spawn), g.Mural), $"seed {seed}: mural out of reach");
        }
    }

    /// <summary>Share of columns whose top height differs between two worlds.</summary>
    public static double SurfaceDifference(GeneratedWorld a, GeneratedWorld b) =>
        Enumerable.Range(0, N * N).Count(i => a.Surface.Height[i] != b.Surface.Height[i]) / (double)(N * N);

    public static long GenerationMilliseconds(Scene s)
    {
        Make(s, 999); // warm up the JIT
        var sw = Stopwatch.StartNew();
        Make(s, 1234);
        return sw.ElapsedMilliseconds;
    }

    /// <summary>
    /// Cells reached on foot without jumping (user decision 2026-11-25): stepping down up to 2 blocks anywhere,
    /// stepping up 1–2 blocks only onto stair columns (stairs, paths, door thresholds).
    /// </summary>
    public static HashSet<BlockPos> ReachWithoutJumping(GeneratedWorld g, BlockPos start)
    {
        var w = g.World;
        var seen = new HashSet<BlockPos>();
        if (!Walkability.IsStandable(w, start.X, start.Y, start.Z)) return seen;
        var queue = new Queue<BlockPos>();
        seen.Add(start);
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = p.X + dx, nz = p.Z + dz;
                if (nx < 0 || nz < 0 || nx >= N || nz >= N) continue;
                bool stair = g.Stairs[nz * N + nx];
                for (int dy = -Walkability.Step; dy <= Walkability.Step; dy++)
                {
                    if (dy > 0 && !stair) break;
                    var q = new BlockPos(nx, p.Y + dy, nz);
                    if (Walkability.IsStandable(w, q.X, q.Y, q.Z) && seen.Add(q)) queue.Enqueue(q);
                }
            }
        }
        return seen;
    }

    /// <summary>Every structure with a door: its door column and the columns round it count as stairs.</summary>
    public static void DoorsNeedNoJump(GeneratedWorld g)
    {
        foreach (var s in g.Structures)
        {
            if (!s.Anchors.TryGetValue("door", out var d)) continue;
            foreach (var (dx, dz) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
                Assert.True(g.Stairs[(d.Z + dz) * N + d.X + dx], $"{s.Name}: no step-up at its door ({d.X + dx},{d.Z + dz})");
        }
    }

    public static bool SeesFromSpawn(GeneratedWorld g, (double X, double Y, double Z) target) =>
        Sight.Clear(g.World, (g.Spawn.X + 0.5, g.Spawn.Y + 6.4, g.Spawn.Z + 0.5), target);

    /// <summary>Godot-style facing (forward = (−sin, 0, −cos)) toward a column, in degrees.</summary>
    public static double FacingTo(BlockPos from, int x, int z) => Math.Atan2(-(x - from.X), -(z - from.Z)) * 180 / Math.PI;

    public static double AngleBetween(double a, double b)
    {
        double d = Math.Abs(a - b) % 360;
        return d > 180 ? 360 - d : d;
    }

    /// <summary>
    /// Whether a player standing at <paramref name="from"/> can get out of <paramref name="box"/>: walking, jumping up
    /// to <paramref name="jump"/> blocks, dropping any height (the game's jump is about 1.08 m, four blocks).
    /// </summary>
    public static bool CanClimbOut(GeneratedWorld g, BlockPos from, PlacedPart box, int jump = 4)
    {
        var w = g.World;
        var seen = new HashSet<BlockPos> { from };
        var queue = new Queue<BlockPos>();
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            if (p.X < box.Min.X || p.X > box.Max.X || p.Z < box.Min.Z || p.Z > box.Max.Z) return true;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = p.X + dx, nz = p.Z + dz;
                if (nx < 0 || nz < 0 || nx >= N || nz >= N) continue;
                for (int y = p.Y + jump; y >= 1; y--)
                {
                    if (!Walkability.IsStandable(w, nx, y, nz)) continue;
                    if (y > p.Y && Enumerable.Range(p.Y, y - p.Y + Walkability.Headroom).Any(k => Block.IsSolid(w.Get(p.X, k, p.Z)))) continue;
                    var q = new BlockPos(nx, y, nz);
                    if (seen.Add(q)) queue.Enqueue(q);
                }
            }
        }
        return false;
    }

    /// <summary>Whether two worlds differ the way the scene contract asks: ground or structure positions by 30% or more.</summary>
    public static bool Differ(GeneratedWorld a, GeneratedWorld b)
    {
        var spots = b.Structures.Select(s => s.Min).ToHashSet();
        double moved = a.Structures.Count == 0 ? 1 : a.Structures.Count(s => !spots.Contains(s.Min)) / (double)a.Structures.Count;
        return SurfaceDifference(a, b) >= 0.3 || moved >= 0.3;
    }
}
