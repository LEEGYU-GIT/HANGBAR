namespace Hangbar.Core.World.Gen;

/// <summary>
/// Residential streets (v2 part 2 plan Task 11). Flat ground; two two-lane streets with sidewalks run along a and one
/// crosses them. Fenced lots line every street: a house (outside only) set back behind a front yard, a gate, a stone
/// walk to the door and a mailbox. One house can be entered — living room, bedroom and a garage whose inner wall holds
/// a framed photo. A small playground fills one lot; the landmark fills another: a bigger neighbourhood playground, a
/// big old tree, or a water tower. The first view looks along the first street's row of front yards.
/// </summary>
/// <remarks>Local frame: streets along a at b = _b1, _b2; the cross street along b at a = _ac.</remarks>
public sealed class ResidentialScene : IScene
{
    const int N = SceneContext.Size, Ground = 57, Lanes = 2, Walk = 6, Edge = SceneContext.EdgeBand;
    const int HouseW = 16, HouseD = 12, HomeL = 30, HomeD = 20;

    public Scene Kind => Scene.Residential;

    LocalFrame _f, _g;
    int _b1, _b2, _ac, _landmark;
    RoadInfo _r1 = null!, _r2 = null!, _c = null!;
    MuralSpot? _mural;

    /// <summary>A fenced lot: local box a0..a1 × b0..b1 (inclusive), its front on the b1 row (+1) or the b0 row (−1).</summary>
    sealed record Lot(int A0, int A1, int B0, int B1, int Front);
    readonly List<Lot> _lots = new();

    (int From, int To) CrossA => (N - _c.SidewalkTo, N - _c.SidewalkFrom);

    public void Shape(SceneContext ctx)
    {
        var rng = ctx.Rng;
        _f = new LocalFrame(rng.NextInt(0, 4));
        _g = new LocalFrame((_f.Side + 1) % 4); // g(a', b') = f(N − 1 − b', a'): roads along g's a run along f's b
        _landmark = rng.NextInt(0, 3);
        _b1 = rng.NextInt(62, 67); _b2 = rng.NextInt(134, 139); _ac = rng.NextInt(88, 101);
        Array.Fill(ctx.Surface, Ground);
        for (int i = 0; i < N * N; i++) { ctx.NoCaves[i] = true; ctx.TopMaterial[i] = Material.Grass; }

        _c = Streets.Road(ctx, _g, 0, N, N - 1 - _ac, Lanes, Walk);
        _r1 = Streets.Road(ctx, _f, 0, N, _b1, Lanes, Walk);
        _r2 = Streets.Road(ctx, _f, 0, N, _b2, Lanes, Walk);
        var (cs0, cs1) = CrossA;
        var (cc0, cc1) = (N - _c.CarriageTo, N - _c.CarriageFrom);
        foreach (var r in new[] { _r1, _r2 })
        {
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
            Streets.Crosswalk(ctx, _f, cs0 - 7, r);
            Streets.Crosswalk(ctx, _f, cs1 + 6, r);
        }

        // the lots: four rows (south of street 1, both sides of the middle, north of street 2), each split by the cross street
        int mid = (_r1.SidewalkTo + _r2.SidewalkFrom) / 2;
        var rows = new[] { (Edge + 2, _r1.SidewalkFrom - 1, 1), (_r1.SidewalkTo, mid - 1, -1), (mid, _r2.SidewalkFrom - 1, 1), (_r2.SidewalkTo, N - Edge - 3, -1) };
        foreach (var (b0, b1, front) in rows)
            foreach (var (a0, a1) in new[] { (Edge + 2, cs0 - 1), (cs1, N - Edge - 3) })
                for (int a = a0; a1 - a >= 22;)
                {
                    // the enterable home takes a wide first lot south of street 1, past the cross street (Front 2 marks it)
                    bool home = b0 == Edge + 2 && a == cs1;
                    int w = home ? HomeL + 6 : a1 - a < 48 ? a1 - a : rng.NextInt(24, 29);
                    var lot = new Lot(a, a + w - 1, b0, b1, home ? 2 : front);
                    if (home) _lots.Insert(0, lot); else _lots.Add(lot);
                    a += w + 1;
                }
    }

    public void Build(SceneContext ctx)
    {
        var rng = ctx.Rng;
        var w = ctx.World;
        uint stone = Block.Solid(ctx.ColorOf(Material.Stone), Material.Stone);
        // which lots hold the playground and the landmark: two of the lots nearest the middle of the map
        var others = _lots.Skip(1).OrderBy(l => Math.Abs((l.A0 + l.A1) / 2 - _ac) + Math.Abs((l.B0 + l.B1) / 2 - 100)).ToList();
        var play = others[0];
        var mark = _landmark == 0 ? play : others[1];

        foreach (var lot in _lots)
        {
            bool isHome = lot.Front == 2;
            int front = isHome ? 1 : lot.Front;
            int frontRow = front > 0 ? lot.B1 : lot.B0;
            int gateA = (lot.A0 + lot.A1) / 2;
            if (isHome)
            {
                Home(ctx, lot);
                gateA = lot.A0 + 19;                                   // one wide opening for the front door and the garage
            }
            else if (lot == play || lot == mark)
            {
                if (lot == play) Playground(ctx, lot, big: lot == mark);
                if (lot == mark && _landmark != 0) Landmark(ctx, lot, stone);
            }
            else
            {
                // a house set back behind its front yard, a stone walk from the gate to its door
                int fy = rng.NextInt(5, 8), ha = gateA - HouseW / 2;
                if (lot.B1 - lot.B0 + 1 < fy + HouseD + 1) fy = lot.B1 - lot.B0 - HouseD;
                int hb = front > 0 ? lot.B1 - fy - HouseD + 1 : lot.B0 + fy;
                SceneTools.Place(ctx, "house_shell", _f.Origin(ha, hb, HouseW, HouseD, Ground), LocalFrame.FrontTo(_f.FacingOf(0, front)));
                int doorRow = front > 0 ? hb + HouseD : hb - 1;
                for (int b = Math.Min(doorRow, frontRow); b <= Math.Max(doorRow, frontRow); b++)
                    for (int a = gateA - 1; a <= gateA + 1; a++)
                    {
                        int i = _f.I(a, b);
                        ctx.TopMaterial[i] = Material.Stone;
                        var (x, z) = _f.W(a, b);
                        w.Set(x, Ground - 1, z, stone);
                    }
            }
            // the fence round the lot with a gate at the front, a mailbox beside the gate
            SceneTools.FenceRing(ctx, _f, lot.A0, lot.B0, lot.A1, lot.B1, Ground, (front > 0 ? 1 : 0, gateA, isHome ? 26 : 4));
            if (lot == play || lot == mark) continue;
            int mailA = isHome ? lot.A0 + 3 : gateA + 3, mailB = frontRow - front;
            SceneTools.Place(ctx, "mailbox", _f.Origin(mailA, mailB, 2, 1, Ground), LocalFrame.Along(_f.FacingOf(1, 0)));
        }

        // lamps along the sidewalks, trees in the yards
        foreach (var r in new[] { _r1, _r2 })
            foreach (int b in new[] { r.SidewalkFrom + 1, r.SidewalkTo - 2 })
                for (int a = Edge + 4; a < N - Edge - 4; a += 24)
                {
                    var (x, z) = _f.W(a, b);
                    if (!ctx.Path[_f.I(a, b)] || w.Get(x, Ground + 1, z) != Block.Air) continue;
                    ctx.Props.Add(new Prop(PropKind.Lamp, x, z, 1f, ctx.ColorOf(Material.Metal), Ground + 1));
                }
        SceneTools.Scatter(ctx, (x, z, mat, r) =>
        {
            if (mat != Material.Grass) return null;
            float size = (float)(0.8 + 0.4 * ctx.Noise.Hash01(x, z, 95));
            if (r < 1.0 / 90) return new Prop(PropKind.Tree, x, z, size, ctx.Colors.Accent);
            if (r is >= 0.5 and < 0.5 + 1.0 / 70) return new Prop(PropKind.Bush, x, z, size * 0.8f, ctx.Colors.Accent);
            if (r is >= 0.7 and < 0.7 + 1.0 / 40) return new Prop(PropKind.Plant, x, z, 0.4f, ctx.Noise.Hash01(x, z, 96) < 0.5 ? ctx.Colors.Light : ctx.Colors.Accent);
            return null;
        }, margin: 2);
    }

    /// <summary>
    /// The house you can enter: front door and an eight-wide garage door on the street side (+b), no windows. The photo
    /// hangs on the garage's inner wall facing +a, backed by the bedroom; the start lies far toward −a, so a look from
    /// it meets that wall's back, and no opening lines up with the bedroom side.
    /// </summary>
    void Home(SceneContext ctx, Lot lot)
    {
        int a0 = lot.A0 + 2, b0 = lot.B1 - 6 - HomeD + 1;
        var plan = new InteriorPlan(HomeL, HomeD, Material.Brick,
            new[]
            {
                new InteriorRoom("living_room", 1, 18, 8, HomeD - 1, Material.Wood),
                new InteriorRoom("bedroom", 1, 18, 1, 7, Material.Wood),
                new InteriorRoom("garage", 19, HomeL - 1, 1, HomeD - 1, Material.Concrete),
            },
            new[]
            {
                new InteriorDoor(false, HomeD - 1, 6), new InteriorDoor(false, HomeD - 1, 21), new InteriorDoor(false, HomeD - 1, 25),
                new InteriorDoor(false, 7, 3), new InteriorDoor(true, 18, 12),
            }, Windows: false, Name: "home");
        var home = Interior.Build(ctx, _f, a0, b0, plan);
        home.Furn("sofa", 3, 14, 0, 1);
        home.Furn("coffee_table", 8, 12, 0, 1);
        home.Furn("tv_stand", 7, 9, 0, 1);
        home.Furn("bed", 4, 1, 0, 1);
        home.Furn("wardrobe", 13, 2, 0, 1);
        home.Furn("bookshelf", HomeL - 3, 4, -1, 0);
        _mural = home.Mural(true, 18, 1, 6, 1, 0, height: 6);
        // the walk to the front door and the drive to the garage
        uint stone = Block.Solid(ctx.ColorOf(Material.Stone), Material.Stone);
        for (int b = b0 + HomeD; b <= lot.B1; b++)
            for (int a = a0 + 6; a < a0 + HomeL - 1; a++)
            {
                if (a >= a0 + 10 && a < a0 + 21) continue;
                var (x, z) = _f.W(a, b);
                ctx.World.Set(x, Ground - 1, z, stone);
            }
    }

    void Playground(SceneContext ctx, Lot lot, bool big)
    {
        int y = Ground;
        for (int b = lot.B0 + 1; b < lot.B1; b++)
            for (int a = lot.A0 + 1; a < lot.A1; a++)
            {
                var (x, z) = _f.W(a, b);
                ctx.World.Set(x, y - 1, z, Block.Solid(ctx.ColorOf(Material.Sand), Material.Sand));
            }
        int pa = (lot.A0 + lot.A1) / 2 - 7, pb = (lot.B0 + lot.B1) / 2 - 5;
        SceneTools.Place(ctx, "playground", _f.Origin(pa, pb, 14, 10, y), LocalFrame.FrontTo(_f.FacingOf(0, lot.Front > 0 ? 1 : -1)));
        if (big)
        {
            // the neighbourhood playground: benches for the parents on the lawn round it
            foreach (int a in new[] { lot.A0 + 3, lot.A1 - 3 })
            {
                var (x, z) = _f.W(a, (lot.B0 + lot.B1) / 2);
                ctx.Props.Add(new Prop(PropKind.Bench, x, z, 1f, ctx.ColorOf(Material.Wood), Ground));
            }
            ctx.Landmark = new Landmark("neighborhood_playground", Center(pa + 7, pb + 5, y + 6));
        }
    }

    void Landmark(SceneContext ctx, Lot lot, uint stone)
    {
        var w = ctx.World;
        int ca = (lot.A0 + lot.A1) / 2, cb = (lot.B0 + lot.B1) / 2, y = Ground;
        void Fill(int a0, int b0, int wa, int wb, int ya, int yb, uint blk)
        {
            for (int b = b0; b < b0 + wb; b++)
                for (int a = a0; a < a0 + wa; a++)
                {
                    var (x, z) = _f.W(a, b);
                    for (int yy = ya; yy <= yb; yy++) w.Set(x, yy, z, blk);
                }
        }
        if (_landmark == 1)
        {
            var (x, z) = _f.W(ca, cb);
            ctx.Props.Add(new Prop(PropKind.Tree, x, z, 3.5f, ctx.Colors.Accent));
            for (int b = cb - 3; b <= cb + 3; b++)
                for (int a = ca - 3; a <= ca + 3; a++)
                    if (Math.Max(Math.Abs(a - ca), Math.Abs(b - cb)) == 3) Fill(a, b, 1, 1, y, y, stone);
            ctx.Structures.Add(_f.Box("big_tree", ca - 3, cb - 3, 7, 7, y, y));
            ctx.Landmark = new Landmark("big_tree", Center(ca, cb, y + 14));
            return;
        }
        // a water tower: four legs with cross braces, a round tank, a cone roof
        uint metal = Block.Solid(ctx.ColorOf(Material.Metal), Material.Metal);
        uint tank = Block.Solid(ctx.Colors.Light, Material.Metal);
        int legs = y + 30;
        foreach (var (da, db) in new[] { (-4, -4), (3, -4), (-4, 3), (3, 3) })
            Fill(ca + da, cb + db, 1, 1, y, legs, metal);
        for (int k = 8; k < 30; k += 10)
        {
            Fill(ca - 4, cb - 4, 8, 1, y + k, y + k, metal); Fill(ca - 4, cb + 3, 8, 1, y + k, y + k, metal);
            Fill(ca - 4, cb - 4, 1, 8, y + k, y + k, metal); Fill(ca + 3, cb - 4, 1, 8, y + k, y + k, metal);
        }
        for (int b = cb - 6; b <= cb + 6; b++)
            for (int a = ca - 6; a <= ca + 6; a++)
            {
                double d = Math.Sqrt((a - ca + 0.5) * (a - ca + 0.5) + (b - cb + 0.5) * (b - cb + 0.5));
                if (d <= 6) Fill(a, b, 1, 1, legs + 1, legs + 10, tank);
                for (int k = 0; k < 5; k++)
                    if (d <= 6 - k * 1.3) Fill(a, b, 1, 1, legs + 11 + k, legs + 11 + k, metal);
            }
        ctx.Structures.Add(_f.Box("water_tower", ca - 6, cb - 6, 13, 13, y, legs + 15));
        ctx.Landmark = new Landmark("water_tower", Center(ca, cb, legs + 6));
    }

    BlockPos Center(int a, int b, int y)
    {
        var (x, z) = _f.W(a, b);
        return new BlockPos(x, y, z);
    }

    public SceneView View(SceneContext ctx)
    {
        // from the south sidewalk of street 1, looking along the row of front yards
        var (sx, sz) = _f.W(Edge + 6, _r1.SidewalkFrom + 3);
        var spawn = new BlockPos(sx, Ground + 1, sz);
        var target = Center(CrossA.From - 8, _r1.SidewalkFrom - 3, Ground + 8);
        return new SceneView(spawn, target, _mural is { } m ? new[] { m } : Array.Empty<MuralSpot>());
    }
}
