namespace Hangbar.Core.World.Gen;

/// <summary>
/// River or lake (v2 part 2 plan Task 7). By seed, a river winds across the map or a lake fills its middle round an
/// island. Water stands to y 56; the bed sinks up to six blocks below it; banks rise from it in steps of two. A stone
/// bridge crosses the river (or reaches the island), dirt paths run along the banks so both sides are reached without a
/// jump, a little dock reaches into the water, reeds grow at the edge. The landmark is a water mill, a waterfall off a
/// cliff on the far bank, or a pavilion on the island. The mural hides on a rock outcrop's far face across the water.
/// </summary>
/// <remarks>Local frame: the river runs along a (centre b = C(a)); the lake sits round (LakeA, LakeB). The start is
/// always on the small-b side, the mural on the large-b side.</remarks>
public sealed class RiverLakeScene : IScene
{
    const int N = SceneContext.Size, Level = 57, BridgeW = 7, OutW = 20, OutD = 4, OutRise = 12, IslandR = 9;
    const int LakeA = 96, LakeB = 92, MillL = 12, MillW = 10;

    public Scene Kind => Scene.RiverLake;

    LocalFrame _f;
    bool _lake;
    int _landmark, _half, _aB, _oA, _oB, _oY, _mA, _mB, _deckY, _fallA, _bridgeB0, _bridgeLen;
    double _amp, _waves, _phase, _lakeR;
    bool[] _water = new bool[N * N];
    readonly List<(int A, int B)> _starts = new();

    int C(int a) => (int)Math.Round(96 + _amp * Math.Sin(2 * Math.PI * _waves * a / N + _phase));
    double LakeRadius(SceneContext ctx, double angle) =>
        _lakeR + 6 * (ctx.Noise.Sample(Math.Cos(angle) * 20 + 50, Math.Sin(angle) * 20 + 50, 10, 311) - 0.5);
    bool Wet(int a, int b) => a >= 0 && b >= 0 && a < N && b < N && _water[_f.I(a, b)];

    /// <summary>The first water cell met walking +b up column a (the near shore); N when the column is dry.</summary>
    int Shore(int a)
    {
        for (int b = 0; b < N; b++)
            if (Wet(a, b)) return b;
        return N;
    }

    /// <summary>The last water cell of the stretch that starts at <paramref name="from"/> (the far shore).</summary>
    int FarShore(int a, int from)
    {
        int b = from;
        while (b + 1 < N && Wet(a, b + 1)) b++;
        return b;
    }

    public void Shape(SceneContext ctx)
    {
        var rng = ctx.Rng;
        _f = new LocalFrame(rng.NextInt(0, 4));
        _lake = rng.Next() < 0.5;
        _landmark = _lake ? (rng.Next() < 0.5 ? 0 : 2) : rng.NextInt(0, 2); // 0 water mill, 1 waterfall, 2 island pavilion
        _amp = 8 + 10 * rng.Next(); _waves = 0.5 + 0.5 * rng.Next(); _phase = rng.Next() * 2 * Math.PI;
        _half = rng.NextInt(16, 21);
        _lakeR = rng.NextInt(46, 52);
        _aB = _lake ? LakeA - BridgeW / 2 : rng.NextInt(84, 104);
        bool millRight = rng.Next() < 0.5;
        _mA = _lake ? LakeA + (millRight ? 1 : -1) * rng.NextInt(24, 32) - MillW / 2 : _aB + (millRight ? 1 : -1) * rng.NextInt(26, 36);
        _fallA = _aB + (millRight ? -1 : 1) * rng.NextInt(40, 50);
        // the outcrop stands off to one side of the bridge, clear of its far approach
        _oA = rng.Next() < 0.5 ? _aB - OutW - rng.NextInt(8, 16) : _aB + BridgeW + rng.NextInt(8, 16);
        _water = new bool[N * N];

        var h = new int[N * N];
        for (int z = 0; z < N; z++)
            for (int x = 0; x < N; x++)
                h[z * N + x] = (int)Math.Round(Level + 2 + 6 * ctx.Noise.Sample(x, z, 64, 301) + 2 * ctx.Noise.Sample(x, z, 16, 302));
        var pins = Enumerable.Repeat(Slope.NoPin, N * N).ToArray();

        if (!_lake)
        {
            for (int a = 0; a < N; a++)
                for (int b = C(a) - _half; b < C(a) + _half; b++)
                {
                    double d = Math.Abs(b + 0.5 - C(a)) / _half;
                    int i = _f.I(a, b);
                    _water[i] = true;
                    pins[i] = Level - 1 - (int)Math.Round(5 * (1 - d * d));
                }
            _deckY = Level + 1;
        }
        else
        {
            for (int b = 0; b < N; b++)
                for (int a = 0; a < N; a++)
                {
                    double da = a - LakeA, db = b - LakeB, r = Math.Sqrt(da * da + db * db);
                    double R = LakeRadius(ctx, Math.Atan2(db, da));
                    int i = _f.I(a, b);
                    if (r < IslandR) { pins[i] = Level + 1; continue; }           // the island, one step above the water
                    if (r >= R) continue;
                    double d = (r - IslandR) / (R - IslandR), depth = Math.Clamp(Math.Min(d, 1 - d) * 2, 0, 1);
                    _water[i] = true;
                    pins[i] = Level - 1 - (int)Math.Round(6 * depth);
                }
            _deckY = Level;
        }

        // the bridge spans the water under its whole width, three cells onto land at each end
        int near = N, far = 0;
        for (int a = _aB; a < _aB + BridgeW; a++)
        {
            int s = Shore(a);
            near = Math.Min(near, s);
            far = Math.Max(far, _lake ? LakeB - IslandR + 1 : FarShore(a, s));
        }
        _bridgeB0 = near - 3;
        _bridgeLen = (_lake ? far + 3 : far + 4) - _bridgeB0;

        // its approaches stand at walking height on both banks, kept two cells off the water so the slope fits
        bool NearWater(int a, int b)
        {
            for (int db = -2; db <= 2; db++)
                for (int da = -2; da <= 2; da++)
                    if (Wet(a + da, b + db)) return true;
            return false;
        }
        for (int b = _bridgeB0 - 8; b < _bridgeB0 + _bridgeLen + 8; b++)
            for (int a = _aB - 1; a <= _aB + BridgeW; a++)
            {
                if (a < 0 || b < 0 || a >= N || b >= N || NearWater(a, b)) continue;
                if (_lake && b >= LakeB - IslandR) continue; // the island is pinned already
                pins[_f.I(a, b)] = _deckY + 1;
            }

        // the mill's plot on the near bank, two cells short of the water; the outcrop's foot on the far side
        if (_landmark == 0)
        {
            int s = int.MaxValue;
            for (int a = _mA; a < _mA + MillW; a++) s = Math.Min(s, Shore(a));
            _mB = s - MillL;
            for (int b = _mB; b < s - 2; b++)
                for (int a = _mA; a < _mA + MillW; a++)
                    if (!NearWater(a, b)) pins[_f.I(a, b)] = Level + 1;
        }
        int farEdge = 0;
        for (int a = _oA - 2; a < _oA + OutW + 2; a++)
            for (int b = N - 1; b > 0; b--)
                if (Wet(a, b)) { farEdge = Math.Max(farEdge, b); break; }
        _oB = Math.Min(farEdge + 12, N - SceneContext.EdgeBand - OutD - 3);
        int oy = h[_f.I(_oA + OutW / 2, _oB + OutD + 1)];
        for (int b = _oB - 2; b < _oB + OutD + 4; b++)
            for (int a = _oA - 2; a < _oA + OutW + 2; a++)
                if (!NearWater(a, b)) pins[_f.I(a, b)] = oy;

        var surface = Slope.Limit(h, pins, N, 2);
        Array.Copy(surface, ctx.Surface, surface.Length);
        for (int i = 0; i < N * N; i++)
        {
            ctx.NoCaves[i] = true;
            if (!_water[i]) continue;
            ctx.WaterTop[i] = Level;
            ctx.TopMaterial[i] = Material.Sand;
        }

        // the outcrop stands up after the slope limit: a cliff, its far face the mural wall
        _oY = ctx.Surface[_f.I(_oA + OutW / 2, _oB + OutD + 1)];
        for (int b = _oB; b < _oB + OutD; b++)
            for (int a = _oA; a < _oA + OutW; a++)
            {
                int i = _f.I(a, b);
                ctx.Surface[i] = _oY + OutRise;
                ctx.TopMaterial[i] = Material.Stone;
            }

        // dirt paths: along both banks (round the lake), over the bridge's approaches, and up to the outcrop's foot
        void PathCell(int a, int b)
        {
            if (a < 1 || b < 1 || a >= N - 1 || b >= N - 1) return;
            int i = _f.I(a, b);
            if (_water[i] || (b >= _oB - 1 && b <= _oB + OutD && a >= _oA - 1 && a <= _oA + OutW)) return;
            ctx.Path[i] = true;
            ctx.TopMaterial[i] = Material.Soil;
        }
        _starts.Clear();
        if (!_lake)
        {
            for (int a = 4; a < N - 4; a++)
                for (int k = -1; k <= 1; k++)
                {
                    PathCell(a, C(a) - _half - 7 + k);
                    PathCell(a, C(a) + _half + 6 + k);
                }
            foreach (int a in new[] { _aB - 40, _aB - 30, _aB + BridgeW + 30, _aB + BridgeW + 40, _aB - 20, _aB + BridgeW + 20 })
                if (a > 24 && a < N - 24) _starts.Add((a, C(a) - _half - 7));
        }
        else
            for (int k = 0; k < 720; k++)
            {
                double t = k * Math.PI / 360, R = LakeRadius(ctx, t) + 7;
                int a = LakeA + (int)Math.Round(Math.Cos(t) * R), b = LakeB + (int)Math.Round(Math.Sin(t) * R);
                for (int d = -1; d <= 1; d++) { PathCell(a + d, b); PathCell(a, b + d); }
                double off = Math.Abs(t - 1.5 * Math.PI);
                if (k % 20 == 0 && off is > 0.45 and < 1.1 && b > SceneContext.EdgeBand + 4) _starts.Add((a, b));
            }
        for (int b = _bridgeB0 - 8; b < _bridgeB0 + _bridgeLen + 8; b++)
            for (int a = _aB; a < _aB + BridgeW; a++) PathCell(a, b);
        for (int b = _oB - 6; b < _oB + OutD + 3; b++)
            for (int a = _oA - 4; a <= _oA - 2; a++) PathCell(a, b);
    }

    public void Build(SceneContext ctx)
    {
        var w = ctx.World;
        uint stone = Block.Solid(ctx.ColorOf(Material.Stone), Material.Stone);
        var bridge = SceneTools.Place(ctx, "bridge", _f.Origin(_aB, _bridgeB0, BridgeW, _bridgeLen, _deckY), LocalFrame.Along(_f.FacingOf(0, 1)),
            new PlaceOptions(StretchTo: _bridgeLen));
        ctx.MarkOld(bridge);

        // a small wooden dock on the near side, away from the bridge
        int dA = _landmark == 0 && _mA > _aB ? _aB - 18 : _aB + BridgeW + 12;
        int dB = Enumerable.Range(dA, 4).Min(Shore) - 2;
        if (dB > 0 && dB < N - 10)
            SceneTools.Place(ctx, "pier_deck", _f.Origin(dA, dB, 4, 10, Level), LocalFrame.Along(_f.FacingOf(0, 1)), new PlaceOptions(StretchTo: 10));

        switch (_landmark)
        {
            case 0:
            {
                // the mill on the near bank, its wheel in the water
                int y = Level + 1;
                for (int b = _mB; b < _mB + MillL; b++)
                    for (int a = _mA; a < _mA + MillW; a++)
                    {
                        if (Wet(a, b)) continue;
                        var (x, z) = _f.W(a, b);
                        SceneTools.Support(w, x, z, 1, 1, y, stone);
                    }
                SceneTools.Place(ctx, "watermill", _f.Origin(_mA, _mB, MillW, MillL + 2, y), LocalFrame.Along(_f.FacingOf(0, 1)));
                ctx.Landmark = new Landmark("watermill", Center(_mA + MillW / 2, _mB + MillL / 2, y + 8));
                break;
            }
            case 1:
            {
                // a cliff on the far bank with a sheet of water falling from its notch into the river
                int top = Level + 13, a0 = _fallA - 6;
                for (int a = a0; a < a0 + 12; a++)
                {
                    int edge = FarShore(a, Shore(a)) + 1;
                    for (int b = edge; b < edge + 5; b++)
                    {
                        var (x, z) = _f.W(a, b);
                        bool notch = a >= a0 + 4 && a < a0 + 8 && b == edge;
                        for (int yy = ctx.Surface[_f.I(a, b)] - 1; yy < top - (notch ? 1 : 0); yy++) w.Set(x, yy, z, stone);
                    }
                    if (a >= a0 + 4 && a < a0 + 8)
                    {
                        var (x, z) = _f.W(a, edge - 1);
                        for (int yy = Level; yy < top - 1; yy++) w.Set(x, yy, z, Block.Water);
                    }
                }
                int mid = FarShore(_fallA, Shore(_fallA)) + 1;
                ctx.Structures.Add(_f.Box("waterfall", a0, mid - 1, 12, 6, Level - 2, top));
                ctx.Landmark = new Landmark("waterfall", Center(_fallA, mid, top - 4));
                break;
            }
            default:
                SceneTools.Place(ctx, "pavilion", _f.Origin(LakeA - 4, LakeB - 4, 9, 9, Level + 1), Rotation.R0);
                ctx.Landmark = new Landmark("island_pavilion", Center(LakeA, LakeB, Level + 8));
                break;
        }
        if (_lake && _landmark != 2)
        {
            var (x, z) = _f.W(LakeA, LakeB);
            ctx.Props.Add(new Prop(PropKind.Tree, x, z, 2.5f, ctx.Colors.Accent));
        }

        // reeds at the water's edge, trees and bushes further up the banks
        SceneTools.Scatter(ctx, (x, z, mat, r) =>
        {
            if (mat == Material.Water) return null;
            bool shore = false;
            for (int dz = -2; dz <= 2 && !shore; dz++)
                for (int dx = -2; dx <= 2 && !shore; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    shore = nx >= 0 && nz >= 0 && nx < N && nz < N && _water[nz * N + nx];
                }
            float size = (float)(0.6 + 0.5 * ctx.Noise.Hash01(x, z, 78));
            if (shore && r < 1.0 / 5) return new Prop(PropKind.Plant, x, z, size * 0.7f, 0x7A8F3C);
            if (shore) return null;
            if (mat == Material.Grass && r is >= 0.5 and < 0.5 + 1.0 / 70) return new Prop(PropKind.Tree, x, z, size + 0.3f, ctx.Colors.Accent);
            if (mat == Material.Grass && r is >= 0.7 and < 0.7 + 1.0 / 120) return new Prop(PropKind.Bush, x, z, size, ctx.Colors.Accent);
            return null;
        }, margin: 2);
    }

    BlockPos Center(int a, int b, int y)
    {
        var (x, z) = _f.W(a, b);
        return new BlockPos(x, y, z);
    }

    public SceneView View(SceneContext ctx)
    {
        var target = Center(_aB + BridgeW / 2, _bridgeB0 + _bridgeLen / 2, _deckY + 4);
        // the start: the first bank-path spot that sees the bridge's middle
        BlockPos At((int A, int B) s)
        {
            var (x, z) = _f.W(s.A, s.B);
            return new BlockPos(x, ctx.Surface[z * N + x], z);
        }
        var spawn = At(_starts[0]);
        foreach (var s in _starts)
        {
            var p = At(s);
            if (!Walkability.IsStandable(ctx.World, p.X, p.Y, p.Z)) continue;
            if (Sight.Clear(ctx.World, (p.X + 0.5, p.Y + 6.4, p.Z + 0.5), (target.X + 0.5, target.Y + 0.5, target.Z + 0.5))) { spawn = p; break; }
        }
        var mural = LocalFrame.Spot(_f.W(_oA + 2, _oB + OutD - 1), _f.W(_oA + OutW - 3, _oB + OutD - 1), _oY, _f.FacingOf(0, 1), OutRise - 2);
        return new SceneView(spawn, target, new[] { mural });
    }
}
