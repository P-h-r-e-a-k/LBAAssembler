using System.Buffers.Binary;
using System.IO;

namespace LBAAssembler;

internal sealed class HqrArchive
{
    private readonly byte[] data;
    private readonly uint[] offsets;

    private HqrArchive(byte[] data, uint[] offsets)
    {
        this.data = data;
        this.offsets = offsets;
    }

    public int Count => offsets.Length;
    // The slots the file really has: its first word is the offset table's size in bytes, which Count takes as the number of slots
    // (4x too many: the slots past the table are read from the first record's own bytes, and can look like records).
    public int Slots => offsets.Length / 4;
    public IEnumerable<int> ValidIndices => Enumerable.Range(0, offsets.Length).Where(IsValid);

    // Count is deliberately not used for this: it treats the raw offset-
    // table-length header value as the slot count directly instead of
    // dividing by 4 first, so it runs ~4x too high (confirmed against
    // BODY.HQR while building the actor attributes editor's Body picker).
    // This reads the same header and applies the real formula (matching
    // the native engine's own HQF_NbRes()) instead.
    public static int CountEntries(string path)
    {
        // (its first word only: the race track build asks this of BODY.HQR and the islands' OBLs hundreds of times, megabytes each)
        Span<byte> bytes = stackalloc byte[4];
        using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
            if (file.ReadAtLeast(bytes, 4, throwOnEndOfStream: false) < 4) return 0;
        var tableBytes = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
        var slots = (int)(tableBytes / 4);
        return Math.Max(0, slots - 1);
    }

    public static HqrArchive Open(string path) => FromBytes(File.ReadAllBytes(path));

    // Open(path).IsValid(index) and Open(path).Read(index), reading only the file's table and the one entry: the same answers and the
    // same errors, without the megabytes round them (the race track build asks for a scene of SCENE.HQR thousands of times: 27 s of a
    // build were spent reading the whole file each time).
    public static bool IsValidInFile(string path, int index)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1);
        return Entry(file, index, out _) >= 0;
    }

    public static byte[] ReadFromFile(string path, int index)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1);
        var offset = Entry(file, index, out var stored);
        if (offset < 0) throw new ArgumentOutOfRangeException(nameof(index));
        Span<byte> head = stackalloc byte[10];
        file.Position = offset;
        file.ReadExactly(head);
        var size = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(head));
        var compressedSize = checked((int)stored);
        var method = BinaryPrimitives.ReadInt16LittleEndian(head[8..]);
        var source = new byte[compressedSize];
        file.ReadExactly(source);
        if (method == 0) return source;
        if (method is not (1 or 2)) throw new InvalidDataException($"Unsupported HQR compression method {method}.");
        return DecodeLz(source, size, method + 1);
    }

    // Where the entry is in the file and its stored size, as FromBytes and IsValid find them; -1 for one IsValid refuses
    private static long Entry(FileStream file, int index, out uint stored)
    {
        stored = 0;
        var length = file.Length;
        // (a file too big for one array can't be opened whole either)
        if (length > Array.MaxLength) throw new IOException("The file is too long.");
        if (length < 4) throw new InvalidDataException("The HQR file is too small.");
        var word = new byte[4];
        uint Word(long at) { file.Position = at; file.ReadExactly(word); return BinaryPrimitives.ReadUInt32LittleEndian(word); }
        var count = Word(0);
        if (count < 1 || count > length / 4) throw new InvalidDataException("The HQR index is invalid.");
        if ((uint)index >= (uint)((int)count / 4)) return -1;
        var offset = Word(index * 4L);
        if (offset == 0 || offset > length - 10) return -1;
        stored = Word(offset + 4);
        if (stored > length - offset - 10) return -1;
        return offset;
    }

    // An archive of a file's bytes already in memory (one being changed entry by entry before it is written).
    public static HqrArchive FromBytes(byte[] data)
    {
        if (data.Length < 4) throw new InvalidDataException("The HQR file is too small.");
        var count = BinaryPrimitives.ReadUInt32LittleEndian(data);
        if (count < 1 || count > data.Length / 4) throw new InvalidDataException("The HQR index is invalid.");
        var offsets = new uint[count];
        for (var index = 0; index < offsets.Length; index++)
        {
            offsets[index] = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(index * 4));
        }
        return new HqrArchive(data, offsets);
    }

    // The decompressed size an entry's header announces (no decoding), or -1 for an empty or invalid slot.
    public int DecodedSize(int index)
        => IsValid(index) ? checked((int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan((int)offsets[index]))) : -1;

    public bool IsValid(int index)
    {
        // (past the file's real slots, Slots, an "offset" is the first record's own bytes and can look like a record: a scene a build
        // added past the game's last read "from" the original SCENE.HQR -- the story's travel check, a two-island build, 2026-11-05)
        if ((uint)index >= (uint)Slots || offsets[index] == 0 || offsets[index] > data.Length - 10) return false;
        var offset = (int)offsets[index];
        var compressedSize = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + 4));
        return compressedSize <= data.Length - offset - 10;
    }

    public byte[] Read(int index)
    {
        if (!IsValid(index)) throw new ArgumentOutOfRangeException(nameof(index));
        var offset = checked((int)offsets[index]);
        var size = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset)));
        var compressedSize = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + 4)));
        var method = BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(offset + 8));
        if (compressedSize < 0 || compressedSize > data.Length - offset - 10)
            throw new InvalidDataException($"HQR record {index} has an invalid payload size.");
        var source = data.AsSpan(offset + 10, compressedSize);
        if (method == 0) return source.ToArray();
        if (method is not (1 or 2)) throw new InvalidDataException($"Unsupported HQR compression method {method}.");
        // minBlockLength matches the native decoder's own MinBloc parameter
        // (LIB386/SYSTEM/LZ.CPP's ExpandLZ, called from HQFILE.CPP's
        // HQF_LoadClose as "ExpandLZ(ptr, ptrdecomp, SizeFile,
        // CompressMethod + 1)") -- a back-reference's block length is
        // (nibble + MinBloc), not always (nibble + 2); method 2 uses
        // MinBloc 3. Hardcoding +2 here previously decoded method-1 records
        // fine but desynced method-2 ones a nibble at a time, eventually
        // producing a distance bigger than what had been decoded so far.
        return DecodeLz(source, size, method + 1);
    }

    // A VOX recording in parts: the entry, then -- while a part's first byte says one more follows (MESSAGE.CPP FlagNextVoc) -- the record
    // stored right after it in the file. No slot of the index names those: the engine's PlaySpeakVoc reads on from where the last part ended.
    public List<byte[]> ReadParts(int index, int most = 32)
    {
        var parts = new List<byte[]> { Read(index) };
        var offset = checked((int)offsets[index]);
        while (parts.Count < most && parts[^1].Length > 0 && parts[^1][0] == 1)
        {
            var stored = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + 4)));
            offset += 10 + stored;
            if (offset < 0 || offset > data.Length - 10) break;
            try { parts.Add(DecodeEntry(data.AsSpan(offset))); }
            catch (InvalidDataException) { break; }
        }
        return parts;
    }

    // Decodes one complete entry ([u32 size][u32 stored size][u16 method][payload], padding after it is ignored).
    internal static byte[] DecodeEntry(ReadOnlySpan<byte> entry)
    {
        if (entry.Length < 10) throw new InvalidDataException("An HQR entry needs its 10-byte header.");
        var size = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(entry));
        var storedSize = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(entry[4..]));
        var method = BinaryPrimitives.ReadInt16LittleEndian(entry[8..]);
        if (storedSize < 0 || storedSize > entry.Length - 10) throw new InvalidDataException("The HQR entry has an invalid payload size.");
        var payload = entry.Slice(10, storedSize);
        if (method == 0) return payload.ToArray();
        if (method is not (1 or 2)) throw new InvalidDataException($"Unsupported HQR compression method {method}.");
        return DecodeLz(payload, size, method + 1);
    }

    private static byte[] DecodeLz(ReadOnlySpan<byte> source, int expectedSize, int minBlockLength)
    {
        var output = new byte[expectedSize];
        var sourceIndex = 0;
        var outputIndex = 0;
        while (outputIndex < output.Length && sourceIndex < source.Length)
        {
            var flags = source[sourceIndex++];
            for (var bit = 0; bit < 8 && outputIndex < output.Length; bit++)
            {
                if ((flags & (1 << bit)) != 0)
                {
                    if (sourceIndex >= source.Length) throw new InvalidDataException("Truncated LZ literal.");
                    output[outputIndex++] = source[sourceIndex++];
                    continue;
                }
                if (sourceIndex + 1 >= source.Length) throw new InvalidDataException("Truncated LZ back-reference.");
                var token = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(sourceIndex, 2));
                sourceIndex += 2;
                var distance = ((token >> 4) & 0x0FFF) + 1;
                var length = (token & 0x0F) + minBlockLength;
                if (distance > outputIndex) throw new InvalidDataException("Invalid LZ back-reference.");
                for (var copy = 0; copy < length && outputIndex < output.Length; copy++)
                    output[outputIndex] = output[outputIndex++ - distance];
            }
        }
        if (outputIndex != output.Length) throw new InvalidDataException("The LZ record decompressed to an unexpected size.");
        return output;
    }
}
