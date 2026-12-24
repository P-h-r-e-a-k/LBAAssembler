using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Polar;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The park's wear and life on its models (2026-12-24: "stickers on the ramps' sides and the vending machine, more of our own graffiti
// on ... the hall's walls ... Tunnel mouths where the mine goes on"):
//   - graffiti on the tiers' faces: a piece each on the north ledge's face west of the Temple Steps, the lift landing's east face, the
//     Deck's west face over the junction and the Deck's south face over the pit plaza -- a panel lying on the face's slope, the words
//     the park's own (ParkGraffiti);
//   - stickers: small rectangles of colour, one on another, on the mini ramp's south back and (ParkModels.Soda) the soda machine's sides;
//   - the mouths of the mine's ways in: a timber frame with a dark way behind it at the lift's door on the lift landing and at the
//     temple's door under the sign, standing proud of the rock (a hole in the wall itself would be hidden by the wall's own faces).
// The models collide with nothing.
internal static partial class ParkModels
{
    private const int WearPage = 4;
    // a tier's face: its top edge's line and its foot's a cell out (cells), the stretch of it the piece is on (cells along it, left to
    // right as one in front of it sees it), the piece's foot over the floor
    private sealed record FacePiece(string Name, double TopX, double TopZ, double FootX, double FootZ, double AlongX, double AlongZ, double Span, ParkGraffiti.Look Look);
    private static readonly FacePiece[] FacePieces =
    {
        // (south-facing: left the west)
        new("the north ledge's face", 25.4, 6, 25.4, 7, 1, 0, 3.4, new(ParkGraffiti.Style.ThrowUp, "PUMP", (236, 200, 96), (196, 120, 40), (40, 26, 30), (60, 110, 120), 71, Size: 1.2)),
        new("the Deck's south face", 76.5, 33, 76.5, 34, 1, 0, 5, new(ParkGraffiti.Style.Piece, "DROP", (150, 210, 200), (36, 110, 120), (34, 24, 44), (200, 90, 60), 72)),
        // (east-facing: left the south; west-facing: left the north)
        new("the lift landing's east face", 24, 13.2, 25, 13.2, 0, -1, 5, new(ParkGraffiti.Style.Piece, "ROLL", (240, 170, 120), (180, 50, 44), (40, 24, 40), (70, 130, 100), 73, Fade: 0.3)),
        new("the Deck's west face", 66, 8.6, 65, 8.6, 0, 1, 5, new(ParkGraffiti.Style.Piece, "CARVE", (170, 200, 120), (60, 120, 60), (30, 30, 44), (210, 150, 70), 74)),
    };
    private const float FaceArtFoot = 760, FaceArtHigh = 63 * TexelUnits, FaceArtOff = 26;

    private static void ParkWear(Dictionary<Tex, (int X, int Y)> place, PolarTextures.Pages pages, byte[] palette, List<Piece> pieces, List<string> log)
    {
        int C(int r, int g, int b) => SnowColour.Nearest(palette, r, g, b);
        float floor = (float)ParkDesign.Floor, drop = (float)(ParkDesign.Upper - ParkDesign.Floor);
        var counts = new List<string>();
        OnPage(WearPage, () =>
        {
            // ---- the graffiti on the tiers' faces
            var painted = 0;
            // (a tile put on the page first: a picture is given no place on a page not yet begun)
            atlas!.Tile(Tex.Timber, WearPage);
            foreach (var f in FacePieces)
            {
                var span = (float)(f.Span * 512);
                if (PaintOn(pages, palette, $"face piece {f.Look.Word}", f.Look, 128, 64, span, FaceArtHigh, ParkDesign.Kind.Concrete, (s, y) => (s, y), log, WearPage) is not { } art) continue;
                // (a point of the face `h` over the floor, `s` along the piece: on the slope from the foot's line to the top's, and off it)
                Vector3 top = new((float)f.TopX * 512, 0, (float)f.TopZ * 512), foot = new((float)f.FootX * 512, 0, (float)f.FootZ * 512), along = new((float)f.AlongX, 0, (float)f.AlongZ);
                var outward = Vector3.Normalize(foot - top);
                var normal = Vector3.Normalize(outward * drop + Vector3.UnitY * 512);
                Vector3 At(float s, float h) => foot + (top - foot) * (h / drop) + along * s + new Vector3(0, floor + h, 0) + normal * FaceArtOff;
                var origin = At(span / 2, FaceArtFoot);
                var m = new Mesh(place);
                const int Cols = 4;
                for (var k = 0; k < Cols; k++)
                {
                    float s0 = span * k / Cols, s1 = span * (k + 1) / Cols;
                    var (c0, c1) = Columns(art, k, 0, Cols);
                    var ids = new[] { At(s0, FaceArtFoot), At(s1, FaceArtFoot), At(s1, FaceArtFoot + FaceArtHigh), At(s0, FaceArtFoot + FaceArtHigh) }.Select(v => m.P(v - origin)).ToArray();
                    m.Art(ids, new[] { (c0, art.H - 0.5f), (c1, art.H - 0.5f), (c1, 0.5f), (c0, 0.5f) }, art, normal);
                }
                Put(pieces, $"graffiti on {f.Name}: {f.Look.Word}", m.Body(), origin.X, origin.Y, origin.Z, 0);
                painted++;
            }
            counts.Add($"{painted} pieces of graffiti on the tiers' faces");

            // ---- stickers on the mini ramp's south back (its plane a little out from the back panel, facing south)
            {
                float z = (float)(ParkDesign.MiniSouth * 512) + 700 + 7, x0 = (float)(ParkDesign.MiniX0 * 512) + 500, x1 = (float)(ParkDesign.MiniX1 * 512) - 500;
                var m = new Mesh(place);
                var origin = new Vector3((x0 + x1) / 2, floor, z);
                Stickers(m, C, new Vector3(-(x1 - x0) / 2, 240, 0), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, x1 - x0, 520, 14, 81);
                Put(pieces, "stickers on the mini ramp's back", m.Body(), origin.X, origin.Y, origin.Z, 0);
                counts.Add("stickers on the mini ramp's back and the soda machine");
            }

            // ---- the mouths of the mine's ways in (beta 0: their front the south)
            var lift = ParkDesign.LiftDoor; var temple = ParkDesign.TempleDoor;
            Put(pieces, "the mouth of the lift's shaft", Mouth(place, C, 1500, 1500, hazard: true), (lift.X0 + lift.X1) / 2 * 512, (float)ParkDesign.Upper, 5.45 * 512, 0);
            Put(pieces, "the mouth of the temple's way", Mouth(place, C, 1300, 1180, hazard: false), (temple.X0 + temple.X1) / 2 * 512, (float)ParkDesign.Upper, 3.1 * 512, 0);
            counts.Add("a timber mouth at the lift's door and at the temple's");
        });
        log.Add($"the park's wear: {string.Join("; ", counts)}");
    }

    // Stickers on a flat face: `count` of them strewn over a patch `wide` by `high` from `corner` (along `right` and `up`, the face looking
    // `normal`) -- each a rectangle of one colour, most with a smaller one of another on it
    private static void Stickers(Mesh m, Func<int, int, int, int> C, Vector3 corner, Vector3 right, Vector3 up, Vector3 normal, float wide, float high, int count, int seed)
    {
        int[] colours = { C(200, 60, 40), C(214, 170, 40), C(60, 130, 70), C(70, 100, 170), C(228, 224, 214), C(34, 32, 34), C(220, 120, 40), C(150, 90, 150) };
        var rng = new Random(seed);
        for (var k = 0; k < count; k++)
        {
            float w = 70 + rng.Next(90), h = 50 + rng.Next(70), x = rng.NextSingle() * (wide - w), y = rng.NextSingle() * (high - h);
            int a = rng.Next(colours.Length), b = (a + 1 + rng.Next(colours.Length - 1)) % colours.Length;
            void Rect(float rx, float ry, float rw, float rh, float off, int colour) =>
                m.Plain(new[] { (rx, ry), (rx + rw, ry), (rx + rw, ry + rh), (rx, ry + rh) }.Select(q => m.P(corner + right * q.Item1 + up * q.Item2 + normal * off)).ToArray(), colour, normal);
            Rect(x, y, w, h, 0, colours[a]);
            if (rng.Next(4) > 0) Rect(x + w * 0.2f, y + h * 0.25f, w * 0.6f, h * 0.5f, 3, colours[b]);
        }
    }

    // A mouth of the mine, its own frame: x across (its middle 0), y up from the floor, z out of the rock (0 the dark way's plane) --
    // two timber posts and a lintel over them, proud of the dark; in the dark a second, smaller frame further in and a third, each
    // darker; a board of yellow and black on the lintel and two cables up from it for the lift's
    private static Body Mouth(Dictionary<Tex, (int X, int Y)> place, Func<int, int, int, int> C, float wide, float high, bool hazard)
    {
        var m = new Mesh(place);
        int dark = C(18, 15, 14), wood = C(88, 62, 40), far = C(52, 38, 26), farther = C(34, 25, 18), steel = C(112, 114, 118);
        float hw = wide / 2;
        int[] Q(params Vector3[] c) => c.Select(m.P).ToArray();
        m.Plain(Q(new(-hw, 0, 0), new(hw, 0, 0), new(hw, high, 0), new(-hw, high, 0)), dark, Vector3.UnitZ);
        // (the frames further in: drawn on the dark, each two posts and a lintel as flat faces)
        foreach (var (scale, colour, off) in new[] { (0.74f, far, 4f), (0.5f, farther, 8f) })
        {
            float w = hw * scale, h = high * scale + high * (1 - scale) * 0.45f, y0 = high * (1 - scale) * 0.3f, t = 90 * scale;
            m.Plain(Q(new(-w, y0, off), new(-w + t, y0, off), new(-w + t, h, off), new(-w, h, off)), colour, Vector3.UnitZ);
            m.Plain(Q(new(w - t, y0, off), new(w, y0, off), new(w, h, off), new(w - t, h, off)), colour, Vector3.UnitZ);
            m.Plain(Q(new(-w, h, off), new(w, h, off), new(w, h + t, off), new(-w, h + t, off)), colour, Vector3.UnitZ);
        }
        // the frame: posts and lintel of rough timber
        var square = new (float A, float B)[] { (-95, -95), (95, -95), (95, 95), (-95, 95) };
        foreach (var side in new[] { -1f, 1f })
            Bar(m, new[] { new Vector3(side * (hw + 95), -20, 120), new Vector3(side * (hw + 95), high + 40, 120) }, Vector3.UnitX, Vector3.UnitZ, square, Tex.Timber, wood, false, false);
        var beam = new (float A, float B)[] { (-110, 110), (110, 110), (110, -110), (-110, -110) };
        Bar(m, new[] { new Vector3(-hw - 330, high + 150, 120), new Vector3(hw + 330, high + 150, 120) }, Vector3.UnitZ, Vector3.UnitY, beam, Tex.Timber, wood, true, true);
        if (hazard)
        {
            m.Textured(Q(new(-hw, high - 170, 236), new(hw, high - 170, 236), new(hw, high + 30, 236), new(-hw, high + 30, 236)),
                new[] { (0f, 0f), (wide, 0f), (wide, 200f), (0f, 200f) }, Tex.Hazard, Vector3.UnitZ);
            foreach (var side in new[] { -1f, 1f })
                Tube(m, new[] { new Vector3(side * hw * 0.45f, high + 260, 60), new Vector3(side * hw * 0.45f, high + 2400, 60) }, 14, 4, steel, caps: false);
        }
        return m.Body();
    }
}
