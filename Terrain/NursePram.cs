using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The Franco nurse's pram (the user, 2026-12-27, of her line "Shh! They've only just dropped off": "this line doesn't make sense as she's on
// her own, is she supposed to be pushing a pram?"). Everyone on the island says she is, and only the race had one (RaceTrackCharacterCars'
// Pram, a car). A coach-built one now, in that car's colours -- a white tub with a blue band and a red cross on each side, a blue folding hood
// at its far end, tall white wheels with spokes, the handle at her end -- and three of the village's babies asleep in it, their heads on the
// pillow under the hood, facing her, a patchwork blanket over them:
//   - pushed: one body with her (the nurse's own, BODY.HQR 447, on her entity as its body PushBody), so it goes and turns with her. The
//     engine moves 30 bones of a body and hers has 30 (AFF_OBJ.H T_OBJ_3D CurrentFrame); three of them, at her cap, hold a point each and
//     nothing drawn: they are the pram's -- the pram (which rolls on its own: its rocking), and each pair of wheels, which turn. Two
//     animations of hers: walking with it (her own walk, her hands on its bar, the wheels turning as far as she walks) and standing, rocking
//     it a little to and fro (her own standing);
//   - parked: the same, on its own, a prop: in Mr. Kurtz's laboratory by the wall, while she sees to his glasses.
internal static class NursePram
{
    private const string What = "the nurse's pram";
    private const int NurseBody = 447;
    // her entity's new body and animations (generic numbers)
    public const int PushBody = 60, AnimRock = 690, AnimPush = 691;
    // the parked pram's (its own entity's)
    public const int Parked = 1;
    // her box with the pram: the engine never turns a box, so one as wide as deep, about the middle of the two of them -- which her body with
    // it stands over and turns about (`Between` before her feet; from there the pram reaches 714 ahead, her heels 670 behind): nobody
    // walks into the pram, from whichever side. And the parked pram's
    private static readonly short[] PushBox = { -560, 0, -560, 560, 1250, 560 };
    private const float Between = 450;
    private static readonly short[] ParkedBox = { -230, 0, -390, 230, 830, 390 };
    // (the parked one's middle, over which its actor stands: the pram's reaches z 310 to 1,125 before her)
    private const float Middle = 720;

    // her bones: the shoulders, elbows and wrists (+x, -x); the three the pram has
    private static readonly (int Upper, int Fore, int Hand)[] Arms = { (10, 11, 12), (13, 14, 15) };
    private const int Pram = 7, NearWheels = 8, FarWheels = 9;

    private const float WheelR = 184, NearZ = 560, FarZ = 985, WheelX = 214;
    private static readonly Vector3 Bar = new(100, 695, 322);

    private static readonly Finish White = new(59, 0.4f), Blue = new(195, 0.55f), Hood = new(194, 0.8f), Lining = new(192, 0.3f), Cream = new(38, 0.4f), Steel = new(52, 0.9f),
        Leather = new(48, 0.4f), Linen = new(58, 0.45f), Skin = new(85, 0.8f), Hub = new(196, 0.6f), Pink = new(76, 0.3f), Cap = new(197, 0.5f);
    private const int RedFlat = 70, DarkFlat = 16, CheekFlat = 77, SpokeFlat = 58;

    // ================= the pram =================

    // the tub's sections along its length: how far along, half its width there, its bottom, its rim
    private static readonly (float Z, float W, float Low, float Rim)[] Tub =
    {
        (428, 112, 440, 582), (446, 146, 392, 576), (510, 172, 338, 566), (630, 184, 308, 560), (780, 187, 300, 558), (920, 184, 306, 560),
        (1040, 166, 342, 566), (1095, 134, 396, 576), (1120, 92, 446, 582),
    };
    private static float HalfWidth(float z)
    {
        for (var k = 0; k + 1 < Tub.Length; k++)
            if (z <= Tub[k + 1].Z) { var t = Math.Clamp((z - Tub[k].Z) / (Tub[k + 1].Z - Tub[k].Z), 0, 1); return Tub[k].W + (Tub[k + 1].W - Tub[k].W) * t; }
        return Tub[^1].W;
    }
    private static float Round(float v) => MathF.Sign(v) * MathF.Pow(MathF.Abs(v), 2 / 2.6f);

    // a thin tube, its ends in what it joins
    private static void Tube(CarMesh m, Vector3 a, Vector3 b, float r, Finish f, int n = 5)
    {
        m.Light = f.Light;
        var axis = Vector3.Normalize(b - a);
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY)) * r;
        var v = Vector3.Normalize(Vector3.Cross(axis, u)) * r;
        m.Skin(m.Loop(0, a, u, v, n), m.Loop(0, b, u, v, n), _ => f.Colour, (a + b) / 2);
    }

    // everything but the wheels
    private static void Carriage(CarMesh m)
    {
        const int Around = 10;
        // the tub's outside: a boat's shape, its points shared so it is lit round
        m.Light = White.Light;
        var skin = Tub.Select(s => Enumerable.Range(0, Around + 1).Select(k =>
        {
            var a = MathF.PI * k / Around;
            return m.P(0, new(-s.W * Round(MathF.Cos(a)), s.Rim - (s.Rim - s.Low) * Round(MathF.Sin(a)), s.Z));
        }).ToArray()).ToArray();
        var inside = new Vector3(0, 480, 775);
        for (var s = 0; s + 1 < Tub.Length; s++)
            for (var k = 0; k < Around; k++)
                m.Out(new[] { skin[s][k], skin[s][k + 1], skin[s + 1][k + 1], skin[s + 1][k] }, k is 1 or Around - 2 ? Blue.Colour : White.Colour, inside);
        foreach (var (ring, z) in new[] { (skin[0], Tub[0].Z - 6), (skin[^1], Tub[^1].Z + 6) })
        {
            var tip = m.P(0, new(0, 520, z));
            for (var k = 0; k < Around; k++) m.Out(new[] { ring[k], ring[k + 1], tip }, White.Colour, inside);
            m.Out(new[] { ring[0], ring[^1], tip }, White.Colour, inside);
        }
        // its rim, a rounded steel edge, and the lining down to the mattress
        Vector3[] Edge(float inset, float up) => Tub.Select(s => new Vector3(-(s.W - inset), s.Rim + up, s.Z + (s.Z < 700 ? 1 : -1) * inset * 0.5f))
            .Concat(Tub.Reverse().Select(s => new Vector3(s.W - inset, s.Rim + up, s.Z + (s.Z < 700 ? 1 : -1) * inset * 0.5f))).ToArray();
        int[] Points(Vector3[] at, float light) { m.Light = light; return at.Select(v => m.P(0, v)).ToArray(); }
        void Strip(int[] a, int[] b, int colour, Func<Vector3, Vector3> towards)
        {
            for (var k = 0; k < a.Length; k++)
            {
                var n = (k + 1) % a.Length;
                var hs = new[] { a[k], a[n], b[n], b[k] };
                m.In(hs, colour, towards(hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4));
            }
        }
        var outer = Points(Edge(-5, -8), Steel.Light);
        var crest = Points(Edge(3, 8), Steel.Light);
        var inner = Points(Edge(12, -4), Steel.Light);
        Strip(outer, crest, Steel.Colour, c => c + new Vector3(c.X * 4, 600, (c.Z - 775) * 4));
        Strip(crest, inner, Steel.Colour, c => c + new Vector3(-c.X, 900, (775 - c.Z)));
        var lip = Points(Edge(12, -4), Cream.Light);
        var bed = Points(Edge(22, -72), Cream.Light);
        Strip(lip, bed, Cream.Colour, _ => new Vector3(0, 700, 775));
        // the mattress
        for (var s = 0; s + 1 < Tub.Length; s++)
            m.Up(new[] { bed[s], bed[s + 1], bed[^(s + 2)], bed[^(s + 1)] }, Linen.Colour);

        // the pillow, and the three on it
        HotelKit.Cushion(m, new(0, 530, 915), new(146, 34, 92), 3, Linen, 12, 4);
        foreach (var x in new[] { -104f, 0f, 104f }) Baby(m, x);
        // the blanket over them: patches, a rise over each, its top turned back in white
        const int Across = 9, Down = 5;
        const float From = 462, To = 792;
        m.Light = 0.6f;
        var quilt = new int[Across + 1, Down + 1];
        for (var i = 0; i <= Across; i++)
            for (var j = 0; j <= Down; j++)
            {
                float z = From + (To - From) * j / Down, u = 2f * i / Across - 1, x = u * (HalfWidth(z) - 16);
                var rise = 34 * (1 - MathF.Pow(MathF.Abs(u), 6)) + 16 * MathF.Pow(MathF.Cos(1.5f * MathF.PI * u * 1.04f), 2) * MathF.Min(1, j / 2f);
                quilt[i, j] = m.P(0, new(x, 508 + rise * (0.5f + 0.5f * MathF.Min(1, j / 1.5f)) + 18f * j / Down, z));
            }
        var patches = new[] { 74, 100, 196, 36, 132 };
        for (var i = 0; i < Across; i++)
            for (var j = 0; j < Down; j++)
                m.Up(new[] { quilt[i, j], quilt[i + 1, j], quilt[i + 1, j + 1], quilt[i, j + 1] }, j == Down - 1 ? Linen.Colour : patches[(i + j * 2) % patches.Length]);

        FoldingHood(m);

        // the handle: two bars up and back to her, the leather grip across
        foreach (var side in new[] { -1f, 1f })
        {
            Tube(m, new(side * 150, 470, 452), new(side * 150, Bar.Y, Bar.Z), 9, Steel);
            HotelKit.Orb(m, new(side * 150, 470, 452), 17, Steel, 6, 3);
        }
        HotelKit.Rod(m, new(-168, Bar.Y, Bar.Z), new(168, Bar.Y, Bar.Z), 14, Leather, 8);

        // the frame under it: two rails, an axle for each pair of wheels, a spring bent up from it to each rail
        foreach (var side in new[] { -1f, 1f })
        {
            Tube(m, new(side * 128, 296, 470), new(side * 128, 296, 1075), 10, Steel);
            foreach (var z in new[] { NearZ, FarZ })
                foreach (var way in new[] { -1f, 1f })
                {
                    m.Light = Steel.Light;
                    m.Strut(0, new(side * 128, WheelR + 4, z), new(side * 128, 294, z + way * 62), 13, Steel.Colour);
                }
        }
        foreach (var z in new[] { NearZ, FarZ }) Tube(m, new(-WheelX, WheelR, z), new(WheelX, WheelR, z), 9, Steel);

        // the red cross on each side
        foreach (var side in new[] { -1f, 1f })
        {
            var c = new Vector3(side * 199, 470, 775);
            HotelKit.Unlit(m, RedFlat, new(side, 0, 0), c + new Vector3(0, 52, -17), c + new Vector3(0, 52, 17), c + new Vector3(0, -52, 17), c + new Vector3(0, -52, -17));
            HotelKit.Unlit(m, RedFlat, new(side, 0, 0), c + new Vector3(side, 17, -52), c + new Vector3(side, 17, 52), c + new Vector3(side, -17, 52), c + new Vector3(side, -17, -52));
        }
    }

    // the hood: ribs fanned from the far end's rim up over the pillow, the cloth between them drawn in a little; its lining; its front edge piped
    private static void FoldingHood(CarMesh m)
    {
        const int Arc = 10;
        const float HingeY = 564, HingeZ = 868, High = 252, Wide = 187;
        var ribs = new[] { (4f, 0.98f), (17f, 0.96f), (30f, 1f), (44f, 0.96f), (58f, 1f), (72f, 0.96f), (88f, 1f) };
        int[][] Cloth(float in_, float light)
        {
            m.Light = light;
            return ribs.Select(r => Enumerable.Range(0, Arc + 1).Select(k =>
            {
                float a = MathF.PI * k / Arc, turn = r.Item1 * MathF.PI / 180, out_ = (High * r.Item2 - in_) * Round(MathF.Sin(a));
                return m.P(0, new(-(Wide - in_) * Round(MathF.Cos(a)), HingeY + out_ * MathF.Sin(turn), HingeZ + out_ * MathF.Cos(turn)));
            }).ToArray()).ToArray();
        }
        var middle = new Vector3(0, HingeY + 30, HingeZ + 20);
        var cloth = Cloth(0, Hood.Light);
        var lining = Cloth(7, Lining.Light);
        for (var r = 0; r + 1 < ribs.Length; r++)
            for (var k = 0; k < Arc; k++)
            {
                if (k is > 0 and < Arc - 1)
                {
                    m.Out(new[] { cloth[r][k], cloth[r][k + 1], cloth[r + 1][k + 1], cloth[r + 1][k] }, Hood.Colour, middle);
                    m.In(new[] { lining[r][k], lining[r][k + 1], lining[r + 1][k + 1], lining[r + 1][k] }, Lining.Colour, middle);
                }
                else
                {
                    // (at the hinge every rib starts from one point)
                    var (o, far) = k == 0 ? (k, k + 1) : (k + 1, k);
                    m.Out(new[] { cloth[r][o], cloth[r][far], cloth[r + 1][far] }, Hood.Colour, middle);
                    m.In(new[] { lining[r][o], lining[r][far], lining[r + 1][far] }, Lining.Colour, middle);
                }
            }
        for (var k = 0; k < Arc; k++)
        {
            Vector3 A(int j) => m.At(cloth[^1][j]);
            Vector3 B(int j) => m.At(lining[^1][j]) + new Vector3(0, -6, -3);
            HotelKit.Face(m, White, new(0, 0.1f, -1), A(k) + new Vector3(0, 0, -3), A(k + 1) + new Vector3(0, 0, -3), B(k + 1), B(k));
        }
        foreach (var side in new[] { -1f, 1f }) HotelKit.Orb(m, new(side * (Wide + 3), HingeY, HingeZ), 17, Steel, 6, 3);
    }

    // one asleep: a little Franco, a round-ended orange sausage as its grown-ups are, on its back, its head up on the pillow and its face to the
    // nurse -- its eyes shut, a smile; the middle one with a dummy, one in a nightcap, one with a tuft of hair
    private static void Baby(CarMesh m, float x)
    {
        var up = Vector3.Normalize(new Vector3(0, 0.52f, 0.85f));
        var face = Vector3.Normalize(new Vector3(0, 0.85f, -0.52f));
        var foot = new Vector3(x, 532, 756);
        const float R = 47;
        HotelKit.Lathe(m, foot, up, Vector3.UnitX, face, new (float, float)[] { (R - 2, 0), (R, 40), (R, 104), (R * 0.86f, 136), (R * 0.52f, 157), (0, 166) }, 8, _ => Skin);
        Vector3 On(float along, float across) => foot + up * along + Vector3.UnitX * across + face * (MathF.Sqrt(R * R - across * across) + 2.5f);
        void Mark(int colour, float along, float from, float to, float half, float droop)
        {
            var mid = (from + to) / 2;
            HotelKit.Unlit(m, colour, face, On(along + half, from), On(along + half - droop, mid), On(along - half - droop, mid), On(along - half, from));
            HotelKit.Unlit(m, colour, face, On(along + half - droop, mid), On(along + half, to), On(along - half, to), On(along - half - droop, mid));
        }
        foreach (var side in new[] { -1f, 1f })
        {
            Mark(DarkFlat, 112, side * 19 - 9, side * 19 + 9, 2.4f, 5);
            HotelKit.Unlit(m, CheekFlat, face, On(100, side * 27 - 6), On(100, side * 27 + 6), On(90, side * 27 + 6), On(90, side * 27 - 6));
        }
        if (x == 0)
        {
            HotelKit.Lathe(m, On(84, 0) - face * 2, face, Vector3.UnitX, up, new (float, float)[] { (17, 0), (17, 5), (8, 8), (8, 14), (0, 16) }, 8, _ => Pink);
            return;
        }
        Mark(DarkFlat, 86, -11, 11, 2.2f, 5);
        if (x < 0)
            HotelKit.Lathe(m, foot + up * 122, up, Vector3.UnitX, face, new (float, float)[] { (R + 3, -6), (R + 4, 4), (R, 8), (R * 0.72f, 34), (R * 0.36f, 56), (0, 66) }, 8,
                k => k == 0 ? White : Cap);
        else
            HotelKit.Lathe(m, foot + up * 160, up, Vector3.UnitX, face, new (float, float)[] { (12, 0), (9, 14), (0, 30) }, 5, _ => new Finish(18, 0.4f));
    }

    // a pair of wheels, one each side: a white tyre, eight spokes, a blue hub
    private static void Wheels(CarMesh m, float z)
    {
        const int Round = 14, Spokes = 8;
        const float In = 162;
        foreach (var side in new[] { -1f, 1f })
        {
            var c = new Vector3(side * WheelX, WheelR, z);
            HotelKit.Lathe(m, c, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, new (float, float)[] { (In, -10), (WheelR - 5, -13), (WheelR, 0), (WheelR - 5, 13), (In, 10), (In, -10) }, Round, _ => White);
            for (var k = 0; k < Spokes; k++)
            {
                var a = (k + 0.5f) * MathF.Tau / Spokes;
                Vector3 d = new(0, MathF.Cos(a), MathF.Sin(a)), w = new(0, -d.Z, d.Y);
                m.Flat(0, SpokeFlat, c + d * 20 + w * 4, c + d * 20 - w * 4, c + d * (In + 2) - w * 4, c + d * (In + 2) + w * 4);
            }
            HotelKit.Lathe(m, c, new(side, 0, 0), Vector3.UnitY, Vector3.UnitZ, new (float, float)[] { (0, -14), (30, -14), (34, 8), (0, 24) }, 8, _ => Hub);
        }
    }

    // ================= parked =================

    private static Body BuildParked(byte[] header)
    {
        var m = new CarMesh(What, new[] { -1 }) { Limit = Body.RacingLimit };
        Carriage(m); Wheels(m, NearZ); Wheels(m, FarZ);
        m.MoveFrom(0, v => v - new Vector3(0, 0, Middle));
        return m.ToBody(header);
    }
    public static (int Entity, string Log) InstallParked(string gameDirectory) =>
        Citadel.CitadelProps.InstallOwn(gameDirectory, What, new (int, string, Func<byte[], Body>, short[]?)[] { (Parked, What, BuildParked, ParkedBox) });

    // ================= pushed =================

    // the nurse with it before her
    internal static Body BuildPushed(byte[] nurse)
    {
        var body = Body.Read(nurse, 2);
        if (body.Bones.Count != 30 || new[] { Pram, NearWheels, FarWheels }.Any(b => body.Bones[b].Count != 1 || body.Faces.Any(f => f.Points.Contains(body.Bones[b].Start))))
            throw new InvalidDataException($"BODY.HQR {NurseBody} isn't the game's nurse: no bones to spare for the pram");
        // (the pram's own two first points: the axles' middles, which the wheels turn about)
        body = TempleRemodelProps.Dress(body, Pram, (m, _) => { m.Limit = Body.RacingLimit; m.P(0, new(0, WheelR, NearZ)); m.P(0, new(0, WheelR, FarZ)); Carriage(m); });
        body = TempleRemodelProps.Dress(body, NearWheels, (m, _) => { m.Limit = Body.RacingLimit; Wheels(m, NearZ); });
        body = TempleRemodelProps.Dress(body, FarWheels, (m, _) => { m.Limit = Body.RacingLimit; Wheels(m, FarZ); });
        body.LimitOverride = Body.RacingLimit;
        var world = body.World();
        var axles = body.Bones[Pram].Start + 1;
        world[body.Bones[Pram].Start] = world[body.Bones[NearWheels].Start] = new(0, WheelR, NearZ);
        world[body.Bones[FarWheels].Start] = new(0, WheelR, FarZ);
        body.Bones[Pram] = body.Bones[Pram] with { Parent = 0, Pivot = 0 };
        body.Bones[NearWheels] = body.Bones[NearWheels] with { Parent = Pram, Pivot = axles };
        body.Bones[FarWheels] = body.Bones[FarWheels] with { Parent = Pram, Pivot = axles + 1 };
        body.SetWorld(world);
        return body;
    }

    // A keyframe of hers with her hands on the pram's bar: the pram `forward` of its place, its wheels turned to match and by `turned` more
    // (degrees) -- each arm bent from where the shoulder is in that frame, its elbow down and out
    private static CharacterAnim.Key Holding(Body body, CharacterAnim.Key from, int ms, float forward, double turned)
    {
        var key = from.Copy();
        key.Milliseconds = ms;
        var wheel = (float)(turned + forward / WheelR * 180 / Math.PI);
        key.Bones[Pram] = (1, new(0, 0, forward));
        key.Bones[NearWheels] = key.Bones[FarWheels] = (0, new(wheel, 0, 0));
        var v = key.Bones.Select((b, i) => i == 0 ? (0, 0.0, 0.0, 0.0)
            : (b.Type & 1) != 0 ? (1, (double)b.Value.X, b.Value.Y, b.Value.Z)
            : (0, b.Value.X * Math.PI / 180, b.Value.Y * Math.PI / 180, b.Value.Z * Math.PI / 180)).ToArray();
        var rest = body.World();
        Vector3 Joint(int bone) => rest[body.Bones[bone].Pivot];
        Vector3 Palm(int bone) => Enumerable.Range(body.Bones[bone].Start, body.Bones[bone].Count).Aggregate(Vector3.Zero, (s, i) => s + rest[i]) / body.Bones[bone].Count;
        void Aim(int bone, Vector3 was, Vector3 to) => v[bone] = PalaceTorturers.Turn(PalaceTorturers.Posed(body, v).Matrices[body.Bones[bone].Parent], Vector3.Normalize(was), Vector3.Normalize(to));
        foreach (var (upper, fore, hand) in Arms)
        {
            var side = MathF.Sign(Joint(upper).X);
            var shoulder = PalaceTorturers.Posed(body, v).Points[body.Bones[upper].Pivot];
            var grip = Bar with { X = side * Bar.X } + new Vector3(0, 6, forward);
            var wrist = grip + Vector3.Normalize(new Vector3(side * 0.1f, 0.42f, -0.9f)) * (Palm(hand) - Joint(hand)).Length();
            float a = (Joint(fore) - Joint(upper)).Length(), b = (Joint(hand) - Joint(fore)).Length();
            var way = wrist - shoulder;
            var far = MathF.Min(way.Length(), a + b - 2);
            way = Vector3.Normalize(way);
            var pole = new Vector3(side * 0.75f, -0.65f, -0.1f);
            pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way));
            var along = (a * a - b * b + far * far) / (2 * far);
            var elbow = shoulder + way * along + pole * MathF.Sqrt(MathF.Max(0, a * a - along * along));
            Aim(upper, Joint(fore) - Joint(upper), elbow - shoulder);
            Aim(fore, Joint(hand) - Joint(fore), wrist - elbow);
            Aim(hand, Palm(hand) - Joint(hand), grip - wrist);
            foreach (var bone in new[] { upper, fore, hand })
                key.Bones[bone] = (0, new((float)(v[bone].Item2 * 180 / Math.PI), (float)(v[bone].Item3 * 180 / Math.PI), (float)(v[bone].Item4 * 180 / Math.PI)));
        }
        return key;
    }

    // Walking with it: her own walk (two steps going off, then four keyframes round and round), the round three times over -- the wheels
    // then come round to where they were: 2,310 units on a wheel 1,156 round is two whole turns, near enough, made exact
    private const int Rounds = 3, WholeTurns = 2;
    internal static CharacterAnim MakePush(Body body, CharacterAnim walk)
    {
        var push = new CharacterAnim { Generic = AnimPush, Name = "pushing the pram", LoopFrame = walk.LoopFrame };
        var round = walk.Keys.Skip(walk.LoopFrame).ToList();
        var perUnit = WholeTurns * 360.0 / (Rounds * round.Sum(k => k.Step.Z));
        double turned = 0;
        foreach (var k in walk.Keys.Take(walk.LoopFrame).Concat(Enumerable.Range(0, Rounds).SelectMany(_ => round)))
        {
            turned += k.Step.Z * perUnit;
            push.Keys.Add(Holding(body, k, k.Milliseconds, 0, turned));
        }
        return push;
    }

    // Standing with it: her own standing's first frames, the pram rocked a little to and fro
    private const int RockMs = 420;
    internal static CharacterAnim MakeRock(Body body, CharacterAnim stand)
    {
        var rock = new CharacterAnim { Generic = AnimRock, Name = "rocking the pram", LoopFrame = 0 };
        var to = new float[] { 0, 38, 54, 38, 0, -30, -42, -30 };
        for (var k = 0; k < to.Length; k++) rock.Keys.Add(Holding(body, stand.Keys[(k < 4 ? k : 7 - k) % stand.Keys.Count], RockMs, to[k], 0));
        foreach (var k in rock.Keys) k.Step = Vector3.Zero;
        return rock;
    }

    // Into the game folder: her body with it at BODY.HQR's end and her entity's body of its number, its box; her two animations at ANIM.HQR's
    // end -- once (an entity that has them keeps them, where they are this build's). FALSE: not made, and she walks without.
    public static bool InstallPushed(string gameDirectory, int nurseEntity, List<string> log)
    {
        string bodyPath = Path.Combine(gameDirectory, "BODY.HQR"), animPath = Path.Combine(gameDirectory, "ANIM.HQR"), ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(animPath) || !File.Exists(ressPath)) { log.Add($"WARNING: {What}: no BODY.HQR, ANIM.HQR or RESS.HQR -- not made"); return false; }
        var table = HqrArchive.Open(ressPath).Read(44);
        var nurse = Lba2EntityTable.Parse(table).Entities[nurseEntity];
        int Of(int generic) => nurse.Anims.Where(a => a.Generic == generic).Select(a => (int?)a.Anim).FirstOrDefault() ?? -1;
        if (nurse.Bodies.All(b => b.Body != NurseBody) || Of(0) < 0 || Of(1) < 0) { log.Add($"WARNING: {What}: entity {nurseEntity} isn't the game's nurse (BODY.HQR {NurseBody}, standing and walking) -- not made"); return false; }
        var bodies = HqrArchive.Open(bodyPath);
        var body = BuildPushed(bodies.Read(NurseBody));
        var made = new List<string>();
        // (her animations are made with her feet at her middle, as the game's own are; no keyframe turns or moves the bone everything hangs
        // from, so they go as well with all of her moved back)
        var over = BuildPushed(bodies.Read(NurseBody));
        over.SetWorld(over.World().Select(v => v - new Vector3(0, 0, Between)).ToArray());
        var bytes = over.Write();
        if (nurse.Bodies.Where(b => b.Generic == PushBody).Select(b => (int?)b.Body).FirstOrDefault() is not { } have || !bodies.IsValid(have) || !bodies.Read(have).AsSpan().SequenceEqual(bytes))
        {
            var at = HqrArchive.CountEntries(bodyPath);
            HqrWriter.AppendToFile(bodyPath, bytes);
            table = Citadel.CitadelProps.WithBodyBox(table, nurseEntity, PushBody, at, PushBox);
            made.Add($"BODY.HQR {at} (body {PushBody}, {body.Vertices.Count} points, {body.Faces.Count} polygons)");
        }
        var anims = HqrArchive.Open(animPath);
        var bones = body.Bones.Count;
        foreach (var anim in new[]
                 {
                     MakeRock(body, CharacterAnim.Read(anims.Read(Of(0)), bones, 0, "standing")),
                     MakePush(body, CharacterAnim.Read(anims.Read(Of(1)), bones, 1, "walking")),
                 })
        {
            var data = anim.Write(bones);
            if (Of(anim.Generic) is >= 0 and var h && anims.IsValid(h) && anims.Read(h).AsSpan().SequenceEqual(data)) continue;
            var at = HqrArchive.CountEntries(animPath);
            HqrWriter.AppendToFile(animPath, data);
            table = RaceTrackJumpAnim.WithAnim(table, nurseEntity, anim.Generic, at);
            made.Add($"{anim.Name} ANIM.HQR {at} (animation {anim.Generic})");
        }
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        log.Add(made.Count == 0 ? $"{What}: entity {nurseEntity} has it already" : $"{What}, entity {nurseEntity}'s: {string.Join(", ", made)}");
        return true;
    }
}
