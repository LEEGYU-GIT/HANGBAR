namespace Hangbar.Core.World.Gen;

/// <summary>
/// Train station (v2 part 2 plan Task 16). Flat ground; four tracks run the length of the map on ballast. A side
/// platform along the station building and an island platform between the second and third tracks stand a metre
/// above the rails, under canopies. A footbridge links them: a straight stair up from each platform and a railed deck
/// over the tracks. The station building opens onto the first platform; its waiting hall can be entered and its
/// office holds a framed photo. On the street side a bus stop waits by the road. The landmark is a clock tower on the
/// station roof, a signal gantry over the tracks, or a train parked on the far track. The first view looks from the
/// island platform along the tracks as they run away.
/// </summary>
/// <remarks>Local frame: the tracks run along a; b rises from the street (small b) to the far track.</remarks>
public sealed class TrainStationScene : IScene
{
    const int N = SceneContext.Size, Ground = 57, Deck = 4, Plat = Ground + Deck, Edge = SceneContext.EdgeBand;
    const int StationB = 48, StationL = 48, StationD = 20, HallP = 36;
    const int P1From = 68, P1To = 80, P2From = 104, P2To = 116;
    const int Rise = 15, BridgeW = 6, Stair1B = 72, Stair2B = 107, StairW = 6;
    static readonly (int From, int To)[] Tracks = { (80, 92), (92, 104), (116, 128), (128, 140) };

    public Scene Kind => Scene.TrainStation;

    LocalFrame _f;
    int _landmark;
    int StationA, StairA;          // by seed: where the station stands along the tracks, where the footbridge climbs
    int BridgeA => StairA + Rise;
    RoadInfo _road = null!;
    MuralSpot? _mural;

    public void Shape(SceneContext ctx)
    {
        var rng = ctx.Rng;
        _f = new LocalFrame(rng.NextInt(0, 4));
        _landmark = rng.NextInt(0, 3);
        StationA = rng.NextInt(70, 127);
        StairA = rng.NextInt(36, 129);
        Array.Fill(ctx.Surface, Ground);
        for (int i = 0; i < N * N; i++) { ctx.NoCaves[i] = true; ctx.TopMaterial[i] = Material.Grass; }
        _road = Streets.Road(ctx, _f, 0, N, 22, 2, 6);
        void Area(int a0, int a1, int b0, int b1, int surface, Material m, bool path)
        {
            for (int b = b0; b < b1; b++)
                for (int a = a0; a < a1; a++)
                {
                    int i = _f.I(a, b);
                    ctx.Surface[i] = surface;
                    ctx.TopMaterial[i] = m;
                    ctx.Path[i] = path;
                }
        }
        // the forecourt, the station's plot and the platforms stand a metre up; the tracks lie on ballast
        Area(Edge, N - Edge, _road.SidewalkTo, StationB - 4, Ground, Material.Stone, true);
        Area(StationA, StationA + StationL, StationB, StationB + StationD, Plat, Material.Concrete, false);
        Area(Edge, N - Edge, P1From, P1To, Plat, Material.Concrete, true);
        Area(Edge, N - Edge, P2From, P2To, Plat, Material.Concrete, true);
        foreach (var (t0, t1) in Tracks) Area(0, N, t0, t1, Ground, Material.Stone, false);
        // four steps up from the forecourt to the station's front door
        for (int k = 0; k < Deck; k++)
            for (int a = StationA + 18; a < StationA + 30; a++)
            {
                int i = _f.I(a, StationB - Deck + k);
                ctx.Surface[i] = Ground + k + 1;
                ctx.TopMaterial[i] = Material.Stone;
                ctx.Path[i] = true;
                ctx.Stairs[i] = true;
            }
    }

    void Fill(VoxelWorld w, int a0, int a1, int b0, int b1, int y0, int y1, uint blk)
    {
        for (int b = b0; b < b1; b++)
            for (int a = a0; a < a1; a++)
            {
                var (x, z) = _f.W(a, b);
                for (int y = y0; y <= y1; y++) w.Set(x, y, z, blk);
            }
    }

    public void Build(SceneContext ctx)
    {
        var w = ctx.World;
        uint rail = Block.Solid(0x7A7F85, Material.Metal), sleeper = Block.Solid(ctx.ColorOf(Material.Wood), Material.Wood);
        uint metal = Block.Solid(ctx.ColorOf(Material.Metal), Material.Metal), concrete = Block.Solid(ctx.ColorOf(Material.Concrete), Material.Concrete);

        // tracks: sleepers in the ballast, two rails on top
        foreach (var (t0, t1) in Tracks)
        {
            for (int a = 0; a < N; a += 3) Fill(w, a, a + 1, t0 + 2, t1 - 2, Ground - 1, Ground - 1, sleeper);
            int mid = (t0 + t1) / 2;
            Fill(w, 0, N, mid - 3, mid - 2, Ground, Ground, rail);
            Fill(w, 0, N, mid + 2, mid + 3, Ground, Ground, rail);
            ctx.Structures.Add(_f.Box("track", 0, t0, N, t1 - t0, Ground - 1, Ground));
        }
        foreach (var (p0, p1) in new[] { (P1From, P1To), (P2From, P2To) })
        {
            ctx.Structures.Add(_f.Box("platform", Edge, p0, N - 2 * Edge, p1 - p0, Plat - 1, Plat - 1));
            // a yellow line along the platform's track edges
            uint line = Block.Solid(0xE8C440, Material.Tile);
            foreach (var (t0, t1) in Tracks)
            {
                if (t1 == p0) Fill(w, Edge, N - Edge, p0 + 1, p0 + 2, Plat - 1, Plat - 1, line);
                if (t0 == p1) Fill(w, Edge, N - Edge, p1 - 2, p1 - 1, Plat - 1, Plat - 1, line);
            }
            // canopies over the platforms, clear of the footbridge stairs
            foreach (var (c0, c1) in new[] { (24, StairA - 4), (BridgeA + BridgeW + 4, 168) })
                if (c1 - c0 >= 16)
                    SceneTools.Place(ctx, "platform_canopy", _f.Origin(c0, (p0 + p1) / 2 - 5, c1 - c0, 10, Plat), LocalFrame.Along(_f.FacingOf(1, 0)),
                    new PlaceOptions(StretchTo: c1 - c0));
        }

        Footbridge(ctx, metal, concrete);
        Station(ctx);
        // the bus stop on the road's far sidewalk, facing the road
        SceneTools.Place(ctx, "bus_stop", _f.Origin(StationA - 30, _road.SidewalkTo - 5, 12, 5, Ground + 1), LocalFrame.FrontTo(_f.FacingOf(0, -1)));
        // and the road's near sidewalk is the bus platform: a kerb line of stone where the buses pull in
        Fill(w, StationA - 40, StationA - 6, _road.CarriageTo, _road.CarriageTo + 1, Ground, Ground, Block.Solid(ctx.ColorOf(Material.Stone), Material.Stone));
        Landmark(ctx, metal);
        // lamps along the platforms
        foreach (int b in new[] { P1From + 2, P2To - 3 })
            for (int a = Edge + 8; a < N - Edge - 4; a += 20)
            {
                if (a >= StairA - 2 && a < BridgeA + BridgeW + 2) continue;
                var (x, z) = _f.W(a, b);
                if (w.Get(x, Plat, z) != Block.Air) continue;
                ctx.Props.Add(new Prop(PropKind.Lamp, x, z, 1f, ctx.ColorOf(Material.Metal), Plat));
            }
        SceneTools.Scatter(ctx, (x, z, mat, r) =>
        {
            if (mat != Material.Grass) return null;
            if (r < 1.0 / 90) return new Prop(PropKind.Tree, x, z, (float)(0.9 + 0.4 * ctx.Noise.Hash01(x, z, 101)), ctx.Colors.Accent);
            if (r is >= 0.5 and < 0.5 + 1.0 / 80) return new Prop(PropKind.Bush, x, z, 0.8f, ctx.Colors.Accent);
            return null;
        }, margin: 3);
    }

    /// <summary>
    /// A straight stair (fifteen steps of one block) climbs +a on each platform to a deck four blocks above the tallest
    /// train; the deck spans both platforms over the first two tracks, railed on both sides.
    /// </summary>
    void Footbridge(SceneContext ctx, uint metal, uint concrete)
    {
        var w = ctx.World;
        int top = Plat + Rise;                                              // standing height on the deck
        uint tread = Block.Solid(ctx.Colors.Light, Material.Concrete);
        foreach (int s in new[] { Stair1B, Stair2B })
        {
            for (int k = 1; k <= Rise; k++)
                Fill(w, StairA + k - 1, StairA + k, s, s + StairW, Plat, Plat + k - 1, k == Rise ? tread : concrete);
            foreach (int b in new[] { s - 1, s + StairW })
                for (int k = 1; k <= Rise; k++) Fill(w, StairA + k - 1, StairA + k, b, b + 1, Plat + k, Plat + k + 2, metal);
            for (int b = s; b < s + StairW; b++)
                for (int a = StairA; a < StairA + Rise; a++) ctx.Stairs[_f.I(a, b)] = true;
        }
        int d0 = Stair1B, d1 = Stair2B + StairW;
        Fill(w, BridgeA - 1, BridgeA + BridgeW, d0, d1, top - 1, top - 1, tread);
        for (int b = d0; b < d1; b++)
            for (int a = BridgeA - 1; a < BridgeA + BridgeW; a++) ctx.Stairs[_f.I(a, b)] = true;
        // rails: the far side all along, the near side where no stair arrives, and both ends
        Fill(w, BridgeA + BridgeW, BridgeA + BridgeW + 1, d0 - 1, d1 + 1, top, top + 3, metal);
        Fill(w, BridgeA - 2, BridgeA - 1, Stair1B + StairW, Stair2B, top, top + 3, metal);
        Fill(w, BridgeA - 2, BridgeA + BridgeW + 1, d0 - 1, d0, top, top + 3, metal);
        Fill(w, BridgeA - 2, BridgeA + BridgeW + 1, d1, d1 + 1, top, top + 3, metal);
        // piers on the platforms carry the deck
        foreach (int b in new[] { Stair1B + 2, Stair2B + 2 })
            Fill(w, BridgeA + 1, BridgeA + BridgeW - 1, b, b + 2, Plat, top - 2, concrete);
        ctx.Structures.Add(_f.Box("footbridge_deck", BridgeA - 1, d0, BridgeW + 1, d1 - d0, top - 1, top + 3));
    }

    /// <summary>The station: a waiting hall onto both the forecourt and the first platform, the office beside it.</summary>
    void Station(SceneContext ctx)
    {
        var plan = new InteriorPlan(StationL, StationD, Material.Brick,
            new[]
            {
                new InteriorRoom("waiting_hall", 1, HallP, 1, StationD - 1, Material.Tile),
                new InteriorRoom("station_office", HallP + 1, StationL - 1, 1, StationD - 1, Material.Wood),
            },
            new[] { new InteriorDoor(false, 0, 22), new InteriorDoor(false, StationD - 1, 14), new InteriorDoor(true, HallP, 4) }, Name: "station");
        var st = Interior.Build(ctx, _f, StationA, StationB, plan);
        foreach (int p in new[] { 4, 26 })
            foreach (int q in new[] { 3, 9 }) st.Furn("sofa", p, q, 0, 1);
        st.Furn("counter", HallP - 13, StationD - 5, 0, -1);
        st.Thing(PropKind.Plant, 2, 2, 0, 1f, ctx.Colors.Accent);
        st.Furn("desk", HallP + 3, 8, 0, 1);
        st.Furn("chair", HallP + 4, 12, 0, -1);
        st.Furn("bookshelf", HallP + 2, StationD - 3, 0, -1);
        // the photo on the office's outer end wall, facing into the room; that stretch of wall has no window
        uint brick = Block.Solid(ctx.ColorOf(Material.Brick), Material.Brick);
        for (int q = 1; q < StationD - 1; q++)
            for (int y = st.Floor; y < st.Floor + 11; y++) st.Set(StationL - 1, y, q, brick);
        _mural = st.Mural(true, StationL - 1, 5, 14, -1, 0, height: 7);
    }

    void Landmark(SceneContext ctx, uint metal)
    {
        var w = ctx.World;
        switch (_landmark)
        {
            case 0:
            {
                // a clock tower on the station roof, over the front door
                int roof = Plat + Interior.Ceiling, a0 = StationA + 20;
                uint brick = Block.Solid(ctx.ColorOf(Material.Brick), Material.Brick), face = Block.Solid(ctx.Colors.Light, Material.Tile);
                Fill(w, a0, a0 + 8, StationB + 2, StationB + 10, roof + 1, roof + 22, brick);
                Fill(w, a0 + 2, a0 + 6, StationB + 1, StationB + 2, roof + 14, roof + 19, face);
                Fill(w, a0 + 1, a0 + 7, StationB + 3, StationB + 9, roof + 23, roof + 26, metal);
                ctx.Structures.Add(_f.Box("station_clock", a0, StationB + 1, 8, 9, roof + 1, roof + 26));
                ctx.Landmark = new Landmark("station_clock", Center(a0 + 4, StationB + 6, roof + 16));
                break;
            }
            case 1:
            {
                // a signal gantry over all four tracks, a light above each
                int a0 = 150, top = Ground + 20;
                foreach (int b in new[] { Tracks[0].From - 1, Tracks[^1].To })
                    Fill(w, a0, a0 + 2, b, b + 1, Ground, top, metal);
                Fill(w, a0, a0 + 2, Tracks[0].From - 1, Tracks[^1].To + 1, top + 1, top + 2, metal);
                foreach (var (t0, t1) in Tracks)
                {
                    Fill(w, a0, a0 + 2, (t0 + t1) / 2 - 1, (t0 + t1) / 2 + 1, top - 3, top, Block.Solid(0x202020, Material.Metal));
                    Fill(w, a0 - 1, a0, (t0 + t1) / 2 - 1, (t0 + t1) / 2 + 1, top - 2, top - 2, Block.Solid(0x50D070, Material.Glass));
                }
                ctx.Structures.Add(_f.Box("signal_gantry", a0, Tracks[0].From - 1, 2, Tracks[^1].To - Tracks[0].From + 2, Ground, top + 2));
                ctx.Landmark = new Landmark("signal_gantry", Center(a0, (Tracks[0].From + Tracks[^1].To) / 2, top));
                break;
            }
            default:
            {
                // a train of three cars standing on the far track
                var (t0, t1) = Tracks[^1];
                for (int k = 0; k < 3; k++)
                    SceneTools.Place(ctx, "subway_car", _f.Origin(60 + 42 * k, t0 + 1, 40, 10, Ground + 1), LocalFrame.Along(_f.FacingOf(1, 0)));
                ctx.Landmark = new Landmark("parked_train", Center(122, t0 - 1, Ground + 8));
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
        // from the island platform's west end, along the tracks
        var (sx, sz) = _f.W(Edge + 6, P2From + 2);
        var spawn = new BlockPos(sx, Plat, sz);
        var target = Center(N - Edge - 6, (Tracks[1].From + Tracks[1].To) / 2, Plat + 2);
        return new SceneView(spawn, target, _mural is { } m ? new[] { m } : Array.Empty<MuralSpot>());
    }
}
