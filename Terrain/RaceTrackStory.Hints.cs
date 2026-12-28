using System.IO;

namespace LBAAssembler.Terrain;

// The hints the quest document of 2026-12-27 found missing (the user: "Prepare a detailed document about all the quests Twinsen has to
// complete along with who gives him hints for each step", then "Yes fix the gaps"):
//   - the souvenir seller's four statuettes: nobody said where they were, and nothing pointed at them -- he marks them on the holomap as he
//     tells of them, says something of each when asked again (LavaSeller), and the kangaroo sees the roof's from the top of its bounce;
//   - the magic ball: the museum's jammed door wants it and nobody said it was at home -- Twinsen says so to Miss Bloop, his house's arrow
//     goes on, and Zoe in the yard says where she locked it (BallWanted);
//   - HAL's two hints for Citadel Island, which he only gives once beaten on the Emerald Moon, with no way back to the island: the Weather
//     Wizard gives the telescope's away by the town circuit, and Zoe the Tralu's bar as she goes home from the lighthouse.
// And the arrows for them. An arrow cleared once is never shown again (HOLOGLOB.CPP: ClrHoloPos marks it asked, and SetHoloPos leaves one
// marked alone -- the game's own way of not putting an arrow back on a thing done), so a place pointed at a second time needs a position of
// its own: Luc's lost wheel at the harbour, where the thief of chapter 1 was, and the refinery's gate again once Twinsen has its key.
internal static partial class RaceTrackStory
{
    // 1 Miss Bloop has told of the ball through the glass, Twinsen without his own
    internal const int BallWanted = 393;
    // the holomap's position of Twinsen's house (the game's: scene 1 clears it as he takes the ball)
    private const int HomeArrow = 0;
    // The new positions, of the records the game's demo scenes left empty (no script of the game's or the story's asks for them): the
    // statuettes' in the order of their variables (StatuetteVars), the harbour's and the refinery's gate's second
    internal static readonly int[] StatuetteArrows = { 209, 210, 211, 217 };
    internal const int WheelArrow = 205, FontaineAgainArrow = 212;

    private static readonly string[] StatuetteArrowLabel =
    {
        "A Dark Monk statuette", "Une statuette de Dark Monk", "Eine Dark-Monk-Statuette", "Una estatuilla de Dark Monk", "Una statuetta di Dark Monk",
        "Uma estatueta de Dark Monk",
    };

    // the statuettes not found yet, their arrows on
    internal static string StatuetteArrowsOn() => string.Concat(Enumerable.Range(0, StatuetteArrows.Length).Select(k => $@"
                    if (0 == var_game({StatuetteVars + k}))
                    {{
                        set_holo_pos({StatuetteArrows[k]});
                    }}"));

    // New arrows on the holomap (off until a script puts them on), at places in the island's units, their label in every language and the
    // rest of their records -- angles, planet, island -- as position `like`'s. A second pass over the same files finds the label there.
    private static List<string> NewArrows(string gameDirectory, IReadOnlyList<(int Position, int X, int Y, int Z)> places, int like, string[] label, string what)
    {
        var log = new List<string>();
        var holoPath = Path.Combine(gameDirectory, RaceTrackHolomap.File);
        var table = HqrArchive.Open(holoPath).Read(12);
        if (places.Any(p => table.Length < (50 + p.Position + 1) * ArrowRecordSize)) { log.Add($"WARNING: {what} left out: the holomap's arrow table is shorter than the game's own"); return log; }
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var english = System.Text.Encoding.Latin1.GetString(Dos.GetBytes(label[0]));
        var id = Lba2TextBank.Load(text, 0, HolomapTexts).Texts.FirstOrDefault(t => t.Value == english)?.Id ?? -1;
        if (id < 0)
        {
            id = NextId(text, languages, HolomapTexts);
            var hqr = File.ReadAllBytes(textPath);
            for (var lang = 0; lang < languages; lang++)
            {
                var bank = Lba2TextBank.Load(text, lang, HolomapTexts);
                bank.Texts.Add(new Lba2TextBank.Text { Id = id, Attribute = LabelAttribute, Bytes = Dos.GetBytes(label[lang < label.Length ? lang : 0]) });
                hqr = bank.WriteInto(hqr);
            }
            File.WriteAllBytes(textPath, hqr);
        }
        foreach (var (position, x, y, z) in places)
        {
            var record = (50 + position) * ArrowRecordSize;
            table.AsSpan((50 + like) * ArrowRecordSize, ArrowRecordSize).CopyTo(table.AsSpan(record));
            void Put(int field, int value) => System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(table.AsSpan(record + field * 4), value);
            Put(0, x); Put(1, y); Put(2, z); Put(6, id);
            table[record + 28] = 0xFF;      // no inventory object
            table[record + 29] = 0;         // off until a script puts it on
        }
        File.WriteAllBytes(holoPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(holoPath), 12, HqrWriter.StoredEntry(table)));
        log.Add($"{what}: the holomap's positions {string.Join(", ", places.Select(p => $"{p.Position} ({p.X}, {p.Y}, {p.Z})"))}, label {id}");
        return log;
    }

    // The arrows shown a second time, each a copy of the first's record under a position of its own: once every track is built, their
    // islands' records where that build leaves them (IslandScaler, FrancosArrows).
    internal static List<string> SecondArrows(string gameDirectory, IReadOnlyCollection<RaceTrackIsland> islands)
    {
        var log = new List<string>();
        var copies = new List<(int From, int To, string What)>();
        if (islands.Any(i => i.IslandByte == RaceTrackIsland.Citadel.IslandByte)) copies.Add((HarbourPos, WheelArrow, "the harbour again, for Luc's wheel"));
        if (islands.Any(i => i.IslandByte == RaceTrackIsland.Knartas.IslandByte)) copies.Add((FontaineArrow, FontaineAgainArrow, "the refinery's gate again, with its key"));
        if (copies.Count == 0) return log;
        var holoPath = Path.Combine(gameDirectory, RaceTrackHolomap.File);
        var table = HqrArchive.Open(holoPath).Read(12);
        foreach (var (from, to, what) in copies)
        {
            int at = (50 + from) * ArrowRecordSize, record = (50 + to) * ArrowRecordSize;
            if (table.Length < record + ArrowRecordSize) { log.Add($"WARNING: the holomap's position {to} ({what}) left out: the table is shorter than the game's own"); continue; }
            table.AsSpan(at, ArrowRecordSize).CopyTo(table.AsSpan(record));
            log.Add($"the holomap's position {to} ({what}): position {from}'s place");
        }
        File.WriteAllBytes(holoPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(holoPath), 12, HqrWriter.StoredEntry(table)));
        return log;
    }
}
