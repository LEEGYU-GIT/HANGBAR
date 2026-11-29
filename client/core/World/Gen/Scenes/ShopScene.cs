namespace Hangbar.Core.World.Gen;

/// <summary>
/// Shop (v2 part 2 plan Task 13; an indoor scene). A one-storey corner shop 60 × 44 on a street: four rows of
/// double-sided shelves two metres tall with aisles of at least two metres between them, two checkouts by the door,
/// a wall of glass-door fridges at the back of the floor, and a storeroom behind, where a framed photo hangs. The
/// landmark is a sign on the roof, a striped awning over the front, or a big display window. The first view looks
/// from just inside the door down the middle aisle.
/// </summary>
/// <remarks>Local frame: the street runs along a at small b; the shop's front (q = 0) faces it. Building p, q = local
/// a − _a0, b − _b0.</remarks>
public sealed class ShopScene : IScene
{
    const int N = SceneContext.Size, Ground = 57, L = 60, D = 44, FloorQ = 32, Door = 28;
    const int ShelfQ = 9, ShelfLen = 11, FridgeQ = 29;
    static readonly int[] ShelfP = { 5, 17, 37, 49 };

    public Scene Kind => Scene.Shop;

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
        _a0 = rng.NextInt(56, 75);
        _b0 = _road.SidewalkTo + 6;
        // a paved forecourt from the sidewalk to the door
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
        var plan = new InteriorPlan(L, D, Material.Concrete,
            new[]
            {
                new InteriorRoom("shop_floor", 1, L - 1, 1, FloorQ, Material.Tile),
                new InteriorRoom("storeroom", 1, L - 1, FloorQ + 1, D - 1, Material.Concrete),
            },
            new[] { new InteriorDoor(false, 0, Door), new InteriorDoor(false, FloorQ, 6) }, Name: "shop");
        var shop = Interior.Build(ctx, _f, _a0, _b0, plan);
        _floor = shop.Floor;

        // shelves run from the front zone toward the back, aisles between them
        foreach (int p in ShelfP) shop.Furn("shop_shelf", p, ShelfQ, 1, 0, stretch: ShelfLen);
        // two checkouts by the door, the cashier's side toward the front wall
        shop.Furn("counter", 4, 3, 0, 1);
        shop.Furn("counter", L - 16, 3, 0, 1);
        // glass-door fridges along the back of the floor, clear of the storeroom door
        shop.Furn("display_fridge", 14, FridgeQ, 0, -1, stretch: L - 18);
        shop.Thing(PropKind.Plant, 2, 2, 0, 1f, ctx.Colors.Accent);
        shop.Thing(PropKind.Plant, L - 3, 2, 0, 1f, ctx.Colors.Accent);
        // the storeroom: shelves of stock, the photo on its back wall (a stretch of plain wall, not window)
        shop.Furn("bookshelf", 2, FloorQ + 3, 1, 0);
        shop.Furn("bookshelf", L - 4, FloorQ + 3, -1, 0);
        uint wall = Block.Solid(ctx.ColorOf(Material.Concrete), Material.Concrete);
        for (int p = 44; p < L - 1; p++)
            for (int y = _floor; y < _floor + 11; y++) shop.Set(p, y, D - 1, wall);
        _mural = shop.Mural(false, D - 1, 47, 57, 0, -1, height: 8);

        Landmark(ctx, shop);
        foreach (var (a, wa) in new[] { (_a0 - 42, 34), (_a0 + L + 8, 34) })
            if (a > 16 && a + wa < N - 16)
                Streets.Building(ctx, _f, a, _road.SidewalkTo, wa, rng.NextInt(24, 33), rng.NextInt(2, 5), (0, -1), rng.Next() < 0.5 ? Material.Brick : Material.Concrete);
        SceneTools.Scatter(ctx, (x, z, mat, r) =>
        {
            if (mat != Material.Grass) return null;
            if (r < 1.0 / 120) return new Prop(PropKind.Tree, x, z, (float)(0.9 + 0.4 * ctx.Noise.Hash01(x, z, 98)), ctx.Colors.Accent);
            if (r is >= 0.5 and < 0.5 + 1.0 / 90) return new Prop(PropKind.Bush, x, z, 0.8f, ctx.Colors.Accent);
            return null;
        }, margin: 3);
        _target = Center(Door, FridgeQ - 2, _floor + 5);
    }

    void Landmark(SceneContext ctx, InteriorBuilder shop)
    {
        int roof = _floor + Interior.Ceiling;
        switch (_landmark)
        {
            case 0:
            {
                uint board = Block.Solid(ctx.Colors.Accent, Material.Cloth), post = Block.Solid(ctx.ColorOf(Material.Metal), Material.Metal);
                for (int p = 16; p < 44; p++)
                    for (int y = roof + 3; y < roof + 10; y++) shop.Set(p, y, 1, p is 16 or 43 ? post : board);
                ctx.Landmark = new Landmark("shop_sign", Center(30, 1, roof + 6));
                break;
            }
            case 1:
            {
                // a striped awning out over the forecourt, above the door's lintel
                uint a = Block.Solid(ctx.Colors.Accent, Material.Cloth), b = Block.Solid(ctx.Colors.Light, Material.Cloth);
                for (int p = 2; p < L - 2; p++)
                    for (int k = 1; k <= 4; k++) shop.Set(p, _floor + 10 - k / 2, -k, (p / 3) % 2 == 0 ? a : b);
                ctx.Landmark = new Landmark("awning", Center(30, -2, _floor + 9));
                break;
            }
            default:
            {
                uint glass = Block.Solid(0xC8E6F0, Material.Glass);
                for (int p = 1; p < L - 1; p++)
                {
                    if (p >= Door - 1 && p <= Door + 4) continue;
                    for (int y = _floor + 1; y <= _floor + 9; y++) shop.Set(p, y, 0, glass);
                }
                ctx.Landmark = new Landmark("display_window", Center(15, 0, _floor + 5));
                break;
            }
        }
    }

    BlockPos Center(int p, int q, int y)
    {
        var (x, z) = _f.W(_a0 + p, _b0 + q);
        return new BlockPos(x, y, z);
    }

    public SceneView View(SceneContext ctx)
    {
        // the start: in the middle aisle a little inside, off the doorway's line, so the camera stays indoors behind it
        var (sx, sz) = _f.W(_a0 + 24, _b0 + 12);
        var spawn = new BlockPos(sx, _floor, sz);
        return new SceneView(spawn, _target, _mural is { } m ? new[] { m } : Array.Empty<MuralSpot>());
    }
}
