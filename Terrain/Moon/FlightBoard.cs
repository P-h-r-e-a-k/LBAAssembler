using System.Numerics;
using LBAAssembler.Characters;
using LBAAssembler.Terrain.BuTemple;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Moon.MoonGear;

namespace LBAAssembler.Terrain.Moon;

// Dispatch's flight board (the plan of 2026-12-28), on the diamond building's west wall over the three pedestals: a flight to Otringal in
// letters of light, and how it stands -- waiting for HAL, after the race, boarding -- with a pair of lamps that blink by turns while it
// waits or boards. Its words are in the game's text language: a body for each state in each of the six (the engine keeps the language in
// game variable LanguageVar, RACEMOD.CPP), so it is modelled words, not a texture's, like everything else on these walls.
// Its middle at the origin, its face to +x (its actor's beta 0), read from +z to -z: from the west hall's floor, left to right.
internal static class FlightBoard
{
    // the game's text language: 0 English, 1 French, 2 German, 3 Spanish, 4 Italian, 5 Portuguese (RACEMOD.CPP LANGUAGE_VAR)
    public const int LanguageVar = 403, Languages = 6;
    public const int First = 70, Blink = 690, BlinkFast = 691;
    // state 0: HAL is ill; 1: he is well, the race to come; 2: won
    public static int Body(int state, int language) => First + state * Languages + language;

    private static readonly string[] To = { "OTRINGAL", "OTRINGAL", "OTRINGAL", "OTRINGAL", "OTRINGAL", "OTRINGAL" };
    private static readonly string[][] How =
    {
        new[] { "WAITING FOR HAL", "ATTEND HAL", "WARTET AUF HAL", "ESPERANDO A HAL", "IN ATTESA DI HAL", "AGUARDANDO HAL" },
        new[] { "AFTER THE RACE", "APRES LA COURSE", "NACH DEM RENNEN", "TRAS LA CARRERA", "DOPO LA GARA", "DEPOIS DA CORRIDA" },
        new[] { "BOARDING PAD B", "EMBARQUEZ PISTE B", "EINSTIEG PLATZ B", "EMBARQUE PISTA B", "IMBARCO PISTA B", "EMBARQUE PISTA B" },
    };

    private const float Long = 4900, High = 1020, Dot = 40;
    public static readonly (int Generic, string Name, Func<byte[], Body> Build, short[]? Box)[] Bodies = Enumerable.Range(0, 3).SelectMany(state => Enumerable.Range(0, Languages).Select(language =>
        (Body(state, language), $"the flight board: {To[language]}: {How[state][language]}", (Func<byte[], Body>)(h => Make(h, state, language)), (short[]?)new short[] { 0, 0, -200, 60, 400, 200 }))).ToArray();

    private static Body Make(byte[] header, int state, int language)
    {
        var body = new CarMesh("the flight board", new[] { -1, 0, 0 }) { Limit = LbaBodyStudio.Body.RacingLimit };
        var m = body;
        // the case: a steel surround, bevelled, the black glass sunk in it, two brackets, a cowl over it with three lamps' glow
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, V(40, 0, s * (Long / 2 + 36)), V(110, High + 150, 72), 16, Steel);
            HotelKit.BevelBox(m, V(40, s * (High / 2 + 36), 0), V(110, 72, Long), 16, s > 0 ? Teal : Steel);
            foreach (var y in new[] { -1f, 1f }) HotelKit.Orb(m, V(100, y * (High / 2 + 36), s * (Long / 2 + 36)), 22, Chrome, 6, 3);
        }
        Mark(m, 208, X, V(24, -High / 2, -Long / 2), V(24, High / 2, -Long / 2), V(24, High / 2, Long / 2), V(24, -High / 2, Long / 2));
        // a line between the two rows, and the unlit dots' faint rows behind the letters
        Mark(m, 50, X, V(26, -8, -Long / 2 + 60), V(26, 8, -Long / 2 + 60), V(26, 8, Long / 2 - 60), V(26, -8, Long / 2 - 60));
        Row(m, To[language], 110, 52, GlowYellow, -Long / 2 + 170);
        var colour = state switch { 0 => GlowRed, 1 => GlowAmber, _ => 139 };
        Row(m, How[state][language], -High / 2 + 100, Dot, colour, -Long / 2 + 170);
        // a saucer drawn at the top row's end: a dome, a rim, three lights
        var c = Long / 2 - 620;
        Vector3 P(float along, float y) => V(28, 290 + y, -(c + along));
        void Quad(int col, float x, params (float A, float Y)[] q) => Mark(m, col, X, q.Select(v => P(v.A, v.Y) + V(x, 0, 0)).ToArray());
        Quad(GlowTeal, 0, (-110, 20), (110, 20), (78, 96), (-78, 96));
        Quad(GlowTeal, 0, (-78, 96), (78, 96), (30, 128), (-30, 128));
        Quad(GlowYellow, 0, (-250, -10), (250, -10), (140, 24), (-140, 24));
        Quad(GlowYellow, 0, (-250, -10), (250, -10), (120, -66), (-120, -66));
        foreach (var k in new[] { -1, 0, 1 }) Quad(GlowRed, 2, (k * 92 - 16, -34), (k * 92 + 16, -34), (k * 92 + 16, -8), (k * 92 - 16, -8));
        // the lamps at its end, one over the other: each a disc on an upright pin, lit on one side and dark on the other, that turns over
        foreach (var b in new[] { 1, 2 })
        {
            var at = V(74, b == 1 ? -200 : -380, -Long / 2 + 150);
            HotelKit.Lathe(m, at + V(-40, 0, 0), X, Y, Z, new[] { (96f, 0f), (96f, 20f), (78f, 26f), (74f, 10f), (0f, 8f) }, 12, _ => Black);
            body.Pivot(b, m.P(0, at));
            foreach (var lit in new[] { true, false })
            {
                var s = lit ? 1f : -1f;
                var ring = Enumerable.Range(0, 8).Select(k => { var a = k * MathF.Tau / 8; return body.P(b, at + V(s * 5, 58 * MathF.Cos(a), 58 * MathF.Sin(a))); }).ToArray();
                var tip = body.P(b, at + V(s * 22, 0, 0));
                for (var k = 0; k < 8; k++) body.Out(new[] { ring[k], ring[(k + 1) % 8], tip }, lit ? colour : 50, at, true);
            }
        }
        return body.ToBody(header);
    }

    // a row of letters of light, five dots by seven: each run of dots one patch, the same runs of rows one over the other the one patch
    private static void Row(CarMesh m, string words, float foot, float dot, int colour, float from)
    {
        var wide = words.Length * 6 * dot;
        if (wide > Long - 200 - (from + Long / 2)) dot *= (Long - 200 - (from + Long / 2)) / wide;
        for (var k = 0; k < words.Length; k++)
        {
            var on = new bool[7, 5];
            for (var r = 0; r < 7; r++) for (var c = 0; c < 5; c++) on[r, c] = Kit.Ink(words, (k * 6 + c + 0.5f) * dot, (r + 0.5f) * dot, dot);
            for (var r = 0; r < 7; r++)
                for (var c = 0; c < 5; c++)
                {
                    if (!on[r, c]) continue;
                    int c1 = c, r1 = r;
                    while (c1 + 1 < 5 && on[r, c1 + 1]) c1++;
                    bool Whole(int row) { for (var i = c; i <= c1; i++) if (!on[row, i]) return false; return true; }
                    // (a stroke upright: as tall as it goes, one dot wide)
                    if (c1 == c || (r + 1 < 7 && !Whole(r + 1))) { if (c1 > c) { } else while (r1 + 1 < 7 && on[r1 + 1, c]) r1++; }
                    else while (r1 + 1 < 7 && Whole(r1 + 1)) r1++;
                    for (var i = r; i <= r1; i++) for (var j = c; j <= c1; j++) on[i, j] = false;
                    float g = dot * 0.05f, z0 = from + (k * 6 + c) * dot + g, z1 = from + (k * 6 + c1 + 1) * dot - g, y0 = foot + r * dot + g, y1 = foot + (r1 + 1) * dot - g;
                    Mark(m, colour, X, V(28, y0, -z0), V(28, y0, -z1), V(28, y1, -z1), V(28, y1, -z0));
                }
        }
    }

    public static readonly Func<CharacterAnim>[] Anims = { () => Blinking(Blink, 900), () => Blinking(BlinkFast, 420) };
    // the lamps over and back, one while the other is dark
    private static CharacterAnim Blinking(int generic, int ms)
    {
        var a = new CharacterAnim { Generic = generic, Name = "the board's lamps", LoopFrame = 0 };
        foreach (var (time, one) in new[] { (ms, 0f), (70, 90f), (70, 180f), (ms, 180f), (70, 270f), (70, 360f) })
            a.Keys.Add(new CharacterAnim.Key { Milliseconds = time, Bones = new() { (0, Vector3.Zero), (0, new Vector3(0, one, 0)), (0, new Vector3(0, one + 180, 0)) } });
        return a;
    }
}
