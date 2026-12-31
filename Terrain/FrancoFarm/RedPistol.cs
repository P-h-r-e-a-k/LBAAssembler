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
//     (RaceTrackLasers), and an enemy's gun (entity 180);
//   - what the bolt bursts into where it hits (the user, 2026-12-31: "when its projectile explodes into pieces it spawns the pieces in
//     green instead of the new red"): the animations' impact 1 (RESS.HQR 47) -- four pieces (OBJFIX.HQR 64), four sparks (the green magic
//     ball's sprite) and a spray of dots (the flow 18, RESS.HQR 45). Four enemies' green guns (entities 7, 9, 10, 11) burst into it too: it
//     stays, and Twinsen's bolt has an impact of its own, the same in red.
internal static class RedPistol
{
    private const int Crystal = 49, Whole = 50, Bolt = 63, HandBody = 6, FiringAnim = 38, TexturePage = 6, EntityTable = 44, ThrowModel = 23;
    private const int Flows = 45, Impacts = 47, Burst = 1, ImpactCommand = 32, FlowSize = 36, GreenSpark = 9, RedSpark = 10;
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
        var burst = RedBurst(ressPath, objfixPath);
        var bursts = 0;
        // (the throw's impact, the command right after it: the model's place, then 10 bytes on the command, 11 its number)
        foreach (var at in throws.Where(at => burst >= 0 && table[at + 10] == ImpactCommand && BinaryPrimitives.ReadInt16LittleEndian(table.AsSpan(at + 11)) == Burst))
        {
            BinaryPrimitives.WriteInt16LittleEndian(table.AsSpan(at + 11), (short)burst);
            bursts++;
        }
        if (bursts < throws.Count) log.Add($"WARNING: the red pistol: {throws.Count - bursts} of its {throws.Count} throws still burst into green");
        HqrWriter.ReplaceInFile(ressPath, EntityTable, table);
        log.Add($"the laser pistol in red: its crystal and its glass (OBJFIX.HQR {Crystal}, {Whole}; the tile at {ToX}, {ToY}), the one in Twinsen's hand (BODY.HQR {HandBody}, {painted} faces), " +
                $"its bolt (OBJFIX.HQR {red}, fired by {throws.Count} of his animations), what it bursts into (impact {burst})");
        return log;
    }

    // The bolt's burst in red: impact 1's copy at the impacts' end, its pieces, its sparks and its spray each a red copy's. The impacts are a
    // table of offsets, the last one the end, then each one's commands (IMPACT.CPP DoImpact). Its number, -1 if impact 1 isn't the game's own.
    private static int RedBurst(string ressPath, string objfixPath)
    {
        byte[] impacts = HqrArchive.Open(ressPath).Read(Impacts), flows = HqrArchive.Open(ressPath).Read(Flows);
        int first = BinaryPrimitives.ReadInt32LittleEndian(impacts), count = first / 4;
        int At(int impact) => BinaryPrimitives.ReadInt32LittleEndian(impacts.AsSpan(impact * 4));
        if (count <= Burst + 1 || At(count - 1) != impacts.Length) return -1;
        var burst = impacts[At(Burst)..At(Burst + 1)];

        // SAMPLE (2: 7 bytes), FLOW (3: its flow), FLOW_SPRITE (8: its flow, first and last sprite ...), FLOW_OBJ (9: its flow, the model ...), END
        const int flowAt = 8, spriteAt = 10, objectAt = 26;
        if (burst.Length < objectAt + 6 || burst[0] != 2 || burst[flowAt] != 3 || burst[spriteAt] != 8 || burst[objectAt] != 9 || burst[objectAt + 5] != 0) return -1;
        int flow = burst[flowAt + 1], pieces = BinaryPrimitives.ReadInt16LittleEndian(burst.AsSpan(objectAt + 2));
        if (BinaryPrimitives.ReadInt16LittleEndian(burst.AsSpan(spriteAt + 2)) != GreenSpark || flows.Length / FlowSize > 255) return -1;

        // the spray's flow: its colours' ramp (a flow's Bank, FLOW.H T_FLOW)
        var spray = flows[(flow * FlowSize)..((flow + 1) * FlowSize)];
        if (BinaryPrimitives.ReadInt16LittleEndian(spray.AsSpan(28)) != GreenRamp / 16) return -1;
        BinaryPrimitives.WriteInt16LittleEndian(spray.AsSpan(28), RedRamp / 16);

        var piece = HqrArchive.Open(objfixPath).Read(pieces);
        var faces = 0;
        for (var green = GreenRamp; green < GreenRamp + 16; green++) faces += Math.Max(0, Citadel.CitadelOveralls.RecolourPolygons(piece, green, Red((byte)green)));
        if (faces == 0) return -1;

        burst[flowAt + 1] = (byte)(flows.Length / FlowSize);
        BinaryPrimitives.WriteInt16LittleEndian(burst.AsSpan(spriteAt + 2), RedSpark);
        BinaryPrimitives.WriteInt16LittleEndian(burst.AsSpan(spriteAt + 4), RedSpark);
        BinaryPrimitives.WriteInt16LittleEndian(burst.AsSpan(objectAt + 2), (short)HqrArchive.CountEntries(objfixPath));
        HqrWriter.AppendToFile(objfixPath, piece);
        HqrWriter.ReplaceInFile(ressPath, Flows, flows.Concat(spray).ToArray());

        // (one offset more: every impact four bytes further on, the new one where the end was)
        var longer = new byte[impacts.Length + 4 + burst.Length];
        for (var k = 0; k < count; k++) BinaryPrimitives.WriteInt32LittleEndian(longer.AsSpan(k * 4), At(k) + 4);
        BinaryPrimitives.WriteInt32LittleEndian(longer.AsSpan(count * 4), longer.Length);
        impacts.AsSpan(first).CopyTo(longer.AsSpan(first + 4));
        burst.CopyTo(longer, impacts.Length + 4);
        HqrWriter.ReplaceInFile(ressPath, Impacts, longer);
        return count - 1;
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
