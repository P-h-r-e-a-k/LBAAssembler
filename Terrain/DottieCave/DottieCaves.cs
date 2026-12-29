using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.DottieCave;

// Dottie's caves, the coffee flask hunt's last two stops (the user, 2026-12-20, plan v3: "Cave 183, REDESIGNED: three valves, Mild, Medium,
// Strong -- turn them in order: the door to the camp opens (a wrong order just hisses and resets)"; "Cave 184, REDESIGNED: Dottie's old camp
// -- a map table, a gramophone, her tin chest -- open the chest: the last note and THE FLASK, full"; 2026-12-21: "Let's start please").
// The two rooms behind the islet across from the Hacienda (scene 73, its rock fall and Dottie's red wedge: RaceTrackStory.DottieIslet),
// both laid anew on the game's own two grids' shapes, modelled whole and drawn into bricks in their own lamps (the user, 2026-12-28: "We need
// to remodel the inside of the caves where dottie's coffee pot is hidden, the first room especially is horrible to look at, the floor
// especially hurts the eyes": the rock is DottieCaves.Cavern, the rooms DottieCaves.Rooms), the game's actors (its guards, its bonuses, the
// protection spell's pickup in 184 -- the sand filters' square now) all gone:
//   - the valve grotto (183): a sandstone cave the sea seeps into, the causeway in from the islet's mouth at its south side; on its north
//     wall Dottie's valve wall -- three standpipes, their tags one, two and three coffee beans (Strong, Mild and Medium, west to east: not
//     in their order), her copper boiler, the note she painted on the rock (note 16) -- and the doorway to her camp, an iron grate in it,
//     her PIT STOP sign over it. Turned in the order her note gives (Mild, Medium, Strong) the boiler clunks and swings the grate open;
//     in another order the boiler hisses its steam and the valves spin back shut;
//   - Dottie's old camp (184): through the doorway's tunnel, a cave lived in -- her map table with the stage maps over it and its chair, a
//     gramophone on a crate, her stove and coffee pot, a camp bed, pennants and a rally poster, lanterns -- and her tin chest against the
//     north wall: opened, the last note (17) and the flask (the Dissidents' ring's square, 16), full.
// Their numbers (game variables): RaceTrackStory.CoffeeHunt -- HuntNotes 382 (the last note Twinsen has), DottieCave 387 (0 the rock fall,
// 1 open, 2 the camp's grate open, 3 the chest opened), FlaskDrinks 383. A note found is shown by the engine itself, as read from her book:
// a lead-in line here, then RaceTrackStory.NoteGiven: 382 set to the note's number and PaceNoteShow (389) to 1, last.
internal static partial class DottieCaves
{
    public const int Islet = 73, Grotto = 183, Camp = 184, DesertTexts = 5;
    // the hunt's numbers (RaceTrackStory.CoffeeHunt's; a note given with its NoteGiven: 382 the note, then 389 = 1, which the engine shows
    // and puts back to 0)
    private const int HuntNotes = RaceTrackStory.HuntNotes, FlaskDrinks = RaceTrackStory.FlaskDrinks, DottieCave = RaceTrackStory.DottieCave,
        FlaskSlot = RaceTrackStory.FlaskSlot, FlaskFull = RaceTrackStory.FlaskFull, CampOpen = RaceTrackStory.CampOpen, ChestOpened = RaceTrackStory.ChestOpened;

    private const int Size = 64, Height = 25;
    public const int FloorLayer = 2, FloorY = (FloorLayer + 1) * 256;
    private const int TopLayer = FloorLayer + 13;

    // A cave's plan (cells, inclusive): its floor; its way in, a causeway out of its south side (PassX0-PassX1, to PassZ1); a doorway in its
    // north wall (GapX0-GapX1, -1: none) and the tunnel behind it north to TunnelZ0
    public sealed record Plan(int Scene, int X0, int X1, int Z0, int Z1, int PassX0, int PassX1, int PassZ1, int GapX0 = -1, int GapX1 = -1, int TunnelZ0 = 0)
    {
        public int WestFace => X0 * 512;
        public int NorthFace => Z0 * 512;
        public int EastEdge => (X1 + 1) * 512;
        public int SouthEdge => (Z1 + 1) * 512;
        public int PassMidX => (PassX0 + PassX1 + 1) * 256;
    }
    public static readonly Plan GrottoPlan = new(Grotto, 14, 33, 20, 35, 23, 24, 43, 29, 30, 15);
    public static readonly Plan CampPlan = new(Camp, 18, 33, 18, 31, 25, 26, 38);

    // ---- the ways between them (units): each door zone, and where it puts Twinsen in the next scene (as the engine does: the zone's Info
    // point plus his offset in the zone, turned Info[3] quarter turns)
    // the islet's mouth into the grotto: he walks south into the rocks' gap and comes in walking north up the causeway (two turns)
    public const int IsletDoorX0 = 21350, IsletDoorX1 = 22150, IsletDoorZ0 = 19000, IsletDoorZ1 = 19455, IsletSwitch = 1;
    public static int[] IsletDoorInfo => new[] { 12688, FloorY, 21800, 2, IsletSwitch, 0, 0, 0 };
    // (and its two sides: the cliff's own box stands out into the opening there -- all its east half, from x 21,850, and a little of its west
    // -- a wall nobody sees at z 18,950. Walking straight up the sand between the rocks he was stopped before the open mouth, the user,
    // 2026-12-29: "We should check Twinsen can walk in without dying". Where he is stopped takes him in too; X, the causeway's place for the
    // side's west end, keeps him clear of its edges)
    public const int IsletSideZ0 = 18600;
    public static readonly (int X0, int X1, int X)[] IsletSides = { (21840, 22200, 12420), (21430, 21515, 12545) };
    // the grotto's causeway's end out to the islet: he walks south into it and comes out before the mouth walking north (two turns)
    public static int GrottoOutZ0 => (GrottoPlan.PassZ1) * 512;
    // -- in the mouth, short of its door: a hydroglider left with its nose at the rocks takes up all the sand before it, and out there he was
    // pushed aside onto the wedge. The free gap is narrower than the causeway, so each half of it leads out into the same gap (X, the half's
    // west edge's place)
    public static readonly (int X0, int X1, int X)[] GrottoOuts = { (GrottoPlan.PassX0 * 512, GrottoPlan.PassX1 * 512 - 1, 22070), (GrottoPlan.PassX1 * 512, (GrottoPlan.PassX1 + 1) * 512 - 1, 21820) };
    public static int[] GrottoOutInfo(int x) => new[] { x, 300, 18850, 2, 0, 0, 0, 1 };
    // the grotto's tunnel into the camp (switched on once the grate is open: CampSwitch): north into it, in walking north up the camp's way in
    public const int CampSwitch = 2;
    public const int TunnelDoorZ0 = 17 * 512, TunnelDoorZ1 = 18 * 512 + 255;
    public static readonly int[] TunnelDoorInfo = { 12800, FloorY, 18133, 0, CampSwitch, 0, 0, 0 };
    // the camp's way out, back to the grotto: south into it, out before the doorway walking south
    public static int CampOutZ0 => CampPlan.PassZ1 * 512;
    public static readonly int[] CampOutInfo = { 14900, FloorY, 10700, 0, 0, 0, 0, 1 };

    // ---- the grotto's things (units): the valve wall on the north wall's face, its stands 1,536 apart -- Strong, Mild, Medium, west to east
    public static readonly int ValveZ = GrottoPlan.NorthFace + 300;
    public static readonly (int X, int Generic, string Name)[] Valves =
    {
        (11008, DottieCaveProps.ValveMild, "Mild"), (12544, DottieCaveProps.ValveMedium, "Medium"), (9472, DottieCaveProps.ValveStrong, "Strong"),
    };
    public static readonly (int X, int Z) BoardAt = (7936, GrottoPlan.NorthFace), BoilerAt = (13950, GrottoPlan.NorthFace + 520), FrameAt = (15360, GrottoPlan.NorthFace),
        GrateHinge = (14805, GrottoPlan.NorthFace + 80);
    public static readonly (int X, int Z) ChestAt = (13300, CampPlan.NorthFace + 320), TableAt = (11000, 12000);

    public enum Kind { Prop, Backdrop }
    public sealed record Placement(Kind Kind, int Generic, int X, int Y, int Z, int Beta = 0, string? Tag = null);

    private const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        try { return Build(gameDirectory, log); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or ArgumentException or IndexOutOfRangeException or ScriptCompileException)
        {
            log.Add($"Dottie's caves left out: {e.Message}");
            return log;
        }
    }

    private static List<string> Build(string gameDirectory, List<string> log)
    {
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Grotto) || !store.SceneExists(Camp) || !store.SceneExists(Islet)) { log.Add($"Dottie's caves left out: no scene {Grotto}, {Camp} or {Islet}"); return log; }
        var oldGrotto = store.Load(Grotto);
        var oldCamp = store.Load(Camp);
        if (!oldGrotto.Zones.Any(z => z.Type == 0 && z.Num == Islet) || !oldCamp.Zones.Any(z => z.Type == 0 && z.Num == Grotto))
        { log.Add($"Dottie's caves left out: scenes {Grotto} and {Camp} aren't the game's caves (built already?)"); return log; }

        log.AddRange(DottieCaveProps.Install(gameDirectory));
        var propEntity = DottieCaveProps.Entity(gameDirectory);
        if (propEntity < 0) { log.Add("Dottie's caves left out: their bodies could not be made"); return log; }
        var sounds = DottieCaveSounds.Install(gameDirectory);

        // ---- the two grids: the game's own, emptied and laid anew, each with a library of its own (every brick of it drawn here)
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + 2 > 256) { log.Add("Dottie's caves left out: LBA_BKG.HQR has no room for two more block libraries"); return log; }
        var plans = new[] { GrottoPlan, CampPlan };
        var raws = plans.Select(p => bkg.Read(header.Gri + table[p.Scene * 2 + 1])).ToArray();
        var types = plans.Select(p => table[p.Scene * 2]).ToArray();
        bkg.InsertAt(header.Brk, new byte[4]); bkg.InsertAt(header.Brk + 1, new byte[4]); header.Brk += 2;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }
        // the floors' sound under a foot: the one most of the game's two caves' solid cells have
        var tally = new Dictionary<int, int>();
        foreach (var number in raws.Select(raw => (int)raw[0]).Distinct())
        {
            var library = bkg.Read(header.Bll + number);
            foreach (var e in Enumerable.Range(1, GridPaint.BlockCount(library)).SelectMany(b => GridPaint.Entries(library, b)))
            {
                if (e.Shape == 1 && e.Sound != 0) tally[e.Sound] = tally.GetValueOrDefault(e.Sound) + 1;
            }
        }
        var sound = tally.Count == 0 ? 0 : tally.MaxBy(t => t.Value).Key;
        var colours = CaveColours(gameDirectory);
        var rooms = new[] { GrottoRoom(), CampRoom() };
        var grids = new byte[2][];
        var libraries = new byte[2][];
        for (var k = 0; k < 2; k++)
        {
            var laid = rooms[k].Lay(colours, sound, AddBrick);
            grids[k] = Lba2GridBackend.FromLba1Shape(raws[k], laid.GridShape);
            libraries[k] = laid.Library;
            bkg.SetStored(header.Bll + firstLibrary + k, laid.Library);
            if (header.MaxBll < (uint)laid.Library.Length) header.MaxBll = (uint)laid.Library.Length;
            log.Add($"Dottie's {rooms[k].Name} (scene {plans[k].Scene}): {rooms[k].Shapes.Count} shapes and {rooms[k].Lamps.Count} lamps drawn into {laid.Cells} cells in {laid.Seconds:0.0} s, " +
                    $"{laid.NewBricks} bricks of its own ({header.MaxBrk} of {MapBricks.RaceEngineMaxBricks} in the file now), {laid.Kinds} kinds of cell, {laid.Firm.Count} cells closed under what stands in them, " +
                    $"its grid {laid.GridShape.Length} bytes");
        }

        // ---- the scenes, their lines into the Desert's text file
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, DesertTexts, Lines, log, "Dottie's caves'");
        int Say(Line l) => firstLine + (int)l;
        var grottoRecord = BuildGrotto(store, oldGrotto, propEntity, sounds, Say, log);
        var campRecord = BuildCamp(store, oldCamp, propEntity, sounds, Say, log);
        if (grottoRecord is null || campRecord is null) return log;

        // ---- saved: the grids after the others, the scenes in their slots
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber + 1 > 255) { log.Add("Dottie's caves left out: LBA_BKG.HQR has no room for two more grids"); return log; }
        for (var k = 0; k < 2; k++)
        {
            grids[k][0] = (byte)(firstLibrary + k);
            bkg.InsertAt(header.Grm, grids[k]);
            header.Grm += 1; header.Bll += 1; header.Brk += 1;
            if (header.MaxGri < (uint)grids[k].Length) header.MaxGri = (uint)grids[k].Length;
            var (brickBytes, usedBricks) = MapBricks.UsedBrickBytes(grids[k], libraries[k], b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
            if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + brickBytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + brickBytes);
            if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64);
        }
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        for (var k = 0; k < 2; k++) { table[plans[k].Scene * 2] = types[k]; table[plans[k].Scene * 2 + 1] = (byte)(gridNumber + k); }
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        foreach (var (number, bytes) in new[] { (Grotto, grottoRecord), (Camp, campRecord) })
        {
            scenes.SetStored(number + 1, bytes);
            if (bytes.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
            { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, bytes.Length); scenes.SetStored(0, size); }
        }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"Dottie's caves: scenes {Grotto} and {Camp} (grids {gridNumber} and {gridNumber + 1}, libraries {firstLibrary} and {firstLibrary + 1}), props entity {propEntity}; " +
                $"sounds: rumble {sounds.Rumble}, hiss {sounds.Hiss}, squeak {sounds.Squeak}, clunk {sounds.Clunk}, creak {sounds.Creak}");
        return log;
    }

    // how high the camp's doorway is open (layers over the floor)
    private const int DoorHigh = 9;
    // the interiors' palette (RESS.HQR)
    private const int InteriorPalette = 42;

    // The colours the caves are drawn in, in the interiors' palette: its sandstone (16-47), its reds (a lamp, a rug), its sea
    // (144-207, but for the near black of it). Not its greys, olives, greens and purples, which a dim brown is as near to: dithered among the browns they
    // made the rock look mouldy
    internal static BrickBake.Colours CaveColours(string gameDirectory)
    {
        var taken = Enumerable.Range(16, 32).Concat(Enumerable.Range(64, 11)).Concat(Enumerable.Range(144, 64).Where(i => i % 16 > 1)).ToArray();
        var swatch = new GphImage(taken.Length, 1);
        for (var i = 0; i < taken.Length; i++) swatch.Set(i, 0, (byte)taken[i]);
        return new BrickBake.Colours(IslandMapRenderer.LoadPaletteEntry(gameDirectory, InteriorPalette), new[] { swatch }, 1);
    }
    // the rooms' picture, for a look at them without a game built (tools: cavepicture)
    internal static Dictionary<(int X, int Y, int Z), GphImage> Picture(bool camp, string gameDirectory)
    {
        var colours = CaveColours(gameDirectory);
        var room = camp ? CampRoom() : GrottoRoom();
        var bake = new BrickBake(colours, new System.Numerics.Vector3(-1e6f)) { SkyPart = room.SkyPart, KeyPart = room.KeyPart, Dark = room.Dark };
        bake.Lamps.AddRange(room.Lamps);
        foreach (var s in room.Shapes) bake.Add(s);
        bake.Ready();
        return bake.Bricks(0, 0, 0, BuTemple.BuRoom.Size - 1, BuTemple.BuRoom.Height - 1, BuTemple.BuRoom.Size - 1);
    }

}
