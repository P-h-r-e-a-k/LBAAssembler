using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Ballroom.BallroomRoom;

namespace LBAAssembler.Terrain.Ballroom;

// The bandstand's two great instruments:
//   - the concert harp before the harpist (BandSeats' harp), turned as she is, leaning back to her right shoulder: a gilt base on its feet,
//     the soundbox rising back to her, its ivory soundboard, the fluted pillar to a crown of gilt leaves, the neck's S curving between
//     them, its strings drawn as they shine (the Cs red, the Fs blue, as a harp's are);
//   - the grand piano at the pianist's (BandSeats' piano), its keyboard before him, its body stretching east along the bandstand's north
//     end: black lacquer, its rim's moulding catching the light, a gilt line round it; the lid raised on its stick towards the floor, the
//     gilt frame and the strings inside; the keys, the music desk with its music, three turned legs, the pedals' lyre.
internal static partial class BallroomProps
{
    public const int Harp = 83, GrandPiano = 84;

    private static Seat HarpSeat => BandSeats.First(s => s.What == Instrument.Harp);
    private static Seat PianoSeat => BandSeats.First(s => s.What == Instrument.Piano);
    // (the harp's foot: before the harpist, its strings' plane through her middle -- her hands either side of it, StringsFront before her
    // place, the strings there from her knees up past her shoulders -- its soundbox leaning back towards her)
    private static Vector3 HarpAt => OnBand(HarpSeat.X, HarpSeat.Z) + Forward(HarpSeat.Beta) * 210;
    // (the piano's origin: the case's front at the keys' back, east of the pianist -- the keys from 250 to 460 before his place, their
    // top KeysOver over the bandstand; the piano's length east, its straight side north)
    private const float PianoKeys = 300, PianoAt = 480, PianoLength = 1840, PianoHalf = 585, KeysOver = SeatTop + 230;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> InstrumentBodies => new (int, string, Func<byte[], Body>)[]
    {
        (Harp, "the orchestra's concert harp", BuildHarp),
        (GrandPiano, "the orchestra's grand piano", BuildPiano),
    };

    private static short[]? InstrumentBox(int generic) => generic switch
    {
        // (the harp's: tight round its foot and up its height, as turned -- so it sorts before the harpist behind it)
        Harp => HarpBox(),
        // (the piano's: its body, from the keys' back (the pianist's hands over them drawn after it) to its tail, up to its raised lid)
        GrandPiano => new short[] { 0, 0, (short)-PianoHalf, (short)PianoLength, 1760, (short)PianoHalf },
        _ => null,
    };

    // (the harp's box: round its middle, a little before its foot -- clear of the harpist, so it sorts before her)
    private static short[] HarpBox()
    {
        var c = Forward(HarpSeat.Beta) * 90;
        return new short[] { (short)(c.X - 150), 0, (short)(c.Z - 150), (short)(c.X + 150), 1480, (short)(c.Z + 150) };
    }

    private static IEnumerable<Placement> InstrumentPlacements()
    {
        var h = HarpAt;
        yield return new(Kind.Prop, Harp, BandOrigin.X + (int)h.X, BandTop, BandOrigin.Z + (int)h.Z);
        yield return new(Kind.Prop, GrandPiano, PianoSeat.X + (int)PianoAt, BandTop, PianoSeat.Z);
    }

    // ---- the harp, built in its own axes (its plane x 0, the pillar towards +z, away from the harpist; the soundbox back towards her)
    // and turned to her
    private static Body BuildHarp(byte[] header)
    {
        var m = Mesh("the orchestra's concert harp");
        Placed(m, Vector3.Zero, HarpSeat.Beta, () => HarpBody(m));
        return Done(m, header);
    }

    private static void HarpBody(CarMesh m)
    {
        // the base: a gilt plinth on four feet, the pedals' slots along its front
        HotelKit.BevelBox(m, new Vector3(0, 80, 10), new Vector3(250, 110, 420), 16, GiltDeep);
        foreach (var (x, z) in new[] { (-100f, -170f), (100f, -170f), (-100f, 190f), (100f, 190f) })
            HotelKit.Turned(m, new Vector3(x, 0, z), new[] { (30f, 0f), (36f, 14f), (22f, 26f) }, 4, Gilt, 0.5f);
        // the soundbox: from the base's back up and back to the harpist's shoulder, round behind, broad at its foot, narrow at its head;
        // its soundboard (towards the strings) ivory with a gilt band
        Vector3 boxFoot = new(0, 130, 110), boxHead = new(0, 1150, -170);
        var along = Vector3.Normalize(boxHead - boxFoot);
        var toStrings = Vector3.Normalize(Vector3.Cross(along, X));   // (up and forward from the soundbox's line)
        if (toStrings.Z < 0) toStrings = -toStrings;
        var len = (boxHead - boxFoot).Length();
        HotelKit.Lathe(m, boxFoot, along, X, -toStrings, new[] { (0f, -20f), (112f, 0f), (104f, len * 0.3f), (76f, len * 0.7f), (44f, len), (0f, len + 30) }, 6,
            k => k == 0 ? GiltDeep : Gilt, 0.5f);
        // (the soundboard on the soundbox's face towards the strings: its radius there, as the profile tapers)
        float Radius(float t) => 112 - 68 * t;
        Vector3 Board(float t, float half) => Vector3.Lerp(boxFoot, boxHead, t) + toStrings * (Radius(t) * 0.92f) + X * half;
        HotelKit.Face(m, Ivory, toStrings, Board(0.04f, -70), Board(0.04f, 70), Board(0.95f, 26), Board(0.95f, -26));
        HotelKit.Face(m, GiltPale, toStrings, Board(0.04f, -12) + toStrings * 3, Board(0.04f, 12) + toStrings * 3, Board(0.95f, 6) + toStrings * 3, Board(0.95f, -6) + toStrings * 3);

        // the pillar: straight up from the base's front, fluted, a crown of gilt leaves at its head
        Vector3 pillarFoot = new(0, 135, 180), crown = new(0, 1380, 130);
        var up = Vector3.Normalize(crown - pillarFoot);
        var plen = (crown - pillarFoot).Length();
        HotelKit.Lathe(m, pillarFoot, up, X, Vector3.Normalize(Vector3.Cross(up, X)), new[]
        {
            (54f, 0f), (54f, 30f), (40f, 60f), (34f, 120f), (30f, plen - 160), (40f, plen - 140), (34f, plen - 120), (62f, plen - 30), (70f, plen), (0f, plen + 20),
        }, 6, k => k is 2 or 5 or 7 ? GiltPale : Gilt);
        foreach (var a in new[] { -1024, 0, 1024, 2048 })
            Placed(m, crown - up * 110, a, () => Acanthus(m, new Vector3(0, 0, 40), 70, 120, a == 0 ? GiltPale : Gilt));
        HotelKit.Orb(m, crown + up * 50, 36, GiltPale, 6, 3);

        // the neck: from the soundbox's head, up in a swell, down over the middle and up to the crown -- its S
        var neck = Curve(new[] { boxHead + new Vector3(0, 10, 10), new Vector3(0, 1290, -80), new Vector3(0, 1240, 20), new Vector3(0, 1345, 100), crown + new Vector3(0, 0, 10) }, 2);
        Tube(m, neck, i => 34 - i * 1.2f, 4, Gilt);
        // a scroll at the neck's back end
        Tube(m, Curve(new[] { boxHead + new Vector3(0, 20, 0), boxHead + new Vector3(0, 90, -60), boxHead + new Vector3(0, 40, -110), boxHead + new Vector3(0, 0, -70) }, 2), 18, 4, GiltPale);

        // the strings: from the neck down to the soundboard's middle line, drawn as they shine -- ivory, the Cs red, the Fs blue
        var view = Vector3.Normalize(CameraWay(HarpSeat.Beta));
        const int Strings = 13;
        for (var k = 0; k < Strings; k++)
        {
            var t = (k + 0.5f) / Strings;
            var top = neck[Math.Min(neck.Length - 1, (int)(t * (neck.Length - 1)) + 0)] - Y * 26;
            // (each string from its point on the board straight up to the neck above it)
            var at = (top.Z - boxFoot.Z) / (boxHead.Z - boxFoot.Z);
            var foot = Vector3.Lerp(boxFoot, boxHead, at) + toStrings * (Radius(at) + 6);
            if (top.Z > boxFoot.Z - 20 || foot.Y >= top.Y - 60) continue;
            var side = Vector3.Normalize(Vector3.Cross(top - foot, view)) * 4;
            var colour = k % 7 == 0 ? 4 * 16 + 10 : k % 7 == 3 ? 12 * 16 + 9 : 2 * 16 + 13;
            HotelKit.Unlit(m, colour, view, foot - side, foot + side, top + side, top - side);
        }
    }

    // ---- the grand piano, built in the room's axes from its origin (the keys' front edge's middle): its length east (+x), its straight
    // side north (-z), its bentside curving south, the lid hinged along the straight side and raised towards the south
    private static Body BuildPiano(byte[] header)
    {
        var m = Mesh("the orchestra's grand piano");
        const float Rim = 300, Top = KeysOver + 88, Foot = Top - Rim, L = PianoLength, H = PianoHalf;
        // the case's outline seen from above, walked round anticlockwise from the treble cheek's front (south) -- the rim's out is then
        // away from the inside
        var outline = new Vector3[]
        {
            new(0, Foot, H), new(420, Foot, H), new(700, Foot, 520), new(980, Foot, 330), new(1250, Foot, 120), new(1520, Foot, -60), new(1720, Foot, -230),
            new(L, Foot, -400), new(L - 60, Foot, -540), new(L - 200, Foot, -H), new(0, Foot, -H),
        };
        var rim = new (float O, float H)[] { (14, 0), (14, 26), (0, 44), (0, Rim - 30), (-16, Rim - 4), (-30, Rim), (-30, Rim), (-64, Rim), (-64, Rim - 90) };
        Sweep(m, outline, Y, rim, k => k is 4 or 5 ? GiltPale : k is 6 or 7 ? Lacquer : k == 0 ? LacquerUnder : Lacquer, closed: true, sharp: 50);

        // inside: the gilt frame over the soundboard, its struts, the strings across it
        var hub = new Vector3(L * 0.45f, Top - 110, 0);
        m.Light = Gilt.Light;
        var plate = outline.Select(p => m.P(0, hub + (new Vector3(p.X, Top - 110, p.Z) - hub) * 0.88f)).ToArray();
        var centre = m.P(0, hub);
        for (var k = 0; k < plate.Length; k++) m.In(new[] { centre, plate[k], plate[(k + 1) % plate.Length] }, GiltDeep.Colour, m.At(centre) + Y * 1000);
        foreach (var (a, b) in new[] { (new Vector3(220, 0, -420), new Vector3(1500, 0, -300)), (new Vector3(220, 0, 0), new Vector3(1100, 0, 200)), (new Vector3(240, 0, 380), new Vector3(700, 0, 420)) })
            Tube(m, new[] { a + Y * (Top - 100), b + Y * (Top - 100) }, 22, 3, Gilt);
        for (var k = 0; k < 9; k++)
        {
            var z = -H + 90 + k * 118;
            var end = z < -400 ? L - 120 : z < -150 ? 1650 : z < 100 ? 1350 : z < 330 ? 1050 : 720;
            HotelKit.Unlit(m, 3 * 16 + 11, Y, new(160, Top - 92, z - 5), new(end, Top - 92, z - 5), new(end, Top - 92, z + 5), new(160, Top - 92, z + 5));
        }

        // the lid: hinged along the straight side, raised 52 degrees towards the south on its stick; its top lacquer, its underside a
        // shade lighter with the maker's gilt name
        const float Raise = 52 * MathF.PI / 180;
        Vector3 Lid(Vector3 p, float off) { var d = p.Z + H; return new Vector3(p.X, Top + d * MathF.Sin(Raise) + off * MathF.Cos(Raise), -H + d * MathF.Cos(Raise) - off * MathF.Sin(Raise)); }
        var lidOutline = outline.Select(p => new Vector3(p.X, 0, p.Z)).ToArray();
        var lidCentre = new Vector3(L * 0.45f, 0, 0);
        var lidUp = new Vector3(0, MathF.Cos(Raise), -MathF.Sin(Raise));
        foreach (var (off, f, n) in new[] { (24f, Lacquer, lidUp), (0f, LacquerUnder, -lidUp) })
        {
            m.Light = f.Light;
            var ring = lidOutline.Select(p => m.P(0, Lid(p, off))).ToArray();
            var c = m.P(0, Lid(lidCentre, off));
            for (var k = 0; k < ring.Length; k++) m.In(new[] { c, ring[k], ring[(k + 1) % ring.Length] }, f.Colour, m.At(c) + n * 1000);
        }
        HotelKit.Face(m, GiltPale, -lidUp, Lid(new(560, 0, -60), -3), Lid(new(900, 0, -60), -3), Lid(new(900, 0, 40), -3), Lid(new(560, 0, 40), -3));
        // (its edge, where the camera sees it: along the bentside)
        for (var k = 0; k + 1 < 6; k++)
        {
            Vector3 a = lidOutline[k], b = lidOutline[k + 1];
            HotelKit.Face(m, Lacquer, Vector3.Normalize(new Vector3(b.Z - a.Z, 0, a.X - b.X) * -1 + Z * 0.3f), Lid(a, 0), Lid(b, 0), Lid(b, 24), Lid(a, 24));
        }
        Tube(m, new[] { new Vector3(900, Top, 330), Lid(new Vector3(900, 0, 330), -4) }, 12, 3, Lacquer);

        // the keys: the keybed before the case, the white keys, the black ones in their twos and threes, the cheek blocks either end, the
        // fallboard behind them
        HotelKit.BevelBox(m, new Vector3(-PianoKeys / 2 + 30, Top - 120, 0), new Vector3(PianoKeys - 60, 60, 2 * H - 140), 10, Lacquer);
        HotelKit.Face(m, Linen, Y, new(-PianoKeys + 70, Top - 88, -H + 80), new(-20, Top - 88, -H + 80), new(-20, Top - 88, H - 80), new(-PianoKeys + 70, Top - 88, H - 80));
        HotelKit.Face(m, LinenShade, X * -1, new(-PianoKeys + 70, Top - 120, -H + 80), new(-PianoKeys + 70, Top - 88, -H + 80), new(-PianoKeys + 70, Top - 88, H - 80), new(-PianoKeys + 70, Top - 120, H - 80));
        var keyW = (2 * H - 160) / 52f;
        for (var octave = 0; octave < 7; octave++)
            foreach (var (from, count) in new[] { (1, 2), (4, 3) })
            {
                float z0 = -H + 80 + (octave * 7 + from) * keyW - keyW * 0.3f, z1 = z0 + (count - 1) * keyW + keyW * 0.6f;
                HotelKit.Unlit(m, 3 * 16 + 1, Y, new(-PianoKeys + 160, Top - 84, z0), new(-20, Top - 84, z0), new(-20, Top - 84, z1), new(-PianoKeys + 160, Top - 84, z1));
            }
        foreach (var s in new[] { -1f, 1f })
            HotelKit.BevelBox(m, new Vector3(-PianoKeys / 2 + 30, Top - 60, s * (H - 40)), new Vector3(PianoKeys - 60, 120, 80), 12, Lacquer);
        HotelKit.Face(m, Lacquer, -X, new(-16, Top - 88, -H + 80), new(-16, Top + 40, -H + 80), new(-16, Top + 40, H - 80), new(-16, Top - 88, H - 80));
        HotelKit.Face(m, GiltPale, -X, new(-18, Top - 10, -60), new(-18, Top + 10, -60), new(-18, Top + 10, 60), new(-18, Top - 10, 60));
        // the music desk, leaning back over the strings, the music on it
        Placed(m, new Vector3(120, Top + 190, 0), 3072, () => Desk(m, Vector3.Zero, 760, 300, 0.32f, 3));

        // the legs: two at the keys' ends, one at the tail; black lacquer, turned, a gilt collar and a brass castor
        foreach (var (x, z) in new[] { (60f, -H + 70), (60f, H - 70), (L - 260, -H + 140) })
            HotelKit.Lathe(m, new Vector3(x, 0, z), Y, X, Z, new[]
            {
                (0f, 0f), (40f, 0f), (40f, 30f), (40f, 30f), (60f, 60f), (44f, 200f), (54f, 300f), (54f, 300f), (70f, 330f), (84f, Foot - 30), (84f, Foot),
            }, 5, k => k is 1 or 2 or 6 or 7 ? GiltPale : Lacquer, 0.5f);
        // the pedals' lyre under the keys' middle, the three pedals
        foreach (var s in new[] { -1f, 1f })
            Tube(m, Curve(new[] { new Vector3(200, Foot, s * 40), new Vector3(200, 340, s * 90), new Vector3(200, 160, s * 50), new Vector3(200, 90, s * 60) }, 1), 14, 3, Lacquer);
        HotelKit.BevelBox(m, new Vector3(190, 60, 0), new Vector3(110, 80, 260), 10, Lacquer);
        foreach (var z in new[] { -70f, 0f, 70f })
            HotelKit.Face(m, GiltPale, Y, new(120, 70, z - 16), new(150, 70, z - 16), new(150, 70, z + 16), new(120, 70, z + 16));
        return Done(m, header);
    }
}
