using System.Buffers.Binary;
using System.IO;

namespace LBAAssembler.Terrain.FrancoFarm;

// The laser pistol in red (the user, 2026-12-26: "We need to remodel the laser pistol so it's red not green", "We also need to make sure
// that our new laser pistol fires red lasers instead of green"): in the story it is the farm's, dead till Twinsen brings it a red crystal
// from the volcano (FarmRoom.Pistol) -- the game's own has a green one. What was green, each in its own place:
//   - the crystal in the inventory (OBJFIX.HQR 49) and the glass of the whole pistol (50): faces that show a picture, a 32 x 32 tile of the
//     bodies' texture page (RESS.HQR 6). The tile stays, for whatever else reads it; a copy in the red ramp goes to a tile nothing reads
//     (ScriptRoundTrip texfree, 2026-12-26), and the two models' faces read that;
//   - the glass and the muzzle of the pistol in Twinsen's hand (his body 6: BODY.HQR 6, six faces of one green and three of the tunic's
//     blue, which the racing suit's recolouring -- CitadelOveralls, after this -- turns green);
//   - the bolt (OBJFIX.HQR 63, five faces of one green): a red copy at OBJFIX.HQR's end, thrown in its place by the firing animation (38) of
//     Twinsen's four behaviours and of his entity on the Dino-Fly's back (13). 63 itself stays green: the laser cars fire it
//     (RaceTrackLasers), and an enemy's gun (entity 180).
internal static class RedPistol
{
    private const int Crystal = 49, Whole = 50, Bolt = 63, HandBody = 6, FiringAnim = 38, TexturePage = 6, EntityTable = 44, ThrowModel = 23;
    private static readonly int[] Shooters = { 0, 1, 2, 3, 13 };
    // (the glass's tile and the free one, on the texture page: x, y; a face's handle has y * 256 + x under the tile's size)
    private const int FromX = 128, FromY = 64, ToX = 32, ToY = 192, Tile = 32;
    private const uint TileSize = 0x1F1F0000;
    private const int GreenRamp = 128, RedRamp = 64, MuzzleBlue = 199;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        string ressPath = Path.Combine(gameDirectory, "RESS.HQR"), objfixPath = Path.Combine(gameDirectory, "OBJFIX.HQR"), bodyPath = Path.Combine(gameDirectory, "BODY.HQR");

        // the glass: the tile's copy in red, and the crystal's and the pistol's faces on it
        var page = HqrArchive.Open(ressPath).Read(TexturePage);
        for (var y = 0; y < Tile; y++)
            for (var x = 0; x < Tile; x++) page[(ToY + y) * 256 + ToX + x] = Red(page[(FromY + y) * 256 + FromX + x]);
        HqrWriter.ReplaceInFile(ressPath, TexturePage, page);
        foreach (var model in new[] { Crystal, Whole })
        {
            var bytes = HqrArchive.Open(objfixPath).Read(model);
            if (Retexture(bytes) == 0) { log.Add($"WARNING: the red pistol: OBJFIX.HQR {model} doesn't read the green glass's tile -- left as it is"); continue; }
            HqrWriter.ReplaceInFile(objfixPath, model, bytes);
        }

        // the glass and the muzzle of the one in his hand (nothing else on him is of those greens, nor of that blue: his racing suit is the
        // green ramp's first, shaded, his tunic the blue one's)
        var hand = HqrArchive.Open(bodyPath).Read(HandBody);
        var painted = 0;
        for (var green = GreenRamp + 1; green < GreenRamp + 16; green++) painted += Math.Max(0, Citadel.CitadelOveralls.RecolourPolygons(hand, green, Red((byte)green)));
        painted += Math.Max(0, Citadel.CitadelOveralls.RecolourPolygons(hand, MuzzleBlue, RedRamp + MuzzleBlue % 16));
        if (painted > 0) HqrWriter.ReplaceInFile(bodyPath, HandBody, hand);

        // the bolt
        var bolt = HqrArchive.Open(objfixPath).Read(Bolt);
        var faces = 0;
        for (var green = GreenRamp; green < GreenRamp + 16; green++) faces += Math.Max(0, Citadel.CitadelOveralls.RecolourPolygons(bolt, green, Red((byte)green)));
        if (faces == 0) { log.Add($"WARNING: the red pistol: nothing green on its bolt, OBJFIX.HQR {Bolt} -- it fires that"); return log; }
        var table = HqrArchive.Open(ressPath).Read(EntityTable);
        var throws = Shooters.SelectMany(e => Lba2EntityTable.Records(table, e).Where(r => r.Command == 3 && r.Generic == FiringAnim).SelectMany(r => Throws(table, r.At, r.Size))).ToList();
        if (throws.Count == 0) { log.Add($"WARNING: the red pistol: Twinsen's animation {FiringAnim} throws no OBJFIX.HQR {Bolt} -- its bolt left green"); return log; }
        var red = HqrArchive.CountEntries(objfixPath);
        HqrWriter.AppendToFile(objfixPath, bolt);
        foreach (var at in throws) BinaryPrimitives.WriteInt16LittleEndian(table.AsSpan(at), (short)red);
        HqrWriter.ReplaceInFile(ressPath, EntityTable, table);
        log.Add($"the laser pistol in red: its crystal and its glass (OBJFIX.HQR {Crystal}, {Whole}; the tile at {ToX}, {ToY}), the one in Twinsen's hand (BODY.HQR {HandBody}, {painted} faces), " +
                $"its bolt (OBJFIX.HQR {red}, fired by {throws.Count} of his animations)");
        return log;
    }

    // (a green of the palette's as the red as bright; the tile's one leaf green too, its light and its near white as they are)
    private static byte Red(byte colour) => colour is >= GreenRamp and < GreenRamp + 16 ? (byte)(colour - GreenRamp + RedRamp) : colour == 119 ? (byte)(RedRamp + 11) : colour;

    // The glass's tile's handles in a model's texture list (the U32s its header's texture count and offset give), moved to the red one's
    private static int Retexture(byte[] body)
    {
        const uint from = TileSize | (FromY * 256 + FromX), to = TileSize | (ToY * 256 + ToX);
        int count = BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(88)), at = BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(92)), n = 0;
        for (var k = 0; k < count && at + 4 <= body.Length; k++, at += 4)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(at)) != from) continue;
            BinaryPrimitives.WriteUInt32LittleEndian(body.AsSpan(at), to);
            n++;
        }
        return n;
    }

    // Where an animation's record throws the bolt: the model's place in each F_THROW_OBJ_3D of it (FICHE.CPP: the command, its frame, x, y
    // and z, then the model). The record: 3, the generic number (2), the size after it, the animation (2), a byte, then its commands.
    private static IEnumerable<int> Throws(byte[] table, int at, int size)
    {
        for (var p = at + 6; p + 10 <= at + size; p++)
            if (table[p] == ThrowModel && table[p + 1] < 40 && BinaryPrimitives.ReadInt16LittleEndian(table.AsSpan(p + 8)) == Bolt) yield return p + 8;
    }
}
