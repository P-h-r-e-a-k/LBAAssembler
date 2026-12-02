using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Golum's throne room (the user, 2026-11-30: "Golum sat in a redesigned back room. Massive throne surrounded by gold zilitos piled
// everywhere"; 2026-12-01: the throne room replaces the Casino's jackpot room): Golum, the owner of Otringal's Casino -- the Casino
// Gloum -- in the Casino's upstairs room, scene 133 (the wheel of fortune's terrace, up the stairs behind the Casino's left arch). The
// build's side; where each goes and what he says is RaceTrackStory.Golum.cs.
//   - The throne: massive, gilt and red velvet, its high carved back under a crowned crest, its arms ending in gilt scrolls, on a stepped
//     dais of the dark violet marble with a velvet footstool; a canopy over it -- gilt posts, a scalloped velvet pelmet, a pleated velvet
//     cloth of state behind. Against the room's west wall, facing east -- down the way Twinsen comes in from the Casino's stairs. Each
//     piece a body of its own, so the game draws Golum between them as he sits: the canopy, the back, the seat with the far arm and the
//     dais before him, the near arm (on the room's +z, the camera's side) after him (SORT.CPP sorts a room's actors by their boxes:
//     each piece's box apart from his).
//   - Gold zlitos piled everywhere: heaps of coins (a mound of coin-sized facets in the gold ramp's shades, coins strewn over it at all
//     angles, stacks at its foot, a few jewels and a goblet), stacks, coins spilled on the floor, two chests overflowing, a velvet runner
//     from the dais down the room.
//   - Golum himself: the jackpot room's own grey gloom (entity 206, its body 0: BODY.HQR 297, a crocodile in a tailcoat) made the boss --
//     a fifth bigger, his tailcoat plum, a gilt crown on his head, a cigar in his jaws, a gold watch chain across his belly and gold at his
//     wrists, his cosh gone, his tail gone behind the throne -- as entity 206's body GolumBody; sitting (GolumSit) and
//     talking as he sits (GolumTalk, his jaw working), entity 206's animations, made bone by bone from its standing as the bowling
//     alley's poker players are (CitadelSpanking.Frame).
// Every prop body stands on the floor at its origin and is placed at beta 0, its boxes in the room's axes (the engine never turns a box);
// the throne's pieces are modelled round one origin facing +z (their "local" frame below: the throne's left, the near side, at -x) and
// turned ThroneBeta -- a quarter, to face +x -- in their bodies, their boxes with them; the chests likewise. Golum himself is placed at
// ThroneBeta, his box turned for it.
internal static class GolumProps
{
    public const int Dais = 1, ThroneSeat = 2, ThroneNearArm = 3, ThroneBack = 4, Canopy = 5, Runner = 6,
                     HeapLarge = 7, HeapLarge2 = 8, HeapLarge3 = 9, HeapMedium = 10, HeapMedium2 = 11, HeapMedium3 = 12, HeapSmall = 13, HeapSmall2 = 14,
                     Stacks = 15, Stacks2 = 16, Spill = 17, Spill2 = 18, ChestSouth = 19, ChestEast = 20;
    // the throne faces +x: its pieces' bodies turned so (as an actor's beta turns them: 1024 a quarter, +z to +x)
    public const int ThroneBeta = 1024;

    // ---- the throne's measures (its origin on the room's floor) -------------------------------------------------------------------
    // the dais: its low step and its top, how far each reaches (x either side; z back and front)
    public const float DaisLow = 200, DaisTop = 400, LowHalf = 1400, TopHalf = 1160, DaisBack = -880, LowFront = 900, TopFront = 640;
    // the seat's top, its sides (x), its back and front (z); the arms' inner and outer sides and their pads' top
    public const float SeatTop = 940, SeatHalf = 480, SeatBack = -420, SeatFront = 260, ArmIn = 492, ArmOut = 790, ArmTop = 1440;
    // the back: its panel's front and back (z), its posts' x
    public const float BackFront = -440, BackRear = -640, BackPost = 800;
    // the footstool under Golum's feet: its middle (z) and top
    public const float StoolZ = 480, StoolTop = DaisTop + 255;

    // ---- the palette (RESS.HQR 0, the rooms' own): each lit finish's base low enough on its ramp for the light's steps to stay in it ------
    private static readonly Finish Gold = new(6 * 16 + 4, 0.9f), GoldBright = new(6 * 16 + 5, 0.8f), GoldDeep = new(6 * 16 + 2, 0.9f),
        Velvet = new(4 * 16 + 2, 0.7f), VelvetDeep = new(4 * 16 + 1, 0.62f), Plum = new(13 * 16 + 1, 0.7f), PlumTop = new(13 * 16 + 2, 0.6f),
        Wood = new(1 * 16 + 3, 0.8f), Ruby = new(4 * 16 + 6, 0.5f), Emerald = new(8 * 16 + 4, 0.6f), Sapphire = new(12 * 16 + 4, 0.6f),
        Pearl = new(2 * 16 + 9, 0.45f), Wine = new(4 * 16 + 1, 0.3f);
    // (the coins' faces and rims, and the mound's facets' shades: mottled, so the heap glints)
    private static readonly Finish CoinFace = new(6 * 16 + 4, 0.9f), CoinRim = new(6 * 16 + 2, 0.9f);
    private static readonly int[] MoundTones = { 6 * 16 + 3, 6 * 16 + 4, 6 * 16 + 3, 6 * 16 + 5, 6 * 16 + 2, 6 * 16 + 4 };
    // (a zlito: its radius and thickness -- bigger than life, a few pixels across in the room's view)
    private const float CoinR = 92, CoinT = 30;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = 1100 };

    // every body, its generic, its name and its box (null: the engine's square one about its origin)
    internal static readonly (int Generic, string Name, Func<byte[], Body> Build)[] Bodies =
    {
        (Dais, "Golum's dais", h => Turned(BuildDais(h), ThroneBeta)),
        (ThroneSeat, "Golum's throne, its seat and far arm", h => Turned(BuildSeat(h), ThroneBeta)),
        (ThroneNearArm, "Golum's throne, its near arm", h => Turned(BuildNearArm(h), ThroneBeta)),
        (ThroneBack, "Golum's throne, its back", h => Turned(BuildBack(h), ThroneBeta)),
        (Canopy, "Golum's canopy", h => Turned(BuildCanopy(h), ThroneBeta)),
        (Runner, "Golum's velvet runner", BuildRunner),
        (HeapLarge, "a great heap of zlitos", h => BuildHeap(h, 1, 0.82f, true)),
        (HeapLarge2, "a great heap of zlitos", h => BuildHeap(h, 2, 0.78f, true)),
        (HeapLarge3, "a great heap of zlitos", h => BuildHeap(h, 3, 0.86f, true)),
        (HeapMedium, "a heap of zlitos", h => BuildHeap(h, 4, 0.68f, false)),
        (HeapMedium2, "a heap of zlitos", h => BuildHeap(h, 5, 0.62f, false)),
        (HeapMedium3, "a heap of zlitos", h => BuildHeap(h, 6, 0.72f, false)),
        (HeapSmall, "a little heap of zlitos", h => BuildHeap(h, 7, 0.42f, false)),
        (HeapSmall2, "a little heap of zlitos", h => BuildHeap(h, 8, 0.38f, false)),
        (Stacks, "stacks of zlitos", h => BuildStacks(h, 9)),
        (Stacks2, "stacks of zlitos", h => BuildStacks(h, 10)),
        (Spill, "zlitos spilled on the floor", h => BuildSpill(h, 11)),
        (Spill2, "zlitos spilled on the floor", h => BuildSpill(h, 12)),
        (ChestSouth, "a chest overflowing with zlitos, facing south", h => BuildChest(h, 13, 0)),
        (ChestEast, "a chest overflowing with zlitos, facing east", h => BuildChest(h, 14, 1024)),
    };

    // The boxes they stand in (x0, y0, z0, x1, y1, z1 from their origin, the room's axes): each throne piece's apart from Golum's
    // (GolumBox) so the game draws them in order round him; the heaps a little inside their foot, so Twinsen brushes them, not an
    // invisible square; what's walked over a point on the floor (it's drawn first, as the hotel's rugs are)
    // (the heaps' boxes square, so a heap can be placed turned)
    public static short[]? Box(int generic) => generic switch
    {
        Dais => Turn(B(-LowHalf, 0, DaisBack, LowHalf, DaisTop, LowFront), ThroneBeta),
        ThroneSeat => Turn(B(-SeatHalf, DaisTop, BackFront + 20, ArmOut, ArmTop + 40, SeatFront + 40), ThroneBeta),
        ThroneNearArm => Turn(B(-ArmOut - 10, DaisTop, BackFront + 20, -ArmIn, ArmTop + 60, SeatFront + 140), ThroneBeta),
        ThroneBack => Turn(B(-BackPost - 120, DaisTop, BackRear, BackPost + 120, 3400, BackFront), ThroneBeta),
        Canopy => Turn(B(-1460, DaisTop, -900, 1460, 4300, BackRear - 10), ThroneBeta),
        Runner or Spill or Spill2 => new short[] { -10, 0, -10, 10, 4, 10 },
        HeapLarge or HeapLarge2 or HeapLarge3 => B(-530, 0, -530, 530, 560, 530),
        HeapMedium or HeapMedium2 or HeapMedium3 => B(-390, 0, -390, 390, 440, 390),
        HeapSmall or HeapSmall2 => B(-230, 0, -230, 230, 260, 230),
        Stacks or Stacks2 => B(-310, 0, -310, 310, 360, 310),
        ChestSouth => B(-450, 0, -280, 450, 700, 280),
        ChestEast => B(-280, 0, -450, 280, 700, 450),
        _ => null,
    };
    private static short[] B(float x0, float y0, float z0, float x1, float y1, float z1) =>
        new[] { (short)x0, (short)y0, (short)z0, (short)x1, (short)y1, (short)z1 };
    // a box turned as a body is turned by `beta` (whole quarters): its corners' x and z turned, the least and most of them
    public static short[] Turn(short[] box, int beta)
    {
        var a = beta * MathF.Tau / 4096;
        float c = MathF.Round(MathF.Cos(a)), s = MathF.Round(MathF.Sin(a));
        var xs = new List<float>(); var zs = new List<float>();
        foreach (var x in new[] { box[0], box[3] })
            foreach (var z in new[] { box[2], box[5] }) { xs.Add(x * c + z * s); zs.Add(z * c - x * s); }
        return new[] { (short)xs.Min(), box[1], (short)zs.Min(), (short)xs.Max(), box[4], (short)zs.Max() };
    }
    // a point turned as an actor's beta turns it (+z to +x at 1024)
    public static Vector3 Turn(Vector3 v, int beta)
    {
        var a = beta * MathF.Tau / 4096;
        float c = MathF.Round(MathF.Cos(a) * 1e6f) / 1e6f, s = MathF.Round(MathF.Sin(a) * 1e6f) / 1e6f;
        return new Vector3(v.X * c + v.Z * s, v.Y, v.Z * c - v.X * s);
    }
    // a body turned (`beta` as an actor's turns it): each point, about its origin
    private static Body Turned(Body body, int beta)
    {
        body.SetWorld(body.World().Select(v => Turn(v, beta)).ToArray());
        return body;
    }

    // ---- into the game folder -------------------------------------------------------------------------------------------------
    private const string What = "Golum's throne room";
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => Bodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static (int Entity, string Log) Install(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own);

    // =================================================================================================================================
    // The throne
    // =================================================================================================================================

    // The dais: a low step and a top step of the dark violet marble, their fronts in marble tiles, a gilt moulding along each step's edge,
    // the top carpeted in velvet with a gilt border; the velvet footstool on bun feet in front of the seat; a few zlitos dropped on the steps
    private static Body BuildDais(byte[] header)
    {
        var m = Mesh("Golum's dais");
        // the steps
        HotelKit.BevelBox(m, new(0, DaisLow / 2, (DaisBack + LowFront) / 2), new(2 * LowHalf, DaisLow, LowFront - DaisBack), 26, Plum, PlumTop, marbled: (0, 9), seed: 21);
        HotelKit.BevelBox(m, new(0, DaisLow + (DaisTop - DaisLow) / 2, (DaisBack + TopFront) / 2), new(2 * TopHalf, DaisTop - DaisLow, TopFront - DaisBack), 22, Plum, PlumTop, marbled: (0, 8), seed: 22);
        // the gilt mouldings along the steps' fronts and sides (a rounded rod), and the gilt plinth band at the floor
        HotelKit.Rod(m, new(-LowHalf + 10, DaisLow - 4, LowFront + 4), new(LowHalf - 10, DaisLow - 4, LowFront + 4), 18, Gold, 6);
        HotelKit.Rod(m, new(-TopHalf + 10, DaisTop - 4, TopFront + 4), new(TopHalf - 10, DaisTop - 4, TopFront + 4), 18, Gold, 6);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Rod(m, new(s * (LowHalf + 4), DaisLow - 4, DaisBack + 10), new(s * (LowHalf + 4), DaisLow - 4, LowFront - 10), 18, Gold, 6);
            HotelKit.Rod(m, new(s * (TopHalf + 4), DaisTop - 4, DaisBack + 10), new(s * (TopHalf + 4), DaisTop - 4, TopFront - 10), 18, Gold, 6);
        }
        HotelKit.HardBox(m, new(0, 14, LowFront + 6), new(2 * LowHalf + 12, 28, 12), GoldDeep);
        // the velvet carpet over the top step, a gilt border round it
        HotelKit.HardBox(m, new(0, DaisTop + 6, (DaisBack + TopFront) / 2 + 40), new(2 * TopHalf - 160, 12, TopFront - DaisBack - 200), VelvetDeep, Velvet);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.HardBox(m, new(0, DaisTop + 10, s > 0 ? TopFront - 64 : DaisBack + 144), new(2 * TopHalf - 150, 14, 34), Gold);
            HotelKit.HardBox(m, new(s * (TopHalf - 80), DaisTop + 10, (DaisBack + TopFront) / 2 + 40), new(34, 14, TopFront - DaisBack - 190), Gold);
        }
        // the footstool: a velvet cushion on a gilt frame, four gilt bun feet
        const float StoolW = 300, StoolD = 170;
        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            HotelKit.Orb(m, new(sx * (StoolW - 40), DaisTop + 30, StoolZ + sz * (StoolD - 40)), 34, Gold, 6, 3);
        HotelKit.BevelBox(m, new(0, DaisTop + 80, StoolZ), new(2 * StoolW, 50, 2 * StoolD), 10, Gold);
        HotelKit.Cushion(m, new(0, StoolTop - 38, StoolZ), new(StoolW - 14, 44, StoolD - 12), 4, Velvet, 10, 4);
        // zlitos dropped on the steps
        var rnd = new Random(31);
        foreach (var (x, y, z) in new[] { (-980f, DaisLow, 760f), (-860f, DaisLow, 820f), (1010f, DaisLow, 790f), (720f, DaisTop, 520f), (-700f, DaisTop, 470f), (930f, DaisTop, 300f) })
            Coin(m, new(x, y + CoinT / 2, z), Vector3.Normalize(Y + new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 0.3f), (float)rnd.NextDouble());
        return m.ToBody(header);
    }

    // The seat: a gilt apron under a deep velvet cushion, its front a velvet panel in a gilt frame with a rosette, turned gilt legs on
    // ball feet; and the far arm (+x: the throne's right)
    private static Body BuildSeat(byte[] header)
    {
        var m = Mesh("Golum's throne, its seat");
        const float ApronTop = SeatTop - 140;
        HotelKit.BevelBox(m, new(0, (DaisTop + ApronTop) / 2, (SeatBack + SeatFront) / 2), new(2 * SeatHalf, ApronTop - DaisTop, SeatFront - SeatBack), 22, Gold);
        // the apron's front: a velvet panel framed, a gilt rosette in it
        HotelKit.HardBox(m, new(0, (DaisTop + ApronTop) / 2 + 10, SeatFront + 6), new(2 * SeatHalf - 150, ApronTop - DaisTop - 130, 14), Velvet);
        HotelKit.Orb(m, new(0, (DaisTop + ApronTop) / 2 + 10, SeatFront + 22), 46, GoldBright, 8, 3, 0.6f);
        HotelKit.Rod(m, new(-SeatHalf + 30, ApronTop - 10, SeatFront + 16), new(SeatHalf - 30, ApronTop - 10, SeatFront + 16), 26, Gold, 6);
        // the seat's cushion, deep velvet, a gilt piping round its edge
        HotelKit.Cushion(m, new(0, SeatTop - 70, (SeatBack + SeatFront) / 2), new(SeatHalf - 12, 72, (SeatFront - SeatBack) / 2 - 6), 4.5f, Velvet, 12, 5);
        // the front legs: turned gilt posts on ball feet
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Turned(m, new(s * (SeatHalf - 40), DaisTop, SeatFront - 30), new[]
            {
                (0f, 0f), (62f, 0f), (74f, 34f), (58f, 70f), (40f, 96f), (54f, 150f), (64f, 210f), (52f, 270f), (36f, 300f), (46f, 330f),
                (46f, ApronTop - DaisTop - 30), (0f, ApronTop - DaisTop - 30),
            }, 8, Gold);
        Arm(m, 1);
        return m.ToBody(header);
    }

    private static Body BuildNearArm(byte[] header)
    {
        var m = Mesh("Golum's throne, its near arm");
        Arm(m, -1);
        return m.ToBody(header);
    }

    // An arm (`s` its side): a gilt side, its outside a velvet panel in a gilt frame; a padded velvet armrest; at its front a gilt scroll
    // rolled round across it, a rosette at its end, and a turned gilt post down from it to the dais on a ball foot
    private static void Arm(CarMesh m, float s)
    {
        const float Mid = (ArmIn + ArmOut) / 2, Wide = ArmOut - ArmIn, Front = SeatFront + 20, Back = BackFront + 10;
        HotelKit.BevelBox(m, new(s * Mid, (DaisTop + ArmTop - 60) / 2, (Back + Front - 120) / 2), new(Wide, ArmTop - 60 - DaisTop, Front - 120 - Back), 20, Gold);
        // the side's velvet panel, out (and the inner one, toward the seat)
        HotelKit.HardBox(m, new(s * (ArmOut + 4), (DaisTop + ArmTop) / 2 - 20, (Back + Front - 120) / 2), new(10, ArmTop - DaisTop - 260, Front - Back - 300), Velvet);
        HotelKit.HardBox(m, new(s * (ArmIn - 4), (SeatTop + ArmTop) / 2 - 30, (Back + Front - 120) / 2), new(10, ArmTop - SeatTop - 120, Front - Back - 300), Velvet);
        // the gilt beads framing the outer panel
        foreach (var y in new[] { DaisTop + 110, ArmTop - 150 })
            HotelKit.Rod(m, new(s * (ArmOut + 10), y, Back + 120), new(s * (ArmOut + 10), y, Front - 240), 14, GoldBright, 5);
        // the armrest's pad
        HotelKit.Cushion(m, new(s * Mid, ArmTop - 20, (Back + Front - 160) / 2), new(Wide / 2 - 4, 50, (Front - 160 - Back) / 2), 4, Velvet, 10, 4);
        // the scroll at the front: a gilt roll across the arm, fuller at its ends, a rosette at its outer end
        HotelKit.Lathe(m, new(s * (ArmIn - 6), ArmTop - 70, Front - 70), s * X, Y, Z, new[]
        {
            (0f, 0f), (96f, 0f), (122f, 24f), (110f, 60f), (96f, 110f), (96f, Wide - 110), (110f, Wide - 60), (122f, Wide - 24), (100f, Wide + 10), (0f, Wide + 10),
        }, 10, _ => Gold);
        HotelKit.Orb(m, new(s * (ArmOut + 18), ArmTop - 70, Front - 70), 52, GoldBright, 8, 3, 0.55f);
        HotelKit.Orb(m, new(s * (ArmOut + 38), ArmTop - 70, Front - 70), 20, Ruby, 6, 2);
        // the post under the scroll
        HotelKit.Turned(m, new(s * Mid, DaisTop, Front - 80), new[]
        {
            (0f, 0f), (66f, 0f), (78f, 36f), (60f, 74f), (42f, 104f), (56f, 170f), (64f, 260f), (50f, 340f), (38f, 380f), (52f, 420f), (40f, 470f),
            (40f, ArmTop - 160 - DaisTop), (60f, ArmTop - 140 - DaisTop), (0f, ArmTop - 120 - DaisTop),
        }, 8, Gold);
    }

    // The back: two tall turned gilt posts under finials; between them a gilt frame round a tufted velvet panel, its buttons gilt; over it
    // a gilt arch of a crest, a velvet fan in it under a ruby in a gilt sunburst, scrolls at the arch's feet and a crown at its top
    private static Body BuildBack(byte[] header)
    {
        var m = Mesh("Golum's throne, its back");
        const float Mid = (BackFront + BackRear) / 2, Deep = BackFront - BackRear, Low = SeatTop - 60, High = 2600, Inner = BackPost - 110;
        // the posts
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Post(m, new(s * BackPost, DaisTop, Mid), High + 160 - DaisTop, 44, 2, Gold, 6);
            HotelKit.Orb(m, new(s * BackPost, High + 300, Mid), 70, GoldBright, 8, 4);
            HotelKit.Turned(m, new(s * BackPost, High + 360, Mid), new[] { (0f, 0f), (30f, 0f), (36f, 40f), (12f, 150f), (0f, 190f) }, 6, Gold);
        }
        // the frame: rails and stiles, bevelled
        HotelKit.BevelBox(m, new(0, Low + 50, Mid), new(2 * Inner + 40, 100, Deep), 18, Gold);
        HotelKit.BevelBox(m, new(0, High - 60, Mid), new(2 * Inner + 40, 120, Deep), 20, Gold);
        foreach (var s in new[] { -1f, 1f })
            HotelKit.HardBox(m, new(s * (Inner - 40), (Low + High) / 2, Mid), new(100, High - Low - 20, Deep), Gold);
        // the velvet panel, bulging forward, buttoned in a diamond pattern
        const float PanelBottom = Low + 100, PanelTop = High - 120, PanelHalf = Inner - 90;
        HotelKit.Cushion(m, new(0, (PanelBottom + PanelTop) / 2, BackFront - 30), new(PanelHalf, (PanelTop - PanelBottom) / 2, 70), 6, Velvet, 10, 6);
        for (var row = 0; row < 5; row++)
            for (var col = 0; col < 3; col++)
            {
                var x = (col - 1f + (row % 2 == 0 ? 0 : 0.5f)) * 300;
                if (Math.Abs(x) > PanelHalf - 120) continue;
                var y = PanelBottom + 240 + row * (PanelTop - PanelBottom - 480) / 4;
                HotelKit.Orb(m, new(x, y, BackFront + 42), 22, GoldBright, 4, 2);
            }
        // the crest: an arch of gilt rods over the top rail, a velvet fan inside it
        const int ArchSteps = 10;
        const float ArchRise = 560, ArchHalf = 760;
        var arch = Enumerable.Range(0, ArchSteps + 1).Select(k =>
        {
            var a = MathF.PI * k / ArchSteps;
            return new Vector3(-ArchHalf * MathF.Cos(a), High + ArchRise * MathF.Sin(a), Mid);
        }).ToArray();
        Tube(m, arch.Select(p => p + new Vector3(0, 0, 20)).ToArray(), 50, Gold, 6);
        Tube(m, arch.Select(p => p * new Vector3(0.82f, 1, 1) + new Vector3(0, -60, 50)).ToArray(), 24, GoldBright, 5);
        // (the fan: velvet wedges from the arch's foot middle to the inner arch, alternately deep and light, facing forward)
        var hub = new Vector3(0, High, Mid + 30);
        for (var k = 0; k < ArchSteps; k++)
        {
            var a = arch[k] * new Vector3(0.8f, 1, 1) + new Vector3(0, -70, 30);
            var b = arch[k + 1] * new Vector3(0.8f, 1, 1) + new Vector3(0, -70, 30);
            a.Y = High + (a.Y - High) * 0.86f; b.Y = High + (b.Y - High) * 0.86f;
            HotelKit.Face(m, k % 2 == 0 ? Velvet : VelvetDeep, Z, hub, a, b);
        }
        // a ruby in a gilt sunburst in the fan's middle
        var sun = new Vector3(0, High + 260, Mid + 60);
        for (var k = 0; k < 12; k++)
        {
            var a = k * MathF.Tau / 12;
            var tip = sun + new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * (k % 2 == 0 ? 190 : 130);
            var l = sun + new Vector3(MathF.Cos(a - 0.22f), MathF.Sin(a - 0.22f), 0) * 70;
            var r = sun + new Vector3(MathF.Cos(a + 0.22f), MathF.Sin(a + 0.22f), 0) * 70;
            HotelKit.Face(m, GoldBright, Vector3.Normalize(Z + new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * 0.3f), l + new Vector3(0, 0, 12), tip, r + new Vector3(0, 0, 12));
        }
        HotelKit.Lathe(m, sun, Z, X, Y, new[] { (0f, -10f), (86f, -10f), (92f, 10f), (76f, 26f), (0f, 30f) }, 10, _ => Gold);
        HotelKit.Orb(m, sun + new Vector3(0, 0, 40), 52, Ruby, 8, 4, 0.8f);
        // scrolls at the arch's feet (rolled along z), and the crown on its top
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Lathe(m, new(s * ArchHalf, High + 40, BackRear - 10), Z, X, Y, new[] { (0f, 0f), (70f, 0f), (88f, 20f), (74f, 50f), (74f, Deep - 30), (88f, Deep), (66f, Deep + 20), (0f, Deep + 20) }, 6, _ => Gold);
            HotelKit.Orb(m, new(s * ArchHalf, High + 40, BackFront + 26), 34, Ruby, 6, 2);
        }
        Crown(m, new(0, High + ArchRise + 10, Mid), 170, 150, 5);
        return m.ToBody(header);
    }

    // A round moulding along a way (an arch's, a chain's): a ring of `n` round each place, across the way there, the rings' points shared
    // (lit smoothly round and along), its ends closed
    internal static void Tube(CarMesh m, Vector3[] way, float r, Finish f, int n = 6)
    {
        m.Light = f.Light;
        var rings = new int[way.Length][];
        for (var k = 0; k < way.Length; k++)
        {
            var along = Vector3.Normalize(way[Math.Min(k + 1, way.Length - 1)] - way[Math.Max(k - 1, 0)]);
            var u = Vector3.Normalize(Vector3.Cross(along, MathF.Abs(along.Z) > 0.9f ? Y : Z));
            var v = Vector3.Cross(along, u);
            rings[k] = Enumerable.Range(0, n).Select(j => { var a = j * MathF.Tau / n; return m.P(0, way[k] + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray();
        }
        for (var k = 0; k + 1 < way.Length; k++)
        {
            var mid = (way[k] + way[k + 1]) / 2;
            for (var j = 0; j < n; j++) m.Out(new[] { rings[k][j], rings[k][(j + 1) % n], rings[k + 1][(j + 1) % n], rings[k + 1][j] }, f.Colour, mid);
        }
        foreach (var (k, next) in new[] { (0, 1), (way.Length - 1, way.Length - 2) })
        {
            var tip = m.P(0, way[k] + Vector3.Normalize(way[k] - way[next]) * r * 0.4f);
            for (var j = 0; j < n; j++) m.Out(new[] { rings[k][j], rings[k][(j + 1) % n], tip }, f.Colour, way[next]);
        }
    }

    // A crown: a gilt band, `points` points on it, each tipped with a pearl, a jewel in the band's front under each
    internal static void Crown(CarMesh m, Vector3 foot, float r, float band, int points, float phase = 0)
    {
        HotelKit.Lathe(m, foot, Y, X, Z, new[] { (0f, 6f), (r - 8, 0f), (r + 12, 26f), (r, band * 0.55f), (r + 10, band), (r - 18, band), (0f, band - 20) }, 2 * points, _ => Gold, phase);
        for (var k = 0; k < points; k++)
        {
            var a = (k + 0.5f + phase / 2) * MathF.Tau / points;
            var out_ = new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
            var side = new Vector3(out_.Z, 0, -out_.X);
            var b = foot + Y * (band - 4) + out_ * (r + 4);
            var tip = b + Y * band * 0.95f;
            HotelKit.Face(m, GoldBright, out_, b - side * r * 0.32f, tip, b + side * r * 0.32f);
            HotelKit.Face(m, GoldDeep, -out_, b + side * r * 0.32f - out_ * 6, tip - out_ * 6, b - side * r * 0.32f - out_ * 6);
            HotelKit.Orb(m, tip + Y * 14, 18, Pearl, 4, 2);
            HotelKit.Orb(m, foot + Y * band * 0.5f + out_ * (r + 14), 20, k % 3 == 0 ? Ruby : k % 3 == 1 ? Emerald : Sapphire, 4, 2);
        }
    }

    // The canopy: two tall gilt posts at the dais's back corners, a gilt cornice between them, a crown on it; a scalloped velvet pelmet
    // under the cornice with a gilt rod along its top, a pleated velvet cloth of state behind the throne down to the dais, and a curtain at
    // each post tied back to it with a gilt tassel
    private static Body BuildCanopy(byte[] header)
    {
        var m = Mesh("Golum's canopy");
        const float Post = 1320, PostZ = -790, Top = 3900, ClothZ = -870;
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Post(m, new(s * Post, DaisTop, PostZ), Top - DaisTop, 50, 4, Gold, 8);
        }
        HotelKit.BevelBox(m, new(0, Top + 80, PostZ), new(2 * Post + 260, 170, 230), 26, Gold);
        HotelKit.BevelBox(m, new(0, Top + 190, PostZ), new(2 * Post + 160, 50, 170), 14, GoldBright);
        foreach (var s in new[] { -1f, 1f }) HotelKit.Orb(m, new(s * (Post + 60), Top + 260, PostZ), 80, Gold, 8, 4);
        Crown(m, new(0, Top + 215, PostZ), 210, 170, 8, 0.5f);
        // the pelmet, its gilt rod
        HotelKit.Drape(m, new(-Post - 120, Top, PostZ + 120), new(Post + 120, Top, PostZ + 120), 470, 9, 40, Z, Velvet, new[] { 1f, 1f, 1f }, 150);
        HotelKit.Rod(m, new(-Post - 130, Top - 10, PostZ + 140), new(Post + 130, Top - 10, PostZ + 140), 24, GoldBright, 6);
        // the cloth of state
        HotelKit.Drape(m, new(-Post + 70, Top - 40, ClothZ), new(Post - 70, Top - 40, ClothZ), Top - 40 - DaisTop - 10, 11, 70, Z, VelvetDeep);
        // the curtains tied back to the posts (each from its post inward along the cornice, gathered to the post at the tie)
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Drape(m, new(s * (Post + 70), Top - 30, PostZ + 60), new(s * (Post - 520), Top - 30, PostZ + 60), Top - 30 - DaisTop - 10, 4, 50, Z, Velvet,
                new[] { 1f, 0.75f, 0.42f, 0.2f, 0.3f, 0.5f, 0.62f });
            var tie = new Vector3(s * (Post - 40), DaisTop + (Top - 30 - DaisTop) * 0.5f, PostZ + 130);
            HotelKit.Orb(m, tie, 40, GoldBright, 6, 3);
            HotelKit.Turned(m, tie - Y * 260, new[] { (0f, 0f), (46f, 10f), (40f, 120f), (18f, 200f), (22f, 230f), (0f, 250f) }, 6, Gold);
        }
        return m.ToBody(header);
    }

    // The runner: velvet from the dais down the room (its north end at its origin, toward +z), its field woven with gilt lozenges, a gilt
    // border and stripes, gilt fringes at its end -- drawn as it is (exact colours), its edges lit
    public const float RunnerHalf = 560, RunnerLong = 3600;
    private static Body BuildRunner(byte[] header)
    {
        var m = Mesh("Golum's velvet runner");
        m.Light = 0.7f;
        const int NX = 8, NZ = 36;
        const float Yt = 12;
        var grid = new int[NX + 1, NZ + 1];
        for (var i = 0; i <= NX; i++)
            for (var j = 0; j <= NZ; j++) grid[i, j] = m.P(0, new(-RunnerHalf + 2 * RunnerHalf * i / NX, Yt, RunnerLong * j / NZ));
        for (var i = 0; i < NX; i++)
            for (var j = 0; j < NZ; j++)
                m.Up(new[] { grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1] }, RunnerKnot(i, j, NX), unlit: true);
        foreach (var (a, b, n) in new[] { (new Vector3(-RunnerHalf, 0, 0), new Vector3(-RunnerHalf, 0, RunnerLong), -X), (new Vector3(RunnerHalf, 0, RunnerLong), new Vector3(RunnerHalf, 0, 0), X),
                                          (new Vector3(-RunnerHalf, 0, RunnerLong), new Vector3(RunnerHalf, 0, RunnerLong), Z) })
            HotelKit.Face(m, VelvetDeep, n, a, b, b + Y * Yt, a + Y * Yt);
        for (var k = 0; k < 12; k++)
        {
            var x = -RunnerHalf + 2 * RunnerHalf * (k + 0.5f) / 12;
            HotelKit.Unlit(m, 6 * 16 + 9, Y, new(x - 16, 5, RunnerLong), new(x - 12, 5, RunnerLong + 110), new(x + 12, 5, RunnerLong + 110), new(x + 16, 5, RunnerLong));
        }
        return m.ToBody(header);
    }

    private static int RunnerKnot(int i, int j, int nx)
    {
        var edge = Math.Min(i, nx - 1 - i);
        if (edge == 0) return (j % 2 == 0) ? 6 * 16 + 6 : 6 * 16 + 5;
        // (the field: dark red, a gilt lozenge every six rows, its middle a lighter red)
        var row = j % 6;
        var c = (nx - 1) / 2.0;
        var across = Math.Abs(i - c);
        if (row == 0) return 4 * 16 + 5;
        var d = across + Math.Abs(row - 3);
        if (d <= 0.6) return 6 * 16 + 9;
        if (d <= 1.6) return 6 * 16 + 6;
        if (d <= 2.6) return 4 * 16 + 8;
        return 4 * 16 + 6;
    }

    // =================================================================================================================================
    // The gold
    // =================================================================================================================================

    // A zlito: a six-sided coin, its face's points its own (lit as the plane it is), its rim round it (`rim`: lying on a heap, sunk in it,
    // its face alone shows); `axis` its face's way
    private static void Coin(CarMesh m, Vector3 c, Vector3 axis, float phase, bool rim = true, bool back = false, float r = CoinR, float t = CoinT)
    {
        axis = Vector3.Normalize(axis);
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(axis, u);
        Vector3 At(int k, float h) { var a = (k + phase) * MathF.Tau / 6; return c + axis * h + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r; }
        m.Light = CoinFace.Light;
        var face = Enumerable.Range(0, 6).Select(k => m.P(0, At(k, t / 2))).ToArray();
        m.In(new[] { face[0], face[1], face[2], face[3] }, CoinFace.Colour, c + axis * 1000);
        m.In(new[] { face[3], face[4], face[5], face[0] }, CoinFace.Colour, c + axis * 1000);
        if (back)
        {
            var under = Enumerable.Range(0, 6).Select(k => m.P(0, At(k, -t / 2))).ToArray();
            m.In(new[] { under[0], under[1], under[2], under[3] }, CoinFace.Colour, c - axis * 1000);
            m.In(new[] { under[3], under[4], under[5], under[0] }, CoinFace.Colour, c - axis * 1000);
        }
        if (!rim) return;
        m.Light = CoinRim.Light;
        var top = Enumerable.Range(0, 6).Select(k => m.P(0, At(k, t / 2))).ToArray();
        var bottom = Enumerable.Range(0, 6).Select(k => m.P(0, At(k, -t / 2))).ToArray();
        for (var k = 0; k < 6; k++) m.Out(new[] { top[k], top[(k + 1) % 6], bottom[(k + 1) % 6], bottom[k] }, CoinRim.Colour, c);
    }

    // A mound of coins: rings of facets from its foot (rx, rz across) up to its top `h` over `c`, a little uneven -- each facet a
    // shade of the gold of its own, so it glints; its points shared, so it is lit round as a heap is. The surface's height at a part
    // `f` of the way out from the middle: MoundY
    private static void Mound(CarMesh m, Vector3 c, float rx, float rz, float h, Random rnd, int rings = 5, int sides = 14)
    {
        m.Light = 0.95f;
        var ring = new int[rings][];
        for (var k = 0; k < rings; k++)
        {
            var f = 1 - (float)k / rings;
            ring[k] = Enumerable.Range(0, sides).Select(j =>
            {
                var a = (j + (k % 2) * 0.5f + ((float)rnd.NextDouble() - 0.5f) * 0.3f) * MathF.Tau / sides;
                var g = f * (1 + ((float)rnd.NextDouble() - 0.5f) * 0.14f);
                var y = k == 0 ? 0 : MoundY(f, h) + ((float)rnd.NextDouble() - 0.5f) * 0.1f * h;
                return m.P(0, c + new Vector3(rx * g * MathF.Sin(a), y, rz * g * MathF.Cos(a)));
            }).ToArray();
        }
        var top = m.P(0, c + Y * h);
        var inside = c - Y * h * 0.4f;
        var shade = 0;
        for (var k = 0; k + 1 < rings; k++)
            for (var j = 0; j < sides; j++)
                m.Out(new[] { ring[k][j], ring[k][(j + 1) % sides], ring[k + 1][(j + 1) % sides], ring[k + 1][j] }, MoundTones[(shade++ * 7 + k) % MoundTones.Length], inside);
        for (var j = 0; j < sides; j++) m.Out(new[] { ring[^1][j], ring[^1][(j + 1) % sides], top }, MoundTones[(shade++ * 5) % MoundTones.Length], inside);
    }
    private static float MoundY(float f, float h) => h * (1 - MathF.Pow(Math.Clamp(f, 0, 1), 1.35f));

    // coins strewn over a mound: most lying along its slope, tipped a little; some stood on edge, half in it
    private static void Strew(CarMesh m, Vector3 c, float rx, float rz, float h, Random rnd, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var f = 0.12f + 0.8f * (float)rnd.NextDouble();
            var a = (float)rnd.NextDouble() * MathF.Tau;
            var (sa, ca) = (MathF.Sin(a), MathF.Cos(a));
            var at = c + new Vector3(rx * f * sa, MoundY(f, h), rz * f * ca);
            // (the slope's normal there: up, leaning out as steep as the profile)
            var slope = h * 1.35f * MathF.Pow(f, 0.35f) / ((rx + rz) / 2);
            var normal = Vector3.Normalize(new Vector3(sa * slope, 1, ca * slope));
            Vector3 J() => new((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f);
            if (rnd.NextDouble() < 0.08)
            {
                var edge = Vector3.Normalize(Vector3.Cross(normal, J()));
                Coin(m, at + normal * CoinR * 0.35f, edge, (float)rnd.NextDouble(), back: true);
            }
            else Coin(m, at + normal * CoinT * 0.1f, Vector3.Normalize(normal + J() * 0.55f), (float)rnd.NextDouble(), rim: false);
        }
    }

    // A stack of `count` coins at `foot`, each a little off the one under it; its top coin's face its own
    private static void Stack(CarMesh m, Vector3 foot, int count, Random rnd)
    {
        const int Sides = 7;
        var y = 0f;
        for (var i = 0; i < count; i++)
        {
            var c = foot + new Vector3(((float)rnd.NextDouble() - 0.5f) * 22, y, ((float)rnd.NextDouble() - 0.5f) * 22);
            var phase = (float)rnd.NextDouble();
            m.Light = CoinRim.Light;
            int[] Ring(float h) => Enumerable.Range(0, Sides).Select(k => { var a = (k + phase) * MathF.Tau / Sides; return m.P(0, c + new Vector3(CoinR * MathF.Cos(a), h, CoinR * MathF.Sin(a))); }).ToArray();
            var lo = Ring(0); var hi = Ring(CoinT - 2);
            for (var k = 0; k < Sides; k++) m.Out(new[] { lo[k], lo[(k + 1) % Sides], hi[(k + 1) % Sides], hi[k] }, i % 2 == 0 ? CoinRim.Colour : CoinRim.Colour + 1, c + Y * CoinT / 2);
            if (i == count - 1)
            {
                m.Light = CoinFace.Light;
                var face = Ring(CoinT - 2);
                m.Up(new[] { face[0], face[1], face[2], face[3] }, CoinFace.Colour);
                m.Up(new[] { face[3], face[4], face[5], face[6] }, CoinFace.Colour);
                m.Up(new[] { face[6], face[0], face[3] }, CoinFace.Colour);
            }
            y += CoinT;
        }
    }

    // a jewel: a faceted ball
    private static void Gem(CarMesh m, Vector3 c, float r, int kind) => HotelKit.Orb(m, c, r, kind % 3 == 0 ? Ruby : kind % 3 == 1 ? Emerald : Sapphire, 6, 3);

    // a gilt goblet, wine in it
    private static void Goblet(CarMesh m, Vector3 foot, float tip = 0)
    {
        var up = Vector3.Normalize(Y + X * tip);
        var right = Vector3.Normalize(Vector3.Cross(up, Z));
        var ahead = Vector3.Cross(right, up);
        HotelKit.Lathe(m, foot, up, right, ahead, new[]
        {
            (0f, 0f), (84f, 0f), (70f, 20f), (26f, 44f), (20f, 130f), (36f, 158f), (98f, 190f), (118f, 260f), (116f, 330f), (100f, 318f), (0f, 300f),
        }, 8, k => k == 9 ? Wine : Gold);
    }

    // A heap: a great one (`great`) of three mounds run together, a goblet and a stack or two at its foot, jewels; or one mound, its
    // `size` of a great one's middle mound
    private static Body BuildHeap(byte[] header, int seed, float size, bool great)
    {
        var m = Mesh(great ? "a great heap of zlitos" : "a heap of zlitos");
        var rnd = new Random(seed * 7919);
        float R = 600 * size, H = 620 * size;
        Mound(m, Vector3.Zero, R, R * 0.92f, H, rnd, great ? 6 : 5, great ? 16 : 14);
        Strew(m, Vector3.Zero, R, R * 0.92f, H, rnd, great ? 22 : (int)(26 * size));
        if (great)
        {
            foreach (var (dx, dz, k) in new[] { (0.62f, 0.38f, 0.55f), (-0.55f, 0.48f, 0.48f) })
            {
                var c = new Vector3(dx * R, 0, dz * R);
                Mound(m, c, R * k, R * k * 0.9f, H * k * 0.85f, rnd, 4, 12);
                Strew(m, c, R * k, R * k * 0.9f, H * k * 0.85f, rnd, 6);
            }
            Stack(m, new(0.1f * R, 0, 1.0f * R), 6 + seed % 3, rnd);
            Stack(m, new(-0.25f * R, 0, 1.08f * R), 3 + seed % 4, rnd);
            Goblet(m, new(0.18f * R, MoundY(0.35f, H) - 30, 0.25f * R), 0.12f);
            Gem(m, new(-0.3f * R, MoundY(0.42f, H) + 20, 0.1f * R), 46, seed);
            Gem(m, new(0.45f * R, MoundY(0.55f, H) + 10, -0.3f * R), 40, seed + 1);
            Gem(m, new(-0.1f * R, MoundY(0.25f, H) + 25, -0.2f * R), 38, seed + 2);
            // a string of pearls over the top
            var p0 = new Vector3(-0.4f * R, MoundY(0.4f, H) + 20, 0.3f * R);
            for (var k = 0; k < 9; k++)
            {
                var t = k / 8f;
                var at = Vector3.Lerp(p0, new Vector3(0.35f * R, MoundY(0.45f, H) + 20, 0.4f * R), t);
                at.Y = MoundY(MathF.Abs(t - 0.5f) * 0.9f, H) + 18;
                HotelKit.Orb(m, at, 17, Pearl, 4, 2);
            }
        }
        else
        {
            if (size > 0.5f) Stack(m, new(0.15f * R, 0, 1.05f * R), 3 + seed % 3, rnd);
            Gem(m, new(0.2f * R, MoundY(0.3f, H) + 15, 0.25f * R), 30 * size + 10, seed);
        }
        return m.ToBody(header);
    }

    // Stacks: six stacks of coins standing together, a few loose at their foot, one laid against them
    private static Body BuildStacks(byte[] header, int seed)
    {
        var m = Mesh("stacks of zlitos");
        var rnd = new Random(seed * 104729);
        foreach (var (x, z, n) in new[] { (-140f, -120f, 9), (60f, -150f, 11), (200f, 10f, 7), (-40f, 60f, 12), (-210f, 120f, 6), (120f, 190f, 5) })
            Stack(m, new(x, 0, z), n + rnd.Next(-1, 2), rnd);
        for (var i = 0; i < 6; i++)
        {
            var a = (float)rnd.NextDouble() * MathF.Tau;
            var d = 260 + (float)rnd.NextDouble() * 70;
            Coin(m, new(d * MathF.Sin(a), CoinT / 2, d * MathF.Cos(a)), Vector3.Normalize(Y + new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 0.2f), (float)rnd.NextDouble());
        }
        Coin(m, new(300, 110, -40), Vector3.Normalize(new Vector3(1, 0.4f, 0.2f)), 0.3f);
        return m.ToBody(header);
    }

    // Spilled coins: lying about on the floor, a few in twos and threes (walked over)
    private static Body BuildSpill(byte[] header, int seed)
    {
        var m = Mesh("zlitos spilled on the floor");
        var rnd = new Random(seed * 15485863);
        for (var i = 0; i < 18; i++)
        {
            var a = (float)rnd.NextDouble() * MathF.Tau;
            var d = 80 + 520 * MathF.Sqrt((float)rnd.NextDouble());
            var c = new Vector3(d * MathF.Sin(a), CoinT / 2, d * MathF.Cos(a) * 0.8f);
            var n = rnd.NextDouble() < 0.2 ? 2 : 1;
            for (var k = 0; k < n; k++)
                Coin(m, c + new Vector3(((float)rnd.NextDouble() - 0.5f) * 40, k * CoinT, ((float)rnd.NextDouble() - 0.5f) * 40),
                    Vector3.Normalize(Y + new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 0.12f), (float)rnd.NextDouble());
        }
        return m.ToBody(header);
    }

    // A chest overflowing: a bevelled wooden box bound in gilt bands, a gilt lock plate, its lid thrown back on its hinges (velvet inside),
    // a mound of coins heaped up out of it, jewels, coins spilling down its front onto the floor. Built facing +z, then turned `beta`
    // (as an actor's beta turns: 1024 a quarter, +z to +x)
    private static Body BuildChest(byte[] header, int seed, int beta)
    {
        var m = Mesh("a chest of zlitos");
        var rnd = new Random(seed * 7727);
        const float W = 440, D = 270, H = 440;
        HotelKit.BevelBox(m, new(0, H / 2, 0), new(2 * W, H, 2 * D), 18, Wood);
        HotelKit.HardBox(m, new(0, 16, 0), new(2 * W + 20, 32, 2 * D + 20), GoldDeep);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.HardBox(m, new(s * (W - 150), H / 2 + 8, 0), new(70, H - 10, 2 * D + 12), Gold);
            HotelKit.HardBox(m, new(s * (W + 4), H / 2, 0), new(12, H - 60, 2 * D - 80), GoldDeep);
        }
        HotelKit.HardBox(m, new(0, H - 90, D + 6), new(130, 150, 14), GoldBright);
        HotelKit.Unlit(m, 1 * 16, Z, new(-14, H - 120, D + 14), new(14, H - 120, D + 14), new(8, H - 60, D + 14), new(-8, H - 60, D + 14));
        // the lid, thrown back past upright about its hinge (the box's back top edge), velvet inside, gilt bands on it
        var hinge = new Vector3(0, H, -D);
        var open = Quaternion.CreateFromAxisAngle(X, -1.95f);
        Vector3 L(float x, float y, float z) => hinge + Vector3.Transform(new Vector3(x, y, z + D), open);
        const float LidT = 70;
        void Lid(Finish f, Vector3 n, params Vector3[] p) => HotelKit.Face(m, f, Vector3.Normalize(Vector3.Transform(n, open)), p);
        Lid(Wood, Y, L(-W, LidT, -D), L(W, LidT, -D), L(W, LidT, D), L(-W, LidT, D));
        Lid(Velvet, -Y, L(-W + 40, 2, -D + 40), L(W - 40, 2, -D + 40), L(W - 40, 2, D - 40), L(-W + 40, 2, D - 40));
        Lid(Wood, -Y, L(-W, 0, -D), L(-W + 40, 2, -D + 40), L(-W + 40, 2, D - 40), L(-W, 0, D));
        Lid(Wood, -Y, L(W, 0, -D), L(W, 0, D), L(W - 40, 2, D - 40), L(W - 40, 2, -D + 40));
        Lid(Wood, -Y, L(-W, 0, D), L(-W + 40, 2, D - 40), L(W - 40, 2, D - 40), L(W, 0, D));
        Lid(Wood, -Y, L(-W, 0, -D), L(W, 0, -D), L(W - 40, 2, -D + 40), L(-W + 40, 2, -D + 40));
        Lid(Wood, Z, L(-W, 0, D), L(W, 0, D), L(W, LidT, D), L(-W, LidT, D));
        Lid(Wood, X, L(W, 0, -D), L(W, 0, D), L(W, LidT, D), L(W, LidT, -D));
        Lid(Wood, -X, L(-W, 0, -D), L(-W, 0, D), L(-W, LidT, D), L(-W, LidT, -D));
        foreach (var s in new[] { -1f, 1f })
            Lid(Gold, Y, L(s * (W - 150) - 35, LidT + 6, -D - 4), L(s * (W - 150) + 35, LidT + 6, -D - 4), L(s * (W - 150) + 35, LidT + 6, D + 4), L(s * (W - 150) - 35, LidT + 6, D + 4));
        // the gold heaped out of it, jewels, a string of pearls hanging over the front, coins down the front and on the floor
        Mound(m, new(0, H - 40, 0), W - 30, D - 20, 300, rnd, 4, 14);
        Strew(m, new(0, H - 40, 0), W - 30, D - 20, 300, rnd, 12);
        Gem(m, new(-150, H + 170, 40), 40, seed);
        Gem(m, new(170, H + 140, -60), 36, seed + 1);
        Gem(m, new(40, H + 230, -20), 32, seed + 2);
        for (var k = 0; k < 8; k++)
        {
            var t = k / 7f;
            HotelKit.Orb(m, new(-200 + 260 * t, H - 40 - 140 * MathF.Sin(MathF.PI * t), D + 26), 16, Pearl, 4, 2);
        }
        foreach (var (x, y, z) in new[] { (120f, H - 80, D + 40), (-60f, H - 210, D + 34), (200f, CoinT / 2, D + 180), (-160f, CoinT / 2, D + 260), (60f, CoinT / 2, D + 330), (-280f, CoinT / 2, D + 130) })
        {
            var axis = y > CoinT ? Vector3.Normalize(Z + Y * 0.3f + X * ((float)rnd.NextDouble() - 0.5f)) : Vector3.Normalize(Y + new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 0.2f);
            Coin(m, new(x, y, z), axis, (float)rnd.NextDouble());
        }
        return Turned(m.ToBody(header), beta);
    }

    // =================================================================================================================================
    // Golum
    // =================================================================================================================================

    // His entity (the jackpot room's grey gloom's), the body he is made from (its generic 0), his body's and animations' numbers there
    public const int GloomEntity = 206, GolumBody = 150, GolumSit = 700, GolumTalk = 701;
    // a fifth bigger than the gloom he's made from
    public const float GolumScale = 1.2f;
    // the gloom's bones: hips, belly, chest, neck, head, its lower jaw; arms (upper, fore, hand) right (+x) and left; legs (the whole leg
    // to the ankle, then the foot's bones); the tail's first; the cosh's in the left hand
    private const int Hips = 2, Belly = 3, Chest = 4, Neck = 5, Head = 6, Jaw = 8, RUpper = 9, RFore = 10, RHand = 11, LUpper = 13, LFore = 14, LHand = 15,
                      LCosh = 16, RLeg = 17, RFoot = 18, LLeg = 21, LFoot = 22, Tail = 25;
    // where he sits: his body drawn back this far from his place (bone 1) -- his place the throne's middle at the dais's top (GolumAt) --
    // and down (or up) so the foot of his belly and coat sits SitSink into the seat's cushion (SitDropOf)
    public const int SitBack = -60, SitSink = 30;
    // (the gloom's belly and coat hang to his knees: as he sits, all of the hips' bone under its legs' joints drawn up to SitSquash of its
    // length -- else the seat, drawn before him, had his belly's foot and his coat's hem drawn over its front)
    private const float SitSquash = 0.32f;
    // his box (from his place; the throne's frame, then turned ThroneBeta for the room's axes): inside the throne's pieces' boxes' gaps --
    // above the seat's, in front of the back's, short of the near arm's -- so the game draws him after the seat, the far arm and the back
    // and before the near arm; short of the dais's front, so Twinsen stands there
    public static readonly short[] GolumBox = Turn(new short[] { (short)(-ArmIn + 12), (short)(SeatTop - DaisTop - 40), (short)(BackFront + 12), 470, 1900, 860 }, ThroneBeta);
    // his place, from the throne's origin (the throne's frame, unturned)
    public static readonly Vector3 GolumAt = new(0, DaisTop, 0);

    // His body: the gloom's, his cosh out of his hand, his tail gone (behind the throne; its points drawn in to its root), his belly's and
    // coat's foot drawn up (SitSquash), a fifth bigger, his coat plum velvet, a crown on his head, a cigar in his jaws, a gold watch chain across
    // his belly, gilt bands at his wrists
    public static Body MakeGolum(byte[] gloom)
    {
        var body = Body.Read(gloom, 2);
        // (more points than the classic engine's 550 -- the crown, the cigar, the chain: drawn by LBA Racing Adventure's own engine, 1,100)
        body.LimitOverride = 1100;
        // (lit: the game's own bodies are, and Body.Read leaves it to the caller -- unlit, every polygon its ramp's first colour, flat)
        body.Lit = true;
        var world = body.World();
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        bool Tailward(int b) { while (b > 0) { if (b == Tail) return true; b = body.Bones[b].Parent; } return false; }
        body.Faces.RemoveAll(f => f.Points.All(p => Tailward(BoneOf(p))) || f.Points.Any(p => BoneOf(p) == LCosh) || (BoneOf(f.Points[0]) == LHand && f.Colour is 16 or 50 && f.Points.Any(p => world[p].Z < -40 || world[p].Z > 130)));
        body.Lines.RemoveAll(l => Tailward(BoneOf(l.A)) || BoneOf(l.A) == LCosh);
        body.Spheres.RemoveAll(s => Tailward(BoneOf(s.Point)) || BoneOf(s.Point) == LCosh);
        // (his tailcoat a step up its violet ramp: lit, a plum velvet against the throne's red)
        for (var i = 0; i < body.Faces.Count; i++)
            if (body.Faces[i].Colour == 13 * 16) body.Faces[i] = body.Faces[i] with { Colour = 13 * 16 + 1 };
        // (the hips' bone's points under its legs' joints drawn up; the tail's to its root)
        var joint = world[body.Bones[RLeg].Pivot].Y - 70;
        for (var i = body.Bones[Hips].Start; i < body.Bones[Hips].Start + body.Bones[Hips].Count; i++)
            if (world[i].Y < joint) world[i].Y = joint - (joint - world[i].Y) * SitSquash;
        var root = world[body.Bones[Tail].Pivot];
        for (var i = 0; i < world.Length; i++) if (Tailward(BoneOf(i))) world[i] = root;
        world = world.Select(v => v * GolumScale).ToArray();
        body.SetWorld(world);
        world = body.World();
        // the crown: on his skull's top, behind his eyes
        var head = Enumerable.Range(body.Bones[Head].Start, body.Bones[Head].Count).Select(i => world[i]).ToList();
        var topY = head.Max(v => v.Y);
        var skull = head.Where(v => v.Y > topY - 50).ToList();
        var crownAt = new Vector3(0, topY - 26, skull.Average(v => v.Z) - 30);
        AddPart(body, Head, m => Crown(m, crownAt, 120, 100, 5));
        world = body.World();
        // the cigar: from the corner of his jaws on his left (-x: the room's +z as he sits, the camera's side), out and forward, its tip
        // glowing, a gold band round it
        var jaw = Enumerable.Range(body.Bones[Jaw].Start, body.Bones[Jaw].Count).Select(i => world[i]).ToList();
        var mouthY = jaw.Max(v => v.Y) + 6;
        var cornerZ = jaw.Min(v => v.Z) + 120;
        var cornerX = jaw.Where(v => MathF.Abs(v.Z - cornerZ) < 90).Select(v => v.X).DefaultIfEmpty(-120).Min();
        var from = new Vector3(cornerX + 30, mouthY, cornerZ);
        var way = Vector3.Normalize(new Vector3(-0.75f, -0.2f, 0.62f));
        var side = Vector3.Normalize(Vector3.Cross(way, Y));
        var round = Vector3.Normalize(Vector3.Cross(side, way));
        AddPart(body, Head, m =>
        {
            HotelKit.Lathe(m, from, way, side, round, new[] { (0f, 0f), (26f, 0f), (33f, 36f), (34f, 330f), (31f, 360f), (0f, 368f) }, 6,
                k => k >= 3 ? new Finish(4 * 16 + 11, 0.2f) : new Finish(1 * 16 + 4, 0.6f));
            HotelKit.Lathe(m, from, way, side, round, new[] { (0f, 70f), (37f, 70f), (37f, 110f), (0f, 110f) }, 6, _ => GoldBright);
        });
        world = body.World();
        // the watch chain: across his belly's front in a sag, from a button on his left to his watch's pocket on his right, the watch
        // hanging from it
        var belly = Enumerable.Range(body.Bones[Belly].Start, body.Bones[Belly].Count).Concat(Enumerable.Range(body.Bones[Hips].Start, body.Bones[Hips].Count))
            .Select(i => world[i]).ToList();
        var chainY = Enumerable.Range(body.Bones[Belly].Start, body.Bones[Belly].Count).Average(i => world[i].Y) - 60;
        float Front(float x, float y) => belly.Where(v => MathF.Abs(v.X - x) < 90 && MathF.Abs(v.Y - y) < 140).Select(v => v.Z).DefaultIfEmpty(belly.Max(v => v.Z)).Max() + 14;
        var links = Enumerable.Range(0, 9).Select(k =>
        {
            var t = k / 8f;
            var x = -190 + 380 * t;
            var y = chainY - 110 * MathF.Sin(MathF.PI * t);
            return new Vector3(x, y, Front(x, y));
        }).ToArray();
        AddPart(body, Belly, m =>
        {
            Tube(m, links, 13, GoldBright, 4);
            HotelKit.Orb(m, links[0] + Z * 6, 22, Gold, 4, 2);
            var watch = links[^1] + new Vector3(10, -70, 16);
            HotelKit.Lathe(m, watch - Z * 10, Z, X, Y, new[] { (0f, 0f), (52f, 0f), (58f, 14f), (50f, 26f), (0f, 30f) }, 10, _ => GoldBright);
        });
        world = body.World();
        // gilt bands at his wrists
        foreach (var (fore, hand) in new[] { (RFore, RHand), (LFore, LHand) })
        {
            var elbow = world[body.Bones[fore].Pivot];
            var wrist = world[body.Bones[hand].Pivot];
            var axis = Vector3.Normalize(wrist - elbow);
            var u = Vector3.Normalize(Vector3.Cross(axis, Z));
            var w = Vector3.Cross(axis, u);
            var fat = Enumerable.Range(body.Bones[fore].Start, body.Bones[fore].Count).Select(i => world[i])
                .Where(v => Vector3.Dot(v - elbow, axis) > Vector3.Distance(wrist, elbow) * 0.6f)
                .Select(v => (v - elbow - axis * Vector3.Dot(v - elbow, axis)).Length()).DefaultIfEmpty(45).Max();
            AddPart(body, fore, m => HotelKit.Lathe(m, wrist - axis * 70, axis, u, w, new[] { (0f, 0f), (fat + 8, 0f), (fat + 16, 20f), (fat + 8, 44f), (0f, 44f) }, 8, _ => Gold));
            world = body.World();
        }
        return body;
    }

    // a part made on a CarMesh of one bone (world places), put on `bone` of `body`: its points after the bone's own (every later index
    // moved on), its polygons lit as the body is
    internal static void AddPart(Body body, int bone, Action<CarMesh> make)
    {
        var m = new CarMesh("part", new[] { -1 });
        make(m);
        var part = m.ToBody(new byte[64]);
        var world = body.World().ToList();
        var owner = body.Bones[bone];
        var at = owner.Start + owner.Count;
        var k2 = part.Vertices.Count;
        int Moved(int p) => p >= at ? p + k2 : p;
        world.InsertRange(at, part.World());
        for (var b = 0; b < body.Bones.Count; b++)
        {
            var bn = body.Bones[b];
            if (b == bone) body.Bones[b] = bn with { Count = bn.Count + k2, Pivot = Moved(bn.Pivot) };
            else if (bn.Start >= at) body.Bones[b] = bn with { Start = bn.Start + k2, Pivot = Moved(bn.Pivot) };
            else body.Bones[b] = bn with { Pivot = Moved(bn.Pivot) };
        }
        for (var i = 0; i < body.Faces.Count; i++) body.Faces[i] = body.Faces[i] with { Points = body.Faces[i].Points.Select(Moved).ToArray(), PointNormals = null };
        for (var i = 0; i < body.Lines.Count; i++) body.Lines[i] = body.Lines[i] with { A = Moved(body.Lines[i].A), B = Moved(body.Lines[i].B) };
        for (var i = 0; i < body.Spheres.Count; i++) body.Spheres[i] = body.Spheres[i] with { Point = Moved(body.Spheres[i].Point) };
        foreach (var f in part.Faces) body.Faces.Add(f with { Points = f.Points.Select(p => at + p).ToArray() });
        var scales = body.LightScale ?? Enumerable.Repeat(1f, world.Count - k2).ToArray();
        var own = part.LightScale ?? Enumerable.Repeat(1f, k2).ToArray();
        body.LightScale = scales.Take(at).Concat(own).Concat(scales.Skip(at)).ToArray();
        body.Vertices = Enumerable.Repeat(Vector3.Zero, world.Count).ToList();
        body.SetWorld(world.ToArray());
    }

    // ---- his sitting ------------------------------------------------------------------------------------------------------------
    static Vector3 N(float x, float y, float z) => Vector3.Normalize(new Vector3(x, y, z));
    // sitting back: his belly leant back a little, his legs forward and down to the footstool, his feet flat on it; his right forearm
    // along the far arm's pad (+x), his left hand on his belly (the near side's)
    private static Dictionary<int, Vector3> Seated(float lean = 0, float hand = 0) => new()
    {
        [Belly] = N(0, 1, -0.16f - lean),
        [RLeg] = N(0.16f, -0.55f, 0.82f), [RFoot] = N(0.05f, 0, -1),
        [LLeg] = N(-0.16f, -0.55f, 0.82f), [LFoot] = N(-0.05f, 0, -1),
        [RUpper] = N(0.45f, -0.89f, 0.1f), [RFore] = N(0.25f, -0.1f, 0.96f),
        [LUpper] = N(-0.3f, -0.9f, 0.3f), [LFore] = N(0.72f, 0.12f + hand, 0.68f),
    };
    // how far his body is drawn down as he sits (bone 1; less than 0 up): the foot of his hips' bone SitSink into the seat's top
    public static int SitDropOf(Body body)
    {
        var world = body.World();
        var b = body.Bones[Hips];
        var foot = Enumerable.Range(b.Start, b.Count).Min(i => world[i].Y);
        return (int)MathF.Round(foot - (SeatTop - DaisTop - SitSink));
    }

    // A keyframe's values (radians; bone 1 his drop and his move back), his jaw open `jaw` radians, his head turned `look` radians
    // (positive to his left) and lifted `lift`
    internal static (int Type, double A, double B, double C)[] Values(Body body, (int Type, double A, double B, double C)[] basis, Dictionary<int, Vector3> aims, double jaw = 0, double look = 0, double lift = 0)
    {
        var frame = Citadel.CitadelSpanking.Frame(body, 1, basis, aims, -SitDropOf(body), Chest, SitBack);
        var v = frame.Bones.Select(b => b.Type == 1 ? (1, (double)b.X, (double)b.Y, (double)b.Z) : (0, b.X * 2 * Math.PI, b.Y * 2 * Math.PI, b.Z * 2 * Math.PI)).ToArray();
        v[Jaw] = (v[Jaw].Item1, v[Jaw].Item2 + jaw, v[Jaw].Item3, v[Jaw].Item4);
        v[Neck] = (v[Neck].Item1, v[Neck].Item2 - lift, v[Neck].Item3 + look, v[Neck].Item4);
        return v;
    }
    private static AnimFrame ToFrame(int time, (int Type, double A, double B, double C)[] v) => new(time, 0, 0, 0, v.Select((b, i) => i == 0 ? AnimBone.Neutral
        : b.Type == 1 ? new AnimBone(1, (float)b.A, (float)b.B, (float)b.C)
        : new AnimBone(0, (float)(b.A / (2 * Math.PI)), (float)(b.B / (2 * Math.PI)), (float)(b.C / (2 * Math.PI)))).ToArray());

    // Sitting: still a few seconds, then a slow look round the room and a puff of his cigar's hand to his belly and back; talking: his
    // jaw working, his head lifted to whoever he talks to, his right hand lifted off his belly as he makes his point
    public static (Anim Sit, Anim Talk) MakeAnims(Body body, (int Type, double A, double B, double C)[] basis)
    {
        var sit = new Anim { Game = 2, LoopFrame = 0 };
        foreach (var (ms, look, lean, jaw) in new[] { (3200, 0.0, 0f, 0.0), (900, 0.0, 0.04f, 0.0), (1600, 0.22, 0.04f, 0.0), (900, 0.22, 0f, 0.0), (1400, -0.12, 0f, 0.06), (800, 0.0, 0f, 0.0) })
            sit.Frames.Add(ToFrame(ms, Values(body, basis, Seated(lean), jaw, look)));
        var talk = new Anim { Game = 2, LoopFrame = 0 };
        foreach (var (ms, jaw, hand, lift) in new[] { (220, 0.0, 0f, 0.1), (200, 0.32, 0.2f, 0.12), (180, 0.08, 0.35f, 0.12), (220, 0.28, 0.45f, 0.1), (200, 0.05, 0.3f, 0.12), (240, 0.3, 0.15f, 0.1), (300, 0.0, 0f, 0.1) })
            talk.Frames.Add(ToFrame(ms, Values(body, basis, Seated(0, hand), jaw, 0, lift)));
        return (sit, talk);
    }

    // His head's middle as he sits, from his place (for his speech bubble)
    public static Vector3 HeadAt(Body body, (int Type, double A, double B, double C)[] basis)
    {
        var v = Values(body, basis, Seated());
        var (points, _) = Palace.PalaceTorturers.Posed(body, v);
        var b = body.Bones[Head];
        return Enumerable.Range(b.Start, b.Count).Select(i => points[i]).Aggregate(Vector3.Zero, (s, p) => s + p) / b.Count;
    }

    // Into the game folder: his body as entity 206's GolumBody (its box GolumBox), his sitting and talking as its GolumSit and GolumTalk --
    // once (an entity that has them keeps them). His head's place as he sits (null: not made) and a line for the build's log.
    public static (Vector3? Head, string Log) InstallGolum(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        var entity = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == GloomEntity);
        if (entity is null || RaceTrackGuards.BodyOf(table, GloomEntity, 0) is not { } gloomIndex || !entity.Anims.Any(a => a.Generic == 0))
            return (null, $"WARNING: Golum: no grey gloom (entity {GloomEntity}, its body 0 and its standing) -- not made");
        var gloom = HqrArchive.Open(bodyPath).Read(gloomIndex);
        var body = MakeGolum(gloom);
        var basis = Palace.PalaceTorturers.ReadFrames(HqrArchive.Open(animPath).Read(entity.Anims.First(a => a.Generic == 0).Anim), body.Bones.Count)[0].Bones;
        var head = HeadAt(body, basis);
        if (entity.Anims.Any(a => a.Generic == GolumTalk) && entity.Bodies.Any(b => b.Generic == GolumBody))
            return (head, $"Golum: entity {GloomEntity}'s body {GolumBody} and animations {GolumSit}, {GolumTalk} there already");
        var bodyIndex = HqrArchive.CountEntries(bodyPath);
        HqrWriter.AppendToFile(bodyPath, body.Write());
        table = Citadel.CitadelProps.WithBodyBox(table, GloomEntity, GolumBody, bodyIndex, GolumBox);
        var (sit, talk) = MakeAnims(body, basis);
        var animIndex = HqrArchive.CountEntries(animPath);
        HqrWriter.AppendToFile(animPath, sit.Write());
        HqrWriter.AppendToFile(animPath, talk.Write());
        table = RaceTrackJumpAnim.WithAnim(table, GloomEntity, GolumSit, animIndex);
        table = RaceTrackJumpAnim.WithAnim(table, GloomEntity, GolumTalk, animIndex + 1);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return (head, $"Golum: the grey gloom made the Casino's boss (entity {GloomEntity}'s body {GolumBody}: BODY.HQR {bodyIndex}, {body.Vertices.Count} points, {body.Faces.Count} polygons), " +
                      $"sitting and talking (its animations {GolumSit}, {GolumTalk}: ANIM.HQR {animIndex}, {animIndex + 1}); his head at {head.X:0}, {head.Y:0}, {head.Z:0} from his place");
    }
}
