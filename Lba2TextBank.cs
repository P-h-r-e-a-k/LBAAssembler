using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace LBAAssembler;

// One LBA2 text file of one language in TEXT.HQR (MESSAGE.CPP InitDial): entry (language * 15 + file) * 2 is the list of text ids (a
// U16 each), the next the texts -- a U16 offset per text plus one past the last, then each text as its attribute byte (FlagDial: how it
// is shown), its characters and a 0. The CD version's speech is looked up by a text's place in the list, so a text added at the end has
// no voice of its own (it is shown, not spoken) and the texts before it keep theirs.
internal sealed class Lba2TextBank
{
    public const int FilesPerLanguage = 15;
    public const byte NormalAttribute = 1;   // the attribute of an ordinary line of dialogue

    public sealed class Text
    {
        public int Id;
        public byte Attribute;
        public byte[] Bytes = Array.Empty<byte>();   // the characters, without the attribute or the closing 0
        public string Value => Encoding.Latin1.GetString(Bytes);
    }

    public int Language { get; }
    public int File { get; }
    public List<Text> Texts { get; } = new();

    private Lba2TextBank(int language, int file) { Language = language; File = file; }

    public static int IdsEntry(int language, int file) => (language * FilesPerLanguage + file) * 2;

    public static Lba2TextBank Load(HqrArchive text, int language, int file)
    {
        var bank = new Lba2TextBank(language, file);
        var order = IdsEntry(language, file);
        if (!text.IsValid(order) || !text.IsValid(order + 1)) return bank;
        var ids = text.Read(order);
        var data = text.Read(order + 1);
        var count = ids.Length / 2;
        var offsets = Offsets(data, count);
        for (var i = 0; i < count; i++)
        {
            int off0 = offsets[i];
            int off1 = offsets[i + 1];
            var t = new Text { Id = BinaryPrimitives.ReadUInt16LittleEndian(ids.AsSpan(i * 2)) };
            if (off1 > off0 && off1 <= data.Length)
            {
                t.Attribute = data[off0];
                var end = off1;
                while (end > off0 + 1 && data[end - 1] == 0) end--;
                t.Bytes = data[(off0 + 1)..end];
            }
            bank.Texts.Add(t);
        }
        return bank;
    }

    public Text? Find(int id) => Texts.FirstOrDefault(t => t.Id == id);

    // Where each of a file's count texts starts in its data entry, and where the last ends (count + 1 of them). The offsets are U16:
    // in a file past 64 KB (a mod's; no retail file is) they are written modulo 0x10000, and since they only ever grow, each one
    // smaller than the one before it has passed another 64 KB. The engine reads them the same way (MESSAGE.CPP TextOffset).
    public static int[] Offsets(byte[] data, int count)
    {
        var offsets = new int[count + 1];
        var wraps = 0; var last = 0;
        for (var i = 0; i <= count && i * 2 + 2 <= data.Length; i++)
        {
            int offset = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(i * 2));
            if (offset < last) wraps++;
            last = offset;
            offsets[i] = wraps * 0x10000 + offset;
        }
        return offsets;
    }

    // The two entries, as the engine reads them.
    public (byte[] Ids, byte[] Data) Encode()
    {
        var ids = new byte[Texts.Count * 2];
        for (var i = 0; i < Texts.Count; i++) BinaryPrimitives.WriteUInt16LittleEndian(ids.AsSpan(i * 2), (ushort)Texts[i].Id);
        var table = (Texts.Count + 1) * 2;
        var body = new MemoryStream();
        var offsets = new List<int>();
        foreach (var t in Texts)
        {
            offsets.Add(table + (int)body.Length);
            body.WriteByte(t.Attribute);
            body.Write(t.Bytes);
            body.WriteByte(0);
        }
        offsets.Add(table + (int)body.Length);
        // (past 64 KB the offsets go modulo 0x10000: Offsets above. A wrap is told by an offset smaller than the one before it, so no
        // one text may be 64 KB or more long)
        for (var i = 1; i < offsets.Count; i++)
            if (offsets[i] - offsets[i - 1] >= 0x10000) throw new InvalidDataException($"Text {Texts[i - 1].Id} of file {File} would be {offsets[i] - offsets[i - 1]} bytes, more than a U16 offset can step over.");
        var data = new byte[offsets[^1]];
        for (var i = 0; i < offsets.Count; i++) BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(i * 2), (ushort)(offsets[i] & 0xFFFF));
        body.ToArray().CopyTo(data, table);
        return (ids, data);
    }

    // TEXT.HQR's bytes with this bank written in place of its own two entries.
    public byte[] WriteInto(byte[] hqr)
    {
        var (ids, data) = Encode();
        var order = IdsEntry(Language, File);
        hqr = HqrWriter.ReplaceEntry(hqr, order, HqrWriter.StoredEntry(ids));
        return HqrWriter.ReplaceEntry(hqr, order + 1, HqrWriter.StoredEntry(data));
    }

    // Which language index is English: the one whose Citadel texts read most like English.
    public static int English(HqrArchive text)
    {
        var best = 0; var bestScore = -1;
        for (var lang = 0; lang < 8; lang++)
        {
            var bank = Load(text, lang, 3);
            var score = bank.Texts.Count(t => t.Value.Contains(" the ") || t.Value.Contains(" you ") || t.Value.Contains(" and "));
            if (score > bestScore) { bestScore = score; best = lang; }
        }
        return best;
    }

    // How many languages the file holds (whole sets of 15 files).
    public static int Languages(string textHqrPath) => HqrArchive.CountEntries(textHqrPath) / (FilesPerLanguage * 2);
}
