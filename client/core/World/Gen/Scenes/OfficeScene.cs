namespace Hangbar.Core.World.Gen;

/// <summary>
/// Office or classroom (v2 part 2 plan Task 14; an indoor scene). By seed, a two-storey office (rows of desks facing
/// a big screen, a pantry; upstairs a meeting room and a second office) or a school (rows of school desks facing a
/// blackboard and a lectern, a store; upstairs a teachers' room and a second classroom). A straight stairwell like
/// the house scene's climbs from the ground floor to upstairs and on to the roof. Upstairs at the back, the archive
/// holds a framed photo. The first view looks from the back of the main room toward the screen or board.
/// </summary>
/// <remarks>Local frame: the street runs along a at small b; the building's front (q = 0) faces it. Building p, q =
/// local a − _a0, b − _b0. The stairwell is p 47–54, q 1–20: lane U (p 47–50) climbs to upstairs along +q, lane D
/// (p 51–54) on to the roof along −q from a landing at q 16–20.</remarks>
public sealed class OfficeScene : IScene
{
    const int N = SceneContext.Size, Ground = 57, L = 56, D = 36, Main = 40, HallP = 47, BackQ = 22;
    const int LaneU = 47, LaneD = 51;

    public Scene Kind => Scene.Office;

    LocalFrame _f;
    int _a0, _b0, _floor;
    bool _school;
    RoadInfo _road = null!;
    MuralSpot? _mural;
    BlockPos _target;

    public void Shape(SceneContext ctx)
    {
        var rng = ctx.Rng;
        _f = new LocalFrame(rng.NextInt(0, 4));
        _school = rng.Next() < 0.5;
        Array.Fill(ctx.Surface, Ground);
        for (int i = 0; i < N * N; i++) { ctx.NoCaves[i] = true; ctx.TopMaterial[i] = Material.Grass; }
        _road = Streets.Road(ctx, _f, 0, N, rng.NextInt(34, 39), 2, 8);
        _a0 = rng.NextInt(60, 77);
        _b0 = _road.SidewalkTo + 8;
        for (int b = _road.SidewalkTo; b < _b0; b++)
            for (int a = _a0 - 2; a < _a0 + L + 2; a++)
            {
                int i = _f.I(a, b);
                ctx.TopMaterial[i] = Material.Stone;
                ctx.Path[i] = true;
            }
    }

    public void Build(SceneContext ctx)
    {
        var rng = ctx.Rng;
        string main = _school ? "classroom" : "workroom", back = _school ? "store" : "pantry";
        var lower = new InteriorPlan(L, D, _school ? Material.Brick : Material.Concrete,
            new[]
            {
                new InteriorRoom(main, 1, Main, 1, D - 1, Material.Wood),
                new InteriorRoom("hall", Main + 1, HallP, 1, BackQ, Material.Tile),
                new InteriorRoom("stair", HallP, L - 1, 1, 21, Material.Concrete),
                new InteriorRoom(back, Main + 1, L - 1, BackQ + 1, D - 1, Material.Tile),
            },
            new[]
            {
                new InteriorDoor(false, 0, 42), new InteriorDoor(true, Main, 4), new InteriorDoor(true, Main, 26), new InteriorDoor(false, BackQ, 42),
            }, Name: "office_ground");
        var g = Interior.Build(ctx, _f, _a0, _b0, lower);
        _floor = g.Floor;
        var upper = new InteriorPlan(L, D, lower.Wall,
            new[]
            {
                new InteriorRoom(_school ? "teachers_room" : "meeting_room", 1, 20, 1, D - 1, Material.Wood),
                new InteriorRoom(_school ? "classroom_2" : "office_2", 21, Main, 1, D - 1, Material.Wood),
                new InteriorRoom("hall_2", Main + 1, HallP, 1, BackQ, Material.Tile),
                new InteriorRoom("stair_2", HallP, L - 1, 1, 21, Material.Concrete),
                new InteriorRoom("archive", Main + 1, L - 1, BackQ + 1, D - 1, Material.Wood),
            },
            new[] { new InteriorDoor(true, 20, 14), new InteriorDoor(true, Main, 8), new InteriorDoor(false, BackQ, 42) }, Name: "office_upper");
        var u = Interior.Build(ctx, _f, _a0, _b0, upper, upperFloor: _floor + Interior.Ceiling + 1);

        Stairs(ctx, g);
        if (_school) School(ctx, g, u); else Office(ctx, g, u);

        // the archive: shelves on its side walls, the photo on its back wall (plain wall there, not window)
        u.Furn("bookshelf", Main + 2, BackQ + 3, 1, 0);
        u.Furn("bookshelf", L - 4, BackQ + 3, -1, 0);
        u.Furn("bookshelf", Main + 2, BackQ + 4 + 6, 1, 0, stretch: 4);
        uint wall = Block.Solid(ctx.ColorOf(lower.Wall), lower.Wall);
        for (int p = Main + 2; p < L - 1; p++)
            for (int y = u.Floor; y < u.Floor + 11; y++) u.Set(p, y, D - 1, wall);
        _mural = u.Mural(false, D - 1, 44, 52, 0, -1, height: 7);

        SceneTools.Scatter(ctx, (x, z, mat, r) =>
        {
            if (mat != Material.Grass) return null;
            if (r < 1.0 / 110) return new Prop(PropKind.Tree, x, z, (float)(0.9 + 0.4 * ctx.Noise.Hash01(x, z, 99)), ctx.Colors.Accent);
            if (r is >= 0.5 and < 0.5 + 1.0 / 90) return new Prop(PropKind.Bush, x, z, 0.8f, ctx.Colors.Accent);
            return null;
        }, margin: 3);
    }

    /// <summary>Two straight flights with steps of one block: ground → upstairs on lane U, upstairs → roof on lane D.</summary>
    void Stairs(SceneContext ctx, InteriorBuilder g)
    {
        uint step = Block.Solid(ctx.ColorOf(Material.Concrete), Material.Concrete);
        int up = _floor + Interior.Ceiling + 1, roof = up + Interior.Ceiling;
        for (int p = LaneU; p < LaneU + 4; p++)
            for (int k = 1; k <= 12; k++)
            {
                int q = 3 + k;
                for (int y = _floor; y < _floor + k; y++) g.Set(p, y, q, step);
                if (k <= 11) g.Set(p, up - 1, q, Block.Air);                // headroom through the upstairs floor
            }
        for (int p = LaneD; p < LaneD + 4; p++)
            for (int k = 1; k <= 12; k++)
            {
                int q = 17 - k;                                              // from the landing back toward the front
                for (int y = up; y < up + k; y++) g.Set(p, y, q, step);
                if (k <= 11) g.Set(p, roof, q, Block.Air);                   // and out through the roof
            }
        g.MarkStairs(HallP, 1, L - 1 - HallP, 20);
    }

    void Office(SceneContext ctx, InteriorBuilder g, InteriorBuilder u)
    {
        // a big screen on the front wall, three rows of four desks facing it, a chair behind each
        uint screen = Block.Solid(0x1E2328, Material.DarkGlass), frame = Block.Solid(ctx.ColorOf(Material.Metal), Material.Metal);
        for (int p = 11; p <= 28; p++)
            for (int y = _floor + 2; y <= _floor + 10; y++) g.Set(p, y, 1, p is 11 or 28 || y == _floor + 2 || y == _floor + 10 ? frame : screen);
        ctx.Landmark = new Landmark("screen", Center(20, 1, _floor + 6));
        foreach (int q in new[] { 9, 17, 25 })
            foreach (int p in new[] { 11, 18, 25, 32 })
            {
                g.Furn("desk", p, q, 0, 1);
                g.Furn("chair", p + 1, q + 4, 0, -1);
            }
        g.Thing(PropKind.Plant, 2, 2, 0, 1f, ctx.Colors.Accent);
        g.Thing(PropKind.Plant, Main - 2, 2, 0, 1f, ctx.Colors.Accent);
        // the pantry: a counter, a fridge, a sink, a little table
        g.Furn("kitchen_counter", Main + 2, D - 4, 0, -1, stretch: 8);
        g.Furn("fridge", L - 6, D - 4, 0, -1);
        g.Furn("sink", L - 4, BackQ + 3, -1, 0);
        g.Furn("dining_table", Main + 3, BackQ + 3, 0, 1);
        // upstairs: a meeting room round two tables, a second office
        u.Furn("dining_table", 4, 8, 0, 1);
        u.Furn("dining_table", 4, 20, 0, 1);
        foreach (int q in new[] { 8, 20 })
        {
            u.Furn("chair", 4, q - 3, 0, 1); u.Furn("chair", 9, q - 3, 0, 1);
            u.Furn("chair", 4, q + 6, 0, -1); u.Furn("chair", 9, q + 6, 0, -1);
        }
        foreach (int q in new[] { 6, 16 })
            foreach (int p in new[] { 23, 31 })
            {
                u.Furn("desk", p, q, 0, 1);
                u.Furn("chair", p + 1, q + 4, 0, -1);
            }
        _target = Center(20, 1, _floor + 7);
    }

    void School(SceneContext ctx, InteriorBuilder g, InteriorBuilder u)
    {
        // the blackboard on the front wall, the lectern before it, four rows of five school desks
        g.Furn("blackboard", 10, 1, 0, 1, up: 2);
        g.Furn("lectern", 18, 4, 0, 1);
        ctx.Landmark = new Landmark("blackboard", Center(20, 1, _floor + 6));
        foreach (int q in new[] { 10, 16, 22, 28 })
            foreach (int p in new[] { 11, 17, 23, 29, 35 })
            {
                g.Furn("school_desk", p, q, 0, 1);
                g.Furn("chair", p + 1, q + 3, 0, -1);
            }
        g.Furn("bookshelf", 30, D - 3, 0, -1);
        // the store: shelves
        g.Furn("bookshelf", Main + 2, BackQ + 3, 1, 0);
        g.Furn("bookshelf", L - 4, BackQ + 3, -1, 0);
        // upstairs: a teachers' room with desks, a second classroom with its own lectern
        foreach (int p in new[] { 3, 11 })
            foreach (int q in new[] { 6, 18 })
            {
                u.Furn("desk", p, q, 0, 1);
                u.Furn("chair", p + 1, q + 4, 0, -1);
            }
        u.Furn("lectern", 28, 3, 0, 1);
        foreach (int q in new[] { 10, 17 })
            foreach (int p in new[] { 23, 30 })
            {
                u.Furn("school_desk", p, q, 0, 1);
                u.Furn("chair", p + 1, q + 3, 0, -1);
            }
        _target = Center(20, 1, _floor + 7);
    }

    BlockPos Center(int p, int q, int y)
    {
        var (x, z) = _f.W(_a0 + p, _b0 + q);
        return new BlockPos(x, y, z);
    }

    public SceneView View(SceneContext ctx)
    {
        // the start: the aisle along the left wall, toward the back, so the camera has room behind it
        var (sx, sz) = _f.W(_a0 + 6, _b0 + 24);
        var spawn = new BlockPos(sx, _floor, sz);
        return new SceneView(spawn, _target, _mural is { } m ? new[] { m } : Array.Empty<MuralSpot>());
    }
}
