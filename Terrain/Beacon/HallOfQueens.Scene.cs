using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Beacon;

// The Hall of Queens' scene: its things and its queens, their scripts; and the ways in outside -- the shrine on the plateau (scene 102)
// and the door zone in Beacon Head's doorway (408).
internal static partial class HallOfQueens
{
    // A queen: her case (its middle, its beta), her head on its cushion (a little nearer the camera than the case's middle, drawn after
    // it), the head's body and the way it rests; Tall a tall case, else a low one (both on the north wall); Grand the eldest's
    public sealed record Queen(int K, bool Tall, bool Grand, int CaseX, int CaseZ, int CaseBeta, int HeadX, int HeadY, int HeadZ, int HeadBeta)
    {
        public int Generic => HallProps.QueenFirst + K;
        public int CaseGeneric => Grand ? HallProps.CaseGrand : Tall ? HallProps.CaseTall : HallProps.CaseLow;
    }
    // (the head nearer the camera than its case's middle by this much: the case's back and cushion drawn before it)
    private const int HeadFore = 40;
    // where they stand, from the shrine's end: the seven along the north wall, five cells apart, tall cases and low ones by turns; the eldest
    // at the west end, beside the doorway out to Beacon Head. (None on the south side: there, between him and the camera, a low case hid
    // his legs as he passed behind it -- the user, 2026-12-18: "Fix the rough edges")
    private static readonly (bool Tall, int Cell)[] Along = { (true, 44), (false, 39), (true, 34), (false, 29), (true, 24), (false, 19), (true, 14) };
    public const int GrandX = 4200, GrandZ = NorthFace + 690;
    public static IReadOnlyList<Queen> Queens { get; } = Along.Select((a, k) =>
    {
        var x = a.Cell * 512 + 256;
        return a.Tall
            ? new Queen(k, true, false, x, NorthFace + 350, 0, x, FloorY + HallProps.CushionTop, NorthFace + 350 + 20 + HeadFore, 0)
            : new Queen(k, false, false, x, NorthFace + 340, 0, x, FloorY + HallProps.LowCushionTop, NorthFace + 340 + HeadFore, 0);
    }).Append(new Queen(7, true, true, GrandX, GrandZ, 0, GrandX, FloorY + HallProps.GrandCushionTop, GrandZ + 20 + HeadFore, 0)).ToList();

    // the lanterns (on the north wall between the cases, one on the passage's west wall over the stairs), the candelabra (by the stairs'
    // foot, either side of the eldest's case, on the landing)
    // (the lanterns in the gaps between the cases: after 39 and 34, 29 and 24, 19 and 14)
    public static readonly (int X, int Y, int Z)[] Lanterns = { (37 * 512, FloorY, NorthFace), (27 * 512, FloorY, NorthFace), (17 * 512, FloorY, NorthFace) };
    private static readonly (int X, int Y, int Z) PassageLantern = (PX0 * 512, (LandingLayer - 2) * 256 + 256, 23 * 512 + 256);
    public static readonly (int X, int Y, int Z)[] Candelabra = { (23400, FloorY, NorthFace + 260), (2850, FloorY, NorthFace + 260), (5500, FloorY, NorthFace + 260), (PX0 * 512 + 160, LandingY, 21 * 512 + 150) };

    // the reaches: a head watches him within WatchReach; she answers Action within TalkReach, in her own stretch of the corridor (her
    // scenario zone, QueenZone wide either side of her: one queen's at a time)
    private const int WatchReach = 3800, TalkReach = 2300, QueenZone = 1100, EldestZoneEast = GrandX + 1300, SignReach = 1400;
    private const int AgainSaid = 20;   // (a scene variable: the eldest's word said this visit)

    private const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19, FallsToGround = 0x0002 | 0x0800;

    private enum Kind { Prop, Backdrop, Stop }
    private sealed record Thing(Kind Kind, int Generic, int X, int Y, int Z, int Beta = 0, string? Track = null);

    // the things that stand about (not the queens and their cases)
    private static IEnumerable<Thing> Things()
    {
        // the doorways: Beacon Head's in the west wall (facing east), the shrine's at the top of the stairs (facing south); their pillars' stops
        yield return new Thing(Kind.Backdrop, HallProps.BeaconArch, WestFace, FloorY, WestDoorZ0 * 512 + 512, 1024);
        foreach (var s in new[] { -1, 1 }) yield return new Thing(Kind.Stop, HallProps.StopPillar, WestFace + 160, FloorY, WestDoorZ0 * 512 + 512 + s * (HallProps.DoorHalf + 190));
        yield return new Thing(Kind.Backdrop, HallProps.ShrineArch, NorthDoorX0 * 512 + 512, LandingY, PZ0 * 512, 0);
        foreach (var s in new[] { -1, 1 }) yield return new Thing(Kind.Stop, HallProps.StopPillar, NorthDoorX0 * 512 + 512 + s * (HallProps.DoorHalf + 150), LandingY, PZ0 * 512 + 80);
        // the lanterns, their worms crawling (two bodies by turns, each a while)
        var n = 0;
        foreach (var (x, y, z) in Lanterns)
            yield return new Thing(Kind.Backdrop, HallProps.Lamp, x, y, z, 0, Flicker(HallProps.Lamp, HallProps.LampStates, 9, n++));
        yield return new Thing(Kind.Backdrop, HallProps.Lamp, PassageLantern.X, PassageLantern.Y, PassageLantern.Z, 1024, Flicker(HallProps.Lamp, HallProps.LampStates, 9, n++));
        // the candelabra, their flames flickering (three bodies, a moment each)
        foreach (var (x, y, z) in Candelabra)
            yield return new Thing(Kind.Prop, HallProps.Candle, x, y, z, 0, Flicker(HallProps.Candle, HallProps.CandleStates, 2, n++));
        // cobwebs high in the corners and over the cases
        yield return new Thing(Kind.Backdrop, HallProps.Web, WestFace, FloorY + 3300, NorthFace);
        yield return new Thing(Kind.Backdrop, HallProps.WebWide, 30 * 512 + 300, FloorY + 3500, NorthFace);
        yield return new Thing(Kind.Backdrop, HallProps.Web, 42 * 512 + 200, FloorY + 2900, NorthFace);
        yield return new Thing(Kind.Backdrop, HallProps.WebWide, 22 * 512, FloorY + 3300, NorthFace);
        yield return new Thing(Kind.Backdrop, HallProps.Web, PX0 * 512, LandingY + 3000, PZ0 * 512);
        // honey urns along the south side, two tipped over
        yield return new Thing(Kind.Prop, HallProps.Urn, 34 * 512 + 256, FloorY, SouthEdge - 360);
        yield return new Thing(Kind.Prop, HallProps.UrnTipped, 44 * 512 + 100, FloorY, SouthEdge - 420, 700);
        yield return new Thing(Kind.Prop, HallProps.Urn, 24 * 512 + 300, FloorY, SouthEdge - 330);
        yield return new Thing(Kind.Prop, HallProps.Urn, 14 * 512 + 256, FloorY, SouthEdge - 360);
        yield return new Thing(Kind.Prop, HallProps.UrnTipped, 9 * 512, FloorY, SouthEdge - 440, 2900);
    }
    // a track that changes the body by turns: `states` bodies from `first`, each up to `tenths` tenths of a second (at random), started
    // at its own one
    private static string Flicker(int first, int states, int tenths, int start)
    {
        var s = "label(0);\nlabel(1);\n";
        for (var i = 0; i < states; i++) s += $"body({first + (start + i) % states});\nwait_nb_dizieme_rnd({tenths + (i == 0 ? 1 : 0)});\n";
        return s + "goto(label_1);\n";
    }

    // ---- the hall
    private static byte[]? BuildHall(SceneStore store, int propEntity, Func<QueenLine, int> say, int draught, int shriek, List<string> log)
    {
        var model = store.Load(Source).Clone();
        model.Island = Island;
        // (its music the Dark Monk's temple's, its ambience the draught alone)
        model.Music = 18;
        foreach (var a in model.Ambient) { a.Sample = -1; a.Repeat = 0; }
        if (draught >= 0) { var slot = model.Ambient[0]; slot.Sample = draught; slot.Repeat = 0; slot.Round = 1; slot.Frequency = 4096; slot.Volume = 70; }
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        // (actor 1 the engine's penguin's slot: an invisible helper, never a prop, and never a script that has to run)
        texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(FromShrine.X, FromShrine.Y, FromShrine.Z + 600))] = (Still, Stop);
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = FromShrine;
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(FromShrine.X, FromShrine.Y, FromShrine.Z));   // (point 0 unused)

        // the doors out: the west doorway to Beacon Head (he walks west into it and comes out before Beacon Head's doorway walking west,
        // as far along it as he was along this one); the shrine's doorway up to the plateau (he walks north into it and comes out before
        // the shrine's door walking east: a quarter turn to the right -- his place across this door his place along that one, the engine
        // turning his offset in the zone with him, OBJECT.CPP)
        // (where he comes out, and facing which way: BEACON.TXT's glide_door lines -- DoorLines; the zones' own info only where those
        // aren't read: before the doors, his place across them kept)
        var (bx, by, bz, _) = BeaconDesign.HallDoorFront;
        var west = HallWestZone;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = BeaconScene, X0 = west.X0, X1 = west.X1, Z0 = west.Z0, Z1 = west.Z1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
            Info = new[] { bx - 511, by - 100, bz - 512, 0, 0, 0, 0, 1 },
        });
        var (sx, sy, sz, _) = BeaconDesign.ShrineFront;
        var north = HallNorthZone;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = BeaconDesign.ShrineScene, X0 = north.X0, X1 = north.X1, Z0 = north.Z0, Z1 = north.Z1, Y0 = LandingY - 100, Y1 = LandingY + 1500,
            Info = new[] { sx - 511, sy - 100, sz, 1, 0, 0, 0, 1 },
        });
        // each queen's stretch of the corridor (scenario zones: one at a time, none overlapping)
        foreach (var q in Queens)
        {
            int x0 = q.Grand ? WestWallX * 512 : q.CaseX - QueenZone, x1 = q.Grand ? EldestZoneEast : q.CaseX + QueenZone;
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = q.K + 1, X0 = x0, X1 = x1, Z0 = Z0 * 512, Z1 = SouthEdge - 1, Y0 = FloorY - 200, Y1 = FloorY + 2400, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 0 } });
        }

        // the things
        var things = 0;
        foreach (var t in Things())
        {
            var a = Citadel.CitadelProps.Actor(t.Generic, t.X, t.Y, t.Z, t.Beta);
            a.Entity = propEntity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            if (t.Kind == Kind.Backdrop) a.Flags |= ObjBackground | NoPreClip;
            if (t.Kind == Kind.Stop) a.Flags |= RaceTrackScenes.InvisibleFlag;
            if (t.Track is not null) a.Move = 3;
            texts[SceneOps.AddActor(model, a)] = (Still, t.Track ?? Stop);
            things++;
        }
        // the cases, then their queens (each head after its case)
        foreach (var q in Queens)
        {
            var c = Citadel.CitadelProps.Actor(q.CaseGeneric, q.CaseX, FloorY, q.CaseZ, q.CaseBeta);
            c.Entity = propEntity; c.Life = new byte[] { 0 }; c.Track = new byte[] { 0 };
            texts[SceneOps.AddActor(model, c)] = (Still, Stop);
        }
        var heads = new List<int>();
        foreach (var q in Queens)
        {
            var h = Citadel.CitadelProps.Actor(q.Grand ? HallProps.EldestAsleep : q.Generic, q.HeadX, q.HeadY, q.HeadZ, q.HeadBeta);
            h.Entity = propEntity; h.Life = new byte[] { 0 }; h.Track = new byte[] { 0 };
            h.Move = 3; h.SRot = 150; h.CoulObj = 9;
            var actor = SceneOps.AddActor(model, h);
            heads.Add(actor);
            texts[actor] = q.Grand ? (EldestLife(q, say, shriek), HeadTrack(q.HeadBeta, eldest: true)) : (QueenLife(q, say), HeadTrack(q.HeadBeta, eldest: false));
        }

        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The Hall of Queens left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The Hall of Queens left out: {e}")); return null; }
        log.Add($"The Hall of Queens: scene {Scene}, {Queens.Count} queens (heads actors {heads.First()}-{heads.Last()}), {Queens.Count} cases, {things} things, {model.Actors.Count} actors, {model.Zones.Count} zones");
        return result.Record!;
    }

    // a head's track: at rest facing her way (label 0, 2: turned back to it); watching him (label 1: turned to face him, again and again);
    // the eldest's shriek (label 3: snapped round to him, a moment, then label 4)
    private static string HeadTrack(int rest, bool eldest) =>
        $"label(0);\nstop();\nlabel(1);\nface_twinsen(-1);\nwait_nb_dizieme(2);\ngoto(label_1);\nlabel(2);\nangle({rest});\nstop();\n" +
        (eldest ? "label(3);\nface_twinsen(-1);\nwait_nb_dizieme(7);\nlabel(4);\nstop();\n" : "");

    // (watching him while he is near: turned to him as he comes within WatchReach, back as he goes)
    private static string Watch => $@"    swif ({WatchReach} > distance(0))
    {{
        set_track(label_1);
    }}
    swif ({WatchReach} <= distance(0))
    {{
        set_track(label_2);
    }}
";
    private static string Answer(Queen q, Func<QueenLine, int> say) => $@"    swif (1 == action())
    {{
        if ({q.K + 1} == zone_obj(0))
        {{
            if ({TalkReach} > distance(0))
            {{
                message({say(QueenLine.Talk0 + q.K)});
            }}
        }}
    }}
";
    // a queen along the corridor: her whisper as he comes into her stretch (once a visit: the script's first behaviour only), her line
    // when spoken to
    private static string QueenLife(Queen q, Func<QueenLine, int> say) => $@"void comportement_0()
{{
{Watch}    if ({q.K + 1} == zone_obj(0))
    {{
        message({say(QueenLine.Whisper0 + q.K)});
        set_comportement(comportement_1);
    }}
{Answer(q, say)}}}
void comportement_1()
{{
{Watch}{Answer(q, say)}}}
";
    // the eldest: asleep in her case till he comes into her stretch; the first time ever (ShriekVar, set once her line is said) her eyes
    // snap open and she shrieks -- the bars, him held where he stands, her shriek's sound, her head snapped round to him, then her line;
    // every time after, her eyes open and her word (once a visit); her eyes shut again as he goes
    private static string EldestLife(Queen q, Func<QueenLine, int> say, int shriek) => $@"void comportement_0()
{{
{Watch}    if ({q.K + 1} == zone_obj(0))
    {{
        body({HallProps.EldestAwake});
        if (0 == var_game({ShriekVar}))
        {{
            cinema_mode(1);
            set_dir_obj(0, NO_MOVE);
            anim_obj(0, 0);
{(shriek >= 0 ? $"            sample({shriek});\n" : "")}            set_track(label_3);
            set_comportement(comportement_2);
        }}
        else
        {{
            if (0 == var_cube({AgainSaid}))
            {{
                set_var_cube({AgainSaid}, 1);
                message({say(QueenLine.Again)});
            }}
            set_comportement(comportement_1);
        }}
    }}
}}
void comportement_1()
{{
{Watch}{Answer(q, say)}    if ({q.K + 1} != zone_obj(0))
    {{
        body({HallProps.EldestAsleep});
        set_comportement(comportement_0);
    }}
}}
void comportement_2()
{{
    if (4 == l_track())
    {{
        message({say(QueenLine.Shriek)});
        set_var_game({ShriekVar}, 1);
        set_dir_obj(0, MOVE_MANUAL);
        cinema_mode(0);
        set_var_cube({AgainSaid}, 1);
        set_track(label_1);
        set_comportement(comportement_1);
    }}
}}
";

    // ---- the plateau (scene 102): the shrine at the north end of the sand between the roads, its door facing south-east (ShrineBeta): the
    // exterior's camera looks north, so a door facing north would be hidden behind the shrine and him with it; facing east, it showed the
    // camera only its side (the user, 2026-12-18: "Fix the rough edges"); and the sand south of it is the track's minefield (six land
    // mines, RaceTrackScenes.AddMine, each going off within 900 of him) -- out of the door he walks east (ShrineFront), clear of it. Its
    // sign beside the door, on its east side; the door zone before the doorway, into the hall at the top of the stairs (in walking south
    // down them, and out walking east: glide_door); shut while he drives.
    // (the ground there 12,750 to 12,830, found in the engine: the shrine stands on it -- not dropped onto it, which had the engine shove
    // it 1,276 away at the scene's start; the door zone's foot under it)
    public const int ShrineGround = 12750;
    // (in through either door a little over the floor: he drops onto it, never put under its top)
    private const int Above = 64;
    public static int ShrineX => 26 * 512;
    public static int ShrineZ => 28 * 512 + 256;
    public const int ShrineBeta = 512;
    // a point of the shrine's own (x across its front, z out of it), where the turned shrine has it
    public static (int X, int Z) ShrineAt(double mx, double mz)
    {
        const double r = 0.70710678;   // (ShrineBeta's cosine and sine)
        return ((int)Math.Round(ShrineX + r * (mx + mz)), (int)Math.Round(ShrineZ + r * (mz - mx)));
    }

    // The door zones (x0, z0, x1, z1): Beacon Head's before the hall's doorway, the plateau's before the shrine's, the hall's own two
    // (its west doorway's, out to Beacon Head; its north one's at the top of the stairs, out to the plateau); and DoorLines, BEACON.TXT's
    // glide_door lines for them -- out of each exactly where he should be, facing out of the door he came through (RACEGLIDE.CPP: a
    // zone's own turn is a quarter turn, and the doors outside look half way). The outside doors' zones where he stops against them: a
    // box is never turned, and his own is some 250 each way -- the doorway's pillars funnel him to its threshold's middle, 70 or so out
    // of its line; the shrine's square box (720 each way) stops him at its corner, 1,370 out of its middle along the way out, and walking
    // in a little to one side of it, along its faces (found in the engine: zones a little short of those had him never reach them)
    private const int BeaconZoneHalf = 180, ShrineZoneHalf = 320;
    public static (int X0, int Z0, int X1, int Z1) BeaconZone
    {
        get { var c = BeaconDesign.HallDoorAt(200); return ((int)c.X - BeaconZoneHalf, (int)c.Y - BeaconZoneHalf, (int)c.X + BeaconZoneHalf, (int)c.Y + BeaconZoneHalf); }
    }
    public static (int X0, int Z0, int X1, int Z1) ShrineZone
    {
        get { var c = ShrineAt(0, 1100); return (c.X - ShrineZoneHalf, c.Z - ShrineZoneHalf, c.X + ShrineZoneHalf, c.Z + ShrineZoneHalf); }
    }
    public static (int X0, int Z0, int X1, int Z1) HallWestZone => (WestWallX * 512, WestDoorZ0 * 512, WestWallX * 512 + 511, WestDoorZ0 * 512 + 1023);
    public static (int X0, int Z0, int X1, int Z1) HallNorthZone => (NorthDoorX0 * 512, PassNorthZ * 512, NorthDoorX0 * 512 + 1023, PassNorthZ * 512 + 511);
    public static IEnumerable<string> DoorLines()
    {
        string Line(int scene, (int X0, int Z0, int X1, int Z1) z, (int X, int Y, int Z, int Beta) to) =>
            $"glide_door={scene} {z.X0} {z.Z0} {z.X1} {z.Z1} {to.X} {to.Y} {to.Z} {to.Beta}";
        yield return Line(BeaconScene, BeaconZone, (FromBeacon.X, FromBeacon.Y + Above, FromBeacon.Z, FromBeacon.Beta));
        yield return Line(Scene, HallWestZone, BeaconDesign.HallDoorFront);
        yield return Line(BeaconDesign.ShrineScene, ShrineZone, (FromShrine.X, FromShrine.Y + Above, FromShrine.Z, FromShrine.Beta));
        var s = BeaconDesign.ShrineFront;
        yield return Line(Scene, HallNorthZone, (s.X, s.Y + 20, s.Z, s.Beta));
    }
    private static byte[]? BuildPlateau(SceneStore store, int propEntity, int signLine, List<string> log)
    {
        var model = store.Load(BeaconDesign.ShrineScene);
        if (model.Zones.Any(z => z.Type == 0 && z.Num == Scene)) { log.Add($"The Hall of Queens left out: scene {BeaconDesign.ShrineScene} has a door into {Scene} already"); return null; }
        var zone = ShrineZone;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Scene, X0 = zone.X0, X1 = zone.X1, Z0 = zone.Z0, Z1 = zone.Z1, Y0 = ShrineGround - 300, Y1 = ShrineGround + 2500,
            Info = new[] { FromShrine.X - 180, FromShrine.Y - 300 + Above, FromShrine.Z - 180, 0, ShrineDoorId, 0, 0, 1 },
        });
        var s = Citadel.CitadelProps.Actor(HallProps.Shrine, ShrineX, ShrineGround, ShrineZ, ShrineBeta);
        s.Entity = propEntity; s.Life = new byte[] { 0 }; s.Track = new byte[] { 0 };
        var shrine = SceneOps.AddActor(model, s);
        var signAt = ShrineAt(1200, HallProps.ShrineDoorZ + 160);
        var g = Citadel.CitadelProps.Actor(HallProps.Sign, signAt.X, ShrineGround + 300, signAt.Z, ShrineBeta);
        g.Entity = propEntity; g.Life = new byte[] { 0 }; g.Track = new byte[] { 0 }; g.Flags |= FallsToGround;
        var sign = SceneOps.AddActor(model, g);
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The Hall of Queens left out: scene {BeaconDesign.ShrineScene} has no room for its shrine"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), BeaconDesign.ShrineScene);
        built.SetText(shrine, ScriptKind.Life, Still);
        built.SetText(shrine, ScriptKind.Track, Stop);
        built.SetText(sign, ScriptKind.Life, $@"void comportement_0()
{{
{CarGuard(ShrineDoorId)}    swif (1 == action())
    {{
        if ({SignReach} > distance(0))
        {{
            message({signLine});
        }}
    }}
}}
");
        built.SetText(sign, ScriptKind.Track, Stop);
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The Hall of Queens left out: scene {BeaconDesign.ShrineScene}: {e}")); return null; }
        log.Add($"The Hall of Queens' shrine: scene {BeaconDesign.ShrineScene}'s actors {shrine} (the shrine, at ({ShrineX}, {ShrineZ}), its door facing south-east) and {sign} (its sign); its door zone into scene {Scene} (x {zone.X0}-{zone.X1}, z {zone.Z0}-{zone.Z1})");
        return result.Record!;
    }
    // (a door shut while he drives, open on foot)
    private static string CarGuard(int id) => $@"    if ({Driving} == comportement_hero())
    {{
        set_change_cube({id}, 0);
    }}
    else
    {{
        set_change_cube({id}, 1);
    }}
";

    // ---- Beacon Head (scene 408): the door zone on the hall's doorway's threshold (he walks north-east into it, and comes in through the
    // west doorway walking east: glide_door); a helper of its own shutting it while he drives
    private static byte[]? BuildBeacon(SceneStore store, List<string> log)
    {
        var model = store.Load(BeaconScene);
        if (model.Zones.Any(z => z.Type == 0 && z.Num == Scene)) { log.Add($"The Hall of Queens left out: scene {BeaconScene} has a door into {Scene} already"); return null; }
        var (x0, z0, x1, z1) = BeaconZone;
        var middle = BeaconDesign.HallDoorAt(200);
        var ground = (int)BeaconDesign.GroundAt(middle.X, middle.Y);
        // (its foot well under the ground: in the corner of the beach and the slope the engine has him lower than the heights say, by
        // as much as 320 -- found in the engine)
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Scene, X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Y0 = ground - 800, Y1 = ground + 2500,
            Info = new[] { FromBeacon.X, FromBeacon.Y - 300 + Above, FromBeacon.Z - 180, 0, BeaconDoorId, 0, 0, 1 },
        });
        var helperAt = BeaconDesign.HallDoorAt(1100);
        var helper = SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper((int)helperAt.X, (int)BeaconDesign.GroundAt(helperAt.X, helperAt.Y), (int)helperAt.Y));
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The Hall of Queens left out: scene {BeaconScene} has no room for its door's helper"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), BeaconScene);
        built.SetText(helper, ScriptKind.Life, $"void comportement_0()\n{{\n{CarGuard(BeaconDoorId)}}}\n");
        built.SetText(helper, ScriptKind.Track, Stop);
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The Hall of Queens left out: scene {BeaconScene}: {e}")); return null; }
        log.Add($"The Hall of Queens' door on Beacon Head: scene {BeaconScene}'s zone x {x0}-{x1}, z {z0}-{z1} (the ground {ground}) into scene {Scene}; its helper actor {helper}");
        return result.Record!;
    }
}
