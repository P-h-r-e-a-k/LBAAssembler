using System.Collections;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace LBAAssembler.Terrain;

// What the race track build worked out before, kept, so that a build after it needn't work it out again (the user, 2026-12-29: "work out
// how we can optimise the updater so it doesn't remake islands that aren't changed, currently updating is very slow").
//
// The build is one long chain: every island and every room adds to the same files and takes the next numbers in them, so an island's
// files can't be kept from one build to the next -- what comes before it decides what it is given. What can be kept are the long
// sums inside it that depend on nothing but what they are handed: a room's bricks rendered, a racing line searched for, a sound made.
// Run keeps one:
//
//     var bricks = BuildMemo.Run("bricks", () => bake.Render(...));
//
// It is given nothing but the work itself, and finds out for itself what the work depends on, so that nobody has to keep a list:
//   - the code: every method the work can reach, read from the program as it runs (Code) -- the methods it calls, those of the delegates
//     it is handed, every override of a virtual one. A method changed anywhere among them, and the answer is worked out afresh;
//   - what it is handed: everything the work can see -- the variables it uses, the objects they lead to, the static fields its code reads
//     -- written out value by value (Writer);
//   - the .NET it runs on, the processor's instruction sets and the language numbers are written in.
// The three make the key, a SHA-256; the answer is kept under it in Folder, with its own SHA-256 at its end.
// What makes a wrong answer impossible rather than unlikely:
//   - work whose code reads a file, the clock, the environment, a random number, or anything else of the world outside, or writes a
//     static field, is not kept at all (Refused says why): its answer could depend on something the key hasn't got;
//   - after the work is done its inputs are written out again: if it changed any of them, the answer isn't all it did, and it is not kept;
//   - a kept answer whose bytes don't add up to their SHA-256 is thrown away and worked out;
//   - anything this doesn't know how to write out (a stream, a thread, a type of .NET's it hasn't met) is a refusal, never a guess.
// Check (LBA_BUILD_CACHE_CHECK=1) works every kept answer out again and stops the build where one differs: the proof, run before a release.
// With no Folder nothing is kept and Run is the work itself.
internal static class BuildMemo
{
    // Where the answers are kept; null: nowhere (LBA_BUILD_CACHE names one for the command line's builds)
    public static string? Folder { get; set; } = Environment.GetEnvironmentVariable("LBA_BUILD_CACHE") is { Length: > 0 } dir ? dir : null;
    public static bool Check { get; set; } = Environment.GetEnvironmentVariable("LBA_BUILD_CACHE_CHECK") == "1";

    // A field that is no part of what its object is: something it worked out and keeps to save time (a colour table filled as colours
    // are asked for). Left out of the inputs: it differs from run to run by what was asked before, and changes nothing that is answered.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ScratchAttribute : Attribute { }

    public sealed class Counts { public int Kept, Made, Refused; public double SavedSeconds, MadeSeconds, KeySeconds; public string? Why; }
    private static readonly Dictionary<string, Counts> counts = new();
    private static readonly HashSet<string> used = new();
    private static readonly object gate = new();

    // What the build's log says of it: for each kind of work, how often the answer was there, and why one was never kept
    public static List<string> Report()
    {
        lock (gate)
        {
            var lines = new List<string>();
            if (Folder is null) return lines;
            foreach (var (site, c) in counts.OrderBy(c => c.Key, StringComparer.Ordinal))
                lines.Add($"build cache: {site}: {c.Kept} kept from before (about {c.SavedSeconds:0.0} s saved), {c.Made} made in {c.MadeSeconds:0.0} s" +
                          (c.Refused > 0 ? $", {c.Refused} not kept -- {c.Why}" : "") + $"; {c.KeySeconds:0.0} s finding out");
            return lines;
        }
    }

    // A build done: the answers it didn't ask for go (they are an older version's), and the counts start again
    public static void Finished(bool prune)
    {
        lock (gate)
        {
            if (Folder is { } folder && prune && Directory.Exists(folder))
                foreach (var file in Directory.GetFiles(folder, "*" + Extension))
                    if (!used.Contains(Path.GetFileName(file)))
                        try { File.Delete(file); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            counts.Clear();
            used.Clear();
        }
    }

    private const string Extension = ".memo";
    private static readonly byte[] Magic = "LBAMEMO1"u8.ToArray();

    public static T Run<T>(string site, Func<T> make)
    {
        if (Folder is not { } folder) return make();
        Counts count;
        lock (gate) count = counts.TryGetValue(site, out var have) ? have : counts[site] = new Counts();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        string key;
        var before = new List<string>();
        try { key = Key(site, make, before); }
        catch (NotKept refusal)
        {
            lock (gate) { count.Refused++; count.Why = refusal.Message; count.KeySeconds += watch.Elapsed.TotalSeconds; }
            if (Check) throw new InvalidOperationException($"build cache: {site} can't be kept: {refusal.Message}");
            return make();
        }
        lock (gate) count.KeySeconds += watch.Elapsed.TotalSeconds;
        var name = $"{site}-{key}{Extension}";
        var path = Path.Combine(folder, name);
        lock (gate) used.Add(name);
        if (Read(path) is { } kept)
        {
            try
            {
                var (seconds, value) = Unpack<T>(kept);
                if (Check)
                {
                    var again = make();
                    if (!Pack(again, 0).AsSpan(8).SequenceEqual(kept.AsSpan(8)))
                        throw new InvalidOperationException($"build cache: {site} ({name}): the kept answer is not the one worked out now");
                }
                lock (gate) { count.Kept++; count.SavedSeconds += seconds; }
                return value;
            }
            catch (Exception e) when (e is NotKept or EndOfStreamException or InvalidDataException or ArgumentException or InvalidCastException or TypeLoadException or FileLoadException or FileNotFoundException or MissingMethodException or TargetInvocationException)
            {
                // (kept by a version that wrote it another way: worked out, and kept anew)
                try { File.Delete(path); } catch (Exception f) when (f is IOException or UnauthorizedAccessException) { }
            }
        }
        watch.Restart();
        var made = make();
        var took = watch.Elapsed.TotalSeconds;
        try
        {
            // (the work changed what it was handed: its answer is not all it did)
            var after = new List<string>();
            if (Key(site, make, after) != key)
            {
                // (which of the things it sees: told, so that it can be handed a copy or the field marked as scratch)
                var what = after.Except(before).Concat(before.Except(after)).FirstOrDefault()?.Split('=')[0] ?? "what it reads";
                throw new NotKept($"the work changes what it is given ({what})");
            }
            var packed = Squeeze(Pack(made, took));
            Directory.CreateDirectory(folder);
            var temp = path + "." + Environment.ProcessId + ".tmp";
            using (var file = File.Create(temp))
            {
                file.Write(Magic);
                file.Write(packed);
                file.Write(SHA256.HashData(packed));
            }
            File.Move(temp, path, true);
            lock (gate) { count.Made++; count.MadeSeconds += took; }
        }
        catch (NotKept refusal)
        {
            lock (gate) { count.Refused++; count.Why = refusal.Message; count.MadeSeconds += took; }
            if (Check) throw new InvalidOperationException($"build cache: {site} can't be kept: {refusal.Message}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // (a cache that can't be written is a slower build next time, no more)
            lock (gate) { count.Refused++; count.Why = e.Message; count.MadeSeconds += took; }
        }
        return made;
    }

    private sealed class NotKept(string why) : Exception(why);

    // A kept answer's bytes, whole (its SHA-256 at its end says so); null for none, and one that isn't whole is removed
    private static byte[]? Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var all = File.ReadAllBytes(path);
            if (all.Length >= Magic.Length + 32 && all.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            {
                var body = all.AsSpan(Magic.Length, all.Length - Magic.Length - 32);
                if (SHA256.HashData(body).AsSpan().SequenceEqual(all.AsSpan(all.Length - 32)))
                {
                    return Unsqueeze(body.ToArray());
                }
            }
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return null;
    }

    // (kept small: a room's bricks are megabytes of much the same)
    private static byte[] Squeeze(byte[] plain)
    {
        using var stream = new MemoryStream();
        using (var deflate = new System.IO.Compression.DeflateStream(stream, System.IO.Compression.CompressionLevel.Fastest, leaveOpen: true)) deflate.Write(plain);
        return stream.ToArray();
    }

    private static byte[]? Unsqueeze(byte[] squeezed)
    {
        try
        {
            using var deflate = new System.IO.Compression.DeflateStream(new MemoryStream(squeezed), System.IO.Compression.CompressionMode.Decompress);
            using var plain = new MemoryStream();
            deflate.CopyTo(plain);
            return plain.ToArray();
        }
        catch (InvalidDataException) { return null; }
    }

    // (an answer: how long it took to make, then the value)
    private static byte[] Pack<T>(T value, double seconds)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8);
        writer.Write(seconds);
        new Writer(writer, null).Write(value);
        writer.Flush();
        return stream.ToArray();
    }

    private static (double Seconds, T Value) Unpack<T>(byte[] packed)
    {
        using var reader = new BinaryReader(new MemoryStream(packed), Encoding.UTF8);
        var seconds = reader.ReadDouble();
        var value = (T)new Reader(reader).Read()!;
        if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException("more than the answer");
        return (seconds, value);
    }

    private static readonly string Machine = string.Join(",",
        RuntimeInformationOf(), System.Runtime.Intrinsics.X86.Sse41.IsSupported, System.Runtime.Intrinsics.X86.Avx.IsSupported, System.Runtime.Intrinsics.X86.Avx2.IsSupported,
        System.Runtime.Intrinsics.X86.Fma.IsSupported, System.Runtime.Intrinsics.X86.Avx512F.IsSupported, System.Runtime.Intrinsics.Vector256.IsHardwareAccelerated, IntPtr.Size);
    private static string RuntimeInformationOf() => System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription + " " + System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture;

    // The key of a piece of work: its code, what it can see, and the machine
    private static string Key(string site, Delegate work, List<string>? trail = null)
    {
        using var stream = new HashStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8);
        var code = new Code.Reach();
        var graph = new Writer(writer, code);
        writer.Write(site);
        writer.Write(Machine);
        writer.Write(System.Globalization.CultureInfo.CurrentCulture.Name);
        graph.Write(work);
        writer.Flush();
        trail?.Add("what it is handed=" + Convert.ToHexString(stream.Current()));
        // (the static fields the code reads, and whatever code and fields their values lead to, until nothing new comes)
        var written = new HashSet<FieldInfo>();
        for (var more = true; more;)
        {
            more = false;
            code.Close();
            foreach (var field in code.Statics.OrderBy(Code.Name, StringComparer.Ordinal).ToList())
            {
                if (!written.Add(field)) continue;
                more = true;
                writer.Write(Code.Name(field));
                object? value;
                try { value = field.GetValue(null); }
                catch (TargetInvocationException e) { throw new NotKept($"{Code.Name(field)} can't be read: {(e.InnerException ?? e).Message}"); }
                graph.Write(value);
                if (trail is not null) { writer.Flush(); trail.Add(Code.Name(field) + "=" + Convert.ToHexString(stream.Current())); }
            }
        }
        if (code.Impure is { } why) throw new NotKept(why);
        writer.Write(code.Fingerprint());
        trail?.AddRange(code.Trail());
        writer.Flush();
        return Convert.ToHexString(stream.Hash())[..32].ToLowerInvariant();
    }

    // (what is written to it is only added up)
    private sealed class HashStream : Stream
    {
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        public byte[] Hash() => hash.GetHashAndReset();
        public byte[] Current() => hash.GetCurrentHash();
        public override void Write(byte[] buffer, int offset, int count) => hash.AppendData(buffer, offset, count);
        public override void Write(ReadOnlySpan<byte> buffer) => hash.AppendData(buffer);
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) hash.Dispose(); base.Dispose(disposing); }
    }

    // ---- values, written out and read back

    private static bool Ours(Type type) => type.Assembly == typeof(BuildMemo).Assembly;
    private static bool Generated(string name) => name.Contains('<');

    private static readonly Dictionary<Type, FieldInfo[]> fieldsOf = new();
    // A type's own fields, its base types' first, each lot by name (the same order however the source is laid out)
    private static FieldInfo[] Fields(Type type)
    {
        lock (fieldsOf)
        {
            if (fieldsOf.TryGetValue(type, out var have)) return have;
            var all = new List<FieldInfo>();
            for (var t = type; t is not null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
                all.InsertRange(0, t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    // (not ours to count: a field marked as scratch, and the compiler's own "<>9__" in a closure, where it keeps a
                    // lambda once made -- empty before the work and full after it; the lambda's code is read where it is made)
                    .Where(f => f.GetCustomAttribute<ScratchAttribute>() is null && !f.Name.StartsWith("<>9", StringComparison.Ordinal)).OrderBy(f => f.Name, StringComparer.Ordinal));
            return fieldsOf[type] = all.ToArray();
        }
    }

    private enum Tag : byte { Null, Again, Bool, Byte, SByte, Char, Short, UShort, Int, UInt, Long, ULong, Float, Double, Decimal, String, Enum, Bytes, Array, List, Dictionary, Set, Fields, Delegate, Type, Text }

    // .NET's own value types that are their fields and nothing else
    private static bool PlainStruct(Type type) =>
        type.IsValueType && !type.IsPrimitive && !type.IsEnum && !type.IsPointer && type != typeof(IntPtr) && type != typeof(UIntPtr) &&
        (type.FullName!.StartsWith("System.ValueTuple`", StringComparison.Ordinal) || type.FullName.StartsWith("System.Nullable`", StringComparison.Ordinal) ||
         type.FullName.StartsWith("System.Collections.Generic.KeyValuePair`", StringComparison.Ordinal) || type.Namespace == "System.Numerics" ||
         type == typeof(TimeSpan) || type == typeof(DateTime) || type == typeof(Guid) || type == typeof(Index) || type == typeof(Range) || type == typeof(Half));

    private sealed class Writer(BinaryWriter to, Code.Reach? code)
    {
        private readonly Dictionary<object, int> seen = new(ReferenceEqualityComparer.Instance);

        public void Write(object? value)
        {
            if (value is null) { to.Write((byte)Tag.Null); return; }
            var type = value.GetType();
            switch (value)
            {
                case bool v: to.Write((byte)Tag.Bool); to.Write(v); return;
                case byte v: to.Write((byte)Tag.Byte); to.Write(v); return;
                case sbyte v: to.Write((byte)Tag.SByte); to.Write(v); return;
                case char v: to.Write((byte)Tag.Char); to.Write((ushort)v); return;
                case short v: to.Write((byte)Tag.Short); to.Write(v); return;
                case ushort v: to.Write((byte)Tag.UShort); to.Write(v); return;
                case int v: to.Write((byte)Tag.Int); to.Write(v); return;
                case uint v: to.Write((byte)Tag.UInt); to.Write(v); return;
                case long v: to.Write((byte)Tag.Long); to.Write(v); return;
                case ulong v: to.Write((byte)Tag.ULong); to.Write(v); return;
                case float v: to.Write((byte)Tag.Float); to.Write(BitConverter.SingleToInt32Bits(v)); return;
                case double v: to.Write((byte)Tag.Double); to.Write(BitConverter.DoubleToInt64Bits(v)); return;
                case decimal v: to.Write((byte)Tag.Decimal); to.Write(v); return;
                case string v: to.Write((byte)Tag.String); to.Write(v); return;
                case Type v:
                    if (code is null) throw new NotKept("a type in an answer");
                    to.Write((byte)Tag.Type); to.Write(Code.Name(v)); code.Touch(v); return;
                case StringBuilder v:
                    if (code is null) throw new NotKept("a StringBuilder in an answer");
                    to.Write((byte)Tag.Text); to.Write(v.ToString()); return;
            }
            if (type.IsEnum) { to.Write((byte)Tag.Enum); Name(type); to.Write(Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture)); return; }
            if (type.IsPointer || value is IntPtr or UIntPtr or Pointer) throw new NotKept($"a pointer ({type})");
            if (!type.IsValueType)
            {
                if (seen.TryGetValue(value, out var id)) { to.Write((byte)Tag.Again); to.Write(id); return; }
                seen[value] = seen.Count;
            }
            if (value is Delegate handed)
            {
                // (code handed over: each method of it, and what the method is bound to)
                if (code is null) throw new NotKept("a delegate in an answer");
                var list = handed.GetInvocationList();
                to.Write((byte)Tag.Delegate); Name(type); to.Write(list.Length);
                foreach (var one in list)
                {
                    to.Write(Code.Name(one.Method));
                    code.Add(one.Method);
                    Write(one.Target);
                }
                return;
            }
            if (value is Array array)
            {
                var element = type.GetElementType()!;
                if ((array.Rank == 1 || code is not null) && element.IsPrimitive && element != typeof(IntPtr) && element != typeof(UIntPtr))
                {
                    var bytes = new byte[Buffer.ByteLength(array)];
                    Buffer.BlockCopy(array, 0, bytes, 0, bytes.Length);
                    to.Write((byte)Tag.Bytes); Name(element); to.Write(array.Length); to.Write(bytes);
                    // (a table of rows and columns, in a key: how long each way)
                    for (var d = 0; array.Rank > 1 && d < array.Rank; d++) to.Write(array.GetLength(d));
                    return;
                }
                if (array.Rank != 1) throw new NotKept($"an array of {array.Rank} dimensions ({type})");
                to.Write((byte)Tag.Array); Name(element); to.Write(array.Length);
                foreach (var item in array) Write(item);
                return;
            }
            if (type.IsGenericType && !Ours(type) && type.Namespace == "System.Collections.Generic")
            {
                var open = type.GetGenericTypeDefinition();
                if (open == typeof(List<>))
                {
                    var list = (IList)value;
                    to.Write((byte)Tag.List); Name(type.GetGenericArguments()[0]); to.Write(list.Count);
                    foreach (var item in list) Write(item);
                    return;
                }
                if (open == typeof(Dictionary<,>) || open == typeof(HashSet<>))
                {
                    // (its entries in its own order -- the order they went in, where none was taken out -- and how it tells keys apart)
                    var comparer = type.GetProperty("Comparer")!.GetValue(value)!;
                    var plain = comparer.GetType().FullName!.StartsWith("System.Collections.Generic.", StringComparison.Ordinal);
                    if (code is null && !plain) throw new NotKept($"a {type} with a comparer of its own in an answer");
                    to.Write((byte)(open == typeof(HashSet<>) ? Tag.Set : Tag.Dictionary));
                    foreach (var argument in type.GetGenericArguments()) Name(argument);
                    if (code is not null) { to.Write(comparer.GetType().FullName!); if (Ours(comparer.GetType())) Write(comparer); }
                    to.Write((int)type.GetProperty("Count")!.GetValue(value)!);
                    if (value is IDictionary dictionary)
                        foreach (DictionaryEntry entry in dictionary) { Write(entry.Key); Write(entry.Value); }
                    else
                        foreach (var item in (IEnumerable)value) Write(item);
                    return;
                }
                if (code is not null && value is IEnumerable many && (open == typeof(Queue<>) || open == typeof(Stack<>) || open == typeof(SortedDictionary<,>) || open == typeof(SortedSet<>) || open == typeof(LinkedList<>)))
                {
                    to.Write((byte)Tag.List); Name(type); to.Write(-1);
                    foreach (var item in many) Write(item);
                    to.Write((byte)Tag.Again); to.Write(-1);
                    return;
                }
            }
            if (Ours(type) || PlainStruct(type))
            {
                if (Ours(type)) code?.Touch(type);
                // (in an answer nothing the compiler made up: its names aren't the same in the next version)
                if (code is null && Generated(type.FullName ?? type.Name)) throw new NotKept($"a {type} in an answer");
                to.Write((byte)Tag.Fields); Name(type);
                var fields = Fields(type);
                to.Write(fields.Length);
                foreach (var field in fields)
                {
                    if (field.FieldType.IsPointer || field.FieldType.IsByRef || field.FieldType.IsByRefLike) throw new NotKept($"{type}.{field.Name} is a pointer");
                    if (code is null) to.Write(field.Name);
                    Write(field.GetValue(value));
                }
                return;
            }
            throw new NotKept($"a {type}, which the build cache doesn't know how to write out");
        }

        // (a type's name written: in a key as the code's names are, the same from one version to the next; in an answer in its parts --
        // an array's, a generic type's -- each by its plain name, to be found again whatever the program's version is by then)
        private void Name(Type type)
        {
            if (code is not null) { to.Write(Code.Name(type)); return; }
            if (type.IsArray && type.GetArrayRank() == 1 && type.GetElementType() is { } element) { to.Write((byte)1); Name(element); return; }
            if (type.IsGenericType)
            {
                to.Write((byte)2); to.Write(type.GetGenericTypeDefinition().FullName!);
                var arguments = type.GetGenericArguments();
                to.Write(arguments.Length);
                foreach (var argument in arguments) Name(argument);
                return;
            }
            to.Write((byte)0); to.Write(type.FullName ?? throw new NotKept($"a {type} in an answer"));
        }
    }

    private sealed class Reader(BinaryReader from)
    {
        private readonly List<object> seen = new();

        private static Type Found(string name) => typeof(BuildMemo).Assembly.GetType(name, false) ?? Type.GetType(name, false) ?? throw new NotKept($"no type {name} any more");
        private Type Named()
        {
            switch (from.ReadByte())
            {
                case 0: return Found(from.ReadString());
                case 1: return Named().MakeArrayType();
                case 2:
                    var open = Found(from.ReadString());
                    var arguments = new Type[from.ReadInt32()];
                    for (var i = 0; i < arguments.Length; i++) arguments[i] = Named();
                    return open.MakeGenericType(arguments);
                default: throw new InvalidDataException("an answer with a type written another way");
            }
        }

        public object? Read()
        {
            var tag = (Tag)from.ReadByte();
            switch (tag)
            {
                case Tag.Null: return null;
                case Tag.Again: return seen[from.ReadInt32()];
                case Tag.Bool: return from.ReadBoolean();
                case Tag.Byte: return from.ReadByte();
                case Tag.SByte: return from.ReadSByte();
                case Tag.Char: return (char)from.ReadUInt16();
                case Tag.Short: return from.ReadInt16();
                case Tag.UShort: return from.ReadUInt16();
                case Tag.Int: return from.ReadInt32();
                case Tag.UInt: return from.ReadUInt32();
                case Tag.Long: return from.ReadInt64();
                case Tag.ULong: return from.ReadUInt64();
                case Tag.Float: return BitConverter.Int32BitsToSingle(from.ReadInt32());
                case Tag.Double: return BitConverter.Int64BitsToDouble(from.ReadInt64());
                case Tag.Decimal: return from.ReadDecimal();
                case Tag.String: return from.ReadString();
                case Tag.Enum: { var type = Named(); return Enum.ToObject(type, from.ReadInt64()); }
                case Tag.Bytes:
                {
                    var array = Array.CreateInstance(Named(), from.ReadInt32());
                    seen.Add(array);
                    var bytes = from.ReadBytes(Buffer.ByteLength(array));
                    if (bytes.Length != Buffer.ByteLength(array)) throw new EndOfStreamException();
                    Buffer.BlockCopy(bytes, 0, array, 0, bytes.Length);
                    return array;
                }
                case Tag.Array:
                {
                    var array = Array.CreateInstance(Named(), from.ReadInt32());
                    seen.Add(array);
                    for (var i = 0; i < array.Length; i++) array.SetValue(Read(), i);
                    return array;
                }
                case Tag.List:
                {
                    var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Named()))!;
                    seen.Add(list);
                    for (var n = from.ReadInt32(); n > 0; n--) list.Add(Read());
                    return list;
                }
                case Tag.Dictionary:
                {
                    var keys = Named();
                    var dictionary = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(keys, Named()))!;
                    seen.Add(dictionary);
                    for (var n = from.ReadInt32(); n > 0; n--) { var key = Read()!; dictionary.Add(key, Read()); }
                    return dictionary;
                }
                case Tag.Set:
                {
                    var type = typeof(HashSet<>).MakeGenericType(Named());
                    var set = Activator.CreateInstance(type)!;
                    seen.Add(set);
                    var add = type.GetMethod("Add")!;
                    for (var n = from.ReadInt32(); n > 0; n--) add.Invoke(set, new[] { Read() });
                    return set;
                }
                case Tag.Fields:
                {
                    var type = Named();
                    var made = RuntimeHelpers.GetUninitializedObject(type);
                    if (!type.IsValueType) seen.Add(made);
                    var fields = Fields(type);
                    if (from.ReadInt32() != fields.Length) throw new NotKept($"{type} has other fields now");
                    foreach (var field in fields)
                    {
                        if (from.ReadString() != field.Name) throw new NotKept($"{type} has other fields now");
                        field.SetValue(made, Read());
                    }
                    return made;
                }
                default: throw new InvalidDataException($"an answer with a {tag} in it");
            }
        }
    }

    // ---- the code a piece of work can reach, read from the program itself

    internal static class Code
    {
        private static readonly Dictionary<short, OpCode> opcodes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (OpCode)f.GetValue(null)!).ToDictionary(o => o.Value);

        // A method's own lines: what they come to (its instructions, each name they use written out), the methods of ours they call or
        // take the address of, the types of ours they use, the static fields they read, and why its work can't be kept, if it can't
        private sealed record Lines(byte[] Hash, MethodBase[] Calls, Type[] Types, FieldInfo[] Reads, string? Impure, string[] Asked);
        private static readonly Dictionary<MethodBase, Lines> lines = new();
        private static readonly Dictionary<(MemberInfo, int), string> shapes = new();
        private static Dictionary<MethodBase, List<MethodBase>>? overrides;
        private static readonly object gate = new();

        // A name the same in every build of the same source: the compiler's own names (a lambda's, a closure's: numbered by where they
        // stand in their file) written as what they hold, so that a method added above them changes nothing
        public static string Name(MemberInfo member) => Name(member, 3);
        private static string Name(MemberInfo member, int depth)
        {
            switch (member)
            {
                case Type type:
                    if (type.IsGenericParameter) return "!" + type.GenericParameterPosition;
                    if (type.HasElementType) return Name(type.GetElementType()!, depth) + (type.IsArray ? "[" + type.GetArrayRank() + "]" : type.IsByRef ? "&" : "*");
                    var arguments = type.IsGenericType && !type.IsGenericTypeDefinition ? "<" + string.Join(",", type.GetGenericArguments().Select(a => Name(a, depth))) + ">" : "";
                    var open = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
                    if (!Ours(open)) return open.FullName + arguments + "@" + Library(open.Assembly);
                    if (!Generated(open.Name) || open.DeclaringType is null) return (open.DeclaringType is { } outer ? Name(outer, depth) + "+" + open.Name : open.FullName) + arguments;
                    // (a closure or a state machine: the type it is nested in, and its fields' names)
                    return Name(open.DeclaringType!, depth) + "+<" + string.Join(",", open.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                        .Select(f => Plain(f.Name)).OrderBy(n => n, StringComparer.Ordinal)) + ">" + arguments;
                case FieldInfo field:
                    // (an array's numbers are a field of the compiler's named by the SHA-256 of what is in it: that name whole)
                    return Name(field.DeclaringType!, depth) + "::" + (Ours(field.DeclaringType!) && field.DeclaringType!.DeclaringType is not null ? Plain(field.Name) : field.Name);
                case MethodBase method:
                    var owner = Name(method.DeclaringType!, depth);
                    var generic = method.IsGenericMethod ? "<" + string.Join(",", method.GetGenericArguments().Select(a => Name(a, depth))) + ">" : "";
                    var signature = "(" + string.Join(",", method.GetParameters().Select(p => Name(p.ParameterType, depth))) + ")";
                    if (!Ours(method.DeclaringType!) || !Generated(method.Name)) return owner + "::" + method.Name + generic + signature;
                    // (a lambda or a local function: what its own lines come to, the names in them a level less deep)
                    lock (gate)
                    {
                        if (shapes.TryGetValue((method, depth), out var shape)) return shape;
                        var definition = Definition(method);
                        var text = depth <= 0 ? "" : Convert.ToHexString(Read(definition, depth - 1).Hash)[..24];
                        return shapes[(method, depth)] = owner + "::<" + text + ">" + generic + signature;
                    }
                default: return member.ToString() ?? "";
            }
        }
        // A library by its name and version -- but one built along with the program, which carries the program's own number (the setup's
        // films), by its name alone: that number is another in every release, whatever is in it
        private static string Library(Assembly library) => library.GetName().Version == typeof(BuildMemo).Assembly.GetName().Version ? library.GetName().Name! : library.FullName!;
        // (the compiler's numbers out of a name of its making)
        private static string Plain(string name) => Generated(name) || name.Contains('$') ? new string(name.Select(c => char.IsDigit(c) ? '#' : c).ToArray()) : name;

        // The method as it is written, whatever types it was asked for with
        private static MethodBase Definition(MethodBase method)
        {
            if (method.DeclaringType is { IsGenericType: true, IsGenericTypeDefinition: false } || method is MethodInfo { IsGenericMethod: true, IsGenericMethodDefinition: false })
                return method.Module.ResolveMethod(method.MetadataToken) ?? method;
            return method;
        }

        // What of .NET's or the system's makes work depend on more than it is given, or do more than answer
        private static string? Outside(MethodBase method)
        {
            var type = method.DeclaringType!;
            var name = type.FullName ?? type.Name;
            if (type.IsGenericType) name = type.GetGenericTypeDefinition().FullName ?? name;
            bool Is(params string[] names) => names.Contains(name);
            if (name.StartsWith("System.IO.", StringComparison.Ordinal) &&
                !Is("System.IO.MemoryStream", "System.IO.BinaryReader", "System.IO.BinaryWriter", "System.IO.Stream", "System.IO.Path", "System.IO.InvalidDataException", "System.IO.IOException",
                    "System.IO.EndOfStreamException", "System.IO.StringReader", "System.IO.StringWriter", "System.IO.TextReader", "System.IO.TextWriter") &&
                !name.StartsWith("System.IO.Compression.", StringComparison.Ordinal)) return "a file";
            if (name == "System.IO.Path" && method.Name is "GetTempPath" or "GetTempFileName" or "GetRandomFileName" or "GetFullPath" or "Exists") return "a file";
            if (name == "System.Environment" && method.Name is not ("get_NewLine" or "get_ProcessorCount" or "get_CurrentManagedThreadId")) return "the environment";
            if (Is("System.DateTime", "System.DateTimeOffset") && method.Name is "get_Now" or "get_UtcNow" or "get_Today") return "the clock";
            if (name == "System.Random" && (method.IsConstructor && method.GetParameters().Length == 0 || method.Name == "get_Shared")) return "a random number";
            if (Is("System.Guid") && method.Name == "NewGuid") return "a random number";
            if (name.StartsWith("System.Security.Cryptography.RandomNumberGenerator", StringComparison.Ordinal)) return "a random number";
            if (name.StartsWith("System.Net.", StringComparison.Ordinal) || name.StartsWith("Microsoft.Win32.", StringComparison.Ordinal) || name.StartsWith("System.Diagnostics.Process", StringComparison.Ordinal)) return "the system";
            if (name.StartsWith("System.Reflection.", StringComparison.Ordinal) || Is("System.Activator", "System.AppDomain", "System.AppContext", "System.Type") && method.Name is not ("GetTypeFromHandle" or "op_Equality" or "op_Inequality" or "get_Name" or "get_FullName")
                || name.StartsWith("System.Linq.Expressions.", StringComparison.Ordinal) || name.StartsWith("System.Runtime.InteropServices.Marshal", StringComparison.Ordinal)) return "the program itself";
            if (Is("System.Threading.Thread") && method.Name is not ("get_CurrentThread" or "get_ManagedThreadId" or "Sleep" or "Yield")) return "a thread";
            if (Is("System.Threading.ThreadLocal`1", "System.Threading.AsyncLocal`1", "System.Runtime.CompilerServices.ConditionalWeakTable`2", "System.WeakReference", "System.WeakReference`1")) return "something kept on the side";
            if (name.StartsWith("System.Windows.", StringComparison.Ordinal)) return "a window";
            return null;
        }

        // (our own code that only writes a log: not followed, and no reason to refuse)
        private static bool LogOnly(Type type) => type.FullName == "LBAAssembler.DebugLog";

        private static Lines Read(MethodBase method, int depth)
        {
            // (the names in a method's lines are written at the depth asked for; what it reaches is the same at every depth, and is kept
            // from the deepest reading)
            if (depth == 3) lock (gate) if (lines.TryGetValue(method, out var have)) return have;
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream, Encoding.UTF8);
            var calls = new List<MethodBase>(); var types = new List<Type>(); var reads = new List<FieldInfo>();
            string? impure = null;
            // (the environment variables it asks for, by the name written on the line before the call; "?" for a name worked out)
            var asked = new List<string>();
            string? lastText = null;
            void Uses(Type? type)
            {
                if (type is null) return;
                while (type.HasElementType) type = type.GetElementType()!;
                if (type.IsGenericParameter) return;
                if (type.IsGenericType) { foreach (var a in type.GetGenericArguments()) Uses(a); type = type.GetGenericTypeDefinition(); }
                if (Ours(type)) types.Add(type);
            }
            w.Write((int)method.Attributes & (int)(MethodAttributes.Static | MethodAttributes.Virtual | MethodAttributes.Abstract));
            if ((method.Attributes & MethodAttributes.PinvokeImpl) != 0 || (method.MethodImplementationFlags & (MethodImplAttributes.InternalCall | MethodImplAttributes.Native | MethodImplAttributes.Unmanaged)) != 0)
                impure = $"{method.DeclaringType}.{method.Name} is the system's";
            MethodBody? body = null;
            try { body = method.GetMethodBody(); } catch (Exception e) when (e is InvalidOperationException or NotSupportedException) { impure = $"{method.DeclaringType}.{method.Name} can't be read"; }
            if (body?.GetILAsByteArray() is { } il)
            {
                var typeArguments = method.DeclaringType!.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
                var methodArguments = method is MethodInfo { IsGenericMethod: true } ? method.GetGenericArguments() : null;
                var module = method.Module;
                foreach (var local in body.LocalVariables) { w.Write(Name(local.LocalType, depth)); w.Write(local.IsPinned); Uses(local.LocalType); }
                foreach (var clause in body.ExceptionHandlingClauses)
                {
                    w.Write((int)clause.Flags); w.Write(clause.TryOffset); w.Write(clause.TryLength); w.Write(clause.HandlerOffset); w.Write(clause.HandlerLength);
                    if (clause.Flags == ExceptionHandlingClauseOptions.Clause && clause.CatchType is { } caught) { w.Write(Name(caught, depth)); Uses(caught); }
                    if (clause.Flags == ExceptionHandlingClauseOptions.Filter) w.Write(clause.FilterOffset);
                }
                for (var at = 0; at < il.Length;)
                {
                    short value = il[at++];
                    if (value == 0xFE) value = unchecked((short)(0xFE00 | il[at++]));
                    if (!opcodes.TryGetValue(value, out var op)) throw new NotKept($"{method.DeclaringType}.{method.Name} has an instruction the build cache doesn't know");
                    w.Write(value);
                    switch (op.OperandType)
                    {
                        case OperandType.InlineNone: break;
                        case OperandType.ShortInlineBrTarget: case OperandType.ShortInlineI: case OperandType.ShortInlineVar: w.Write(il[at]); at += 1; break;
                        case OperandType.InlineVar: w.Write(il, at, 2); at += 2; break;
                        case OperandType.InlineBrTarget: case OperandType.InlineI: case OperandType.ShortInlineR: w.Write(il, at, 4); at += 4; break;
                        case OperandType.InlineI8: case OperandType.InlineR: w.Write(il, at, 8); at += 8; break;
                        case OperandType.InlineSwitch:
                        {
                            var n = BitConverter.ToInt32(il, at);
                            w.Write(il, at, 4 + 4 * n); at += 4 + 4 * n;
                            break;
                        }
                        case OperandType.InlineString: w.Write(lastText = module.ResolveString(BitConverter.ToInt32(il, at))); at += 4; continue;
                        case OperandType.InlineSig: w.Write(module.ResolveSignature(BitConverter.ToInt32(il, at))); at += 4; impure ??= $"{method.DeclaringType}.{method.Name} calls through a pointer"; break;
                        case OperandType.InlineMethod: case OperandType.InlineField: case OperandType.InlineType: case OperandType.InlineTok:
                        {
                            MemberInfo member;
                            try { member = module.ResolveMember(BitConverter.ToInt32(il, at), typeArguments, methodArguments)!; }
                            catch (Exception e) when (e is ArgumentException or BadImageFormatException) { throw new NotKept($"{method.DeclaringType}.{method.Name} names something that can't be found"); }
                            at += 4;
                            w.Write(Name(member, depth));
                            switch (member)
                            {
                                case Type type: Uses(type); break;
                                case FieldInfo field:
                                    Uses(field.DeclaringType); Uses(field.FieldType);
                                    if (!field.IsStatic || field.IsLiteral) break;
                                    if (!Ours(field.DeclaringType!))
                                    {
                                        // (.NET's own: its constants -- string.Empty, a comparer -- and nothing else)
                                        if (!field.IsInitOnly) impure ??= $"{method.DeclaringType}.{method.Name} uses {field.DeclaringType}.{field.Name}";
                                        break;
                                    }
                                    // (the compiler's own statics -- a lambda kept once made, an array's numbers -- are no state of ours)
                                    if (Generated(field.DeclaringType!.Name) || field.DeclaringType.FullName!.StartsWith("<PrivateImplementationDetails>", StringComparison.Ordinal)) break;
                                    if (field.GetCustomAttribute<ScratchAttribute>() is not null) break;
                                    if (field.GetCustomAttribute<ThreadStaticAttribute>() is not null) impure ??= $"{method.DeclaringType}.{method.Name} uses {field.Name}, kept a thread at a time";
                                    if (op == OpCodes.Stsfld && !(method.IsConstructor && method.IsStatic)) impure ??= $"{method.DeclaringType}.{method.Name} writes the static field {field.DeclaringType!.Name}.{field.Name}";
                                    else if (op != OpCodes.Stsfld) reads.Add(field);
                                    break;
                                case MethodBase called:
                                    Uses(called.DeclaringType);
                                    if (called is MethodInfo { IsGenericMethod: true } g) foreach (var a in g.GetGenericArguments()) Uses(a);
                                    if (called is MethodInfo info) Uses(info.ReturnType);
                                    // (a delegate of ours called: the methods it stands for come with the delegate itself -- handed
                                    // in, read from a static field, or made here by a line that names them)
                                    if (typeof(Delegate).IsAssignableFrom(called.DeclaringType)) break;
                                    if (Ours(called.DeclaringType!)) { if (!LogOnly(called.DeclaringType!)) calls.Add(Definition(called)); }
                                    else if (Outside(called) is { } world) impure ??= $"{method.DeclaringType}.{method.Name} uses {world} ({called.DeclaringType!.Name}.{called.Name})";
                                    // (asked for by a name the line doesn't spell out: "?" and who asks. This class's own asking is of
                                    // the names found here, below)
                                    if (called.DeclaringType == typeof(Environment) && called.Name == "GetEnvironmentVariable" && !(lastText is null && method.DeclaringType == typeof(Code)))
                                        asked.Add(lastText ?? $"?{method.DeclaringType?.Name}.{method.Name}");
                                    break;
                            }
                            break;
                        }
                        default: throw new NotKept($"{method.DeclaringType}.{method.Name} has an instruction the build cache doesn't know");
                    }
                    lastText = null;
                }
            }
            w.Flush();
            var read = new Lines(SHA256.HashData(stream.ToArray()), calls.Distinct().ToArray(), types.Distinct().ToArray(), reads.Distinct().ToArray(), impure, asked.ToArray());
            if (depth == 3) lock (gate) lines[method] = read;
            return read;
        }

        // Every method of ours that stands in for another when it is called: an override of a virtual one, a class's method for an interface's
        private static Dictionary<MethodBase, List<MethodBase>> Overrides()
        {
            lock (gate)
            {
                if (overrides is not null) return overrides;
                var found = new Dictionary<MethodBase, List<MethodBase>>();
                void Add(MethodBase of, MethodBase by) { if (!found.TryGetValue(of, out var list)) found[of] = list = new(); list.Add(by); }
                Type[] all;
                try { all = typeof(BuildMemo).Assembly.GetTypes(); } catch (ReflectionTypeLoadException e) { all = e.Types.OfType<Type>().ToArray(); }
                foreach (var type in all)
                {
                    if (type.IsInterface) continue;
                    // (a virtual method stands in for every one of its name, with as many parameters, in the types above its own: a call
                    // names the method of the type it was written against. More than the overrides, never fewer)
                    foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (!method.IsVirtual) continue;
                        for (var t = type.BaseType; t is not null; t = t.BaseType)
                        {
                            var open = t.IsGenericType ? t.GetGenericTypeDefinition() : t;
                            if (!Ours(open)) break;
                            foreach (var m in open.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                                if (m.IsVirtual && m.Name == method.Name && m.GetParameters().Length == method.GetParameters().Length) Add(m, method);
                        }
                    }
                    Type[] interfaces;
                    try { interfaces = type.GetInterfaces(); } catch (Exception e) when (e is TypeLoadException or FileNotFoundException) { continue; }
                    foreach (var face in interfaces)
                    {
                        var open = face.IsGenericType ? face.GetGenericTypeDefinition() : face;
                        if (!Ours(open)) continue;
                        try
                        {
                            var map = type.GetInterfaceMap(face);
                            for (var i = 0; i < map.InterfaceMethods.Length; i++)
                                if (map.TargetMethods[i] is { } target && Ours(target.DeclaringType!)) Add(Definition(map.InterfaceMethods[i]), Definition(target));
                        }
                        catch (Exception e) when (e is ArgumentException or NotSupportedException or InvalidOperationException) { }
                    }
                }
                return overrides = found;
            }
        }

        // What a piece of work reaches: begun from the methods and types its inputs name, closed over what those call and use
        public sealed class Reach
        {
            private readonly HashSet<MethodBase> methods = new();
            private readonly HashSet<Type> types = new();
            private readonly Queue<MethodBase> todo = new();
            public HashSet<FieldInfo> Statics { get; } = new();
            public string? Impure { get; private set; }

            public void Add(MethodBase method)
            {
                if (!Ours(method.DeclaringType!))
                {
                    // (a delegate to a method of .NET's: only one that depends on nothing outside)
                    if (Outside(method) is { } world) Impure ??= $"a delegate to {method.DeclaringType!.Name}.{method.Name} uses {world}";
                    return;
                }
                method = Definition(method);
                if (methods.Add(method)) todo.Enqueue(method);
            }

            // A type of ours in use: whatever of it .NET or a caller can reach without naming it -- its virtual methods, its base types'
            public void Touch(Type type)
            {
                while (type.HasElementType) type = type.GetElementType()!;
                if (type.IsGenericParameter) return;
                if (type.IsGenericType) { foreach (var a in type.GetGenericArguments()) Touch(a); type = type.GetGenericTypeDefinition(); }
                if (!Ours(type) || LogOnly(type) || typeof(Delegate).IsAssignableFrom(type) || !types.Add(type)) return;
                foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (method.IsVirtual && !method.IsAbstract) Add(method);
                if (type.BaseType is { } parent) Touch(parent);
            }

            public void Close()
            {
                var stands = Overrides();
                while (todo.Count > 0)
                {
                    var method = todo.Dequeue();
                    var read = Read(method, 3);
                    Impure ??= read.Impure;
                    foreach (var type in read.Types) Touch(type);
                    foreach (var field in read.Reads) Statics.Add(field);
                    foreach (var called in read.Calls)
                    {
                        Add(called);
                        if (called.IsVirtual && stands.TryGetValue(called, out var by)) foreach (var one in by) Add(one);
                    }
                }
            }

            // Every method reached, by its name and what its lines come to
            public byte[] Fingerprint()
            {
                using var stream = new MemoryStream();
                using var w = new BinaryWriter(stream, Encoding.UTF8);
                foreach (var (name, hash) in methods.Select(m => (Name: Name(m), Read(m, 3).Hash)).OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => Convert.ToHexString(m.Hash), StringComparer.Ordinal))
                { w.Write(name); w.Write(hash); }
                w.Write(methods.Count);
                w.Flush();
                return SHA256.HashData(stream.ToArray());
            }
            public IEnumerable<string> Trail() => methods.Select(m => Name(m) + "=" + Convert.ToHexString(Read(m, 3).Hash));
            public int Methods => methods.Count;
        }

        // The whole of the build's code, for whoever asks whether anything at all of it changed: every method of the program in a
        // namespace that `ofBuild` says is the build's (none given: LBA Assembler's own), and the value now of every environment
        // variable any of them asks for. Throws InvalidOperationException where it can't tell. `told`: a line for each thing counted, to
        // compare two programs by.
        public static byte[] Everything(Func<string, bool>? ofBuild = null, List<string>? told = null)
        {
            try { return EveryMethod(ofBuild ?? (space => space.StartsWith("LBAAssembler", StringComparison.Ordinal) || space == "LbaBodyStudio"), told); }
            catch (NotKept e) { throw new InvalidOperationException(e.Message); }
        }

        private static byte[] EveryMethod(Func<string, bool> ofBuild, List<string>? told)
        {
            var variables = new SortedSet<string>(StringComparer.Ordinal);
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream, Encoding.UTF8);
            Type[] all;
            try { all = typeof(BuildMemo).Assembly.GetTypes(); } catch (ReflectionTypeLoadException e) { all = e.Types.OfType<Type>().ToArray(); }
            var entries = new List<(string Name, byte[] Hash)>();
            foreach (var type in all)
            {
                var outer = type;
                while (outer.DeclaringType is { } up) outer = up;
                if (outer.Namespace is not { } space || !ofBuild(space)) continue;
                foreach (var member in type.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (member is MethodBase method) { var read = Read(method, 3); entries.Add((Name(method), read.Hash)); variables.UnionWith(read.Asked); }
                    // (a constant's value is in no method that only declares it)
                    else if (member is FieldInfo { IsLiteral: true } constant) entries.Add((Name(constant), Encoding.UTF8.GetBytes(Convert.ToString(constant.GetRawConstantValue(), System.Globalization.CultureInfo.InvariantCulture) ?? "")));
                    else if (member is FieldInfo field) entries.Add((Name(field) + ":" + Name(field.FieldType), Array.Empty<byte>()));
                }
            }
            foreach (var (name, hash) in entries.OrderBy(e => e.Name, StringComparer.Ordinal).ThenBy(e => Convert.ToHexString(e.Hash), StringComparer.Ordinal)) { w.Write(name); w.Write(hash); told?.Add($"{name} = {Convert.ToHexString(hash)}"); }
            if (variables.FirstOrDefault(v => v.StartsWith('?')) is { } unknown)
                throw new NotKept($"{unknown[1..]} asks for an environment variable by a name worked out as the program runs");
            // (where Windows looks for programs, longer with each one installed: asked for by what starts the editor's preview, no part of a build)
            variables.Remove("PATH");
            foreach (var variable in variables)
            {
                var value = Environment.GetEnvironmentVariable(variable);
                w.Write(variable); w.Write(value ?? "\0");
                told?.Add($"variable {variable} = {value ?? "(none)"}");
            }
            w.Write(Machine);
            told?.Add($"machine = {Machine}, {System.Globalization.CultureInfo.CurrentCulture.Name}");
            w.Write(System.Globalization.CultureInfo.CurrentCulture.Name);
            w.Flush();
            return SHA256.HashData(stream.ToArray());
        }
    }
}
