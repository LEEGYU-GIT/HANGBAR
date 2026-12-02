namespace Hangbar.Core.World.Gen;

/// <summary>
/// Forest (v2 part 2 plan Task 8; the Forest biome's default). A gently rolling forest floor thick with trees, a creek
/// across the middle with a little stone bridge where the forest path crosses it, and a rocky hill split by a narrow
/// canyon. The path runs the length of the map past a camp (a tent and a fire ring) to the landmark: a giant tree, a
/// ruined log cabin or a mossy stone tower. Fallen logs and mushrooms lie between the trees. The mural hides on the
/// canyon's near wall, facing into the cleft.
/// </summary>
/// <remarks>Local frame: the path climbs b from the start (small b) to the landmark (large b); the creek runs along a.</remarks>
public sealed class ForestScene : IScene
{
    const int N = SceneContext.Size, PathFrom = 18, PathTo = N - 18, SpawnB = 24;
    const int HillR = 22, HillH = 14, Canyon = 2, MuralW = 14, MuralH = 9, BridgeW = 7, BridgeHalf = 5;
    const int TentW = 7, TentD = 6;

    public Scene Kind => Scene.Forest;

    LocalFrame _f;
    int _pa, _cb, _xb, _hA, _hB, _hY, _campA, _campB, _lA, _lB, _landmark, _crossY;
    double _wig, _ph;

    int Pa(int b) => (int)Math.Round(_pa + _wig * Math.Sin(b / 31.0 + _ph));
    int Cb(int a) => (int)Math.Round(_cb + 5 * Math.Sin(a / 23.0));
    bool InCanyon(int a, int b) => Math.Abs(b - _hB) <= Canyon && Math.Abs(a - _hA) <= HillR + 1;

    public void Shape(SceneContext ctx)
    {
        var rng = ctx.Rng;
        _f = new LocalFrame(rng.NextInt(0, 4));
        _landmark = rng.NextInt(0, 3);
        _pa = rng.NextInt(84, 109);
        _wig = 8 + 8 * rng.Next(); _ph = rng.Next() * 2 * Math.PI;
        _cb = rng.NextInt(72, 88);
        _hB = rng.NextInt(124, 140);
        int side = Pa(_hB) <= N / 2 ? 1 : -1;                    // the hill on the roomier side of the path, the camp and landmark on the other
        _hA = Math.Clamp(Pa(_hB) + side * rng.NextInt(44, 54), 42, N - 42);
        _campB = rng.NextInt(44, 58);
        _campA = Pa(_campB + TentD / 2) - side * rng.NextInt(10, 14) - (side > 0 ? TentW + 6 : 0);
        _lB = rng.NextInt(150, 160);
        _lA = Pa(_lB) - side * rng.NextInt(16, 22);

        var h = new int[N * N];
        for (int z = 0; z < N; z++)
            for (int x = 0; x < N; x++)
                h[z * N + x] = (int)Math.Round(57 + 7 * ctx.Noise.Sample(x, z, 48, 401) + 2 * ctx.Noise.Sample(x, z, 12, 402));

        var pins = Enumerable.Repeat(Slope.NoPin, N * N).ToArray();
        void Pad(int a0, int b0, int wa, int wb, int y)
        {
            for (int b = b0; b < b0 + wb; b++)
                for (int a = a0; a < a0 + wa; a++)
                    if (a >= 0 && b >= 0 && a < N && b < N) pins[_f.I(a, b)] = y;
        }
        int At(int a, int b) => h[_f.I(Math.Clamp(a, 0, N - 1), Math.Clamp(b, 0, N - 1))];
        // the hill's footprint is levelled first, so the canyon floor meets the ground at both mouths
        _hY = At(_hA, _hB);
        for (int b = _hB - HillR - 2; b <= _hB + HillR + 2; b++)
            for (int a = _hA - HillR - 2; a <= _hA + HillR + 2; a++)
                if ((a - _hA) * (a - _hA) + (b - _hB) * (b - _hB) <= (HillR + 2) * (HillR + 2)) Pad(a, b, 1, 1, _hY);
        Pad(_campA - 7, _campB - 3, TentW + 17, TentD + 6, At(_campA + 3, _campB + 3));
        Pad(_lA - 10, _lB - 10, 20, 20, At(_lA, _lB));
        // the path where it crosses the creek, held level so the bridge meets it at both ends
        _xb = Cb(Pa(_cb));
        _crossY = At(Pa(_xb), _xb);
        for (int b = _xb - BridgeHalf - 6; b <= _xb + BridgeHalf + 6; b++)
            Pad(Pa(b) - 3, b, 7, 1, _crossY);
        var s = Slope.Limit(h, pins, N, 2);
        Array.Copy(s, ctx.Surface, s.Length);
        for (int i = 0; i < N * N; i++) ctx.NoCaves[i] = true;

        // the rocky hill: a steep dome on the levelled ground, split by the canyon
        for (int b = _hB - HillR; b <= _hB + HillR; b++)
            for (int a = _hA - HillR; a <= _hA + HillR; a++)
            {
                double d = Math.Sqrt((a - _hA) * (a - _hA) + (b - _hB) * (b - _hB)) / HillR;
                if (d >= 1 || InCanyon(a, b)) continue;
                var (wx, wz) = _f.W(a, b);
                double rough = 0.7 + 0.6 * ctx.Noise.Sample(wx, wz, 6, 403);   // lumpy rock, not a smooth dome
                int add = (int)Math.Round(HillH * (1 - Math.Pow(d, 3)) * rough);
                if (add <= 0) continue;
                int i = _f.I(a, b);
                ctx.Surface[i] += add;
                if (add >= 3) ctx.TopMaterial[i] = Material.Stone;
            }
        for (int b = _hB - Canyon; b <= _hB + Canyon; b++)
            for (int a = _hA - HillR; a <= _hA + HillR; a++) ctx.TopMaterial[_f.I(a, b)] = Material.Stone;

        // the creek: a narrow cut below its lower bank, water one block under it; it sinks away before the map's edge
        for (int a = SceneContext.EdgeBand + 2; a < N - SceneContext.EdgeBand - 2; a++)
        {
            int c = Cb(a), bank = int.MaxValue;
            for (int b = c - 4; b <= c + 4; b++) bank = Math.Min(bank, ctx.Surface[_f.I(a, b)]);
            for (int b = c - 2; b <= c + 2; b++)
            {
                int i = _f.I(a, b);
                ctx.Surface[i] = bank - (Math.Abs(b - c) == 2 ? 2 : 3);
                ctx.WaterTop[i] = bank - 1;
                ctx.TopMaterial[i] = Material.Sand;
            }
        }

        // the forest path: three cells wide, soil, from the start to the landmark
        for (int b = PathFrom; b <= PathTo; b++)
            for (int k = -1; k <= 1; k++)
            {
                int i = _f.I(Pa(b) + k, b);
                if (ctx.WaterTop[i] > 0) continue;
                ctx.Path[i] = true;
                ctx.TopMaterial[i] = Material.Soil;
            }
    }

    public void Build(SceneContext ctx)
    {
        var w = ctx.World;
        uint stone = Block.Solid(ctx.ColorOf(Material.Stone), Material.Stone);
        uint wood = Block.Solid(ctx.ColorOf(Material.Wood), Material.Wood);

        // the bridge over the creek, level with the path on both banks
        int bridgeA = Pa(_xb) - BridgeW / 2;
        var bridge = SceneTools.Place(ctx, "bridge", _f.Origin(bridgeA, _xb - BridgeHalf, BridgeW, 2 * BridgeHalf + 1, _crossY - 1),
            LocalFrame.Along(_f.FacingOf(0, 1)), new PlaceOptions(StretchTo: 2 * BridgeHalf + 1));
        ctx.MarkOld(bridge);

        // the camp: a tent facing the path and a ring of stones round a fire
        int campY = SceneTools.MaxSurface(ctx, _f, _campA, _campB, TentW, TentD);
        bool pathToRight = Pa(_campB) > _campA;
        SceneTools.Place(ctx, "tent", _f.Origin(_campA, _campB, TentW, TentD, campY), LocalFrame.FrontTo(_f.FacingOf(0, -1)));
        int fireA = pathToRight ? _campA + TentW + 2 : _campA - 5, fireB = _campB + 1;
        for (int b = fireB; b < fireB + 3; b++)
            for (int a = fireA; a < fireA + 3; a++)
            {
                var (x, z) = _f.W(a, b);
                bool centre = a == fireA + 1 && b == fireB + 1;
                w.Set(x, ctx.Surface[z * N + x], z, centre ? Block.Solid(0xE07A2E, Material.Wood) : stone);
            }
        ctx.Structures.Add(_f.Box("campfire", fireA, fireB, 3, 3, campY, campY));

        // fallen logs off the path, along either axis
        var rng = ctx.Rng;
        for (int n = 0, tries = 0; n < 9 && tries < 200; tries++)
        {
            bool alongA = rng.Next() < 0.5;
            int a0 = rng.NextInt(24, N - 32), b0 = rng.NextInt(24, N - 32), wa = alongA ? 8 : 2, wb = alongA ? 2 : 8;
            if (Blocked(ctx, a0 - 2, b0 - 2, wa + 4, wb + 4)) continue;
            int y = SceneTools.MinSurface(ctx, _f, a0, b0, wa, wb);
            if (SceneTools.MaxSurface(ctx, _f, a0, b0, wa, wb) - y > 2) continue;
            var log = SceneTools.Place(ctx, "log", _f.Origin(a0, b0, wa, wb, y), LocalFrame.Along(alongA ? _f.FacingOf(1, 0) : _f.FacingOf(0, 1)));
            ctx.MarkOld(log);
            n++;
        }

        Landmark(ctx, stone);

        // a dense wood: trees, bushes, mushrooms; nothing right beside the path, so it stays open
        SceneTools.Scatter(ctx, (x, z, mat, r) =>
        {
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    if (nx >= 0 && nz >= 0 && nx < N && nz < N && ctx.Path[nz * N + nx]) return null;
                }
            if (ctx.WaterTop[z * N + x] > 0) return null;
            float size = (float)(0.7 + 0.6 * ctx.Noise.Hash01(x, z, 81));
            if (mat == Material.Stone) return r < 1.0 / 60 ? new Prop(PropKind.Rock, x, z, size, ctx.ColorOf(Material.Stone)) : null;
            if (mat != Material.Grass) return null;
            if (r < 1.0 / 25) return new Prop(PropKind.Tree, x, z, size + 0.2f, ctx.Colors.Accent);
            if (r is >= 0.5 and < 0.5 + 1.0 / 30) return new Prop(PropKind.Bush, x, z, size * 0.9f, ctx.Colors.Accent);
            if (r is >= 0.7 and < 0.7 + 1.0 / 45) return new Prop(PropKind.Plant, x, z, 0.3f, ctx.Noise.Hash01(x, z, 82) < 0.6 ? 0xC8553Du : 0xE8DCC0u);
            return null;
        }, margin: 1);
    }

    /// <summary>Whether a local box touches the path, water, the hill or another structure.</summary>
    bool Blocked(SceneContext ctx, int a0, int b0, int wa, int wb)
    {
        for (int b = b0; b < b0 + wb; b++)
            for (int a = a0; a < a0 + wa; a++)
            {
                if (a < 0 || b < 0 || a >= N || b >= N) return true;
                int i = _f.I(a, b);
                if (ctx.Path[i] || ctx.WaterTop[i] > 0 || ctx.TopMaterial[i] == Material.Stone) return true;
                var (x, z) = _f.W(a, b);
                foreach (var s in ctx.Structures)
                    if (x >= s.Min.X && x <= s.Max.X && z >= s.Min.Z && z <= s.Max.Z) return true;
            }
        return false;
    }

    void Landmark(SceneContext ctx, uint stone)
    {
        var w = ctx.World;
        int y = SceneTools.MaxSurface(ctx, _f, _lA - 6, _lB - 6, 12, 12);
        switch (_landmark)
        {
            case 0:
            {
                // a giant tree in a ring of mossy stones
                var (x, z) = _f.W(_lA, _lB);
                ctx.Props.Add(new Prop(PropKind.Tree, x, z, 4f, ctx.Colors.Accent));
                for (int b = _lB - 3; b <= _lB + 3; b++)
                    for (int a = _lA - 3; a <= _lA + 3; a++)
                    {
                        int d = Math.Max(Math.Abs(a - _lA), Math.Abs(b - _lB));
                        if (d != 3) continue;
                        var (sx, sz) = _f.W(a, b);
                        w.Set(sx, ctx.Surface[sz * N + sx], sz, stone);
                    }
                ctx.Structures.Add(_f.Box("giant_tree", _lA - 3, _lB - 3, 7, 7, y, y));
                ctx.Landmark = new Landmark("giant_tree", Center(_lA, _lB, y + 14));
                break;
            }
            case 1:
            {
                var cabin = SceneTools.Place(ctx, "ruined_cabin", _f.Origin(_lA - 6, _lB - 5, 12, 10, y), LocalFrame.FrontTo(_f.FacingOf(0, -1)),
                    new PlaceOptions(Missing: 0.2, State: BlockState.Worn));
                ctx.MarkOld(cabin);
                ctx.Landmark = new Landmark("ruined_cabin", Center(_lA, _lB, y + 5));
                break;
            }
            default:
            {
                var tower = SceneTools.Place(ctx, "ruined_tower", _f.Origin(_lA - 3, _lB - 3, 7, 7, y), LocalFrame.FrontTo(_f.FacingOf(0, -1)),
                    new PlaceOptions(Missing: 0.1, State: BlockState.Mossy));
                ctx.MarkOld(tower);
                ctx.Landmark = new Landmark("moss_tower", Center(_lA, _lB, y + 12));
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
        var (sx, sz) = _f.W(Pa(SpawnB), SpawnB);
        var spawn = new BlockPos(sx, ctx.Surface[sz * N + sx], sz);
        // the first view looks up the path, as far along it as the ground lets the eye see
        BlockPos target = default;
        for (int tb = 72; tb >= 40; tb -= 4)
        {
            var (tx, tz) = _f.W(Pa(tb), tb);
            target = new BlockPos(tx, ctx.Surface[tz * N + tx] + 4, tz);
            if (Sight.Clear(ctx.World, (spawn.X + 0.5, spawn.Y + 6.4, spawn.Z + 0.5), (tx + 0.5, target.Y + 0.5, tz + 0.5))) break;
        }
        // the canyon's near wall, its face toward the cleft (+b), out of sight from the path's start
        int floor = _hY;
        var mural = LocalFrame.Spot(_f.W(_hA - MuralW / 2, _hB - Canyon - 1), _f.W(_hA + MuralW / 2 - 1, _hB - Canyon - 1), floor, _f.FacingOf(0, 1), MuralH);
        return new SceneView(spawn, target, new[] { mural });
    }
}
