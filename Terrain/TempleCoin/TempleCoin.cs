using System.IO;
using System.Numerics;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.TempleCoin;

// The five-zlito coin over the Dark Monk's altar (the user, 2026-12-24: "Money on celebration island is a concern as there's no source of
// money as we removed the enemy Twinsen used to be able to kill for taxi fare. Let's turn the inside celebration island room so at the
// centre when entering from celebration 1 there's a 5 zilto coin in the centre of the middle pedestal and if a user does action on it then
// it turns into a money fountain shooting out zilitos").
//
// The temple (scene 93) is one scene for Celebration Island with its lava lake and with its statue: the coin is there while the statue
// hasn't risen (the game's variable 79). It turns on its edge over the middle of the round red altar, in the sparks that rise there.
// Action anywhere round the altar, facing it: it spins faster, and is gone in a fountain of coins that land on the floor all round -- Coins of them, a
// zlito each, to be walked over as any the game throws (the engine's give_bonus(2): EXTRA.CPP GiveFountainBonus). It is there again each
// time he comes in, so nobody is left on the island without the yellow taxi's five zlitos.
//
// The four statues round the altar have the game's own inscriptions, read by the same Action from between them and the altar, facing them:
// his back is to the coin then, and it stays.
// The game puts the Monk's own figure on the altar, and stops the sparks, from its chapter 10 -- where its statue rises. In the story the
// chapters are others, and the statue rises in the last: both go by the statue.
internal static class TempleCoin
{
    public const int Temple = 93;
    private const int StatueVar = 79, Monk = 2, Sparks = 4;
    // the altar's middle (its inscriptions' own middles), the height the coin's foot turns at over its top
    private const int AltarX = 7168, AltarZ = 8192, CoinY = 960;
    // how near its middle for Action (as far as the statues' feet), and how far from it he may be turned, of 2048 for his back
    private const int Reach = 2400, Facing = 768;
    // the fountain: the coins, a zlito each, two at a time, a tenth of a second apart
    private const int Coins = 30, Each = 1;
    // (scene variable: the pairs thrown)
    private const int ThrownVar = 61;
    // (SAMPLES.HQR: the slab's slide of the temple's other stones, as it starts)
    private const int StartSample = 552;
    private const int CoinBody = 1;
    private const string What = "the temple's coin";

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build, short[]? Box)> Own => new (int, string, Func<byte[], Body>, short[]?)[]
    {
        (CoinBody, "a five-zlito coin on its edge", BuildCoin, new short[] { -250, 0, -250, 250, 500, 250 }),
    };

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Temple)) { log.Add($"The temple's coin left out: no scene {Temple}"); return log; }
        var (entity, made) = Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own);
        log.Add(made);
        if (entity < 0) { log.Add("The temple's coin left out: no entity for its body"); return log; }
        RaceTrackStory.GroupB.EditScene(store, Temple, log, $"the five-zlito coin over the altar, a fountain of {Coins} zlitos, while game variable {StatueVar} is 0", model =>
        {
            var coin = Citadel.CitadelProps.Actor(CoinBody, AltarX, CoinY, AltarZ, 0);
            coin.Entity = entity; coin.NbBonus = Each; coin.SRot = 45;
            coin.Life = new byte[] { 0 }; coin.Track = new byte[] { 0 };
            var index = SceneOps.AddActor(model, coin);
            return scripts =>
            {
                scripts.SetText(index, ScriptKind.Life, $@"void comportement_0()
{{
    if (0 == var_game({StatueVar}))
    {{
        set_track(label_1);
        set_comportement(comportement_1);
    }}
    else
    {{
        no_body();
        set_comportement(comportement_3);
    }}
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({Reach} > distance(0) && {Facing} > angle_obj(0))
        {{
            sample({StartSample});
            set_track(label_2);
            set_comportement(comportement_2);
        }}
    }}
}}

// (the coin spun up; then it is gone, and the fountain runs)
void comportement_2()
{{
    if (3 == l_track())
    {{
        no_body();
        set_track(label_4);
    }}
    if (5 == l_track())
    {{
        give_bonus(2);
        give_bonus(2);
        add_var_cube({ThrownVar}, 1);
        if ({Coins / 2} > var_cube({ThrownVar}))
        {{
            set_track(label_4);
        }}
        else
        {{
            set_track(label_0);
            set_comportement(comportement_3);
        }}
    }}
}}

void comportement_3()
{{
}}
");
                // (speed: 51,200 over it, in 4096ths of a turn a second -- a turn in three and a half seconds; spun up, two to the second)
                const string turn = "angle(1024);\nangle(2048);\nangle(3072);\nangle(0);\n";
                scripts.SetText(index, ScriptKind.Track, "label(0);\nstop();\nlabel(1);\nspeed(45);\n" + turn + "goto(label_1);\n" +
                                                         "label(2);\nspeed(7);\n" + turn + turn + "label(3);\nstop();\nlabel(4);\nwait_nb_dizieme(1);\nlabel(5);\nstop();\n");
                Statue(scripts, Monk, "9 < chapter()", $"0 < var_game({StatueVar})", log);
                Statue(scripts, Sparks, "10 > chapter()", $"0 == var_game({StatueVar})", log);
            };
        });
        return log;
    }

    private static void Statue(SceneScripts scripts, int actor, string was, string now, List<string> log)
    {
        var life = scripts.GetText(actor, ScriptKind.Life);
        var at = life.IndexOf(was, StringComparison.Ordinal);
        if (at < 0 || life.IndexOf(was, at + 1, StringComparison.Ordinal) >= 0) { log.Add($"the temple's actor {actor}: its script isn't the game's own (\"{was}\"), left as it is"); return; }
        scripts.SetText(actor, ScriptKind.Life, life[..at] + now + life[(at + was.Length)..]);
    }

    // ================================================================================================================================
    // The coin: six-sided as the game's zlito is, standing on a corner, its faces to +z and -z: a bevelled rim, a raised border, the field
    // sunk inside it, and a raised 5 on both sides. Its origin under its foot.
    private const float R = 235, Half = 30, Field = 21;
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly Finish Edge = new(6 * 16 + 5, 1f), Bevel = new(6 * 16 + 8, 1f), Border = new(6 * 16 + 9, 1f), Step = new(6 * 16 + 3, 0.9f),
        FieldGold = new(6 * 16 + 6, 1f), Five = new(6 * 16 + 11, 1f), FiveSide = new(6 * 16 + 2, 0.9f);

    private static Body BuildCoin(byte[] header)
    {
        var m = new CarMesh("a five-zlito coin", new[] { -1 }) { Limit = 1100 };
        var middle = new Vector3(0, R, 0);
        // the coin's outline from the middle of its back face round its rim to the middle of its front's (the radius, the way along +z)
        var half = new (float R, float Y)[] { (R, Half * 0.55f), (R - 14, Half), (R - 46, Half), (R - 54, Field), ((R - 54) * 0.55f, Field), (0, Field) };
        var profile = half.Reverse().Select(p => (p.R, -p.Y)).Concat(half).ToArray();
        // (each band's finish: the back's five, the edge, the front's five)
        var bands = new[] { FieldGold, FieldGold, Step, Border, Bevel, Edge, Bevel, Border, Step, FieldGold, FieldGold };
        HotelKit.Lathe(m, middle, Z, Y, X, profile, 6, k => bands[k]);
        foreach (var side in new[] { 1f, -1f }) Digit(m, middle, side);
        return m.ToBody(header);
    }

    // The 5 on one face (`side` +1 the front, -1 the back, where it reads the right way round too): its strokes' fronts, and their sides
    // down to the field
    private static void Digit(CarMesh m, Vector3 middle, float side)
    {
        const float top = Half + 6, s = R * 0.98f;
        Vector3 At(float x, float y, float z) => middle + new Vector3(x * s * side, y * s, z * side);
        var out_ = Z * side;
        void Stroke(params (float X, float Y)[] c)
        {
            HotelKit.Face(m, Five, out_, c.Select(p => At(p.X, p.Y, top)).ToArray());
            var mid = new Vector2(c.Average(p => p.X), c.Average(p => p.Y));
            for (var k = 0; k < c.Length; k++)
            {
                var (a, b) = (c[k], c[(k + 1) % c.Length]);
                var n = new Vector2(b.Y - a.Y, a.X - b.X);
                if (Vector2.Dot(n, new Vector2((a.X + b.X) / 2, (a.Y + b.Y) / 2) - mid) < 0) n = -n;
                HotelKit.Face(m, FiveSide, new Vector3(n.X * side, n.Y, 0), At(a.X, a.Y, Field), At(b.X, b.Y, Field), At(b.X, b.Y, top), At(a.X, a.Y, top));
            }
        }
        Stroke((-0.27f, 0.5f), (0.29f, 0.5f), (0.29f, 0.35f), (-0.27f, 0.35f));
        Stroke((-0.27f, 0.35f), (-0.12f, 0.35f), (-0.14f, 0.02f), (-0.29f, 0.02f));
        // (the bowl: round from the stem's foot over to the right and back under to the left)
        const int n5 = 7;
        const float cx = -0.01f, cy = -0.16f, outer = 0.33f, inner = 0.18f, from = 140, to = -140;
        (float, float) Round(float r, int k) { var a = (from + (to - from) * k / n5) * MathF.PI / 180; return (cx + r * MathF.Cos(a), cy + r * MathF.Sin(a)); }
        for (var k = 0; k < n5; k++) Stroke(Round(outer, k), Round(outer, k + 1), Round(inner, k + 1), Round(inner, k));
    }
}
