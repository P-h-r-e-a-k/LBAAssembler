using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using System.Text;
using LbaBodyStudio;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain.Citadel;

// The hoverboard -- the user, 2026-11-18: "Let's redesign the protopack and jetpack as a hoverboard. On Twinsun the hoverboard should have
// the power of the protopack and everywhere else it should have the power of the jetpack." Its power is the engine's (RACEMOD.CPP
// RaceMod_HoverPack: the protopack item hovers on Twinsun and flies as the super jet-pack everywhere else); its look is this, into the
// story's game folder before the overalls (CitadelOveralls recolours these bodies' tunic, colour 192, which the board doesn't use):
//   - Twinsen with the protopack and with the super jet-pack (BODY.HQR 16, entity 4's body; 21, entity 8's): the pack gone from his back
//     -- its box, its straps, its handlebars round to his front: every polygon of its colours on his chest bone (its points stay, unused)
//     -- and a board under his feet on his hip bone (bone 1: the one the protopack's animations lift as he hovers, which turns with him
//     and never tilts, so the board rises and falls with him and stays level). The same board in both: one Hoverboard, never a super one
//     (the user, 2026-11-19: "We should call the Hoverboard hoverboard everywhere and never super hoverboard. Less gravity will be our
//     explanation for its additional power") -- it flies off Twinsun because the gravity's lighter there, not for a tune-up of Baldino's
//     (he stays on Twinsun: RaceTrackStory.Otringal.cs);
//   - the packs' own animations (ANIM.HQR 104-110, 112, 113, 160-162, 164-166: entities 4's and 8's alone use them, every other entity's
//     checked): his legs under him, the knees a little bent, his feet flat on the board -- the lean his hips had moved up to his chest,
//     so he leans as before -- and his hips lifted: the board hovering over the ground even as he stands still, higher as he goes;
//   - the inventory's model (OBJFIX.HQR 12, the protopack's): the board on its tail, its deck to the front. Not 48, the super jet-pack's:
//     with Baldino's upgrade gone the item never shows it, and the races' super jet-pack power-up is a copy of it (RaceTrackSuperJet: from
//     LBRA 2026.11.19.1723 to 1757 the car turned into a gold board, not the jet-pack);
//   - the texts that named the packs: the item's (file 2's 12, 112, 212, and the upgrade's 48, 148, 248 the same words), the behaviours'
//     names (file 0's 84 and 88), the J key's (file 0's 133), the gazogem can's (file 2's 15 and 215: "your new super jet-pack").
// A second pass leaves a body with its board as it is (its hip bone has more than its one point) and the animations as they are (the
// standing one's hips already lifted).
internal static class CitadelHoverboard
{
    private const int ProtoBody = 16, JetBody = 21, Hip = 1, Pelvis = 2, Chest = 3;
    // (the pack's colours on his chest: its frame and box 208 and 64, its grips 112 and 16, the jet-pack's flames 96 and 224 -- the tunic
    // there is 192, 32 and 80)
    private static readonly HashSet<int> PackColours = new() { 16, 64, 96, 112, 208, 224 };
    // (his back's hole where the pack was, its polygons by the points round it as the body stands -- the same in both bodies: from the
    // waist's right (166, 566, 0) up his right side, over his right shoulder blade, down the right of the strip on his spine, under it,
    // up its left, over his left shoulder blade, down to the waist's left and along the waist's back, 533 up, to the right again)
    private const int TunicColour = 192;
    private static readonly Vector3[][] BackHole =
    {
        new Vector3[] { new(133, 699, -67), new(133, 899, -53), new(33, 899, -60), new(33, 665, -67) },
        new Vector3[] { new(166, 566, 0), new(133, 699, -67), new(33, 665, -67) },
        new Vector3[] { new(166, 566, 0), new(33, 665, -67), new(133, 533, -33) },
        new Vector3[] { new(33, 665, -67), new(0, 533, -100), new(133, 533, -33) },
        new Vector3[] { new(33, 665, -67), new(-33, 665, -67), new(0, 533, -100) },
        new Vector3[] { new(-33, 665, -67), new(-133, 533, -33), new(0, 533, -100) },
        new Vector3[] { new(-166, 566, 0), new(-33, 665, -67), new(-133, 533, -33) },
        new Vector3[] { new(-166, 566, 0), new(-133, 699, -67), new(-33, 665, -67) },
        new Vector3[] { new(-133, 699, -67), new(-133, 899, -53), new(-33, 899, -60), new(-33, 665, -67) },
    };
    // (the board's normals as long as most of Twinsen's: 16,384, the light's whole ramp)
    private const float NormalLength = 16384;
    // (its deck's top under his soles as he stands, in his body's units)
    private const float DeckY = -6;

    // ---- the board: its own frame, x across it, y up, z along it, its nose +z, its deck's top at 0 -- rows from its tail to its nose:
    // where along it, its half-width there, how far its deck rises (the kick of its tail and its nose)
    private static readonly (float Z, float Half, float Rise)[] Rows =
        { (-470, 80, 52), (-400, 165, 18), (-270, 190, 0), (250, 190, 0), (420, 165, 22), (520, 80, 62) };
    private const float Thick = 40, StripeHalf = 42, PadHalf = 120;
    private static readonly (float From, float To)[] Pads = { (-250, -100), (100, 240) };

    // its colours (the islands' palettes' rows -- Citadel's, RESS.HQR 27 -- each lit polygon its colour and as many steps more as its light
    // gives, about five): the deck the pack's metal (208, the blue-greys), the rails red (69), the underside dark (224), a grey stripe
    // down the deck (50: facing the light, a colour high in its row runs past it in OpenGL -- the ferry's roof); the glow under it unlit,
    // as it is (a light cyan, 174)
    internal readonly record struct Look(int Deck, int Rail, int Under, int Stripe, int Glow);
    internal static readonly Look Plain = new(208, 69, 224, 50, 174);

    // Its polygons: each quad's corners (wound to face out: the side it faces given -- its middle's way from the board's middle won't do
    // at the kicked ends), its colour, lit or not.
    internal static List<(Vector3[] Corners, int Colour, bool Lit)> Faces(Look look)
    {
        var faces = new List<(Vector3[], int, bool)>();
        void Add(Vector3[] q, int colour, bool lit, Vector3 facing) =>
            faces.Add((Vector3.Dot(PalaceTorturers.Newell(q), facing) < 0 ? q.Reverse().ToArray() : q, colour, lit));
        Vector3 Top(int r, float side) => new(side * Rows[r].Half, Rows[r].Rise, Rows[r].Z);
        Vector3 Under(int r, float side) => Top(r, side) - new Vector3(0, Thick, 0);
        Vector3 Stripe(int r, float side) => new(side * StripeHalf, Rows[r].Rise + 3, Rows[r].Z);
        for (var r = 0; r + 1 < Rows.Length; r++)
        {
            Add(new[] { Top(r, -1), Top(r, 1), Top(r + 1, 1), Top(r + 1, -1) }, look.Deck, true, Vector3.UnitY);
            Add(new[] { Under(r, -1), Under(r, 1), Under(r + 1, 1), Under(r + 1, -1) }, look.Under, true, -Vector3.UnitY);
            foreach (var side in new[] { -1f, 1f })
                Add(new[] { Top(r, side), Top(r + 1, side), Under(r + 1, side), Under(r, side) }, look.Rail, true, new Vector3(side, 0, 0));
        }
        Add(new[] { Top(0, -1), Top(0, 1), Under(0, 1), Under(0, -1) }, look.Rail, true, -Vector3.UnitZ);
        var nose = Rows.Length - 1;
        Add(new[] { Top(nose, -1), Top(nose, 1), Under(nose, 1), Under(nose, -1) }, look.Rail, true, Vector3.UnitZ);
        // (the stripe a hair over the deck, from the tail's kick to the nose's)
        for (var r = 1; r + 2 < Rows.Length; r++)
            Add(new[] { Stripe(r, -1), Stripe(r, 1), Stripe(r + 1, 1), Stripe(r + 1, -1) }, look.Stripe, true, Vector3.UnitY);
        // (the glow: two pads under its flat middle)
        foreach (var (from, to) in Pads)
        {
            var y = -Thick - 3;
            Add(new[] { new Vector3(-PadHalf, y, from), new Vector3(PadHalf, y, from), new Vector3(PadHalf, y, to), new Vector3(-PadHalf, y, to) },
                look.Glow, false, -Vector3.UnitY);
        }
        return faces;
    }

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        // ---- his bodies
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var bodies = HqrArchive.Open(bodyPath);
        // (the rider in his racing suit, whatever he wears off the board -- the user, 2026-11-20: "Twinsen on the snowboard appears to be
        // Twinsen in his tunic, Twinsen should always be in his racing suit when he's on the hoverboard" -- the suit's shape, not the tunic's
        // recoloured: CitadelOveralls' own body of his, its back patch, made the rider's; and with the helmet on, one more body)
        CitadelOveralls.Colour = CitadelOveralls.Chosen();
        // (lit, as his suit's body is off the board: a body read and written without Lit is drawn flat, every polygon its ramp's first
        // colour -- the rider was, till the quality sweep of 2026-12-09)
        static Body Lit(Body b) { b.Lit = true; return b; }
        Body Suit() => Lit(CitadelOveralls.WithBackPatch(CitadelOveralls.Overalls(Body.Read(bodies.Read(SuitFrom), 2))));
        var bare = SuitRider(Suit().Write(), Plain, out var bareNote);
        var helmeted = SuitRider(Lit(CitadelOveralls.WithBackPatch(CitadelOveralls.WithHelmet(CitadelOveralls.Overalls(Body.Read(bodies.Read(SuitFrom), 2))))).Write(), Plain, out _);
        foreach (var entry in new[] { ProtoBody, JetBody })
        {
            HqrWriter.ReplaceInFile(bodyPath, entry, bare);
            log.Add($"the hoverboard: BODY.HQR {entry} ({(entry == ProtoBody ? "the protopack's" : "the super jet-pack's")}) the rider in his racing suit, {bareNote}");
        }
        // (the helmeted rider: the hoverboard's entities' body HelmetRider -- the race file's hover_helmet= puts it on him while he has the
        // helmet, and the Moon's foot_body= outside -- RACEMOD.CPP)
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        var helmetIndex = RaceTrackGuards.BodyOf(table, PackEntities[0], HelmetRider) is { } had && had > JetBody ? had : -1;
        if (helmetIndex >= 0) HqrWriter.ReplaceInFile(bodyPath, helmetIndex, helmeted);
        else
        {
            helmetIndex = HqrArchive.CountEntries(bodyPath);
            HqrWriter.AppendToFile(bodyPath, helmeted);
            foreach (var e in PackEntities) table = RaceTrackBaldinoCar.WithBodyLike(table, e, HelmetRider, helmetIndex, 0);
            HqrWriter.ReplaceInFile(ressPath, 44, table);
        }
        log.Add($"the hoverboard: the rider with the helmet on, BODY.HQR {helmetIndex}: entities {string.Join(" and ", PackEntities)}'s body {HelmetRider}");
        // ---- the packs' animations
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var anims = HqrArchive.Open(animPath);
        if (Hips(anims.Read(RiderAnims[0])) == Lift) log.Add("the hoverboard: the packs' animations already the rider's");
        else
        {
            var changed = new List<int>();
            // (the game's standing, before it's the rider's: the ollie's keys are made from it)
            var gameStanding = anims.Read(RiderStanding);
            foreach (var a in RiderAnims)
            {
                var bytes = Riding(anims.Read(a));
                if (bytes is null) continue;
                HqrWriter.ReplaceInFile(animPath, a, bytes);
                changed.Add(a);
            }
            log.Add($"the hoverboard: ANIM.HQR {string.Join(", ", changed)} the rider's (his legs under him, his lean in his chest, his hips {Lift} up)");
            // the ollie (Space on the board: RACEMOD.CPP Ollie) -- the entities' generic OllieGen
            var ollie = HqrArchive.CountEntries(animPath);
            HqrWriter.AppendToFile(animPath, Ollie(gameStanding));
            var ress = Path.Combine(gameDirectory, "RESS.HQR");
            var entities = HqrArchive.Open(ress).Read(44);
            foreach (var e in PackEntities) entities = RaceTrackJumpAnim.WithAnim(entities, e, OllieGen, ollie);
            HqrWriter.ReplaceInFile(ress, 44, entities);
            log.Add($"the hoverboard: the ollie, ANIM.HQR {ollie}, entities {string.Join(" and ", PackEntities)}'s generic {OllieGen}");
            // the board's bone (BoardOn: the riders' 20th) in each of the packs' animations -- the hits and falls off it too -- and the
            // tricks (the skate park, M3: RACESKATE.CPP TrickGen)
            var padded = new List<int>();
            foreach (var a in RiderAnims.Concat(OffBoardAnims).Append(ollie))
            {
                var bytes = HqrArchive.Open(animPath).Read(a);
                var with = WithBoard(bytes);
                if (ReferenceEquals(with, bytes)) continue;
                HqrWriter.ReplaceInFile(animPath, a, with);
                padded.Add(a);
            }
            log.Add($"the hoverboard: the board's bones ({BoardLift}, {BoardTurn}) in ANIM.HQR {string.Join(", ", padded)}");
            var tricked = HqrArchive.Open(ress).Read(44);
            var riderParts = PalaceTorturers.Parts.Read(bare);
            var made = new List<string>();
            foreach (var t in Tricks)
            {
                var index = HqrArchive.CountEntries(animPath);
                HqrWriter.AppendToFile(animPath, Trick(gameStanding, t, riderParts));
                foreach (var e in PackEntities) tricked = RaceTrackJumpAnim.WithAnim(tricked, e, t.Gen, index);
                made.Add($"{t.Name} {t.Gen} = {index}");
            }
            HqrWriter.ReplaceInFile(ress, 44, tricked);
            log.Add($"the hoverboard: the tricks' animations, entities {string.Join(" and ", PackEntities)}'s generics: {string.Join(", ", made)}");
        }
        // ---- the inventory's model (the protopack's; the super jet-pack's, 48, left the game's: the race's power-up copies it)
        var objfixPath = Path.Combine(gameDirectory, "OBJFIX.HQR");
        var header = Body.Read(bodies.Read(30), 2, allowStatic: true).Header;
        HqrWriter.ReplaceInFile(objfixPath, ProtoSlot, CitadelOveralls.InventorySized(Model(header, Plain)).Write());
        log.Add($"the hoverboard: OBJFIX.HQR {ProtoSlot} (the protopack's model) the board");
        // ---- the texts
        log.Add(InstallTexts(gameDirectory));
        return log;
    }

    // ---- his bodies

    // (the racing suit made from his everyday body, BODY.HQR 0 -- as CitadelOveralls makes it; the hoverboard's entities, the protopack's
    // and the jet-pack's behaviours; the helmeted rider's body number, the helmet's own on the hero -- CitadelOveralls.HelmetBody)
    private const int SuitFrom = 0, HelmetRider = CitadelOveralls.HelmetBody;
    internal static readonly int[] PackEntities = { 4, 8 };
    // (sideways on the board, as a skater rides -- the user, 2026-11-20: "We need to change Twinsen's stance on his hoverboard, so he's
    // sideways on like a skateboarder": regular, his left foot to the nose -- he faces the board's right, its nose over his left shoulder.
    // His body a quarter turn about the upright, the board not: his front, +z, to +x; his left, -x, to the nose)
    internal static Vector3 Sideways(Vector3 v) => new(v.Z, v.Y, -v.X);

    // The racing suit's body (its bytes) made the rider's: turned sideways on the board -- every point, its normal and the faces' normals a
    // quarter turn about the upright -- and the board on his hip bone, its deck under his soles as he stands astride it
    internal static byte[] SuitRider(byte[] suit, Look look, out string note)
    {
        var p = PalaceTorturers.Parts.Read(suit);
        if (p.Bones.Count != 19 || p.Points.Count != p.Normals.Count) throw new InvalidDataException("not Twinsen's racing suit: 19 bones, a normal a point");
        static short S(float v) => checked((short)Math.Round(v));
        for (var i = 0; i < p.Points.Count; i++)
        {
            var (x, y, z, b) = p.Points[i];
            var q = Sideways(new Vector3(x, y, z));
            p.Points[i] = (S(q.X), S(q.Y), S(q.Z), b);
            var (nx, ny, nz, nb) = p.Normals[i];
            var n = Sideways(new Vector3(nx, ny, nz));
            p.Normals[i] = (S(n.X), S(n.Y), S(n.Z), nb);
        }
        for (var i = 0; i < p.FaceNormalCount; i++)
        {
            var at = i * 8;
            var n = Sideways(new Vector3(BinaryPrimitives.ReadInt16LittleEndian(p.FaceNormals.AsSpan(at)), BinaryPrimitives.ReadInt16LittleEndian(p.FaceNormals.AsSpan(at + 2)),
                BinaryPrimitives.ReadInt16LittleEndian(p.FaceNormals.AsSpan(at + 4))));
            BinaryPrimitives.WriteInt16LittleEndian(p.FaceNormals.AsSpan(at), S(n.X));
            BinaryPrimitives.WriteInt16LittleEndian(p.FaceNormals.AsSpan(at + 2), S(n.Y));
            BinaryPrimitives.WriteInt16LittleEndian(p.FaceNormals.AsSpan(at + 4), S(n.Z));
        }
        note = BoardOn(p, look, DeckY + StanceRise);
        return p.Write();
    }

    // The game's body with the pack (its bytes) made the rider's: the pack's polygons gone, the board's on his hip bone, its deck under his
    // soles. Null (and why) if the board is on it already. (Not used since 2026-11-20: the rider is the racing suit's body, SuitRider)
    internal static byte[]? Rider(byte[] game, Look look, out string note)
    {
        var p = PalaceTorturers.Parts.Read(game);
        if (p.Bones.Count != 19 || p.Points.Count != p.Normals.Count) throw new InvalidDataException("not Twinsen with a pack: 19 bones, a normal a point");
        if (p.Bones[Hip].Count > 1) { note = "has its board already"; return null; }
        var world = p.World();
        int chest = p.StartOf(Chest), chestEnd = chest + p.Bones[Chest].Count;
        static int U(byte[] r, int at) => BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(at));
        static void W(byte[] r, int at, int v) => BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(at), (ushort)v);

        // the pack's polygons gone: its colours with a point on his chest -- and its left handlebar's end, which the game's body has in the
        // tunic's colour (every point of it out past his front and his side)
        bool Handlebar(int i) => i >= chest && i < chestEnd && world[i].Z > 140 && Math.Abs(world[i].X) > 150;
        var gone = 0;
        foreach (var (type, records) in p.Blocks)
        {
            var corners = (type & 0x8000) != 0 ? 4 : 3;
            gone += records.RemoveAll(r => PackColours.Contains(r[8]) && Enumerable.Range(0, corners).Any(k => U(r, k * 2) is var i && i >= chest && i < chestEnd)
                                           || Enumerable.Range(0, corners).All(k => Handlebar(U(r, k * 2))));
        }
        if (gone == 0) throw new InvalidDataException("no pack on his chest");

        // his back closed where the pack was -- the game's body has no tunic there: from his shoulder blades to his waist either side of the
        // strip down his spine, and under it -- its polygons on the tunic's own points round the hole, in its colour, lit as it is
        int Back(Vector3 at)
        {
            for (var i = chest; i < chestEnd; i++) if (Vector3.DistanceSquared(world[i], at) < 4) return i;
            throw new InvalidDataException($"his back's hole: no point of his chest at {at}");
        }
        var hole = new List<int[]>();
        foreach (var poly in BackHole) hole.Add(poly.Select(Back).ToArray());
        foreach (var size in new[] { 3, 4 })
        {
            var records = new List<byte[]>();
            foreach (var poly in hole.Where(h => h.Length == size))
            {
                // (facing out of his back: -z)
                var q = PalaceTorturers.Newell(poly.Select(i => world[i]).ToArray()).Z > 0 ? poly.Reverse().ToArray() : poly;
                var r = new byte[12];
                for (var c = 0; c < q.Length; c++) W(r, c * 2, q[c]);
                W(r, 8, TunicColour);
                records.Add(r);
            }
            p.Blocks.Add(((size == 4 ? 0x8000 : 0) | 4, records));
        }

        note = $"the pack off ({gone} polygons), " + BoardOn(p, look, DeckY);
        return p.Write();
    }

    // The board on bones of its own (the skate park's tricks, 2026-11-30 -- the user: "all skateboarding tricks": a kickflip turns the board
    // under his feet, a shove-it spins it, a grind tilts it, a grab lifts it to his drawn-up feet): BoardLift, a child of the hip bone (bone
    // 1, the one the hoverboard's animations lift as he hovers, which turns with him and never tilts), its pivot a point of the hip's at the
    // deck's middle -- moved by a frame, not turned -- and BoardTurn, its child there, the board's points on it -- turned, not moved. The
    // bones' points the body's last (each bone's points follow the one before's): the lift's one at its own pivot, the board's from it; the
    // board where it stood on the hip, its deck's top `deckY` under his origin; the body's box as it stands. What was done, for the log.
    internal const int BoardBone = 19, BoardLift = 19, BoardTurn = 20, RiderBones = 21;
    private static string BoardOn(PalaceTorturers.Parts p, Look look, float deckY)
    {
        static int U(byte[] r, int at) => BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(at));
        static void W(byte[] r, int at, int v) => BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(at), (ushort)v);
        static short S(float v) => checked((short)Math.Round(v));
        if (p.Bones.Count != BoardBone) throw new InvalidDataException($"the board's bone: the body has {p.Bones.Count} bones, not {BoardBone}");
        var faces = Faces(look);
        var k = faces.Sum(f => f.Corners.Length);
        var under = new Vector3(0, deckY, 0);
        var middle = faces.SelectMany(f => f.Corners).Aggregate(Vector3.Zero, (s, c) => s + c) / k + under;
        var world = p.World();
        var hipOrigin = world[p.Bones[Hip].Pivot];
        // the pivot: the hip's last point, at `at`; then the board's own, after every other point. Every index at or past `at` one on, and
        // a light's past the points (the faces', ListLights) the board's points on as well
        var oldCount = p.Points.Count;
        var at = p.StartOf(Hip) + p.Bones[Hip].Count;
        int Moved(int i) => i >= oldCount ? i + 2 + k : i >= at ? i + 1 : i;
        for (var b = 0; b < p.Bones.Count; b++)
        {
            var bone = p.Bones[b];
            p.Bones[b] = bone with { Pivot = b == 0 ? bone.Pivot : Moved(bone.Pivot), Count = b == Hip ? bone.Count + 1 : bone.Count };
        }
        // (every kind of polygon -- plain, lit, textured, environment-mapped -- its points first, its light at 10: AFF_OBJ.CPP STRUC_POLY*)
        foreach (var (type, records) in p.Blocks)
        {
            var corners = (type & 0x8000) != 0 ? 4 : 3;
            foreach (var r in records)
            {
                for (var c = 0; c < corners; c++) W(r, c * 2, Moved(U(r, c * 2)));
                W(r, 10, Moved(U(r, 10)));
            }
        }
        for (var i = 0; i < p.LineCount; i++) { W(p.Lines, i * 8 + 4, Moved(U(p.Lines, i * 8 + 4))); W(p.Lines, i * 8 + 6, Moved(U(p.Lines, i * 8 + 6))); }
        for (var i = 0; i < p.SphereCount; i++) W(p.Spheres, i * 8 + 4, Moved(U(p.Spheres, i * 8 + 4)));
        var pivot = middle - hipOrigin;
        p.Points.Insert(at, (S(pivot.X), S(pivot.Y), S(pivot.Z), Hip));
        p.Normals.Insert(at, (0, 0, 0, Hip));
        // the lift's point, at its pivot (the turn's pivot)
        var liftPoint = p.Points.Count;
        p.Points.Add((0, 0, 0, BoardLift));
        p.Normals.Add((0, 0, 0, BoardLift));
        p.Bones.Add((Hip, at, 1, 0));
        // the board's points, from the deck's middle -- each polygon its own corners, so its light is its face's, its edges sharp
        var first = p.Points.Count;
        var lit = new List<byte[]>();
        var unlit = new List<byte[]>();
        foreach (var (cornersOf, colour, isLit) in faces)
        {
            var n = Vector3.Normalize(PalaceTorturers.Newell(cornersOf)) * NormalLength;
            var r = new byte[12];
            for (var c = 0; c < cornersOf.Length; c++)
            {
                var q = cornersOf[c] + under - middle;
                W(r, c * 2, p.Points.Count);
                p.Points.Add((S(q.X), S(q.Y), S(q.Z), BoardTurn));
                p.Normals.Add(isLit ? (S(n.X), S(n.Y), S(n.Z), BoardTurn) : ((short)0, (short)0, (short)0, BoardTurn));
            }
            W(r, 8, colour);
            (isLit ? lit : unlit).Add(r);
        }
        p.Bones.Add((BoardLift, liftPoint, p.Points.Count - first, 0));
        p.Blocks.Add((0x8000 | 4, lit));
        p.Blocks.Add((0x8000 | 0, unlit));
        // (its box, as it stands: the board's below and before and behind him)
        var all = p.World();
        int[] box = { (int)Math.Floor(all.Min(v => v.X)), (int)Math.Ceiling(all.Max(v => v.X)), (int)Math.Floor(all.Min(v => v.Y)), (int)Math.Ceiling(all.Max(v => v.Y)),
                      (int)Math.Floor(all.Min(v => v.Z)), (int)Math.Ceiling(all.Max(v => v.Z)) };
        for (var b = 0; b < 6; b++) BinaryPrimitives.WriteInt32LittleEndian(p.Header.AsSpan(8 + b * 4), box[b]);
        return $"the board on its own bones, {BoardLift} (lifted) and {BoardTurn} (turned), from his hips ({faces.Count} polygons, {k} points)";
    }

    // ---- the animations

    // the protopack's (entity 4's: standing, forward, back, the turns, the turns going, the fall, the landing) and the super jet-pack's
    // (entity 8's own: flying, its turns, its fall, its landing, its 32nd) -- not the hits, the deaths, the drowning (111, 114-116, 163):
    // he comes off the board
    internal static readonly int[] RiderAnims = { 104, 105, 106, 107, 108, 109, 110, 112, 113, 160, 161, 162, 164, 165, 166 };
    // (and the packs' others: the hits, the deaths, the drowning -- he comes off the board, his body still the rider's)
    internal static readonly int[] OffBoardAnims = { 111, 114, 115, 116, 163 };
    private const int Thigh = 8, OtherThigh = 11;
    // (his hips over the ground: the standing's, and a third of what the pack's own lift them as he goes -- a fall's landing all but down)
    private const int Lift = 150;
    private static int Angle(double degrees) => (int)Math.Round(degrees * 4096 / 360);
    // (a rider's legs: the thighs a little forward, the knees as much back, the feet flat; and how far his lean goes to his chest -- the
    // landings fold him at the hips past a right angle)
    // (since 2026-11-22 his feet wider apart along the board, over its pads, his thighs out from the hips and his knees a little bent -- the
    // user: "he looks like he's got his legs together, and just his lower legs apart at the knees. It should be a more natural stance like a
    // skateboarder": a spread of 26 degrees with the knees at 28 closed his knees in and splayed his shins)
    internal static int StanceThigh = Angle(-12), StanceKnee = Angle(24), StanceFoot = Angle(-12), MostLean = Angle(50);
    // (astride the board, sideways: his legs apart to either side of him -- along the board once he's turned on it -- the front one, his
    // left, the thigh FrontThigh; his feet flat again; his head turned to look over his left shoulder, the way he goes; and the deck as
    // much higher as his feet rise with his legs apart: about a leg's length less its height at that spread)
    private const int FrontThigh = OtherThigh, Head = 14;
    internal static int Spread = Angle(36), HeadLook = Angle(-70);
    private const float StanceRise = 50;

    // ---- the ollie (the user, 2026-11-21: "perhaps an ollie animation that allows Twinsen to do a basic jump if he presses space whilst
    // riding the hoverboard"; the research's keyframes): a crouch, the pop, up -- his hips, the board on them, lifted -- a little tuck at the
    // top, down onto bent knees, back to the stance. The rider's standing pose (the game's 104, made the rider's frame by frame with each key's
    // legs) under each key; the tuck kept small, as the board rides on his hips and a deep one lifts his feet off it.
    public const int OllieGen = 200;
    private const int RiderStanding = 104;
    private static readonly (int Time, double Thigh, double Knee, double Foot, int Lift)[] OllieKeys =
    {
        (90, -12, 24, -12, 0), (170, -30, 56, -26, -90), (80, -8, 12, -6, 220), (190, -16, 32, -16, 460), (150, -26, 50, -24, -70), (200, -12, 24, -12, 0),
    };
    internal static byte[] Ollie(byte[] gameStanding)
    {
        int bones = BinaryPrimitives.ReadUInt16LittleEndian(gameStanding.AsSpan(2)), frameSize = 8 + bones * 8;
        // (the game's standing pose, its first frame alone, made the rider's once for each key)
        var one = new byte[8 + frameSize];
        Array.Copy(gameStanding, one, 8 + frameSize);
        BinaryPrimitives.WriteUInt16LittleEndian(one, 1);
        BinaryPrimitives.WriteUInt16LittleEndian(one.AsSpan(4), 0);
        var a = new byte[8 + OllieKeys.Length * frameSize];
        BinaryPrimitives.WriteUInt16LittleEndian(a, (ushort)OllieKeys.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(2), (ushort)bones);
        BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(4), (ushort)(OllieKeys.Length - 1));
        var (thigh, knee, foot) = (StanceThigh, StanceKnee, StanceFoot);
        try
        {
            for (var k = 0; k < OllieKeys.Length; k++)
            {
                var key = OllieKeys[k];
                (StanceThigh, StanceKnee, StanceFoot) = (Angle(key.Thigh), Angle(key.Knee), Angle(key.Foot));
                var frame = Riding(one) ?? throw new InvalidDataException("the rider's standing isn't Twinsen's 19 bones");
                Array.Copy(frame, 8, a, 8 + k * frameSize, frameSize);
                var at = 8 + k * frameSize;
                BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(at), (ushort)key.Time);
                BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 2), 0);
                BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 4), 0);
                BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 6), 0);
                // (his hips -- the board on them -- up or down by the key's lift)
                var hip = at + 8 + Hip * 8;
                if ((BinaryPrimitives.ReadInt16LittleEndian(a.AsSpan(hip)) & 1) == 1)
                    BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(hip + 4), (short)(BinaryPrimitives.ReadInt16LittleEndian(a.AsSpan(hip + 4)) + key.Lift));
            }
        }
        finally { (StanceThigh, StanceKnee, StanceFoot) = (thigh, knee, foot); }
        return a;
    }

    private static int Hips(byte[] anim)
    {
        int bones = BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2));
        var hip = 8 + 8 + Hip * 8;
        return bones > Hip && (BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(hip)) & 1) == 1 ? BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(hip + 4)) : int.MinValue;
    }

    // ---- the board's bones in every animation of the rider's: two more bones a frame -- the lift (`board(frame)`'s Lift, or none) and the
    // turn (its A, B, G, or none). (The game draws every bone a body has from the frame's -- AFF_OBJ.CPP -- so each animation the rider's
    // bodies play carries the board's, none leaving it where a trick's left it.) An animation that isn't the rider's 19 bones comes back as
    // it was.
    internal static byte[] WithBoard(byte[] anim, Func<int, (int Lift, int A, int B, int G)>? board = null)
    {
        int frames = BinaryPrimitives.ReadUInt16LittleEndian(anim), bones = BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2));
        if (bones != BoardLift) return anim;
        int oldFrame = 8 + bones * 8, newFrame = oldFrame + 16, framesEnd = 8 + frames * oldFrame;
        var tail = anim.Length > framesEnd ? anim[framesEnd..] : Array.Empty<byte>();
        var a = new byte[8 + frames * newFrame + tail.Length];
        Array.Copy(anim, a, 8);
        BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(2), (ushort)RiderBones);
        for (var f = 0; f < frames; f++)
        {
            Array.Copy(anim, 8 + f * oldFrame, a, 8 + f * newFrame, oldFrame);
            var at = 8 + f * newFrame + oldFrame;
            var (lift, x, y, z) = board?.Invoke(f) ?? (0, 0, 0, 0);
            BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at), 1);
            BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 4), (short)lift);
            BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 10), (short)(x & 0xFFF));
            BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 12), (short)(y & 0xFFF));
            BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 14), (short)(z & 0xFFF));
        }
        Array.Copy(tail, 0, a, 8 + frames * newFrame, tail.Length);
        return a;
    }

    // A body (its parts and their places as it stands) in a frame of an animation: each point's place, every bone turned or moved as the
    // game does it (AFF_OBJ.CPP: a turn's matrix its parent's times InitMatrixStd's Rx(alpha) Rz(gamma) Ry(beta); a lift its parent's
    // matrix on the offset; a bone past the frame's as it stands)
    internal static Vector3[] Pose(PalaceTorturers.Parts p, Vector3[] rest, byte[] anim, int frame)
    {
        int bones = BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2));
        static Matrix4x4 Std(int a, int b, int g)
        {
            float A = a * MathF.Tau / 4096, B = b * MathF.Tau / 4096, G = g * MathF.Tau / 4096;
            float sa = MathF.Sin(A), ca = MathF.Cos(A), sb = MathF.Sin(B), cb = MathF.Cos(B), sg = MathF.Sin(G), cg = MathF.Cos(G);
            return new Matrix4x4(cg * cb, -sg, cg * sb, 0, sg * ca * cb + sb * sa, ca * cg, sb * sg * ca - cb * sa, 0,
                                 sa * sg * cb - ca * sb, sa * cg, sa * sg * sb + ca * cb, 0, 0, 0, 0, 1);
        }
        static Vector3 Apply(Matrix4x4 m, Vector3 v) =>
            new(m.M11 * v.X + m.M12 * v.Y + m.M13 * v.Z, m.M21 * v.X + m.M22 * v.Y + m.M23 * v.Z, m.M31 * v.X + m.M32 * v.Y + m.M33 * v.Z);
        var posed = new Vector3[p.Points.Count];
        var mats = new Matrix4x4[p.Bones.Count];
        var start = 0;
        for (var b = 0; b < p.Bones.Count; b++)
        {
            var (parent, pivot, count, _) = p.Bones[b];
            Matrix4x4 mat = Matrix4x4.Identity;
            var origin = Vector3.Zero;
            if (b > 0)
            {
                int at = 8 + frame * (8 + bones * 8) + 8 + b * 8;
                bool has = b < bones;
                int type = has ? BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at)) : 0;
                int x = has ? BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + 2)) : 0, y = has ? BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + 4)) : 0,
                    z = has ? BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + 6)) : 0;
                if ((type & 1) == 1) { mat = mats[parent]; origin = posed[pivot] + Apply(mats[parent], new Vector3(x, y, z)); }
                else { mat = mats[parent] * Std(x, y, z); origin = posed[pivot]; }
            }
            mats[b] = mat;
            var bonePivot = b == 0 ? Vector3.Zero : rest[pivot];
            for (var i = start; i < start + count; i++) posed[i] = origin + Apply(mat, rest[i] - bonePivot);
            start += count;
        }
        return posed;
    }

    // ---- the tricks (the skate park, M3 -- the user, 2026-11-30: "all skateboarding tricks"): the rider's animations for the skate engine's
    // tricks, the board on its own bones. RACESKATE.CPP TrickGen plays them by the trick going (flips by s_flips, grabs by s_grabs, grinds
    // by s_grinds, the manuals, the lip tricks by s_lips) -- the board's entities' (4 and 8) generics Gen. Each from the rider's standing
    // (as the ollie): each key's legs (thigh, knee and foot), his hips' lift, his lean forward (into his chest), his arms -- each upper arm
    // forward (negative) and out from his side, and its elbow's bend, as he holds them in his own frame before he's turned sideways on the
    // board -- and the board's turn in its own frame: A about its width (end over end), B about the upright (a shove-it), G about its
    // length (a kickflip), in steps of a quarter turn at the most, the way the game's frames go round (INTFRAME.CPP: the shorter way). The
    // board kept under his feet as he draws them up -- lifted by as much as they rise (Follow of it: in a flip a little less, so it turns
    // clear of them). A trick's keys a loop: its last the first's, so it goes round again while the trick lasts.
    internal readonly record struct Arm(double Forward, double Out, double Elbow);
    internal readonly record struct TrickKey(int Time, double Thigh, double Knee, double Foot, int Lift, double Lean, Arm Right, Arm Left,
                                             (double A, double B, double G) Board, double Follow = 1);
    internal sealed record TrickAnim(int Gen, string Name, TrickKey[] Keys);

    // (arms as he holds them: out for balance, down to the board's edge before him, up and wide)
    private static readonly Arm Balance = new(-10, 50, -20), Low = new(-10, 28, -24), Reach = new(-4, 8, -6), Wide = new(0, 100, 0);
    // a flip: popped, the legs drawn up out of the board's way as it turns `turns` (quarter turns in A, B and G, four keys), caught
    private static TrickKey[] Flip(int time, (int A, int B, int G) turns)
    {
        var step = time / 5;
        TrickKey K(int i, double thigh, double knee, double foot, int lift) =>
            new(step, thigh, knee, foot, lift, 12, Low, Low, (90.0 * turns.A * i / 4, 90.0 * turns.B * i / 4, 90.0 * turns.G * i / 4), 0.55);
        return new[] { K(0, -30, 56, -26, 20), K(1, -46, 92, -46, 50), K(2, -52, 104, -52, 60), K(3, -46, 92, -46, 50), K(4, -24, 48, -24, 20) };
    }
    // a pose held (a grab, a grind, a manual, a stall): two keys, the second a little deeper, so it breathes as it's held
    private static TrickKey[] Hold(double thigh, double knee, double foot, int lift, double lean, Arm right, Arm left, (double, double, double) board) =>
        new[]
        {
            new TrickKey(260, thigh, knee, foot, lift, lean, right, left, board),
            new TrickKey(260, thigh - 3, knee + 6, foot - 3, lift - 10, lean + 2, right, left, board),
        };

    internal static readonly TrickAnim[] Tricks =
    {
        // the flips (s_flips: their Time the loop's)
        new(201, "kickflip", Flip(400, (0, 0, 4))),
        new(202, "impossible", Flip(500, (4, 0, 0))),
        new(203, "shove-it", Flip(350, (0, 4, 0))),
        new(204, "heelflip", Flip(400, (0, 0, -4))),
        new(205, "360 flip", Flip(550, (0, -4, 4))),
        new(206, "laser flip", Flip(600, (0, 4, -4))),
        new(207, "varial flip", Flip(450, (0, 4, 4))),
        new(208, "hardflip", Flip(500, (4, 0, 4))),
        // the grabs: his legs drawn up, bent over to the board, a hand down to it
        new(210, "indy", Hold(-56, 110, -54, 40, 40, Reach, Balance, (0, 0, 0))),
        new(211, "nosegrab", Hold(-56, 110, -54, 40, 44, Balance, Reach, (8, 0, 0))),
        new(212, "tailgrab", Hold(-56, 110, -54, 40, 44, Reach, Balance, (-8, 0, 0))),
        new(213, "melon", Hold(-56, 110, -54, 40, 36, Balance, Reach, (0, 0, 0))),
        new(214, "christ air", Hold(-16, 28, -14, 40, -4, Wide, Wide, (0, 0, 0))),
        new(215, "method", Hold(-36, 104, -20, 40, 20, Balance, Reach, (0, 0, -24))),
        // the grinds and slides: low over the board, his arms out; the board along the rail, tipped, or across it
        new(220, "50-50", Hold(-34, 66, -32, 0, 14, Balance, Balance, (0, 0, 0))),
        new(221, "nosegrind", Hold(-30, 60, -30, 0, 22, Balance, Balance, (14, 0, 0))),
        new(222, "5-0", Hold(-30, 60, -30, 0, 4, Balance, Balance, (-14, 0, 0))),
        new(223, "boardslide", Hold(-32, 64, -32, 0, 12, Balance, Balance, (0, 90, 0))),
        new(224, "crooked grind", Hold(-30, 62, -30, 0, 20, Balance, Balance, (14, 22, 0))),
        new(225, "smith grind", Hold(-30, 62, -30, 0, 8, Balance, Balance, (-12, -22, 0))),
        new(226, "bluntslide", Hold(-36, 72, -34, 0, 6, Balance, Balance, (-28, 0, 0))),
        // the manuals: on the tail (his weight back), on the nose
        new(230, "manual", Hold(-20, 40, -20, 0, -10, Balance, Balance, (-12, 0, 0))),
        new(231, "nose manual", Hold(-24, 48, -24, 0, 24, Balance, Balance, (12, 0, 0))),
        // the lip tricks on the coping: a stall, an invert's hand down to it, a rock, the nose's and the tail's stalls
        new(240, "axle stall", Hold(-40, 80, -38, 0, 16, Balance, Balance, (0, 0, 0))),
        new(241, "invert", Hold(-60, 116, -56, 40, 60, Reach, Wide, (0, 0, 30))),
        new(242, "rock to fakie", Hold(-36, 72, -34, 0, 10, Balance, Balance, (24, 0, 0))),
        new(243, "nose stall", Hold(-34, 68, -32, 0, 26, Balance, Balance, (22, 0, 0))),
        new(244, "tail stall", Hold(-34, 68, -32, 0, -4, Balance, Balance, (-22, 0, 0))),
    };

    // (Twinsen's arms: the upper arms, his right (+x) and his left, each its elbow the next bone; his feet, the legs' last bones)
    private const int RightArm = 4, LeftArm = 6, RightFoot = 10, LeftFoot = 13;
    // A trick's animation from the game's standing (its bytes) for the rider `rider` (its parts: the board on its bones -- BoardOn): each
    // key the standing made the rider's with the key's legs, lean and arms, its hips lifted, and the board's bones -- lifted to his feet,
    // turned.
    internal static byte[] Trick(byte[] gameStanding, TrickAnim t, PalaceTorturers.Parts rider)
    {
        int bones = BinaryPrimitives.ReadUInt16LittleEndian(gameStanding.AsSpan(2)), frameSize = 8 + bones * 8;
        if (bones != BoardLift) throw new InvalidDataException("the rider's standing isn't Twinsen's 19 bones");
        if (rider.Bones.Count != RiderBones) throw new InvalidDataException($"the rider has {rider.Bones.Count} bones, not {RiderBones}");
        var rest = rider.World();
        var a = new byte[8 + t.Keys.Length * frameSize];
        BinaryPrimitives.WriteUInt16LittleEndian(a, (ushort)t.Keys.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(2), (ushort)bones);
        BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(4), 0);
        var (thigh, knee, foot) = (StanceThigh, StanceKnee, StanceFoot);
        byte[] Frame(TrickKey key)
        {
            // (the game's standing pose, its first frame alone, his lean and arms put on it in his own frame)
            var one = new byte[8 + frameSize];
            Array.Copy(gameStanding, one, 8 + frameSize);
            BinaryPrimitives.WriteUInt16LittleEndian(one, 1);
            BinaryPrimitives.WriteUInt16LittleEndian(one.AsSpan(4), 0);
            void Set(int bone, double alpha, double gamma)
            {
                var at = 16 + bone * 8;
                if ((BinaryPrimitives.ReadInt16LittleEndian(one.AsSpan(at)) & 1) == 1) return;
                BinaryPrimitives.WriteInt16LittleEndian(one.AsSpan(at + 2), (short)(Angle(alpha) & 0xFFF));
                BinaryPrimitives.WriteInt16LittleEndian(one.AsSpan(at + 4), 0);
                BinaryPrimitives.WriteInt16LittleEndian(one.AsSpan(at + 6), (short)(Angle(gamma) & 0xFFF));
            }
            Set(Chest, -key.Lean, 0);
            Set(RightArm, key.Right.Forward, key.Right.Out);
            Set(RightArm + 1, key.Right.Elbow, 0);
            Set(LeftArm, key.Left.Forward, -key.Left.Out);
            Set(LeftArm + 1, key.Left.Elbow, 0);
            (StanceThigh, StanceKnee, StanceFoot) = (Angle(key.Thigh), Angle(key.Knee), Angle(key.Foot));
            return Riding(one) ?? throw new InvalidDataException("the rider's standing isn't Twinsen's 19 bones");
        }
        // (how low his feet are in a pose: their lowest point, his hips not lifted)
        float Feet(byte[] frame)
        {
            var posed = Pose(rider, rest, WithBoard(frame), 0);
            int lo = rider.StartOf(RightFoot), lo2 = rider.StartOf(LeftFoot);
            var ys = Enumerable.Range(lo, rider.Bones[RightFoot].Count).Concat(Enumerable.Range(lo2, rider.Bones[LeftFoot].Count)).Select(i => posed[i].Y);
            return ys.Min();
        }
        var lifts = new int[t.Keys.Length];
        try
        {
            var stance = Feet(Frame(new TrickKey(0, -12, 24, -12, 0, 0, new Arm(-29.5, 0, -38.7), new Arm(-29.5, 0, -32.3), (0, 0, 0))));
            for (var k = 0; k < t.Keys.Length; k++)
            {
                var key = t.Keys[k];
                var frame = Frame(key);
                lifts[k] = (int)Math.Round((Feet(frame) - stance) * key.Follow);
                Array.Copy(frame, 8, a, 8 + k * frameSize, frameSize);
                var at = 8 + k * frameSize;
                BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(at), (ushort)key.Time);
                BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 2), 0);
                BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 4), 0);
                BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at + 6), 0);
                var hip = at + 8 + Hip * 8;
                if ((BinaryPrimitives.ReadInt16LittleEndian(a.AsSpan(hip)) & 1) == 1)
                    BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(hip + 4), (short)(BinaryPrimitives.ReadInt16LittleEndian(a.AsSpan(hip + 4)) + key.Lift));
            }
        }
        finally { (StanceThigh, StanceKnee, StanceFoot) = (thigh, knee, foot); }
        return WithBoard(a, f => (lifts[f], Angle(t.Keys[f].Board.A), Angle(t.Keys[f].Board.B), Angle(t.Keys[f].Board.G)));
    }

    // An animation of the pack's made the rider's (null if it isn't one of Twinsen's 19 bones)
    internal static byte[]? Riding(byte[] game)
    {
        var a = (byte[])game.Clone();
        int frames = BinaryPrimitives.ReadUInt16LittleEndian(a), bones = BinaryPrimitives.ReadUInt16LittleEndian(a.AsSpan(2));
        if (bones != 19) return null;
        short Get(int at) => BinaryPrimitives.ReadInt16LittleEndian(a.AsSpan(at));
        void Set(int at, int v) => BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(at), (short)v);
        static int Wrap(int v) => ((v & 0xFFF) ^ 0x800) - 0x800;
        for (var f = 0; f < frames; f++)
        {
            int Bone(int b) => 8 + f * (8 + bones * 8) + 8 + b * 8;
            // the hips: lifted (a turn of them -- the protopack's first turning one has its hips a turn, not a lift -- given to the pelvis)
            var hip = Bone(Hip);
            var turn = 0;
            if ((Get(hip) & 1) == 1) Set(hip + 4, Lift + Get(hip + 4) / 3);
            else { turn = Get(hip + 4); Set(hip, 1); Set(hip + 2, 0); Set(hip + 4, Lift + 15); Set(hip + 6, 0); }
            // the pelvis's lean (forward or back, and to a side) to the chest, its twist kept -- his legs his own from the hips down
            int pelvis = Bone(Pelvis), chest = Bone(Chest);
            if ((Get(pelvis) & 1) == 0 && (Get(chest) & 1) == 0)
            {
                var lean = Math.Clamp(Wrap(Get(pelvis + 2)), -MostLean, MostLean);
                var roll = Math.Clamp(Wrap(Get(pelvis + 6)), -MostLean, MostLean);
                Set(chest + 2, Wrap(Get(chest + 2) + lean));
                Set(chest + 6, Wrap(Get(chest + 6) + roll));
                Set(pelvis + 2, 0);
                Set(pelvis + 4, Wrap(Get(pelvis + 4) + turn));
                Set(pelvis + 6, 0);
            }
            // the legs: a rider's stance, astride the board -- each thigh out to its side, its foot back flat
            foreach (var top in new[] { Thigh, OtherThigh })
                for (var j = 0; j < 3; j++)
                {
                    var leg = Bone(top + j);
                    var side = top == FrontThigh ? 1 : -1;
                    Set(leg, 0);
                    Set(leg + 2, j == 0 ? StanceThigh : j == 1 ? StanceKnee : StanceFoot);
                    Set(leg + 4, 0);
                    Set(leg + 6, j == 0 ? side * Spread : j == 2 ? -side * Spread : 0);
                }
            // his head over his left shoulder, the way he goes
            if (bones > Head && (Get(Bone(Head)) & 1) == 0) Set(Bone(Head) + 4, Wrap(Get(Bone(Head) + 4) + HeadLook));
            // and the whole of him a quarter turn about the upright, as his body is on the board (Sideways): a turn about his left-right
            // axis is one about the board's length now, about his front-back one one about its width (a turn by an angle about an axis is
            // the same turn about the axis turned); a lift, turned as a place is
            for (var b = 1; b < bones; b++)
            {
                var at = Bone(b);
                int x = Get(at + 2), y = Get(at + 4), z = Get(at + 6);
                if ((Get(at) & 1) == 1) { var q = Sideways(new Vector3(x, y, z)); Set(at + 2, (int)q.X); Set(at + 4, (int)q.Y); Set(at + 6, (int)q.Z); }
                else { Set(at + 2, Wrap(z)); Set(at + 6, Wrap(-x)); }
            }
        }
        return a;
    }

    // ---- the inventory's models

    public const int ProtoSlot = 12, SuperSlot = 48;

    // The board on its tail, its deck to the front (+z, the side the inventory shows first), turned to show a rail and leaning back a
    // little, in the light's whole ramp (flat on and at 0.6 its dark deck was a grey shape in a black box)
    internal static Body Model(byte[] header, Look look)
    {
        var m = new CarMesh("the hoverboard", new[] { -1 });
        m.Light = 1f;
        var back = Matrix4x4.CreateRotationY(0.6f) * Matrix4x4.CreateRotationX(-0.3f);
        // (the board's frame to the model's: x to -x, y -- its deck's way -- to +z, z -- its nose -- to +y: a turn, not a mirror)
        Vector3 Stood(Vector3 v) => Vector3.Transform(new Vector3(-v.X, v.Z, v.Y), back);
        foreach (var (corners, colour, lit) in Faces(look))
        {
            var hs = corners.Select(c => m.P(0, Stood(c))).ToArray();
            m.Raw(hs, colour, unlit: !lit);
        }
        return m.ToBody(header);
    }

    // ---- the texts

    private const int SystemTexts = 0, InventoryTexts = 2;
    // (the behaviours' names, 80 + the behaviour: the protopack's 4, the super jet-pack's 8; the J key's, in the keys' list)
    private const int ProtoName = 84, JetName = 88, JetKey = 133, GazogemCan = 15;
    private static readonly string[] Name = { "Hoverboard", "Hoverboard", "Hoverboard", "Hoverboard", "Hoverboard", "Hoverboard" };
    private static readonly string[] Found =
    {
        "You just found the Hoverboard! Step on it and you'll glide a few inches above the ground.",
        "Tu viens de trouver l'Hoverboard ! Monte dessus et tu glisseras à quelques centimètres du sol.",
        "Du hast das Hoverboard gefunden! Stell dich drauf, und du gleitest ein paar Zentimeter über dem Boden.",
        "¡Acabas de encontrar el Hoverboard! Súbete y te deslizarás a unos centímetros del suelo.",
        "Hai appena trovato l'Hoverboard! Salici sopra e scivolerai a pochi centimetri da terra.",
        "Acabaste de encontrar o Hoverboard! Sobe para ele e vais deslizar a uns centímetros do chão.",
    };
    private static readonly string[] About =
    {
        "Designed by Jerome Baldino. On Twinsun it glides just above the ground: to cross water, ride onto it low and level, or you'll sink with your board. Anywhere else the gravity is lighter, and it flies.",
        "Conçu par Jérôme Baldino. Sur Twinsun, il glisse juste au-dessus du sol : pour passer sur l'eau, abordes-la bas et à plat, sinon tu couleras avec ta planche. Partout ailleurs, la gravité est plus faible, et il vole.",
        "Von Jerome Baldino entworfen. Auf Twinsun gleitet es knapp über dem Boden: um über Wasser zu kommen, fahr flach und tief darauf zu, sonst gehst du mit deinem Brett unter. Überall sonst ist die Schwerkraft geringer, und es fliegt.",
        "Diseñado por Jerome Baldino. En Twinsun se desliza justo por encima del suelo: para cruzar el agua, entra en ella bajo y en horizontal, o te hundirás con tu tabla. En cualquier otro sitio la gravedad es menor, y vuela.",
        "Progettato da Jerome Baldino. Su Twinsun scivola appena sopra il suolo: per passare sull'acqua, entraci basso e in piano, o affonderai con la tua tavola. Ovunque altro la gravità è più debole, e vola.",
        "Desenhado por Jerome Baldino. Em Twinsun desliza mesmo rente ao chão: para atravessar a água, entra nela baixo e a direito, ou afundas com a tua prancha. Em qualquer outro lado a gravidade é mais fraca, e voa.",
    };
    private static readonly (int File, int Id, string[] Words)[] Texts =
    {
        (InventoryTexts, ProtoSlot, Found),
        (InventoryTexts, ProtoSlot + 100, Name),
        (InventoryTexts, ProtoSlot + 200, About),
        // (the game's upgrade's -- Baldino's, gone: the same board, the same words)
        (InventoryTexts, SuperSlot, Found),
        (InventoryTexts, SuperSlot + 100, Name),
        (InventoryTexts, SuperSlot + 200, About),
        (SystemTexts, ProtoName, Name),
        (SystemTexts, JetName, Name),
        (SystemTexts, JetKey, new[] { "Hoverboard On/Off", "Hoverboard On/Off", "Hoverboard Ein/Aus", "Hoverboard Encendido/Apagado", "Hoverboard On/Off", "Hoverboard ATIVADO/DESATIVADO" }),
        // (the can of gazogem: the Island of the Francos' slick gives it -- RaceTrackStory.Francos.cs -- and nobody turns the pack into
        // anything with it now)
        (InventoryTexts, GazogemCan, new[]
        {
            "You just found a can of Gazogem, the most powerful fuel on Zeelich.",
            "Tu viens de trouver un bidon de Gazogem, le carburant le plus puissant de Zeelich.",
            "Du hast einen Behälter mit GazoGem gefunden, dem stärksten Treibstoff auf Zeelich.",
            "Acabas de encontrar un bidón de Gazogem, el carburante más potente de Zeelich.",
            "Hai trovato un bidone di gazogem, il carburante più potente di Zeelich.",
            "Você encontrou um galão de gasógeno, o combustível mais potente de Zeelich.",
        }),
        (InventoryTexts, GazogemCan + 200, new[]
        {
            "A can of gazogem, the most powerful fuel on Zeelich. It's refined from the gems of the Wannies' mine.",
            "Un bidon de gazogem, le carburant le plus puissant de Zeelich. On le raffine à partir des gemmes de la mine des Wannies.",
            "Ein Behälter mit GazoGem, dem stärksten Treibstoff auf Zeelich. Er wird aus den Edelsteinen der Mine der Wannies raffiniert.",
            "Un bidón de gazogem, el carburante más potente de Zeelich. Se refina a partir de las gemas de la mina de los Wannies.",
            "Un bidone di gazogem, il carburante più potente di Zeelich. Viene raffinato dalle gemme della miniera dei Wannies.",
            "Um galão de gasógeno, o combustível mais potente de Zeelich. Ele é refinado a partir das gemas da mina dos Wannies.",
        }),
    };

    private static string InstallTexts(string gameDirectory)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var dos = Encoding.GetEncoding(850);
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var hqr = File.ReadAllBytes(textPath);
        var written = 0;
        for (var lang = 0; lang < languages; lang++)
            foreach (var file in Texts.Select(t => t.File).Distinct())
            {
                var bank = Lba2TextBank.Load(text, lang, file);
                foreach (var (_, id, words) in Texts.Where(t => t.File == file))
                {
                    var wanted = dos.GetBytes(words[lang < words.Length ? lang : 0]);
                    var have = bank.Find(id);
                    if (have is null) bank.Texts.Add(new Lba2TextBank.Text { Id = id, Attribute = Lba2TextBank.NormalAttribute, Bytes = wanted });
                    else if (!have.Bytes.AsSpan().SequenceEqual(wanted)) have.Bytes = wanted;
                    else continue;
                    written++;
                }
                hqr = bank.WriteInto(hqr);
            }
        if (written > 0) File.WriteAllBytes(textPath, hqr);
        return $"the hoverboard's texts: {written} written (file {InventoryTexts}'s {ProtoSlot}, {SuperSlot} and +100, +200, {GazogemCan} and +200; file {SystemTexts}'s {ProtoName}, {JetName}, {JetKey}; in all {languages} languages)";
    }
}
