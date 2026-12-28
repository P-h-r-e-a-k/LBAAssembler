using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The refinery's yard key, the farm's own, in Twinsen's inventory (the user, 2026-12-27: "Perhaps Twinsen completing the farm quest could give
// him a key to access the refinery area that's fenced off"): the errands' slot's fifth thing (RaceTrackStory.Errands: the bait, the tyre, the
// trophy and the ring before it, none of them his in chapter 7), a brass key with an enamel tag, an egg on it. The farm's manager gives it
// (FrancoFarm/FarmRoom.YardKey.cs); the porter keeps the gate open once it has turned (RaceTrackStory.FrancoTrail.cs), and it is gone from the
// inventory then.
internal static partial class RaceTrackStory
{
    public const int ErrandYardKey = 5, YardKeyModel = 163;
    // into his hand: the found box, the holomap's arrow off the hatch and on the gate
    internal static string YardKeyGiven => $@"set_var_game({ErrandSlot}, {ErrandYardKey});
                        found_object({ErrandSlot});
                        set_var_game({YardKeyVar}, {YardKeyHeld});
                        clr_holo_pos({HatchArrow});
                        set_holo_pos({FontaineAgainArrow});";

    // (its name, its description: file 2's, as the errands' other things have them -- the found box's line, +100, +200)
    private static readonly string[][] YardKeyWords =
    {
        new[] { "The farm's manager gives you his yard key.", "Yard key", "The farm's key to the refinery's south gate. A brass key with an egg on its tag." },
        new[] { "Le gérant de la ferme te confie sa clé de la cour.", "Clé de la cour", "La clé de la ferme pour le portail sud de la raffinerie. Un œuf est dessiné sur l'étiquette." },
        new[] { "Der Verwalter der Farm gibt dir seinen Hofschlüssel.", "Hofschlüssel", "Der Schlüssel der Farm zum Südtor der Raffinerie. Auf dem Anhänger ist ein Ei." },
        new[] { "El encargado de la granja te da su llave del patio.", "Llave del patio", "La llave de la granja para la puerta sur de la refinería. Lleva un huevo en la etiqueta." },
        new[] { "Il fattore ti dà la sua chiave del piazzale.", "Chiave del piazzale", "La chiave della fattoria per il cancello sud della raffineria. Sull'etichetta c'è un uovo." },
        new[] { "O capataz da quinta dá-te a sua chave do pátio.", "Chave do pátio", "A chave da quinta para o portão sul da refinaria. Tem um ovo na etiqueta." },
    };

    // Into the game folder: its model and its texts (a second pass finds them there and leaves them)
    private static List<string> YardKeyInstall(string gameDirectory)
    {
        var objfixPath = Path.Combine(gameDirectory, "OBJFIX.HQR");
        var objfix = HqrArchive.Open(objfixPath);
        var header = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var bytes = File.ReadAllBytes(objfixPath);
        var count = HqrArchive.CountEntries(objfixPath);
        var filler = HqrWriter.StoredEntry(objfix.Read(0));
        while (count < YardKeyModel + 1) { bytes = HqrWriter.AppendEntry(bytes, filler); count++; }
        File.WriteAllBytes(objfixPath, HqrWriter.ReplaceEntry(bytes, YardKeyModel, HqrWriter.StoredEntry(InventorySized(YardKeyBody(header)).Write())));
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < Lba2TextBank.Languages(textPath); lang++)
        {
            var bank = Lba2TextBank.Load(text, lang, HolomapTexts);
            for (var k = 0; k < 3; k++)
            {
                var wanted = Dos.GetBytes(YardKeyWords[lang < YardKeyWords.Length ? lang : 0][k]);
                if (bank.Find(YardKeyModel + 100 * k) is { } have) have.Bytes = wanted;
                else bank.Texts.Add(new Lba2TextBank.Text { Id = YardKeyModel + 100 * k, Attribute = Lba2TextBank.NormalAttribute, Bytes = wanted });
            }
            hqr = bank.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        return new List<string> { $"the refinery's yard key: OBJFIX.HQR {YardKeyModel}, the errands' slot's ({ErrandSlot}) {ErrandYardKey}; texts {YardKeyModel}, +100, +200" };
    }

    // The key hanging upright, its face to the front: a round bow of three lobes, a turned shank with its collar and beads, a bit cut for its
    // wards, and on a cord through the bow the farm's tag -- white enamel in a brass rim, an egg raised on both its faces
    internal static Body YardKeyBody(byte[] header)
    {
        var m = new CarMesh("the yard key", new[] { -1 }) { Limit = 1100 };
        Finish brass = new(6 * 16 + 5, 1f), brassDark = new(6 * 16 + 3, 0.95f), enamel = new(3 * 16 + 9, 0.6f), cord = new(4 * 16 + 3, 0.7f), egg = new(2 * 16 + 10, 0.5f);
        Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
        // the bow's three lobes, each a ring
        foreach (var (x, y, r) in new[] { (-190f, 560f, 170f), (190f, 560f, 170f), (0f, 830f, 190f) })
        {
            var ring = Enumerable.Range(0, 15).Select(k => { var a = k * MathF.Tau / 14; return new Vector3(x + MathF.Cos(a) * r, y + MathF.Sin(a) * r, 0); }).ToArray();
            ModelKit.Tube(m, ring, 48, 7, brass, capA: false, capB: false);
        }
        HotelKit.Orb(m, new Vector3(0, 610, 0), 78, brass, 8, 5);
        // the shank down from it, its end domed
        HotelKit.Lathe(m, new Vector3(0, 470, 0), -Y, X, Z, new[]
        {
            (0f, -60f), (70f, -40f), (118f, 10f), (118f, 50f), (72f, 90f), (72f, 120f), (100f, 150f), (100f, 190f), (62f, 230f), (62f, 900f), (84f, 920f), (84f, 960f), (62f, 980f), (62f, 1330f), (40f, 1380f), (0f, 1395f),
        }, 10, k => k is 2 or 5 or 6 or 9 or 10 ? brassDark : brass);
        // the bit: a plate with a notch in its foot and two in its edge
        var bit = new[] { new Vector2(40, -480), new(400, -480), new(400, -590), new(310, -590), new(310, -650), new(400, -650), new(400, -880), new(290, -880), new(290, -800), new(190, -800), new(190, -880), new(40, -880) }.Reverse().ToArray();
        ModelKit.Plate(m, bit, Vector3.Zero, X, Y, -46, 46, 14, brass, brassDark, smooth: false, back: true, backBevel: true, backFace: brass);
        // the cord through the bow's west lobe, down to the tag
        ModelKit.Tube(m, new[] { new Vector3(-330, 520, 30), new(-370, 420, 60), new(-420, 240, 40), new(-440, 60, 10), new(-450, 0, 0) }, 20, 5, cord);
        ModelKit.Tube(m, new[] { new Vector3(-330, 520, -30), new(-390, 440, -60), new(-440, 260, -40), new(-456, 60, -10), new(-450, 0, 0) }, 20, 5, cord);
        // the tag,: round enamel in its rim, an egg raised on both faces
        var at = new Vector3(-450, -270, 0);
        var round = Enumerable.Range(0, 18).Select(k => { var a = k * MathF.Tau / 18; return new Vector2(MathF.Cos(a) * 270, MathF.Sin(a) * 270); }).ToArray();
        ModelKit.Plate(m, round, at, X, Y, -34, 34, 16, enamel, brass, smooth: true, back: true, backBevel: true, backFace: enamel);
        var shape = Enumerable.Range(0, 16).Select(k =>
        {
            var a = k * MathF.Tau / 16;
            var up = MathF.Sin(a);
            return new Vector2(MathF.Cos(a) * (132 - 26 * up), up * 176);
        }).ToArray();
        foreach (var (u, w) in new[] { (X, Z), (-X, -Z) })
        {
            m.Light = egg.Light;
            var edge = shape.Select(p => m.P(0, at + u * p.X + Y * p.Y + w * 36)).ToArray();
            var brow = shape.Select(p => m.P(0, at + u * p.X * 0.62f + Y * p.Y * 0.62f + w * 72)).ToArray();
            var top = m.P(0, at + w * 86);
            for (var k = 0; k < 16; k++)
            {
                m.In(new[] { edge[k], edge[(k + 1) % 16], brow[(k + 1) % 16], brow[k] }, egg.Colour, at + w * 5000);
                m.In(new[] { brow[k], brow[(k + 1) % 16], top }, egg.Colour, at + w * 5000);
            }
        }
        // (its eyelet)
        HotelKit.Orb(m, new Vector3(-450, 4, 0), 44, brass, 7, 4);
        return m.ToBody(header);
    }
}
