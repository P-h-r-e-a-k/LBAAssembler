using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The barley field's bodies (167-179; its stops 23-25): the user, 2026-12-14, "we could model an extra farm scene of a field of crops and
// Twinsen has to destroy all of the mechanical chickens ... to prevent the mechanical chickens destroying the crops". Each at beta 0, made
// of what the room's camera sees (CropView).
//   - Barley, a patch of a row (2048 along x by 1024 deep), in BarleyKinds sowings and three states the engine swaps as the hens eat
//     (RACEHENS.CPP): standing -- a lumpy sheet of ears' tops in the straw golds, every tile its own slope and tone, its south and east
//     sides walls of stalks (green-gold at the foot, gold at the top), nodding ears with their awns standing out of it all over; pecked
//     over -- the sheet torn down to the soil in hollows, the ears left only where it still stands, stalks broken over the hollows' edges;
//     bare -- stubble, stalks lying where they fell, chaff;
//   - FieldGateNorth, FieldGateSouth: the grow floor's gate to the field, a five-bar farm gate's two halves swung open into the room, each
//     on its post (a lantern on the north one);
//   - FieldDoor, FieldDoorLeaves: the farm's barn doorway turned to stand in the field's west wall (its front east), barley painted on
//     its board;
//   - HenShed: the clockwork hens' shed against the north wall -- boards on legs under a lean-to roof of corrugated iron, a row of
//     winding-key hooks, its pop-hole's ramp down to the yard, and its door hanging open on one hinge, the hasp's padlock on the floor.
internal static partial class FarmProps
{
    public const int BarleyFirst = 167, BarleyKinds = 2, BarleyStates = 3;
    public static int BarleyOf(int kind, int state) => BarleyFirst + kind * BarleyStates + state;
    public static int BarleyKindOf(int generic) => (generic - BarleyFirst) / BarleyStates;
    public const int FieldGateNorth = 173, FieldGateSouth = 174, FieldDoor = 175, FieldDoorLeaves = 176, HenShed = 178;
    public const int StopFieldDoorNorth = 23, StopFieldDoorSouth = 24, StopHenShed = 25;

    private static readonly string[] BarleyStateName = { "standing", "pecked over", "eaten bare" };
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> FieldBodies =>
        Enumerable.Range(0, BarleyKinds * BarleyStates).Select(i => (BarleyFirst + i, $"the field's barley, {BarleyStateName[i % BarleyStates]} (sowing {i / BarleyStates + 1})",
            (Func<byte[], Body>)(h => BuildBarley(h, i / BarleyStates, i % BarleyStates))))
        .Concat(new (int, string, Func<byte[], Body>)[]
        {
            (FieldGateNorth, "the gate to the barley field, its north half", h => BuildFieldGate(h, -1)),
            (FieldGateSouth, "the gate to the barley field, its south half", h => BuildFieldGate(h, 1)),
            (FieldDoor, "the barley field's doorway", h => FacingEast(DoorMesh(true)).ToBody(h)),
            (FieldDoorLeaves, "the barley field's doorway's leaves", h => FacingEast(DoorLeavesMesh()).ToBody(h)),
            (HenShed, "the clockwork hens' shed, its door open", BuildHenShed),
            (StopFieldDoorNorth, "a stop at the field's doorway's post and leaf, north", BuildStop),
            (StopFieldDoorSouth, "a stop at the field's doorway's post and leaf, south", BuildStop),
            (StopHenShed, "a stop at the hens' shed", BuildStop),
        });

    // (a patch's half sizes: along the row, across it)
    private const float BarleyHalfX = 1024, BarleyHalfZ = 470, BarleyTop = 560;
    private static short[]? FieldBox(int generic) => generic switch
    {
        // (the barley: he walks round it, not through; eaten bare its box is under the floor -- nothing to stop him or a hen's parts)
        >= BarleyFirst and < BarleyFirst + BarleyKinds * BarleyStates => (generic - BarleyFirst) % BarleyStates == 2
            ? new short[] { -1000, -90, -440, 1000, -40, 440 }
            : new short[] { -1024, 0, -460, 1024, 330, 460 },
        // (the gate's halves: the post and the leaf swung open west of it, each side of the way through)
        FieldGateNorth => new short[] { -640, 0, -660, -30, 700, -545 },
        FieldGateSouth => new short[] { -640, 0, 545, -30, 700, 660 },
        // (the doorway in the west wall, drawn as the wall is: its box behind the wall's face, as the north walls' doorways' -- WallBox)
        FieldDoor or FieldDoorLeaves => new short[] { -700, 0, -1, -600, 40, 1 },
        HenShed => new short[] { -1, 0, -700, 1, 40, -600 },
        StopFieldDoorNorth => new short[] { 0, 0, -1232, 254, 2200, -500 },
        StopFieldDoorSouth => new short[] { 0, 0, 500, 254, 2200, 1232 },
        StopHenShed => new short[] { -860, 0, 0, 860, 1500, 800 },
        _ => null,
    };

    // a body built with its front towards +z turned to front +x (a quarter turn: x -> -z, z -> x)
    private static CarMesh FacingEast(CarMesh m) { m.MoveFrom(0, v => new Vector3(v.Z, v.Y, -v.X)); return m; }

    // ---- the barley --------------------------------------------------------------------------------------------------------------------
    // (the straw golds, ramp 6; the stalks' feet green-gold, ramp 7; the soil, ramp 1)
    private static readonly Finish BarleyEar = new(6 * 16 + 8, 0.6f), BarleyEarPale = new(6 * 16 + 9, 0.5f), BarleyAwn = new(6 * 16 + 10, 0.4f),
        BarleyStem = new(7 * 16 + 4, 0.8f), BarleyStubble = new(6 * 16 + 4, 0.7f), BarleyFallen = new(6 * 16 + 5, 0.8f);

    private static Body BuildBarley(byte[] header, int kind, int state)
    {
        var name = $"the field's barley ({BarleyStateName[state]})";
        var m = new CarMesh(name, new[] { -1 }) { Limit = BodyMax };
        var seed = 900 + kind * 77;
        // the hollows the hens have pecked (a pecked-over patch): where, how wide
        var hollows = Enumerable.Range(0, state == 1 ? 5 : 0).Select(k => (
            X: -BarleyHalfX + (k + 0.5f) * 2 * BarleyHalfX / 5 + (CropRand(seed, k * 3 + 1) - 0.5f) * 190,
            Z: (CropRand(seed, k * 3 + 2) - 0.5f) * 2 * (BarleyHalfZ - 110) * 0.9f,
            R: 190 + CropRand(seed, k * 3 + 3) * 90)).ToArray();
        // how much of the barley stands at a place: 1 whole, 0 down to the soil
        float Standing(float x, float z)
        {
            var s = 1f;
            foreach (var h in hollows)
            {
                var d = MathF.Sqrt((x - h.X) * (x - h.X) + (z - h.Z) * (z - h.Z)) / h.R;
                if (d < 1) s = MathF.Min(s, d < 0.7f ? 0 : (d - 0.7f) / 0.3f);
            }
            return s;
        }
        // the ears' tops' height: rolling a little, a row of drills along x showing as ridges
        float Height(float x, float z)
        {
            var roll = 34 * MathF.Sin(x * 0.0061f + kind * 1.7f) * MathF.Cos(z * 0.009f + kind) + 22 * MathF.Sin(x * 0.019f + z * 0.013f);
            var drill = 26 * MathF.Cos(z * MathF.Tau / 235);
            return 26 + (BarleyTop - 26 + roll + drill) * Standing(x, z);
        }

        if (state < 2)
        {
            // the sheet of ears' tops: tiles of their own tones, the hollows' the soil's and the trodden straw's
            const int nx = 18, nz = 7;
            CropCanopy(m, -BarleyHalfX, BarleyHalfX, -BarleyHalfZ, BarleyHalfZ, 0, nx, nz, Height, (i, j) =>
            {
                float x = -BarleyHalfX + (i + 0.5f) * 2 * BarleyHalfX / nx, z = -BarleyHalfZ + (j + 0.5f) * 2 * BarleyHalfZ / nz;
                var s = Standing(x, z);
                var r = CropRand(seed + i * 31, j * 17 + 5);
                if (s < 0.15f) return r < 0.35f ? BarleyStubble.Colour : r < 0.6f ? 1 * 16 + 4 : 1 * 16 + 3;
                if (s < 0.8f) return 6 * 16 + 5 + (int)(r * 2);
                // (each tone low enough on the ramp that its light keeps it there: past the ramp's top is the next ramp's dark)
                return r < 0.1f ? 6 * 16 + 10 : r < 0.26f ? 6 * 16 + 6 : 6 * 16 + 7 + (int)(CropRand(seed + j * 13, i * 7 + 3) * 3);
            }, 0.5f);
            CropMark(m, "sheet");
            // its sides, south and east: stalks standing close, each strip its own tone -- green-gold feet, gold heads
            BarleyWall(m, seed, true, Height);
            BarleyWall(m, seed + 5, false, Height);
            CropMark(m, "sides");
            // the ears standing out of it, nodding each its own way, their awns fanned over them
            var ears = state == 0 ? 92 : 70;
            for (var k = 0; k < ears; k++)
            {
                float x = -BarleyHalfX + 40 + CropRand(seed + k, 11) * (2 * BarleyHalfX - 80), z = -BarleyHalfZ + 30 + CropRand(seed + k, 12) * (2 * BarleyHalfZ - 60);
                if (Standing(x, z) < 0.9f) continue;
                BarleyEarAt(m, new Vector3(x, Height(x, z) - 30, z), seed + k * 7, 1);
            }
            CropMark(m, "ears");
            // (pecked over: stalks broken down over the hollows, an ear on the soil in each)
            foreach (var (h, k) in hollows.Select((h, k) => (h, k)))
                for (var j = 0; j < 3; j++)
                {
                    var a = CropRand(seed + k * 5 + j, 21) * MathF.Tau;
                    var at = new Vector3(h.X + MathF.Cos(a) * h.R * 0.25f, 34, h.Z + MathF.Sin(a) * h.R * 0.25f);
                    BarleyLying(m, at, a + 1.3f, 200 + CropRand(seed + k + j, 22) * 120, seed + k * 9 + j);
                }
            CropMark(m, "broken");
        }
        else
        {
            // bare: stubble in its drills, stalks lying where they fell, chaff
            for (var k = 0; k < 90; k++)
            {
                var row = k % 4;
                float x = -BarleyHalfX + 30 + CropRand(seed + k, 31) * (2 * BarleyHalfX - 60), z = -BarleyHalfZ + 118 + row * 235 + (CropRand(seed + k, 32) - 0.5f) * 70;
                float hgt = 50 + CropRand(seed + k, 33) * 80, lean = (CropRand(seed + k, 34) - 0.5f) * 50;
                m.Light = BarleyStubble.Light;
                var hs = new[] { m.P(0, new Vector3(x - 9, 0, z + 9)), m.P(0, new Vector3(x + 9, 0, z - 9)), m.P(0, new Vector3(x + 5 + lean, hgt, z - 5)), m.P(0, new Vector3(x - 5 + lean, hgt, z + 5)) };
                CropSheet(m, k % 3 == 0 ? BarleyStem.Colour : BarleyStubble.Colour + (k % 2), hs);
            }
            CropMark(m, "stubble");
            for (var k = 0; k < 16; k++)
            {
                var at = new Vector3(-BarleyHalfX + 150 + CropRand(seed + k, 41) * (2 * BarleyHalfX - 300), 8, -BarleyHalfZ + 90 + CropRand(seed + k, 42) * (2 * BarleyHalfZ - 180));
                BarleyLying(m, at, CropRand(seed + k, 43) * MathF.Tau, 220 + CropRand(seed + k, 44) * 160, seed + k * 3);
            }
            CropMark(m, "fallen");
            // (chaff: pale flecks on the soil)
            for (var k = 0; k < 40; k++)
            {
                float x = -BarleyHalfX + 40 + CropRand(seed + k, 51) * (2 * BarleyHalfX - 80), z = -BarleyHalfZ + 40 + CropRand(seed + k, 52) * (2 * BarleyHalfZ - 80), r = 12 + CropRand(seed + k, 53) * 14;
                var a = CropRand(seed + k, 54) * MathF.PI;
                var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * r * 2; var w = new Vector3(-MathF.Sin(a), 0, MathF.Cos(a)) * r * 0.6f; var c = new Vector3(x, 5, z);
                HotelKit.Unlit(m, k % 2 == 0 ? BarleyAwn.Colour : BarleyEarPale.Colour, CropY, c - d, c + w, c + d, c - w);
            }
            CropMark(m, "chaff");
        }
        return CropBody(m, header, name);
    }

    // a side of a patch of barley: the south (along x, at z = +half) or the east (along z, at x = +half) -- strips of stalks from the soil up
    // to the ears' tops there, bulging and leaning out a little, each strip's tiles its own tone
    private static void BarleyWall(CarMesh m, int seed, bool south, Func<float, float, float> height)
    {
        var n = south ? 26 : 10;
        const int ny = 3;
        var g = new int[n + 1, ny + 1];
        m.Light = 0.8f;
        for (var i = 0; i <= n; i++)
        {
            var t = (float)i / n;
            float x = south ? -BarleyHalfX + t * 2 * BarleyHalfX : BarleyHalfX, z = south ? BarleyHalfZ : -BarleyHalfZ + t * 2 * BarleyHalfZ;
            var top = height(x, z);
            for (var j = 0; j <= ny; j++)
            {
                var u = (float)j / ny;
                var bulge = (j == 0 ? -14 : j == ny ? 0 : 12 + 16 * CropRand(seed + i, j)) + (i % 2) * 9 * (j < ny ? 1 : 0);
                g[i, j] = m.P(0, new Vector3(x + (south ? 0 : bulge), top * u, z + (south ? bulge : 0)));
            }
        }
        for (var i = 0; i < n; i++)
            for (var j = 0; j < ny; j++)
            {
                var hs = new[] { g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1] };
                if (MathF.Abs(m.At(hs[2]).Y - m.At(hs[1]).Y) + MathF.Abs(m.At(hs[3]).Y - m.At(hs[0]).Y) < 2) continue;
                var r = CropRand(seed + i * 13, j * 5 + 1);
                var colour = j == 0 ? (r < 0.5f ? 7 * 16 + 3 : 7 * 16 + 4) : j == 1 ? (r < 0.4f ? 7 * 16 + 5 : 6 * 16 + 4) : 6 * 16 + 5 + (int)(r * 3);
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4;
                m.In(hs, colour, mid + (south ? CropZ : CropX) * 4000 + CropY * 800);
            }
    }

    // an ear of barley on its stalk's top at `foot`: two lengths of it bending over the way it nods, its awns a fan past its tip
    private static void BarleyEarAt(CarMesh m, Vector3 foot, int seed, float size)
    {
        var a = CropRand(seed, 1) * MathF.Tau;
        var nod = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
        // (its width across the camera's view, so it never shows edge on)
        var side = Vector3.Normalize(Vector3.Cross(CropView, CropY + nod * 0.4f)) * 10 * size;
        float len = (150 + CropRand(seed, 2) * 60) * size, bend = 0.25f + CropRand(seed, 3) * 0.5f;
        var mid = foot + CropY * len * 0.5f + nod * len * 0.12f * bend;
        var tip = foot + CropY * len * 0.86f + nod * len * 0.5f * bend;
        var f = CropRand(seed, 4) < 0.3f ? BarleyEarPale : BarleyEar;
        m.Light = f.Light;
        int a0 = m.P(0, foot - side * 0.5f), a1 = m.P(0, foot + side * 0.5f), b0 = m.P(0, mid - side), b1 = m.P(0, mid + side), c0 = m.P(0, tip - side * 0.6f), c1 = m.P(0, tip + side * 0.6f);
        CropSheet(m, f.Colour, a0, a1, b1, b0);
        CropSheet(m, f.Colour + 1, b0, b1, c1, c0);
        // the awns: a pale fan from the ear's top, on the way it nods
        m.Light = BarleyAwn.Light;
        var far = tip + (CropY * 0.55f + nod * bend) * len * 0.55f;
        CropSheet(m, BarleyAwn.Colour, m.P(0, tip - side * 0.5f), m.P(0, tip + side * 0.5f), m.P(0, far + side * 1.7f), m.P(0, far - side * 1.7f));
    }

    // a stalk lying on the soil from `at` along the angle `a`, its ear at its end
    private static void BarleyLying(CarMesh m, Vector3 at, float a, float len, int seed)
    {
        var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
        var w = new Vector3(-d.Z, 0, d.X);
        var end = at + d * len + CropY * 6;
        HotelKit.Face(m, BarleyFallen, CropY + w * 0.3f, at - w * 5, at + w * 5, end + w * 5, end - w * 5);
        var tip = end + d * 110 + CropY * 4;
        HotelKit.Face(m, seed % 2 == 0 ? BarleyEar : BarleyEarPale, CropY - w * 0.3f, end - w * 6, end + w * 15, tip + w * 9, tip - w * 9);
    }

    // ---- the gate to the field: a half of a five-bar farm gate (side -1 north, 1 south), its post by the rim's gap and its leaf swung open
    // into the room (west), the origin the gap's middle on the rim's inner edge
    private static Body BuildFieldGate(byte[] header, int side)
    {
        var m = new CarMesh("the gate to the barley field", new[] { -1 }) { Limit = BodyMax };
        const float postX = -100, postZ = 600, postTop = 760, leafLen = 500, leafLow = 110, leafTop = 640;
        var pz = side * postZ;
        // the post: bevelled timber on an iron shoe, a turned cap; the north one a lantern on a bracket over the way through
        HotelKit.BevelBox(m, new Vector3(postX, postTop / 2, pz), new Vector3(130, postTop, 130), 16, Timber);
        HotelKit.HardBox(m, new Vector3(postX, 50, pz), new Vector3(154, 100, 154), IronDark);
        HotelKit.Turned(m, new Vector3(postX, postTop, pz), new[] { (0f, 0f), (86f, 0f), (86f, 20f), (40f, 70f), (0f, 80f) }, 4, TimberDark, 0.5f);
        if (side < 0) Lantern(m, new Vector3(postX + 10, postTop + 230, pz + 150), 1);
        if (side < 0) HotelKit.Rod(m, new Vector3(postX, postTop + 60, pz), new Vector3(postX, postTop + 500, pz), 18, IronDark, 4);
        if (side < 0) HotelKit.Rod(m, new Vector3(postX, postTop + 490, pz), new Vector3(postX + 10, postTop + 490, pz + 150), 14, IronDark, 4);
        // the leaf, open flat along the rim's side of the room: two stiles, five bars, a brace from the hinge's foot to the latch's top
        float x0 = postX - 70, x1 = x0 - leafLen, z = pz;
        foreach (var x in new[] { x0 - 30, x1 + 30 })
            HotelKit.BevelBox(m, new Vector3(x, (leafLow + leafTop) / 2, z), new Vector3(60, leafTop - leafLow, 56), 10, Plank);
        for (var k = 0; k < 5; k++)
        {
            var y = leafLow + 40 + k * (leafTop - leafLow - 80) / 4f;
            HotelKit.BevelBox(m, new Vector3((x0 + x1) / 2, y, z + 6), new Vector3(leafLen - 40, 58, 36), 8, k % 2 == 0 ? Plank : Timber);
        }
        HotelKit.Rod(m, new Vector3(x0 - 40, leafLow + 50, z + 30), new Vector3(x1 + 40, leafTop - 50, z + 30), 22, TimberDark, 4);
        // (its strap hinges on the post, its latch's ring at the far stile)
        foreach (var y in new[] { leafLow + 70f, leafTop - 70 })
            HotelKit.HardBox(m, new Vector3(x0 + 10, y, z + 34), new Vector3(150, 40, 12), IronDark);
        HotelKit.Lathe(m, new Vector3(x1 + 30, (leafLow + leafTop) / 2 + 60, z + 30), Z, X, Y, new[] { (54f, 0f), (54f, 12f), (40f, 16f), (40f, 0f) }, 8, _ => Iron);
        // (the north leaf: a board on its bars, barley painted on it -- what is through the gate)
        if (side < 0)
        {
            var c = new Vector3((x0 + x1) / 2 + 20, (leafLow + leafTop) / 2 + 10, z + 36);
            HotelKit.BevelBox(m, c, new Vector3(300, 330, 20), 6, Board);
            BarleySign(m, new Vector2(c.X, c.Y + 20), 0.62f, c.Z + 11);
        }
        return m.ToBody(header);
    }

    // three ears of barley painted on the doorway's board
    private static void BarleySign(CarMesh m, Vector2 c, float k, float z)
    {
        foreach (var (dx, tilt, s) in new[] { (-70f, -0.28f, 0.9f), (0f, 0f, 1.1f), (70f, 0.28f, 0.9f) })
        {
            var up = new Vector2(MathF.Sin(tilt), MathF.Cos(tilt));
            var across = new Vector2(up.Y, -up.X);
            var foot = c + new Vector2(dx * 0.4f, -150) * k;
            Stroke(m, SignVein, foot, foot + up * 150 * k * s, 9 * k, z);
            for (var g = 0; g < 5; g++)
            {
                var at = foot + up * (150 + g * 34) * k * s;
                foreach (var sd in new[] { -1f, 1f })
                {
                    Ellipse(m, SignEgg, at + across * sd * 17 * k, 16 * k, 24 * k, z + 1, 6, tilt + sd * 0.5f);
                    Stroke(m, SignEggShade, at + across * sd * 22 * k, at + (across * sd * 46 + up * 70) * k, 5 * k, z + 2);
                }
            }
            Ellipse(m, SignEgg, foot + up * (150 + 5 * 34) * k * s, 13 * k, 24 * k, z + 1, 6, tilt);
        }
    }

    // ---- the hens' shed: against the north wall (its back on z 0), its door hanging open
    private const float ShedHalf = 820, ShedDeep = 760, ShedLegs = 180, ShedEaves = 1080, ShedRidge = 1420;
    private static Body BuildHenShed(byte[] header)
    {
        var m = new CarMesh("the clockwork hens' shed", new[] { -1 }) { Limit = BodyMax };
        // the legs, and the floor's frame on them
        foreach (var sx in new[] { -1f, 1f })
            HotelKit.BevelBox(m, new Vector3(sx * (ShedHalf - 70), ShedLegs / 2, ShedDeep - 70), new Vector3(110, ShedLegs, 110), 12, TimberDark);
        HotelKit.BevelBox(m, new Vector3(0, ShedLegs + 30, ShedDeep / 2), new Vector3(2 * ShedHalf, 60, ShedDeep), 10, Timber);
        // the front wall: upright boards, each its own tone, grooves between; the doorway's dark in the middle, the pop-hole west of it
        float y0 = ShedLegs + 60, front = ShedDeep;
        const float doorX0 = -230, doorX1 = 230, doorTop = 930, holeX0 = -640, holeX1 = -400, holeTop = 560;
        const int boards = 14;
        for (var k = 0; k < boards; k++)
        {
            float bx0 = -ShedHalf + k * 2 * ShedHalf / boards, bx1 = bx0 + 2 * ShedHalf / boards;
            var f = k % 3 == 0 ? Timber : k % 3 == 1 ? Plank : new Finish(1 * 16 + 4, 0.7f);
            float lo = y0, hi = ShedEaves;
            var mid = (bx0 + bx1) / 2;
            if (mid > doorX0 && mid < doorX1) lo = doorTop;
            else if (mid > holeX0 && mid < holeX1) lo = holeTop;
            HotelKit.Face(m, f, Z, new Vector3(bx0 + 4, lo, front), new Vector3(bx1 - 4, lo, front), new Vector3(bx1 - 4, hi, front), new Vector3(bx0 + 4, hi, front));
            HotelKit.Unlit(m, Groove, Z, new Vector3(bx1 - 4, lo, front - 2), new Vector3(bx1 + 4, lo, front - 2), new Vector3(bx1 + 4, hi, front - 2), new Vector3(bx1 - 4, hi, front - 2));
        }
        // (the dark inside the doorway and the pop-hole, a perch and two brass keys' glint in the door's)
        HotelKit.Unlit(m, 1 * 16 + 1, Z, new Vector3(doorX0, y0, front - 6), new Vector3(doorX1, y0, front - 6), new Vector3(doorX1, doorTop, front - 6), new Vector3(doorX0, doorTop, front - 6));
        HotelKit.Unlit(m, 1 * 16 + 1, Z, new Vector3(holeX0, y0, front - 6), new Vector3(holeX1, y0, front - 6), new Vector3(holeX1, holeTop, front - 6), new Vector3(holeX0, holeTop, front - 6));
        HotelKit.Rod(m, new Vector3(doorX0 + 20, y0 + 300, front - 4), new Vector3(doorX1 - 20, y0 + 300, front - 4), 16, TimberDark, 4);
        // the door's frame and the pop-hole's
        foreach (var x in new[] { doorX0 - 30, doorX1 + 30 })
            HotelKit.BevelBox(m, new Vector3(x, (y0 + doorTop) / 2, front + 14), new Vector3(60, doorTop - y0, 40), 8, TimberDark);
        HotelKit.BevelBox(m, new Vector3(0, doorTop + 30, front + 14), new Vector3(doorX1 - doorX0 + 120, 60, 40), 8, TimberDark);
        HotelKit.BevelBox(m, new Vector3((holeX0 + holeX1) / 2, holeTop + 22, front + 12), new Vector3(holeX1 - holeX0 + 70, 44, 36), 6, TimberDark);
        // the east wall (the camera's side): boards along it
        for (var k = 0; k < 5; k++)
        {
            float bz0 = k * ShedDeep / 5, bz1 = bz0 + ShedDeep / 5;
            float h0 = ShedRidge - (ShedRidge - ShedEaves) * bz0 / ShedDeep, h1 = ShedRidge - (ShedRidge - ShedEaves) * bz1 / ShedDeep;
            HotelKit.Face(m, k % 2 == 0 ? Timber : Plank, X, new Vector3(ShedHalf, y0, bz0 + 3), new Vector3(ShedHalf, y0, bz1 - 3), new Vector3(ShedHalf, h1, bz1 - 3), new Vector3(ShedHalf, h0, bz0 + 3));
        }
        // the lean-to roof: corrugated iron, each corrugation a ridge of two slopes, overhanging the front and the ends
        const int waves = 22;
        float rx0 = -ShedHalf - 90, rx1 = ShedHalf + 90, over = 150;
        var slope = Vector3.Normalize(new Vector3(0, ShedEaves - ShedRidge, ShedDeep));
        var back = new Vector3(0, ShedRidge + 30, 0);
        var eave = back + slope * ((ShedDeep + over) / slope.Z);
        var rise = Vector3.Normalize(Vector3.Cross(X, slope)) * -1;
        if (rise.Y < 0) rise = -rise;
        var iron = new Finish(11 * 16 + 4, 0.9f); var ironDark = new Finish(11 * 16 + 2, 0.8f); var rust = new Finish(5 * 16 + 3, 0.7f);
        for (var k = 0; k < waves; k++)
        {
            float wx0 = rx0 + k * (rx1 - rx0) / waves, wx1 = wx0 + (rx1 - rx0) / waves, wm = (wx0 + wx1) / 2;
            Vector3 B(float x, float up) => new Vector3(x, back.Y, back.Z) + rise * up;
            Vector3 E(float x, float up) => new Vector3(x, eave.Y, eave.Z) + rise * up;
            var f = k % 7 == 3 ? rust : iron;
            HotelKit.Face(m, f, rise - X * 0.6f, B(wx0, 0), B(wm, 26), E(wm, 26), E(wx0, 0));
            HotelKit.Face(m, k % 7 == 3 ? rust : ironDark, rise + X * 0.6f, B(wm, 26), B(wx1, 0), E(wx1, 0), E(wm, 26));
        }
        // (its fascia along the eave, a gutter's worth of timber)
        HotelKit.BevelBox(m, new Vector3(0, eave.Y - 40, eave.Z - 20), new Vector3(rx1 - rx0, 60, 40), 8, TimberDark);
        // a row of hooks under the eave east of the door: the hens' winding keys, three hung, the rest gone
        for (var k = 0; k < 5; k++)
        {
            var hx = doorX1 + 110 + k * 95;
            HotelKit.Rod(m, new Vector3(hx, 860, front), new Vector3(hx, 860, front + 40), 8, IronDark, 4);
            if (k is 0 or 2 or 3)
            {
                HotelKit.Rod(m, new Vector3(hx, 850, front + 30), new Vector3(hx, 720, front + 30), 9, BrassF, 4);
                Ellipse(m, SignKey, new Vector2(hx - 26, 690), 24, 34, front + 32, 8);
                Ellipse(m, SignKey, new Vector2(hx + 26, 690), 24, 34, front + 32, 8);
            }
        }
        // the hen painted on the front over the pop-hole: the farm's egg, as its signs have it
        EggSign(m, new Vector2((holeX0 + holeX1) / 2 + 10, 800), 0.6f, front + 2);
        // the pop-hole's ramp down to the yard: a plank with cleats
        var top = new Vector3((holeX0 + holeX1) / 2, y0, front);
        var foot = new Vector3((holeX0 + holeX1) / 2, 0, front + 620);
        var run = Vector3.Normalize(foot - top);
        var rampUp = Vector3.Normalize(Vector3.Cross(X, run));
        if (rampUp.Y < 0) rampUp = -rampUp;
        HotelKit.Face(m, Plank, rampUp, top - X * 100, top + X * 100, foot + X * 100, foot - X * 100);
        HotelKit.Face(m, TimberDark, X, top + X * 100, foot + X * 100, foot + X * 100 - rampUp * 30, top + X * 100 - rampUp * 30);
        for (var k = 1; k < 6; k++)
        {
            var c = Vector3.Lerp(top, foot, k / 6f) + rampUp * 10;
            HotelKit.HardBox(m, c, new Vector3(200, 20, 30), TimberDark);
        }
        // the door, hanging open on its lower hinge: swung out east of the doorway, leaning, its top corner dropped
        var hinge = new Vector3(doorX1 + 60, y0 + 20, front + 30);
        var q = Quaternion.CreateFromAxisAngle(Y, 0.5f) * Quaternion.CreateFromAxisAngle(Z, -0.16f);
        var from = m.Count;
        const float dw = 440, dh = 700;
        HotelKit.BevelBox(m, new Vector3(dw / 2, dh / 2, 0), new Vector3(dw, dh, 44), 8, Board);
        for (var k = 1; k < 4; k++)
            HotelKit.Unlit(m, Groove, Z, new Vector3(k * dw / 4 - 4, 20, 23), new Vector3(k * dw / 4 + 4, 20, 23), new Vector3(k * dw / 4 + 4, dh - 20, 23), new Vector3(k * dw / 4 - 4, dh - 20, 23));
        foreach (var y in new[] { 130f, dh - 130 })
            HotelKit.BevelBox(m, new Vector3(dw / 2, y, 34), new Vector3(dw - 30, 80, 26), 6, Timber);
        HotelKit.Rod(m, new Vector3(30, 150, 36), new Vector3(dw - 30, dh - 150, 36), 22, Timber, 4);
        // (the hasp, forced: its staple bent out)
        HotelKit.HardBox(m, new Vector3(dw - 40, dh / 2, 50), new Vector3(90, 36, 10), Iron);
        m.MoveFrom(from, v => hinge + Vector3.Transform(v, q));
        // the padlock on the floor before the door, its shackle open
        var lockAt = new Vector3(80, 0, front + 330);
        HotelKit.BevelBox(m, lockAt + new Vector3(0, 22, 0), new Vector3(90, 44, 70), 8, BrassF);
        HotelKit.Rod(m, lockAt + new Vector3(-30, 30, -30), lockAt + new Vector3(-30, 40, -110), 9, Iron, 4);
        HotelKit.Rod(m, lockAt + new Vector3(-30, 40, -110), lockAt + new Vector3(50, 44, -120), 9, Iron, 4);
        return m.ToBody(header);
    }
}
