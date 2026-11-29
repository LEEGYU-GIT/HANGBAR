namespace Hangbar.Core.World.Gen;

/// <summary>
/// Park (v2 part 2 plan Task 9). Gentle lawns inside a ring of paved walkways. From the entrance a straight walk leads
/// to a central plaza with the landmark (a fountain, a gazebo or a statue); a cross walk runs east–west over a pond on
/// a wooden footbridge. Benches and lamps line the ring; a playground and a little restroom building stand inside it.
/// The restroom can be entered; a framed photo hangs in its back storeroom.
/// </summary>
/// <remarks>Local frame: the entrance is at small b; the plaza at (Ca, Cb). The pond sits on the cross walk on one side
/// of the plaza (side s), the restroom on the same side nearer the entrance, the playground on the other.</remarks>
public sealed class ParkScene : IScene
{
    const int N = SceneContext.Size, Ca = 96, Cb = 104, SpawnB = 22, Half = 2, PlazaR = 12, PondR = 10;
    const int RestL = 16, RestD = 16, PlayW = 14, PlayD = 10;

    public Scene Kind => Scene.Park;

    LocalFrame _f;
    int _s, _landmark, _ra, _rb, _pondA, _restA, _restB, _playA, _playB, _plazaY, _pondY, _frontDoor;
    double _wob;
    MuralSpot? _mural;

    (int A, int B) Ring(double t)
    {
        double k = 1 + 0.05 * Math.Sin(3 * t + _wob);
        return ((int)Math.Round(Ca + Math.Cos(t) * _ra * k), (int)Math.Round(Cb + Math.Sin(t) * _rb * k));
    }

    /// <summary>The ring's b on its entrance side at column a.</summary>
    int RingSouth(int a)
    {
        int best = Cb;
        for (int k = 0; k < 1440; k++)
        {
            var (ra, rb) = Ring(k * Math.PI / 720);
            if (ra == a && rb < best) best = rb;
        }
        return best;
    }

    public void Shape(SceneContext ctx)
    {
        var rng = ctx.Rng;
        _f = new LocalFrame(rng.NextInt(0, 4));
        _landmark = rng.NextInt(0, 3);
        _s = rng.Next() < 0.5 ? -1 : 1;
        _ra = rng.NextInt(60, 66); _rb = rng.NextInt(54, 60); _wob = rng.Next() * 2 * Math.PI;
        _pondA = Ca + _s * rng.NextInt(30, 36);
        _restA = Ca + _s * rng.NextInt(32, 40) - RestL / 2;
        _playA = Ca - _s * rng.NextInt(30, 38) - PlayW / 2;

        var h = new int[N * N];
        for (int z = 0; z < N; z++)
            for (int x = 0; x < N; x++)
                h[z * N + x] = (int)Math.Round(57 + 5 * ctx.Noise.Sample(x, z, 56, 501) + ctx.Noise.Sample(x, z, 14, 502));
        int H(int a, int b) => h[_f.I(a, b)];

        var pins = Enumerable.Repeat(Slope.NoPin, N * N).ToArray();
        void Disc(int a0, int b0, int r, int y)
        {
            for (int b = b0 - r; b <= b0 + r; b++)
                for (int a = a0 - r; a <= a0 + r; a++)
                    if ((a - a0) * (a - a0) + (b - b0) * (b - b0) <= r * r) pins[_f.I(a, b)] = y;
        }
        void Box(int a0, int b0, int wa, int wb, int y)
        {
            for (int b = b0; b < b0 + wb; b++)
                for (int a = a0; a < a0 + wa; a++) pins[_f.I(a, b)] = y;
        }
        _plazaY = H(Ca, Cb);
        _pondY = H(_pondA, Cb);
        Disc(Ca, Cb, PlazaR + 2, _plazaY);
        Disc(_pondA, Cb, PondR + 5, _pondY);
        // the entrance walk is a straight even slope from the gate to the plaza, so the first view runs along it
        int spawnY = H(Ca, SpawnB), walkEnd = Cb - PlazaR - 2;
        for (int b = SpawnB - 4; b < walkEnd; b++)
        {
            double t = Math.Clamp((b - SpawnB) / (double)(walkEnd - SpawnB), 0, 1);
            for (int a = Ca - Half - 1; a <= Ca + Half + 1; a++) pins[_f.I(a, b)] = (int)Math.Round(spawnY + (_plazaY - spawnY) * t);
        }
        // inside the ring, clear of it where it curves up toward the sides
        _restB = Enumerable.Range(_restA - 2, RestL + 4).Max(RingSouth) + Half + 4;
        _playB = Enumerable.Range(_playA - 2, PlayW + 4).Max(RingSouth) + Half + 4;
        _frontDoor = _s > 0 ? 2 : RestL - 6;
        Box(_restA - 2, _restB - 3, RestL + 4, RestD + 5, H(_restA + RestL / 2, _restB + RestD / 2));
        Box(_playA - 2, _playB - 2, PlayW + 4, PlayD + 4, H(_playA + PlayW / 2, _playB + PlayD / 2));
        var s = Slope.Limit(h, pins, N, 2);
        Array.Copy(s, ctx.Surface, s.Length);
        for (int i = 0; i < N * N; i++) ctx.NoCaves[i] = true;

        // the pond: a bowl below the levelled ground round it, its water a block under the bank
        for (int b = Cb - PondR; b <= Cb + PondR; b++)
            for (int a = _pondA - PondR; a <= _pondA + PondR; a++)
            {
                double d = Math.Sqrt((a - _pondA) * (a - _pondA) + (b - Cb) * (b - Cb)) / PondR;
                if (d > 1) continue;
                int i = _f.I(a, b);
                ctx.Surface[i] = _pondY - 2 - (int)Math.Round(3 * (1 - d * d));
                ctx.WaterTop[i] = _pondY - 1;
                ctx.TopMaterial[i] = Material.Sand;
            }

        // walkways: the ring, the entrance walk, the cross walk, the plaza, a stub to the restroom door
        void Walk(int a, int b, Material m)
        {
            if (a < 1 || b < 1 || a >= N - 1 || b >= N - 1) return;
            int i = _f.I(a, b);
            if (ctx.WaterTop[i] > 0) return;
            ctx.Path[i] = true;
            ctx.TopMaterial[i] = m;
        }
        for (int k = 0; k < 2880; k++)
        {
            var (a, b) = Ring(k * Math.PI / 1440);
            for (int db = -Half; db <= Half; db++)
                for (int da = -Half; da <= Half; da++)
                    if (da * da + db * db <= Half * Half + 1) Walk(a + da, b + db, Material.Concrete);
        }
        for (int b = SpawnB - 4; b < Cb; b++)
            for (int a = Ca - Half; a <= Ca + Half; a++) Walk(a, b, Material.Concrete);
        int reach = (int)Math.Ceiling(_ra * 1.05) + 2;
        for (int a = Ca - reach; a <= Ca + reach; a++)
            for (int b = Cb - Half; b <= Cb + Half; b++) Walk(a, b, Material.Concrete);
        for (int b = Cb - PlazaR; b <= Cb + PlazaR; b++)
            for (int a = Ca - PlazaR; a <= Ca + PlazaR; a++)
                if ((a - Ca) * (a - Ca) + (b - Cb) * (b - Cb) <= PlazaR * PlazaR) Walk(a, b, Material.Concrete);
        for (int b = RingSouth(_restA + _frontDoor + 2) - 1; b < _restB; b++)
            for (int a = _restA + _frontDoor; a < _restA + _frontDoor + 4; a++) Walk(a, b, Material.Concrete);
        for (int b = _playB - 1; b < _playB + PlayD + 1; b++)
            for (int a = _playA - 1; a < _playA + PlayW + 1; a++)
                if (!ctx.Path[_f.I(a, b)]) ctx.TopMaterial[_f.I(a, b)] = Material.Sand;
    }

    public void Build(SceneContext ctx)
    {
        var w = ctx.World;
        uint stone = Block.Solid(ctx.ColorOf(Material.Stone), Material.Stone);

        // the footbridge over the pond, level with the cross walk at both ends
        int len = 2 * PondR + 7;
        SceneTools.Place(ctx, "footbridge", _f.Origin(_pondA - len / 2, Cb - Half, len, 2 * Half + 1, _pondY - 1),
            LocalFrame.Along(_f.FacingOf(1, 0)), new PlaceOptions(StretchTo: len));

        // the restroom: a washroom at the front, a storeroom behind, no windows. The doors are out of line, and the
        // inner one sits on the far side from the entrance, so a look in from the park slants away from the photo.
        int inner = _s > 0 ? RestL - 6 : 2, muralFrom = _s > 0 ? 3 : RestL - 9;
        var plan = new InteriorPlan(RestL, RestD, Material.Brick,
            new[] { new InteriorRoom("washroom", 1, RestL - 1, 1, 7, Material.Tile), new InteriorRoom("storeroom", 1, RestL - 1, 8, RestD - 1, Material.Concrete) },
            new[] { new InteriorDoor(false, 0, _frontDoor), new InteriorDoor(false, 7, inner) }, Windows: false, Name: "restroom");
        var rest = Interior.Build(ctx, _f, _restA, _restB, plan);
        rest.Furn("sink", RestL / 2 - 1, 2, 0, 1);
        rest.Furn("bookshelf", _s > 0 ? 2 : RestL - 4, 10, _s > 0 ? 1 : -1, 0);
        _mural = rest.Mural(false, RestD - 1, muralFrom, muralFrom + 5, 0, -1, height: 6);

        int playY = SceneTools.MaxSurface(ctx, _f, _playA, _playB, PlayW, PlayD);
        SceneTools.Place(ctx, "playground", _f.Origin(_playA, _playB, PlayW, PlayD, playY), LocalFrame.FrontTo(_f.FacingOf(0, -1)));

        Landmark(ctx, stone);

        // benches outside the ring and lamps inside it, every so often
        for (int k = 0; k < 2880; k += 60)
        {
            double t = k * Math.PI / 1440;
            var (a, b) = Ring(t);
            int ox = (int)Math.Round(Math.Cos(t) * (Half + 2)), oz = (int)Math.Round(Math.Sin(t) * (Half + 2));
            Put(ctx, (k / 60) % 2 == 0 ? PropKind.Bench : PropKind.Lamp, (k / 60) % 2 == 0 ? a + ox : a - ox, (k / 60) % 2 == 0 ? b + oz : b - oz);
        }
        // lawns: scattered trees, bushes and flowers, kept a step off the walkways
        SceneTools.Scatter(ctx, (x, z, mat, r) =>
        {
            for (int dz = -2; dz <= 2; dz++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    if (nx >= 0 && nz >= 0 && nx < N && nz < N && (ctx.Path[nz * N + nx] || ctx.WaterTop[nz * N + nx] > 0)) return null;
                }
            if (mat != Material.Grass) return null;
            float size = (float)(0.8 + 0.5 * ctx.Noise.Hash01(x, z, 91));
            if (r < 1.0 / 70) return new Prop(PropKind.Tree, x, z, size + 0.2f, ctx.Colors.Accent);
            if (r is >= 0.5 and < 0.5 + 1.0 / 90) return new Prop(PropKind.Bush, x, z, size, ctx.Colors.Accent);
            if (r is >= 0.7 and < 0.7 + 1.0 / 25) return new Prop(PropKind.Plant, x, z, 0.4f, ctx.Noise.Hash01(x, z, 92) < 0.5 ? ctx.Colors.Light : ctx.Colors.Accent);
            return null;
        }, margin: 2);
    }

    void Put(SceneContext ctx, PropKind kind, int a, int b)
    {
        if (a < 2 || b < 2 || a >= N - 2 || b >= N - 2) return;
        int i = _f.I(a, b);
        if (ctx.Path[i] || ctx.WaterTop[i] > 0) return;
        var (x, z) = _f.W(a, b);
        foreach (var s in ctx.Structures)
            if (x >= s.Min.X - 1 && x <= s.Max.X + 1 && z >= s.Min.Z - 1 && z <= s.Max.Z + 1) return;
        ctx.Props.Add(new Prop(kind, x, z, 1f, kind == PropKind.Bench ? ctx.ColorOf(Material.Wood) : ctx.ColorOf(Material.Metal)));
    }

    void Landmark(SceneContext ctx, uint stone)
    {
        var w = ctx.World;
        int y = _plazaY;
        void Fill(int a0, int b0, int wa, int wb, int ya, int yb, uint blk)
        {
            for (int b = b0; b < b0 + wb; b++)
                for (int a = a0; a < a0 + wa; a++)
                {
                    var (x, z) = _f.W(a, b);
                    for (int yy = ya; yy <= yb; yy++) w.Set(x, yy, z, blk);
                }
        }
        switch (_landmark)
        {
            case 0:
            {
                // a round basin with a rim, water inside, a column with a bowl spilling at the top
                for (int b = Cb - 6; b <= Cb + 6; b++)
                    for (int a = Ca - 6; a <= Ca + 6; a++)
                    {
                        double d = Math.Sqrt((a - Ca) * (a - Ca) + (b - Cb) * (b - Cb));
                        if (d > 6.4) continue;
                        if (d > 5.2) Fill(a, b, 1, 1, y, y + 1, stone);
                        else { Fill(a, b, 1, 1, y - 1, y - 1, stone); Fill(a, b, 1, 1, y, y, Block.Water); }
                    }
                Fill(Ca - 1, Cb - 1, 2, 2, y, y + 5, stone);
                Fill(Ca - 2, Cb - 2, 4, 4, y + 6, y + 6, stone);
                Fill(Ca - 1, Cb - 1, 2, 2, y + 7, y + 7, Block.Water);
                ctx.Structures.Add(_f.Box("fountain", Ca - 6, Cb - 6, 13, 13, y - 1, y + 7));
                ctx.Landmark = new Landmark("fountain", Center(Ca, Cb, y + 9));
                break;
            }
            case 1:
                SceneTools.Place(ctx, "pavilion", _f.Origin(Ca - 4, Cb - 4, 9, 9, y), Rotation.R0);
                ctx.Landmark = new Landmark("gazebo", Center(Ca, Cb, y + 5));
                break;
            default:
            {
                // a stone figure on a plinth: a stepped base, a body, a head
                uint light = Block.Solid(ctx.Colors.Light, Material.Stone);
                Fill(Ca - 3, Cb - 3, 7, 7, y, y, stone);
                Fill(Ca - 2, Cb - 2, 5, 5, y + 1, y + 3, stone);
                Fill(Ca - 1, Cb - 1, 3, 2, y + 4, y + 10, light);
                Fill(Ca - 2, Cb - 1, 1, 2, y + 7, y + 10, light);
                Fill(Ca + 2, Cb - 1, 1, 2, y + 7, y + 10, light);
                Fill(Ca - 1, Cb - 1, 3, 3, y + 11, y + 13, light);
                ctx.Structures.Add(_f.Box("statue", Ca - 3, Cb - 3, 7, 7, y, y + 13));
                ctx.Landmark = new Landmark("statue", Center(Ca, Cb - 3, y + 9));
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
        var (sx, sz) = _f.W(Ca, SpawnB);
        var spawn = new BlockPos(sx, ctx.Surface[sz * N + sx], sz);
        return new SceneView(spawn, ctx.Landmark!.Center, _mural is { } m ? new[] { m } : Array.Empty<MuralSpot>());
    }
}
