using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's people (BallroomRoom): the dancing couples of both worlds -- Twinsun's Quetches, Grobos, Rabbibunnies, Spheros; Zeelich's
// Francos, Sups, Mosquibees, Wannies -- dressed for a ball, the orchestra on the bandstand, the master of ceremonies at the doors, the
// guests round the floor and the waiter. Each is one of the game's own bodies of its kind (BODY.HQR's, its bones as they are), dressed
// (BallroomDancers.Outfits: tail coats, ball gowns, livery), given what it holds (BallroomDancers.Things: instruments, a baton, a tray, a
// fan, a glass, a staff), and an animation made for its own bones from one routine for all (BallroomDancers.Waltz, .Band, .Guests).
// Install puts them on an entity of their own -- body and animation generic numbers its own, one each -- and says who is who; BallroomRoom
// places them (the couples carried round the floor by the engine: dance_couple=, each partner an actor of its own at the couple's middle,
// set its hold out from it, facing its partner).
internal static partial class BallroomDancers
{
    // An actor's look: its entity, its body (the entity's body number), its animation (the entity's animation number)
    public sealed record Dancer(int Entity, int Body, int Anim);
    // A couple: who leads, who follows, the line they answer Action with, how far each stands from the couple's middle (0: the room's
    // HoldReach) -- the engine places each partner that far out, facing the other -- how often it turns (ms), and whether it dances on a
    // spot of its own rather than round the line of dance (BallroomDancers.OnSpot)
    public sealed record Couple(Dancer Leader, Dancer Follower, BallroomRoom.BallLine Line, int Hold = 0, int TurnMs = BallroomRoom.TurnMs, bool Spot = false);
    // Someone placed: who, the line they answer with, where (units; y their feet's) and facing (0 south, 1024 east, 2048 north, 3072 west)
    public sealed record Person(Dancer Who, BallroomRoom.BallLine Line, int X, int Y, int Z, int Beta);
    // What Install made: its log, the couples, the musicians (one for each of BallroomRoom.BandSeats, in its order; null: none there), the
    // people standing or sitting round the room, the horn players (one for each of BallroomRoom.GallerySeats, in its order; null: none)
    public sealed record Made(List<string> Log, Couple[] Couples, Dancer?[] Musicians, Person[] People, Dancer?[]? Horns = null);

    // ---- who is who -------------------------------------------------------------------------------------------------------------------

    // Someone of the game's: a name, the BODY.HQR body they are made from, how they're dressed, the bones dropped from (what they carried
    // in the game), what they hold
    public sealed record Who(string Name, int Source, Look Look, int[]? Drop = null, Held Holds = Held.Nothing);
    public enum Held { Nothing, Fan, Glass, Tray, Staff }
    public sealed record Pair(Who Leader, Who Follower, Hold Hold, BallroomRoom.BallLine Line);

    private static Look Tails(bool barefoot = false, bool noShirt = false) => new(Dress.TailCoat, Black, Barefoot: barefoot, NoShirt: noShirt);
    private static Look Gown(int colour, int gloves = -1, bool barefoot = false, float fullness = 1, int skin = -1, bool sleeves = false) =>
        new(Dress.Gown, colour, Sleeves: sleeves, Gloves: gloves, Barefoot: barefoot, Fullness: fullness, Skin: skin);

    // The couples: five of one kind, five of the two worlds together (the ball celebrates the races fraternizing)
    public static readonly Pair[] Pairs =
    {
        new(new("a Sup in tails", 393, Tails()), new("a Quetch in pearl white", 232, Gown(Pearl, gloves: Ivory), Drop: new[] { 21 }), Hold.Closed, BallroomRoom.BallLine.DancerA),
        new(new("a Quetch in tails", 102, Tails()), new("a Quetch in rose", 44, Gown(Rose)), Hold.Closed, BallroomRoom.BallLine.DancerB),
        new(new("a Franco in tails and top hat", 96, Tails()), new("a Quetch in emerald", 45, Gown(Emerald, gloves: Ivory)), Hold.Closed, BallroomRoom.BallLine.DancerC),
        new(new("a Rabbibunny in tails", 68, Tails()), new("a Franco in gold", 402, Gown(Gold)), Hold.Closed, BallroomRoom.BallLine.DancerC),
        new(new("a Grobo in tails", 142, Tails(barefoot: true)), new("a Grobo in ivory", 122, Gown(Ivory, barefoot: true)), Hold.Trunks, BallroomRoom.BallLine.DancerA),
        new(new("a Sphero in tails", 228, Tails(noShirt: true)), new("a Sphero in sky blue", 243, Gown(SkyBlue)), Hold.Hands, BallroomRoom.BallLine.DancerB),
        new(new("a Mosquibee in tails", 192, Tails(barefoot: true)), new("a Mosquibee in crimson", 193, Gown(Crimson, barefoot: true, fullness: 0.9f)), Hold.Apart, BallroomRoom.BallLine.DancerA),
        new(new("a Wannie in tails", 323, Tails(barefoot: true)), new("a Rabbibunny in teal", 121, Gown(Teal)), Hold.Hands, BallroomRoom.BallLine.DancerC),
        new(new("a Sup in tails", 411, Tails()), new("a Rabbibunny in royal blue", 124, Gown(Royal, gloves: Ivory)), Hold.Closed, BallroomRoom.BallLine.DancerC),
        new(new("a Franco in tails", 233, Tails()), new("a Sup in lilac", 144, Gown(Lilac, gloves: ShirtWhite) with { Swap = new[] { (194, 86) } }), Hold.Closed, BallroomRoom.BallLine.DancerB),   // (both of Zeelich: not "my partner's from the other planet")
    };

    // ---- the bodies -----------------------------------------------------------------------------------------------------------------

    // Someone's body as the game has it, what they carried dropped: its parts and rig
    internal static (PalaceTorturers.Parts Parts, Rig Rig, byte[] Bytes) Source(byte[] body, Who w)
    {
        if (w.Drop is { Length: > 0 })
        {
            var p0 = PalaceTorturers.Parts.Read(body);
            var e0 = new GridGirl.Edit(p0);
            e0.DropBonesFrom(w.Drop.Min());
            body = e0.Finish();
        }
        var p = PalaceTorturers.Parts.Read(body);
        return (p, FindRig(p), body);
    }

    // Their body dressed, standing (or sitting: `seated`), and their things on it
    internal static byte[] Body(byte[] source, Who w, Func<Skeleton, List<(int Type, Vector3 Value)>>? seated = null,
        Action<PalaceTorturers.Parts, GridGirl.Edit, Skeleton>? things = null)
    {
        var (_, rig, bytes) = Source(source, w);
        // (a Franco's face is on its body, under its hat: the collar goes under the face)
        var look = w.Name.Contains("Franco") ? w.Look with { FaceOnBody = true } : w.Look;
        // (the points nothing uses any more -- under the clothes, a dropped tray -- taken away: the engine's 1,100 are for what's seen;
        // still over them, the clothes made leaner, a step at a time)
        byte[] dressed;
        for (var lean = 0; ; lean++)
        {
            dressed = Settled(Pruned(Dressed(bytes, rig, look with { Lean = lean }, seated, null, things)));
            if (lean == 2 || PalaceTorturers.Parts.Read(dressed).Points.Count <= 1100) break;
        }
        var points = PalaceTorturers.Parts.Read(dressed).Points.Count;
        if (points > 1100) throw new InvalidDataException($"{w.Name}: {points} points, more than the engine's 1100");
        var check = LbaBodyStudio.Body.Read(dressed, 2);
        if (check.Vertices.Count > 1100) throw new InvalidDataException($"{w.Name}: {check.Vertices.Count} points, more than the engine's 1100");
        if (check.Faces.Count > 1100) throw new InvalidDataException($"{w.Name}: {check.Faces.Count} polygons, more than the engine's 1100");
        return dressed;
    }

    // A couple's two bodies and waltzes, and their hold (each partner's way out from the middle)
    internal static (byte[] Leader, byte[] Follower, CharacterAnim LeaderWaltz, CharacterAnim FollowerWaltz, CoupleHold Hold) MakeCouple(HqrArchive bodies, Pair pair)
    {
        var (lp, lr, _) = Source(bodies.Read(pair.Leader.Source), pair.Leader);
        var (fp, fr, _) = Source(bodies.Read(pair.Follower.Source), pair.Follower);
        var lk = new Skeleton(lp); var fk = new Skeleton(fp);
        var lf = FrameOf(lk, lr); var ff = FrameOf(fk, fr);
        var holdKind = HoldKind(lf, ff, pair.Hold);
        var hold = HoldFor(lf, ff, holdKind, spot: OnSpot(lf, ff));
        var leader = Body(bodies.Read(pair.Leader.Source), pair.Leader);
        var follower = Body(bodies.Read(pair.Follower.Source), pair.Follower);
        var lw = Waltz(lk, lr, lf, true, holdKind, hold, 0, $"waltz {pair.Leader.Name}");
        var fw = Waltz(fk, fr, ff, false, holdKind, hold, 0, $"waltz {pair.Follower.Name}");
        return (leader, follower, lw, fw, hold);
    }

    // ---- installing ------------------------------------------------------------------------------------------------------------------

    // Into the game folder: every body and animation at the ends of BODY.HQR and ANIM.HQR, given to an entity of their own (at the entity
    // table's end) as its bodies and animations 0 on, one each; who is who for BallroomRoom to place
    public static Made Install(string gameDirectory)
    {
        var log = new List<string>();
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var none = new Made(log, Array.Empty<Couple>(), new Dancer?[BallroomRoom.BandSeats.Length], Array.Empty<Person>(), new Dancer?[BallroomRoom.GallerySeats.Length]);
        if (!File.Exists(bodyPath) || !File.Exists(animPath) || !File.Exists(ressPath)) { log.Add("WARNING: the ballroom's people: no BODY.HQR, ANIM.HQR or RESS.HQR -- none made"); return none; }
        var bodies = HqrArchive.Open(bodyPath);
        var made = new List<(string Name, byte[] Body, CharacterAnim Anim, short[] Box)>();
        int Add(string name, byte[] body, CharacterAnim anim, float widest = 700)
        {
            var generic = made.Count;
            anim.Generic = generic;
            made.Add((name, body, anim, BoxOf(body, anim.Keys.Count > 0 ? anim.Keys[0].Bones : null, widest)));
            return generic;
        }
        var couples = new List<(int Leader, int Follower, BallroomRoom.BallLine Line, CoupleHold Hold)>();
        foreach (var pair in Pairs)
        {
            try
            {
                var c = MakeCouple(bodies, pair);
                var l = Add(pair.Leader.Name, c.Leader, c.LeaderWaltz);
                var f = Add(pair.Follower.Name, c.Follower, c.FollowerWaltz);
                couples.Add((l, f, pair.Line, c.Hold));
                log.Add($"  {pair.Leader.Name} (BODY {pair.Leader.Source}) and {pair.Follower.Name} (BODY {pair.Follower.Source}): {pair.Hold} hold, {c.Hold.Hold} out each");
            }
            catch (InvalidDataException e) { log.Add($"WARNING: the ballroom's couple {pair.Leader.Name} and {pair.Follower.Name} left out: {e.Message}"); }
        }
        var musicians = new int?[BallroomRoom.BandSeats.Length];
        for (var seat = 0; seat < Band.Length && seat < musicians.Length; seat++)
        {
            var who = Band[seat];
            try
            {
                var (body, anim) = MakeMusician(bodies, who, BallroomRoom.BandSeats[seat].What);
                musicians[seat] = Add(who.Name, body, anim);
            }
            catch (InvalidDataException e) { log.Add($"WARNING: the ballroom's {who.Name} left out: {e.Message}"); }
        }
        // (the horn players' boxes kept within GalleryBoxReach of them: the gallery's rail, in front of them, is drawn after them only
        // while their boxes stop short of it)
        var gallery = BallroomRoom.GallerySeats;
        var horns = new int?[gallery.Length];
        for (var seat = 0; seat < Horns.Length && seat < horns.Length; seat++)
        {
            var who = Horns[seat];
            try
            {
                var (body, anim) = MakeMusician(bodies, who, gallery[seat].What);
                horns[seat] = Add(who.Name, body, anim, GalleryBoxReach);
                log.Add($"  {who.Name} (BODY {who.Source}) on the gallery: {PalaceTorturers.Parts.Read(body).Points.Count} points, its box {string.Join(' ', made[^1].Box)}");
            }
            catch (InvalidDataException e) { log.Add($"WARNING: the ballroom's {who.Name} left out: {e.Message}"); }
        }
        var people = new List<(int Generic, Guest Guest)>();
        foreach (var g in Guests)
        {
            try
            {
                var (body, anim) = MakeGuest(bodies, g);
                people.Add((Add(g.Who.Name, body, anim), g));
            }
            catch (InvalidDataException e) { log.Add($"WARNING: the ballroom's {g.Who.Name} left out: {e.Message}"); }
        }
        if (made.Count == 0) { log.Add("WARNING: the ballroom's people: none made"); return none; }

        // ---- into the game folder: the entity at the table's end, its bodies and animations
        var table = HqrArchive.Open(ressPath).Read(44);
        (table, var entity) = WithNewEntity(table);
        var firstBody = HqrArchive.CountEntries(bodyPath);
        var firstAnim = HqrArchive.CountEntries(animPath);
        var bodyFile = File.ReadAllBytes(bodyPath);
        var animFile = File.ReadAllBytes(animPath);
        for (var k = 0; k < made.Count; k++)
        {
            bodyFile = HqrWriter.AppendEntry(bodyFile, HqrWriter.StoredEntry(made[k].Body));
            table = Citadel.CitadelProps.WithBodyBox(table, entity, k, firstBody + k, made[k].Box);
            var bones = PalaceTorturers.Parts.Read(made[k].Body).Bones.Count;
            animFile = HqrWriter.AppendEntry(animFile, HqrWriter.StoredEntry(made[k].Anim.Write(bones)));
            table = RaceTrackJumpAnim.WithAnim(table, entity, k, firstAnim + k);
        }
        File.WriteAllBytes(bodyPath, bodyFile);
        File.WriteAllBytes(animPath, animFile);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        for (var k = 0; k < made.Count; k++)
            File.WriteAllText(Path.Combine(gameDirectory, HqdWriter.SidecarName("BODY.HQR")),
                HqdWriter.Describe(gameDirectory, "BODY.HQR", Scenes.SceneGame.Lba2, firstBody + k, $"The ballroom: {made[k].Name}"), System.Text.Encoding.Latin1);
        Dancer D(int generic) => new(entity, generic, generic);
        var cast = new Made(log,
            couples.Select(c => new Couple(D(c.Leader), D(c.Follower), c.Line, c.Hold.Hold, c.Hold.TurnMs, c.Hold.Pace == 0)).ToArray(),
            musicians.Select(m => m is { } g ? D(g) : null).ToArray(),
            people.Select(p => Place(D(p.Generic), p.Guest)).ToArray(),
            horns.Select(m => m is { } g ? D(g) : null).ToArray());
        log.Insert(0, $"The ballroom's people: {couples.Count} couples, {musicians.Count(m => m is not null)} musicians and {horns.Count(m => m is not null)} on the gallery, {people.Count} guests and staff -- entity {entity}, " +
                      $"BODY.HQR {firstBody}-{firstBody + made.Count - 1}, ANIM.HQR {firstAnim}-{firstAnim + made.Count - 1} ({made.Max(m => PalaceTorturers.Parts.Read(m.Body).Points.Count)} points at most)");
        return cast;
    }

    // How far a horn player's box reaches round him at most (units): the engine draws the gallery's rail, in front of him, after him -- him
    // behind it -- only while his box reaches no more than 650 in front of his place
    public const int GalleryBoxReach = 640;

    // A body's box (the engine's ZV, as it reads it: X, Y and Z's least, then X, Y and Z's most): round the body as its animation's first
    // key has it (sitting: up on the seat), square -- the engine doesn't turn it with the body -- and no wider than `widest` each way
    internal static short[] BoxOf(byte[] body, List<(int Type, Vector3 Value)>? pose, float widest = 700)
    {
        var parts = PalaceTorturers.Parts.Read(body);
        var k = new Skeleton(parts);
        var w = pose is null ? parts.World() : k.All(k.Pose(pose));
        short S(float v) => (short)Math.Clamp(MathF.Round(v), -32000, 32000);
        var half = MathF.Max(MathF.Max(-w.Min(v => v.X), w.Max(v => v.X)), MathF.Max(-w.Min(v => v.Z), w.Max(v => v.Z)));
        half = Math.Clamp(half, 150, widest);
        return new[] { S(-half), (short)0, S(-half), S(half), S(w.Max(v => v.Y) + 20), S(half) };
    }

    // The entity table with a new entity at its end, no records yet (as the farm's ants': FarmAnimals.DairyAnt.WithNewEntity)
    internal static (byte[] Table, int Entity) WithNewEntity(byte[] table)
    {
        var count = BinaryPrimitives.ReadInt32LittleEndian(table) / 4 - 1;
        var offsets = Enumerable.Range(0, count + 1).Select(i => BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(i * 4))).ToArray();
        var data = table.AsSpan(offsets[0], offsets[count] - offsets[0]).ToArray();
        var result = new byte[(count + 2) * 4 + data.Length + 1];
        for (var i = 0; i <= count; i++) BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(i * 4), offsets[i] + 4);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan((count + 1) * 4), offsets[count] + 4 + 1);
        data.CopyTo(result.AsSpan((count + 2) * 4));
        result[^1] = 255;
        return (result, count);
    }
}
