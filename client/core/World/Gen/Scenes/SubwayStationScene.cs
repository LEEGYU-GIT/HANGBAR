namespace Hangbar.Core.World.Gen;

/// <summary>
/// Subway station (v2 part 2 plan Task 15; the Transport biome's default; the start is underground, §6-8). A platform
/// hall 24 blocks under the street with a 16-block ceiling: by seed one island platform between two tracks, or two
/// side platforms facing each other across them. Pillars hold the ceiling; a subway car waits on one track. Past the
/// platform's end a concourse with a row of ticket gates leads to two exits — a stair and a ramp — up to the street,
/// each under a canopy. At the far end of the platform a small station office holds a framed photo.
/// </summary>
/// <remarks>Local frame: the tracks run along a. Hall a 40–151, b 76–116; concourse a 152–171; office a 24–38,
/// b 98–114. Platform floor stands at <see cref="Pf"/>.</remarks>
public sealed class SubwayStationScene : IScene
{
    const int N = SceneContext.Size, Ground = 57, Pf = 33, Hall0 = 40, Hall1 = 152, B0 = 76, B1 = 117, HallH = 16;
    const int Conc1 = 172, ConcH = 12, ExitA = 160, ExitW = 6, Office0 = 24, OfficeB0 = 98, OfficeB1 = 115;

    public Scene Kind => Scene.SubwayStation;

    LocalFrame _f;
    bool _island;
    int _da, _db;   // the seed's shift of the whole station along the tracks (a) and across them (b)

    (int X, int Z) W(int a, int b) => _f.W(a + _da, b + _db);
    int I(int a, int b) => _f.I(a + _da, b + _db);
    PlacedPart Box(string name, int a0, int b0, int wa, int wb, int y0, int y1) => _f.Box(name, a0 + _da, b0 + _db, wa, wb, y0, y1);
    BlockPos Origin(int a0, int b0, int wa, int wb, int y) => _f.Origin(a0 + _da, b0 + _db, wa, wb, y);
    RoadInfo _road = null!;
    BlockPos _target;
    int _spawnB;

    public void Shape(SceneContext ctx)
    {
        var rng = ctx.Rng;
        _f = new LocalFrame(rng.NextInt(0, 4));
        _island = rng.Next() < 0.5;
        _da = rng.NextInt(-12, 7); _db = rng.NextInt(-4, 9);
        Array.Fill(ctx.Surface, Ground);
        for (int i = 0; i < N * N; i++) { ctx.NoCaves[i] = true; ctx.TopMaterial[i] = Material.Grass; }
        _road = Streets.Road(ctx, _f, 0, N, 156 + _db, 2, 6);
        // a small paved square where the ramp comes up
        for (int b = 18; b < 34; b++)
            for (int a = ExitA - 10; a < ExitA + ExitW + 10; a++)
            {
                int i = I(a, b);
                ctx.TopMaterial[i] = Material.Stone;
                ctx.Path[i] = true;
            }
    }

    void Fill(VoxelWorld w, int a0, int a1, int b0, int b1, int y0, int y1, uint blk)
    {
        for (int b = b0; b < b1; b++)
            for (int a = a0; a < a1; a++)
            {
                var (x, z) = W(a, b);
                for (int y = y0; y <= y1; y++) w.Set(x, y, z, blk);
            }
    }

    public void Build(SceneContext ctx)
    {
        var w = ctx.World;
        uint tile = Block.Solid(ctx.Colors.Light, Material.Tile), wall = Block.Solid(ctx.ColorOf(Material.Tile), Material.Tile);
        uint concrete = Block.Solid(ctx.ColorOf(Material.Concrete), Material.Concrete), stone = Block.Solid(ctx.ColorOf(Material.Stone), Material.Stone);
        uint rail = Block.Solid(0x7A7F85, Material.Metal), sleeper = Block.Solid(ctx.ColorOf(Material.Wood), Material.Wood);

        // the hall and the concourse: a lined box carved out of the rock
        Fill(w, Hall0 - 1, Conc1 + 1, B0 - 1, B1 + 1, Pf - 6, Pf + HallH, concrete);
        Fill(w, Hall0, Hall1, B0, B1, Pf, Pf + HallH - 1, Block.Air);
        Fill(w, Hall1, Conc1, B0, B1, Pf, Pf + ConcH - 1, Block.Air);
        Fill(w, Hall0, Conc1, B0, B1, Pf - 1, Pf - 1, tile);
        Fill(w, Hall0 - 1, Hall0, B0, B1, Pf, Pf + HallH - 1, wall);
        Fill(w, Conc1, Conc1 + 1, B0, B1, Pf, Pf + ConcH - 1, wall);

        // the tracks: trenches four blocks deep with two rails on sleepers; the platforms between or beside them
        // island: track | platform | track; side: platform | track | track | platform (ranges of b, end exclusive)
        var tracks = _island ? new[] { (78, 90), (103, 115) } : new[] { (89, 99), (99, 109) };
        var platforms = _island ? new[] { (90, 103) } : new[] { (B0, 89), (109, B1) };
        foreach (var (t0, t1) in tracks)
        {
            Fill(w, Hall0, Hall1, t0, t1, Pf - 5, Pf - 1, Block.Air);
            Fill(w, Hall0, Hall1, t0, t1, Pf - 6, Pf - 6, stone);
            for (int a = Hall0; a < Hall1; a += 3) Fill(w, a, a + 1, t0 + 1, t1 - 1, Pf - 5, Pf - 5, sleeper);
            int mid = (t0 + t1) / 2;
            Fill(w, Hall0, Hall1, mid - 3, mid - 2, Pf - 5, Pf - 4, rail);
            Fill(w, Hall0, Hall1, mid + 2, mid + 3, Pf - 5, Pf - 4, rail);
            ctx.Structures.Add(Box("track", Hall0, t0, Hall1 - Hall0, t1 - t0, Pf - 6, Pf - 2));
        }
        foreach (var (p0, p1) in platforms)
        {
            ctx.Structures.Add(Box("platform", Hall0, p0, Hall1 - Hall0, p1 - p0, Pf - 1, Pf - 1));
            // a yellow safety line along each platform edge
            foreach (var (t0, t1) in tracks)
            {
                if (t0 == p1) Fill(w, Hall0, Hall1, p1 - 2, p1 - 1, Pf - 1, Pf - 1, Block.Solid(0xE8C440, Material.Tile));
                if (t1 == p0) Fill(w, Hall0, Hall1, p0 + 1, p0 + 2, Pf - 1, Pf - 1, Block.Solid(0xE8C440, Material.Tile));
            }
        }
        // pillars down the platforms' middles
        foreach (var (p0, p1) in platforms)
        {
            int mid = (p0 + p1) / 2;
            for (int a = Hall0 + 10; a < Hall1 - 6; a += 16) Fill(w, a, a + 2, mid - 1, mid + 1, Pf, Pf + HallH - 1, stone);
        }
        // the car on the first track, its floor level with the platform
        var (c0, c1) = tracks[0];
        SceneTools.Place(ctx, "subway_car", Origin(Hall0 + 46, c0 + (c1 - c0 - 10) / 2, 40, 10, Pf - 4), LocalFrame.Along(_f.FacingOf(1, 0)));
        _spawnB = _island ? 96 : 110 + 3;
        int carMid = Hall0 + 66;
        _target = Center(carMid, c0 + (c1 - c0 - 10) / 2 + 10, Pf + 4);   // just off the car's side toward the start
        ctx.Landmark = new Landmark(_island ? "island_platform" : "side_platforms", Center((Hall0 + Hall1) / 2, (B0 + B1) / 2, Pf + 8));
        ctx.Structures.Add(Box("platform_hall", Hall0, B0, Hall1 - Hall0, B1 - B0, Pf, Pf + HallH - 1));

        // the ticket gates across the concourse, lanes of four between the cabinets
        for (int b = B0 + 4; b + 2 <= B1 - 2; b += 6)
            SceneTools.Place(ctx, "turnstile", Origin(ExitA - 3, b, 6, 2, Pf), LocalFrame.Along(_f.FacingOf(1, 0)));

        Exits(ctx, wall, concrete);
        Office(ctx, wall, concrete);
        // lamps along the platforms
        foreach (var (p0, p1) in platforms)
            for (int a = Hall0 + 6; a < Hall1 - 4; a += 16)
            {
                var (x, z) = W(a, (p0 + p1) / 2 + 3);
                ctx.Props.Add(new Prop(PropKind.Lamp, x, z, 1f, ctx.ColorOf(Material.Metal), Pf));
            }
        SceneTools.Scatter(ctx, (x, z, mat, r) =>
        {
            if (mat != Material.Grass) return null;
            if (r < 1.0 / 100) return new Prop(PropKind.Tree, x, z, (float)(0.9 + 0.4 * ctx.Noise.Hash01(x, z, 100)), ctx.Colors.Accent);
            if (r is >= 0.5 and < 0.5 + 1.0 / 90) return new Prop(PropKind.Bush, x, z, 0.8f, ctx.Colors.Accent);
            return null;
        }, margin: 3);
    }

    /// <summary>
    /// Exit A climbs north from the concourse by stairs (24 steps of one block) to the street's sidewalk; exit B climbs
    /// south by a ramp (one block every two) to the little square. Both are lined, roofed where they run under rock,
    /// fenced where they open in the ground, and covered by a canopy at the top.
    /// </summary>
    void Exits(SceneContext ctx, uint wall, uint concrete)
    {
        var w = ctx.World;
        int rise = Ground - Pf;
        uint rail = Block.Solid(ctx.ColorOf(Material.Metal), Material.Metal);
        void Run(int b, int stand)
        {
            // one cross-section of an exit at row b, standing height `stand`: lined sides below ground, a tiled tread,
            // twelve blocks of headroom, a concrete roof while it still runs under the rock
            foreach (int a in new[] { ExitA - 1, ExitA + ExitW })
                Fill(w, a, a + 1, b, b + 1, stand - 1, Math.Min(stand + 12, Ground - 1), concrete);
            Fill(w, ExitA, ExitA + ExitW, b, b + 1, stand - 1, stand - 1, Block.Solid(ctx.Colors.Light, Material.Tile));
            Fill(w, ExitA, ExitA + ExitW, b, b + 1, stand, stand + 11, Block.Air);
            if (stand + 12 <= Ground - 1) Fill(w, ExitA, ExitA + ExitW, b, b + 1, stand + 12, stand + 12, concrete);
            for (int a = ExitA; a < ExitA + ExitW; a++) ctx.Stairs[I(a, b)] = true;
            // where the cut opens in the ground, a waist-high wall on both sides
            if (stand + 12 > Ground)
                foreach (int a in new[] { ExitA - 1, ExitA + ExitW })
                    Fill(w, a, a + 1, b, b + 1, Ground, Ground + 3, rail);
        }
        for (int k = 1; k <= rise; k++) Run(B1 - 1 + k, Pf + k);              // stairs north, from the hall's wall row
        for (int j = 1; j <= 2 * rise; j++) Run(B0 - j, Pf + (j + 1) / 2);    // ramp south, a block every two rows
        // canopies over the tops
        uint glass = Block.Solid(0xC8E6F0, Material.Glass);
        foreach (var (s0, s1) in new[] { (B1 + rise - 10, B1 + rise + 2), (B0 - 2 * rise - 2, B0 - 2 * rise + 10) })
        {
            Fill(w, ExitA - 1, ExitA + ExitW + 1, s0, s1, Ground + 12, Ground + 12, glass);
            foreach (int a in new[] { ExitA - 1, ExitA + ExitW })
                foreach (int b in new[] { s0, s1 - 1 })
                    Fill(w, a, a + 1, b, b + 1, Ground, Ground + 11, rail);
        }
        ctx.Structures.Add(Box("exit_stairs", ExitA - 1, B1, ExitW + 2, rise + 3, Pf, Ground + 12));
        ctx.Structures.Add(Box("exit_ramp", ExitA - 1, B0 - 2 * rise - 2, ExitW + 2, 2 * rise + 2, Pf, Ground + 12));
    }

    /// <summary>The station office past the platform's west end: a door from the platform, the photo on its north wall.</summary>
    void Office(SceneContext ctx, uint wall, uint concrete)
    {
        var w = ctx.World;
        Fill(w, Office0 - 1, Hall0, OfficeB0 - 1, OfficeB1 + 1, Pf - 1, Pf + 12, concrete);
        Fill(w, Office0, Hall0 - 1, OfficeB0, OfficeB1, Pf, Pf + 10, Block.Air);
        Fill(w, Office0, Hall0 - 1, OfficeB0, OfficeB1, Pf - 1, Pf - 1, Block.Solid(ctx.ColorOf(Material.Wood), Material.Wood));
        int door = _island ? 98 : 109;
        Fill(w, Hall0 - 1, Hall0, door, door + 4, Pf, Pf + 8, Block.Air);
        ctx.Structures.Add(Box("doorway", Hall0 - 1, door, 1, 4, Pf, Pf + 8));
        SceneTools.Place(ctx, "desk", Origin(Office0 + 3, OfficeB1 - 6, 6, 4, Pf), LocalFrame.FrontTo(_f.FacingOf(0, -1)));
        SceneTools.Place(ctx, "chair", Origin(Office0 + 4, OfficeB1 - 10, 3, 3, Pf), LocalFrame.FrontTo(_f.FacingOf(0, 1)));
        SceneTools.Place(ctx, "bookshelf", Origin(Office0 + 1, OfficeB0 + 8, 2, 6, Pf), LocalFrame.FrontTo(_f.FacingOf(1, 0)));
        ctx.Structures.Add(Box("station_office", Office0, OfficeB0, Hall0 - 1 - Office0, OfficeB1 - OfficeB0, Pf, Pf + 10));
    }

    BlockPos Center(int a, int b, int y)
    {
        var (x, z) = W(a, b);
        return new BlockPos(x, y, z);
    }

    public SceneView View(SceneContext ctx)
    {
        var (sx, sz) = W(Hall0 + 32, _spawnB);
        var spawn = new BlockPos(sx, Pf, sz);
        // the photo on the office's south wall (row b = OfficeB0 − 1), facing north into the room: a look in through the
        // door from the platform runs away from that wall
        var mural = LocalFrame.Spot(W(Office0 + 2, OfficeB0 - 1), W(Office0 + 11, OfficeB0 - 1), Pf + 2, _f.FacingOf(0, 1), 7, framed: true);
        return new SceneView(spawn, _target, new[] { mural });
    }
}
