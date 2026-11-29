namespace Hangbar.Core.World.Gen;

/// <summary>
/// Downtown (v2 part 2 plan Task 10; the City biome's default). Flat ground cut into blocks by a grid of two-lane
/// streets, two each way, with raised sidewalks and crosswalks. The middle block is a paved plaza holding the
/// landmark: a glass tower, a clock tower or a big ring sculpture. The other blocks are lined with outside-only towers
/// 36–84 blocks tall; one lobby building north of the plaza can be entered, its back office holding a framed photo.
/// The first view looks from the plaza's south edge at the landmark.
/// </summary>
/// <remarks>Local frame: streets along a at b = _b1, _b2 and along b at a = _a1, _a2; the plaza lies between them.</remarks>
public sealed class DowntownScene : IScene
{
    const int N = SceneContext.Size, Ground = 57, Lanes = 2, Walk = 8, Edge = SceneContext.EdgeBand;
    const int LobbyL = 28, LobbyD = 22;

    public Scene Kind => Scene.Downtown;

    LocalFrame _f, _g;
    int _a1, _a2, _b1, _b2, _landmark, _pa0, _pa1, _pb0, _pb1, _lobbyA;
    RoadInfo _r1 = null!, _r2 = null!, _c1 = null!, _c2 = null!;
    MuralSpot? _mural;
    BlockPos _target;

    int Pa => (_pa0 + _pa1) / 2;
    int Pb => (_pb0 + _pb1) / 2;
    /// <summary>A road built in frame g covers f's a range [N − to, N − from).</summary>
    static (int From, int To) AcrossA(int from, int to) => (N - to, N - from);

    public void Shape(SceneContext ctx)
    {
        var rng = ctx.Rng;
        _f = new LocalFrame(rng.NextInt(0, 4));
        _g = new LocalFrame((_f.Side + 1) % 4); // g(a', b') = f(N − 1 − b', a'): roads along g's a run along f's b
        _landmark = rng.NextInt(0, 3);
        _a1 = rng.NextInt(54, 59); _a2 = rng.NextInt(132, 138);
        _b1 = rng.NextInt(54, 59); _b2 = rng.NextInt(126, 131);
        Array.Fill(ctx.Surface, Ground);
        for (int i = 0; i < N * N; i++) ctx.NoCaves[i] = true;

        _c1 = Streets.Road(ctx, _g, 0, N, N - 1 - _a1, Lanes, Walk);
        _c2 = Streets.Road(ctx, _g, 0, N, N - 1 - _a2, Lanes, Walk);
        _r1 = Streets.Road(ctx, _f, 0, N, _b1, Lanes, Walk);
        _r2 = Streets.Road(ctx, _f, 0, N, _b2, Lanes, Walk);
        // the four intersections: carriageway wherever either road's carriageway runs
        foreach (var c in new[] { _c1, _c2 })
        {
            var (cs0, cs1) = AcrossA(c.SidewalkFrom, c.SidewalkTo);
            var (cc0, cc1) = AcrossA(c.CarriageFrom, c.CarriageTo);
            foreach (var r in new[] { _r1, _r2 })
                for (int b = r.SidewalkFrom; b < r.SidewalkTo; b++)
                    for (int a = cs0; a < cs1; a++)
                    {
                        bool inRoad = b >= r.CarriageFrom && b < r.CarriageTo, inCross = a >= cc0 && a < cc1;
                        if (!inRoad && !inCross) continue;
                        int i = _f.I(a, b);
                        ctx.Surface[i] = Ground;
                        ctx.TopMaterial[i] = Material.Concrete;
                        ctx.Path[i] = false;
                    }
        }
        // crosswalks on every arm next to the intersections
        foreach (var c in new[] { _c1, _c2 })
        {
            var (cs0, cs1) = AcrossA(c.SidewalkFrom, c.SidewalkTo);
            foreach (var r in new[] { _r1, _r2 })
            {
                Streets.Crosswalk(ctx, _f, cs0 - 7, r);
                Streets.Crosswalk(ctx, _f, cs1 + 6, r);
            }
        }
        foreach (var r in new[] { _r1, _r2 })
            foreach (var c in new[] { _c1, _c2 })
            {
                Streets.Crosswalk(ctx, _g, r.SidewalkFrom - 7, c);
                Streets.Crosswalk(ctx, _g, r.SidewalkTo + 6, c);
            }

        // the plaza: the middle block, paved at sidewalk height
        (_pa0, _pa1) = (AcrossA(_c1.SidewalkFrom, _c1.SidewalkTo).To, AcrossA(_c2.SidewalkFrom, _c2.SidewalkTo).From);
        (_pb0, _pb1) = (_r1.SidewalkTo, _r2.SidewalkFrom);
        for (int b = _pb0; b < _pb1; b++)
            for (int a = _pa0; a < _pa1; a++)
            {
                int i = _f.I(a, b);
                ctx.Surface[i] = Ground + 1;
                ctx.TopMaterial[i] = Material.Stone;
                ctx.Path[i] = true;
            }
        _lobbyA = Pa - LobbyL / 2 + rng.NextInt(-3, 4);
    }

    public void Build(SceneContext ctx)
    {
        var rng = ctx.Rng;
        // the lobby north of the plaza, its door on the sidewalk. The inner door and the photo sit at opposite ends
        // of the back wall, so a look in through the front glass never reaches the photo.
        var plan = new InteriorPlan(LobbyL, LobbyD, Material.Concrete,
            new[]
            {
                new InteriorRoom("lobby", 1, LobbyL - 1, 1, 13, Material.Tile),
                new InteriorRoom("office", 1, LobbyL - 1, 14, LobbyD - 1, Material.Wood),
            },
            new[] { new InteriorDoor(false, 0, LobbyL / 2 - 2), new InteriorDoor(false, 13, 2) }, Name: "lobby");
        var lobby = Interior.Build(ctx, _f, _lobbyA, _r2.SidewalkTo, plan);
        lobby.Furn("kitchen_counter", LobbyL / 2 - 4, 6, 0, 1, stretch: 8);
        lobby.Furn("sofa", 3, 2, 1, 0);
        lobby.Furn("sofa", LobbyL - 6, 2, -1, 0);
        lobby.Thing(PropKind.Plant, 2, 11, 0, 1f, ctx.Colors.Accent);
        lobby.Thing(PropKind.Plant, LobbyL - 3, 11, 0, 1f, ctx.Colors.Accent);
        lobby.Furn("dining_table", LobbyL - 10, 16, 0, 1);
        lobby.Furn("chair", LobbyL - 9, 19, 0, -1);
        lobby.Furn("bookshelf", 2, LobbyD - 3, 0, -1);
        _mural = lobby.Mural(false, LobbyD - 1, LobbyL - 14, LobbyL - 4, 0, -1, height: 7);

        // towers fill the other eight blocks in a loose grid, each front to the nearest street; every block has a tall one
        var aBands = new[] { (Edge + 2, AcrossA(_c1.SidewalkFrom, _c1.SidewalkTo).From), (_pa0, _pa1), (AcrossA(_c2.SidewalkFrom, _c2.SidewalkTo).To, N - Edge - 2) };
        var bBands = new[] { (Edge + 2, _r1.SidewalkFrom), (_pb0, _pb1), (_r2.SidewalkTo, N - Edge - 2) };
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                if (i == 1 && j == 1) continue;                     // the plaza
                var (a0, a1) = aBands[i];
                var (b0, b1) = bBands[j];
                bool first = true;
                for (int b = b0; b1 - b >= 10;)
                {
                    int depth = Math.Min(rng.NextInt(14, 23), b1 - b);
                    if (b1 - b - depth < 10) depth = b1 - b;         // no sliver behind the last row
                    for (int a = a0; a1 - a >= 10;)
                    {
                        int width = Math.Min(rng.NextInt(12, 21), a1 - a);
                        if (a1 - a - width < 10) width = a1 - a;
                        bool onLobby = i == 1 && j == 2 && a < _lobbyA + LobbyL + 3 && a + width > _lobbyA - 3 && b < b0 + LobbyD + 3;
                        if (!onLobby)
                        {
                            Streets.Building(ctx, _f, a, b, width, depth, first ? rng.NextInt(5, 8) : rng.NextInt(3, 8),
                                Front(i, j, a - a0, a1 - a - width, b - b0, b1 - b - depth), rng.Next() < 0.6 ? Material.Concrete : Material.Brick);
                            first = false;
                        }
                        a += width + rng.NextInt(3, 6);
                    }
                    b += depth + rng.NextInt(3, 6);
                }
            }

        // street trees and lamps along the sidewalks' outer edges
        foreach (var r in new[] { _r1, _r2 })
            foreach (int b in new[] { r.SidewalkFrom + 1, r.SidewalkTo - 2 })
                for (int a = Edge + 6; a < N - Edge - 6; a += 18)
                {
                    int i = _f.I(a, b);
                    var (x, z) = _f.W(a, b);
                    if (!ctx.Path[i] || ctx.World.Get(x, Ground + 1, z) != Block.Air) continue;
                    ctx.Props.Add(new Prop((a / 18) % 2 == 0 ? PropKind.Tree : PropKind.Lamp, x, z, 1f,
                        (a / 18) % 2 == 0 ? ctx.Colors.Accent : ctx.ColorOf(Material.Metal), Ground + 1));
                }
        // benches round the plaza's rim
        for (int a = _pa0 + 4; a < _pa1 - 4; a += 8)
            foreach (int b in new[] { _pb0 + 2, _pb1 - 3 })
            {
                if (Math.Abs(a - Pa) < 6) continue;
                var (x, z) = _f.W(a, b);
                ctx.Props.Add(new Prop(PropKind.Bench, x, z, 1f, ctx.ColorOf(Material.Wood), Ground + 1));
            }
        Landmark(ctx);
    }

    /// <summary>
    /// The front of a building in block (i, j) toward its nearest street, given its gaps to the block's four sides
    /// (−a, +a, −b, +b). Sides on the map's edge are not streets.
    /// </summary>
    static (int Da, int Db) Front(int i, int j, int gapLoA, int gapHiA, int gapLoB, int gapHiB)
    {
        var options = new List<(int Gap, (int, int) Dir)>();
        if (i > 0) options.Add((gapLoA, (-1, 0)));
        if (i < 2) options.Add((gapHiA, (1, 0)));
        if (j > 0) options.Add((gapLoB, (0, -1)));
        if (j < 2) options.Add((gapHiB, (0, 1)));
        return options.MinBy(o => o.Gap).Dir;
    }

    void Landmark(SceneContext ctx)
    {
        var w = ctx.World;
        int y0 = Ground + 1, a = Pa, b = Pb;
        uint stone = Block.Solid(ctx.ColorOf(Material.Stone), Material.Stone);
        uint metal = Block.Solid(ctx.ColorOf(Material.Metal), Material.Metal);
        void Fill(int a0, int b0, int wa, int wb, int ya, int yb, uint blk)
        {
            for (int bb = b0; bb < b0 + wb; bb++)
                for (int aa = a0; aa < a0 + wa; aa++)
                {
                    var (x, z) = _f.W(aa, bb);
                    for (int y = ya; y <= yb; y++) w.Set(x, y, z, blk);
                }
        }
        switch (_landmark)
        {
            case 0:
            {
                // a glass tower: pale glass walls, metal corners and a band at every storey, a lit crown
                uint glass = Block.Solid(0x9FC6D8, Material.Glass);
                int top = y0 + 92;
                Fill(a - 5, b - 5, 10, 10, y0, top, glass);
                foreach (var (ca, cb) in new[] { (a - 5, b - 5), (a + 4, b - 5), (a - 5, b + 4), (a + 4, b + 4) })
                    Fill(ca, cb, 1, 1, y0, top, metal);
                for (int y = y0 + 12; y < top; y += 12) Fill(a - 5, b - 5, 10, 10, y, y, metal);
                Fill(a - 3, b - 3, 6, 6, top + 1, top + 6, Block.Solid(ctx.Colors.Light, Material.Glass));
                ctx.Structures.Add(_f.Box("glass_tower", a - 5, b - 5, 10, 10, y0, top + 6));
                ctx.Landmark = new Landmark("glass_tower", Center(a, b, y0 + 60));
                _target = Center(a, b - 7, y0 + 40);
                break;
            }
            case 1:
            {
                uint face = Block.Solid(ctx.Colors.Light, Material.Tile);
                Fill(a - 4, b - 4, 8, 8, y0, y0 + 48, stone);
                Fill(a - 1, b - 5, 2, 1, y0 + 38, y0 + 43, face);
                Fill(a - 1, b + 4, 2, 1, y0 + 38, y0 + 43, face);
                Fill(a - 5, b - 1, 1, 2, y0 + 38, y0 + 43, face);
                Fill(a + 4, b - 1, 1, 2, y0 + 38, y0 + 43, face);
                Fill(a - 3, b - 3, 6, 6, y0 + 49, y0 + 53, metal);
                ctx.Structures.Add(_f.Box("plaza_clock", a - 5, b - 5, 10, 10, y0, y0 + 53));
                ctx.Landmark = new Landmark("plaza_clock", Center(a, b, y0 + 40));
                _target = Center(a, b - 7, y0 + 40);
                break;
            }
            default:
            {
                // a big ring standing on edge across the plaza's long axis, on a low plinth
                uint steel = Block.Solid(0xC9CED3, Material.Metal);
                Fill(a - 7, b - 2, 14, 4, y0, y0, stone);
                for (int k = 0; k < 720; k++)
                {
                    double t = k * Math.PI / 360;
                    int da = (int)Math.Round(Math.Cos(t) * 6), dy = (int)Math.Round(Math.Sin(t) * 6);
                    Fill(a + da, b - 1, 1, 2, y0 + 7 + dy, y0 + 7 + dy, steel);
                }
                ctx.Structures.Add(_f.Box("sculpture", a - 7, b - 2, 14, 4, y0, y0 + 13));
                ctx.Landmark = new Landmark("sculpture", Center(a, b, y0 + 7));
                _target = Center(a, b - 3, y0 + 7);
                break;
            }
        }
    }

    BlockPos Center(int a, int b, int y)
    {
        var (x, z) = _f.W(a, b);
        return new BlockPos(x, y, z);
    }

    public SceneView View(SceneContext ctx)
    {
        var (sx, sz) = _f.W(Pa, _pb0 + 2);
        var spawn = new BlockPos(sx, Ground + 1, sz);
        return new SceneView(spawn, _target, _mural is { } m ? new[] { m } : Array.Empty<MuralSpot>());
    }
}
