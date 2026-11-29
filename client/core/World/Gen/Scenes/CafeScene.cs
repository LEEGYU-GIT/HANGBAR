namespace Hangbar.Core.World.Gen;

/// <summary>
/// Cafe (v2 part 2 plan Task 12; an indoor scene). A one-storey cafe 56 × 40 on a quiet street: a big hall with
/// tables for four and a service counter, a kitchen behind it, a restroom and a storeroom at the back, where a framed
/// photo hangs. A paved terrace with parasols and tables lies between the hall and the sidewalk; plain buildings
/// stand on either side. The landmark is the hall's big window front, a sign on the roof, or the terrace's parasols.
/// The first view looks from a corner of the hall at the counter.
/// </summary>
/// <remarks>Local frame: the street runs along a at small b; the cafe's front (q = 0) faces it. Building p, q = local
/// a − _a0, b − _b0.</remarks>
public sealed class CafeScene : IScene
{
    const int N = SceneContext.Size, Ground = 57, L = 56, D = 40, HallP = 36, HallQ = 26, RestP = 16;
    const int CounterP = 20, CounterQ = 21, TerraceDepth = 10;

    public Scene Kind => Scene.Cafe;

    LocalFrame _f;
    int _a0, _b0, _landmark, _floor;
    RoadInfo _road = null!;
    MuralSpot? _mural;
    BlockPos _target;

    public void Shape(SceneContext ctx)
    {
        var rng = ctx.Rng;
        _f = new LocalFrame(rng.NextInt(0, 4));
        _landmark = rng.NextInt(0, 3);
        Array.Fill(ctx.Surface, Ground);
        for (int i = 0; i < N * N; i++) { ctx.NoCaves[i] = true; ctx.TopMaterial[i] = Material.Grass; }
        _road = Streets.Road(ctx, _f, 0, N, rng.NextInt(34, 39), 2, 8);
        _a0 = rng.NextInt(60, 77);
        _b0 = _road.SidewalkTo + TerraceDepth;
        // the terrace: paving from the sidewalk to the cafe's front, a step down from the sidewalk
        for (int b = _road.SidewalkTo; b < _b0; b++)
            for (int a = _a0 - 4; a < _a0 + L + 4; a++)
            {
                int i = _f.I(a, b);
                ctx.TopMaterial[i] = Material.Stone;
                ctx.Path[i] = true;
            }
    }

    public void Build(SceneContext ctx)
    {
        var rng = ctx.Rng;
        var plan = new InteriorPlan(L, D, Material.Brick,
            new[]
            {
                new InteriorRoom("hall", 1, HallP, 1, HallQ, Material.Wood),
                new InteriorRoom("kitchen", HallP + 1, L - 1, 1, HallQ, Material.Tile),
                new InteriorRoom("restroom", 1, RestP, HallQ + 1, D - 1, Material.Tile),
                new InteriorRoom("storeroom", RestP + 1, L - 1, HallQ + 1, D - 1, Material.Concrete),
            },
            new[]
            {
                new InteriorDoor(false, 0, 6), new InteriorDoor(false, 0, 26),          // two doors onto the terrace
                new InteriorDoor(true, HallP, 17),                                     // hall to kitchen, behind the counter
                new InteriorDoor(false, HallQ, 4),                                     // hall to restroom
                new InteriorDoor(false, HallQ, 44),                                    // kitchen to storeroom
            }, Name: "cafe");
        var cafe = Interior.Build(ctx, _f, _a0, _b0, plan);
        _floor = cafe.Floor;

        // the hall: three tables for four, the counter at the back facing the room
        foreach (int p in new[] { 3, 14, 25 })
        {
            cafe.Furn("dining_table", p, 8, 0, 1);
            cafe.Furn("chair", p, 5, 0, 1);
            cafe.Furn("chair", p + 5, 5, 0, 1);
            cafe.Furn("chair", p, 14, 0, -1);
            cafe.Furn("chair", p + 5, 14, 0, -1);
            cafe.Thing(PropKind.Cup, p + 2, 10, 3, 0.3f, ctx.Colors.Light);
            cafe.Thing(PropKind.Plant, p + 5, 11, 3, 0.3f, ctx.Colors.Accent);
        }
        cafe.Furn("counter", CounterP, CounterQ, 0, -1);
        cafe.Thing(PropKind.Plant, 2, HallQ - 2, 0, 1f, ctx.Colors.Accent);
        cafe.Thing(PropKind.Lamp, CounterP + 6, CounterQ + 1, 5, 0.4f, ctx.Colors.Light);
        // the kitchen: counters along the walls, a fridge, a sink
        cafe.Furn("kitchen_counter", HallP + 2, 1, 0, 1, stretch: 14);
        cafe.Furn("kitchen_counter", L - 4, 6, -1, 0, stretch: 12);
        cafe.Furn("fridge", HallP + 3, HallQ - 4, 0, -1);
        cafe.Furn("sink", L - 6, HallQ - 3, 0, -1);
        // the restroom: two basins; the storeroom: shelves, and the photo on its back wall
        cafe.Furn("sink", 3, D - 3, 0, -1);
        cafe.Furn("sink", 8, D - 3, 0, -1);
        cafe.Furn("bookshelf", RestP + 2, HallQ + 2, 1, 0);
        cafe.Furn("bookshelf", L - 4, HallQ + 4, -1, 0);
        // the photo's stretch of the back wall is plain brick, not window
        uint brick = Block.Solid(ctx.ColorOf(Material.Brick), Material.Brick);
        for (int p = 40; p < L - 1; p++)
            for (int y = _floor; y < _floor + 11; y++) cafe.Set(p, y, D - 1, brick);
        _mural = cafe.Mural(false, D - 1, 43, 53, 0, -1, height: 8);

        BuildTerrace(ctx, cafe);
        // plain neighbours along the street on either side, and a lawn with a few trees behind
        foreach (var (a, wa) in new[] { (_a0 - 44, 34), (_a0 + L + 10, 34) })
            if (a > 16 && a + wa < N - 16)
                Streets.Building(ctx, _f, a, _road.SidewalkTo, wa, rng.NextInt(24, 33), rng.NextInt(2, 4), (0, -1), rng.Next() < 0.5 ? Material.Brick : Material.Concrete);
        SceneTools.Scatter(ctx, (x, z, mat, r) =>
        {
            if (mat != Material.Grass) return null;
            if (r < 1.0 / 120) return new Prop(PropKind.Tree, x, z, (float)(0.9 + 0.4 * ctx.Noise.Hash01(x, z, 97)), ctx.Colors.Accent);
            if (r is >= 0.5 and < 0.5 + 1.0 / 90) return new Prop(PropKind.Bush, x, z, 0.8f, ctx.Colors.Accent);
            return null;
        }, margin: 3);
        _target = Center(CounterP + 8, CounterQ - 1, _floor + 5);
    }

    void BuildTerrace(SceneContext ctx, InteriorBuilder cafe)
    {
        var w = ctx.World;
        // two outdoor tables with chairs, parasols between them
        foreach (int a in new[] { _a0 + 16, _a0 + 38 })
        {
            int b = _road.SidewalkTo + 2;
            SceneTools.Place(ctx, "dining_table", _f.Origin(a, b + 3, 8, 6, Ground), LocalFrame.FrontTo(_f.FacingOf(0, 1)));
            SceneTools.Place(ctx, "chair", _f.Origin(a, b, 3, 3, Ground), LocalFrame.FrontTo(_f.FacingOf(0, 1)));
            SceneTools.Place(ctx, "chair", _f.Origin(a + 5, b, 3, 3, Ground), LocalFrame.FrontTo(_f.FacingOf(0, 1)));
        }
        bool big = _landmark == 2;
        foreach (int a in big ? new[] { _a0 + 4, _a0 + 28, _a0 + 50 } : new[] { _a0 + 28 })
        {
            var (x, z) = _f.W(a, _road.SidewalkTo + 5);
            ctx.Props.Add(new Prop(PropKind.Parasol, x, z, big ? 1.8f : 1.2f, ctx.Colors.Accent, Ground));
        }
        int roof = _floor + Interior.Ceiling;
        switch (_landmark)
        {
            case 0:
            {
                // the big window front: the hall's front wall is glass from knee to lintel, between the doors
                uint glass = Block.Solid(0xC8E6F0, Material.Glass);
                for (int p = 1; p < HallP; p++)
                {
                    if (p is >= 5 and <= 10 or >= 25 and <= 30) continue;
                    for (int y = _floor + 1; y <= _floor + 9; y++) cafe.Set(p, y, 0, glass);
                }
                ctx.Landmark = new Landmark("big_window", Center(HallP / 2, 0, _floor + 5));
                break;
            }
            case 1:
            {
                // a sign standing on the roof's front edge
                uint board = Block.Solid(ctx.Colors.Accent, Material.Cloth), post = Block.Solid(ctx.ColorOf(Material.Metal), Material.Metal);
                for (int p = 8; p < 30; p++)
                    for (int y = roof + 3; y < roof + 10; y++) cafe.Set(p, y, 1, p is 8 or 29 ? post : board);
                ctx.Landmark = new Landmark("sign", Center(18, 1, roof + 6));
                break;
            }
            default:
                ctx.Landmark = new Landmark("terrace_parasols", CenterLocal(_a0 + 28, _road.SidewalkTo + 5, Ground + 8));
                break;
        }
    }

    /// <summary>World position of building coordinates (p, q).</summary>
    BlockPos Center(int p, int q, int y) => CenterLocal(_a0 + p, _b0 + q, y);

    BlockPos CenterLocal(int a, int b, int y)
    {
        var (x, z) = _f.W(a, b);
        return new BlockPos(x, y, z);
    }

    public SceneView View(SceneContext ctx)
    {
        // the start: the hall's back strip between the tables and the counter, so the camera has room behind it
        var (sx, sz) = _f.W(_a0 + 7, _b0 + 19);
        var spawn = new BlockPos(sx, _floor, sz);
        return new SceneView(spawn, _target, _mural is { } m ? new[] { m } : Array.Empty<MuralSpot>());
    }
}
