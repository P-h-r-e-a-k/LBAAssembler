using System;
using System.Collections.Generic;
using System.Linq;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.DottieCave;

// Dottie's caves' scenes: their things placed, their doors, their scripts.
//   - The grotto (183): Action before a valve turns it (Twinsen's own script, the game's distance_message: what he faces, near) -- once he
//     has read her painted note (382 at 16); before that he wonders in what order. The order kept in a scene variable (Step): Mild from 0,
//     Medium from 1, Strong from 2 opens the grate (DottieCave to CampOpen: the boiler's clunk, the grate swinging open on its hinge, its
//     tunnel's door to the camp switched on); any other turn hisses the boiler's steam and spins the open ones back shut (Step 0). Action
//     before the painted note with 382 at 15: his lead-in, 382 to 16, the note shown (RaceTrackStory.NoteGiven). Opened, the valves stand open and the
//     grate open on every visit.
//   - The camp (184): Action before the chest with the grate open (CampOpen): its lid lifts, his lead-in, the flask found (its square,
//     FlaskSlot, its item flag) full (FlaskDrinks to FlaskFull), DottieCave to ChestOpened, 382 to 17, the last note shown -- the chest
//     open and empty after; Action before the table, the gramophone, the stove, the bed or the poster: a line of his.
internal static partial class DottieCaves
{
    // scene variables: the valves' order so far; a turn's sounds and steam playing out (no Action meanwhile)
    private const int StepVar = 1, BusyVar = 2;
    // Action's reach before each thing (the game's distance_message)
    private const int ValveReach = 800, BoardReach = 1300, BoilerReach = 1000, GrateReach = 1400, ChestReach = 1000, TableReach = 1300, ThingReach = 1100;
    // the game's particle flow 62: a hundred pale grey-blue dots drifting slowly up (steam)
    private const int SteamFlow = 62;
    // (how fast a wheel turns: the engine's rotation speed, SRot; the grate's swing in steps of a tenth of a second)
    private const int WheelTurn = 500, GrateSteps = 8;

    public static IEnumerable<Placement> GrottoThings()
    {
        var p = GrottoPlan;
        for (var i = 0; i < Valves.Length; i++)
        {
            yield return new Placement(Kind.Prop, Valves[i].Generic, Valves[i].X, FloorY, ValveZ, 0, $"stand{i}");
            yield return new Placement(Kind.Prop, DottieCaveProps.Wheel, Valves[i].X, FloorY + DottieCaveProps.WheelY, ValveZ, 0, $"wheel{i}");
        }
        yield return new Placement(Kind.Backdrop, DottieCaveProps.NoteBoard, BoardAt.X, FloorY, BoardAt.Z, 0, "board");
        yield return new Placement(Kind.Prop, DottieCaveProps.Boiler, BoilerAt.X, FloorY, BoilerAt.Z, 0, "boiler");
        yield return new Placement(Kind.Prop, DottieCaveProps.DoorFrame, FrameAt.X, FloorY, FrameAt.Z, 0, "frame");
        yield return new Placement(Kind.Prop, DottieCaveProps.Grate, GrateHinge.X, FloorY, GrateHinge.Z, 0, "grate");
        // the lanterns: by the note, at the east side, by the causeway (each hung out into the cave)
        yield return new Placement(Kind.Prop, DottieCaveProps.Lantern, p.WestFace + 500, FloorY, 11500, 1024);
        yield return new Placement(Kind.Prop, DottieCaveProps.Lantern, p.EastEdge - 500, FloorY, 11300, 3072);
        yield return new Placement(Kind.Prop, DottieCaveProps.Lantern, 10700, FloorY, p.SouthEdge - 700, 2048);
        // her stores, the rock's own spires (tall ones only along the back wall: none between the camera and him)
        yield return new Placement(Kind.Prop, DottieCaveProps.Crates, p.EastEdge - 700, FloorY, 13600);
        yield return new Placement(Kind.Prop, DottieCaveProps.Barrel, p.EastEdge - 600, FloorY, 15200);
        yield return new Placement(Kind.Prop, DottieCaveProps.Barrel, p.WestFace + 800, FloorY, 12700);
        yield return new Placement(Kind.Prop, DottieCaveProps.SpireTall, p.WestFace + 450, FloorY, 14500);
        yield return new Placement(Kind.Prop, DottieCaveProps.SpireTall, p.WestFace + 500, FloorY, 16700, 1500);
        yield return new Placement(Kind.Prop, DottieCaveProps.SpireLow, 9300, FloorY, p.SouthEdge - 600);
        yield return new Placement(Kind.Prop, DottieCaveProps.SpireLow, 15900, FloorY, p.SouthEdge - 650, 900);
        yield return new Placement(Kind.Prop, DottieCaveProps.SpireLow, 14300, FloorY, 14500, 300);
    }

    public static IEnumerable<Placement> CampThings()
    {
        var p = CampPlan;
        yield return new Placement(Kind.Prop, DottieCaveProps.ChestClosed, ChestAt.X, FloorY, ChestAt.Z, 0, "chest");
        yield return new Placement(Kind.Prop, DottieCaveProps.Lantern, ChestAt.X - 1000, FloorY, p.NorthFace + 250, 0);
        yield return new Placement(Kind.Backdrop, DottieCaveProps.Bunting, ChestAt.X, FloorY, p.NorthFace);
        yield return new Placement(Kind.Backdrop, DottieCaveProps.Poster, 10500, FloorY, p.NorthFace, 0, "poster");
        yield return new Placement(Kind.Prop, DottieCaveProps.MapTable, TableAt.X, FloorY, TableAt.Z, 0, "table");
        yield return new Placement(Kind.Prop, DottieCaveProps.CampChair, TableAt.X + 200, FloorY, TableAt.Z + 950, 2048);
        yield return new Placement(Kind.Prop, DottieCaveProps.Gramophone, p.WestFace + 340, FloorY, 10800, 1024, "gramophone");
        yield return new Placement(Kind.Prop, DottieCaveProps.Stove, 16000, FloorY, p.NorthFace + 330, 0, "stove");
        yield return new Placement(Kind.Prop, DottieCaveProps.Cot, 15600, FloorY, 15300, 0, "cot");
        yield return new Placement(Kind.Prop, DottieCaveProps.Cans, p.WestFace + 800, FloorY, 15500);
        yield return new Placement(Kind.Prop, DottieCaveProps.Crates, p.EastEdge - 600, FloorY, 12200);
        yield return new Placement(Kind.Prop, DottieCaveProps.Barrel, p.EastEdge - 500, FloorY, 10600);
        yield return new Placement(Kind.Prop, DottieCaveProps.Lantern, p.EastEdge - 450, FloorY, 13800, 3072);
        yield return new Placement(Kind.Prop, DottieCaveProps.Lantern, p.WestFace + 400, FloorY, 13300, 1024);
        yield return new Placement(Kind.Prop, DottieCaveProps.SpireLow, p.WestFace + 450, FloorY, p.NorthFace + 450, 700);
    }

    // the things of a scene placed: (actor, placement), by tag
    private static List<(int Actor, Placement P)> Place(SceneModel model, IEnumerable<Placement> things, int propEntity, Dictionary<int, (string Life, string Track)> texts)
    {
        var placed = new List<(int, Placement)>();
        foreach (var p in things)
        {
            var a = Citadel.CitadelProps.Actor(p.Generic, p.X, p.Y, p.Z, p.Beta);
            a.Entity = propEntity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            if (p.Kind == Kind.Backdrop) a.Flags |= ObjBackground | NoPreClip;
            var actor = SceneOps.AddActor(model, a);
            placed.Add((actor, p));
            texts[actor] = (Still, Stop);
        }
        return placed;
    }

    private static byte[]? Finish(SceneModel model, int scene, Dictionary<int, (string Life, string Track)> texts, string what, List<string> log)
    {
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"Dottie's caves left out: {what} has {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"Dottie's caves left out: {what}: {e}")); return null; }
        log.Add($"Dottie's {what}: scene {scene}, {model.Actors.Count} actors, {model.TrackPoints.Count} points");
        return result.Record!;
    }

    // ---- the valve grotto
    private static byte[]? BuildGrotto(SceneStore store, SceneModel old, int propEntity, DottieCaveSounds.Made sounds, Func<Line, int> say, List<string> log)
    {
        var p = GrottoPlan;
        var model = old.Clone();
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        // (actor 1 the engine's penguin's slot, killed at every load: a placeholder; then an invisible helper -- the scene's clock, its
        // track the pause before Twinsen speaks)
        texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(p.PassMidX, FloorY, p.SouthEdge - 600))] = (Still, Stop);
        var helperActor = RaceTrackScenes.InvisibleHelper(p.PassMidX, FloorY, p.SouthEdge - 600);
        helperActor.Move = 3;
        var helper = SceneOps.AddActor(model, helperActor);
        texts[helper] = (Still, $"label(0);\nstop();\nlabel(1);\nwait_nb_dizieme(14);\nlabel(2);\nstop();\n");
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (p.PassMidX, FloorY, IsletDoorInfo[2] - 300, 2048);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        int Point(int x, int y, int z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, y, z));
        Point(p.PassMidX, FloorY, p.SouthEdge);   // (point 0 unused: a goto to it never arrives)

        // the doors: out down the causeway to the islet, always; north through the tunnel to the camp, once the grate is open (its switch)
        model.Zones.Add(new SceneZoneModel { Type = 0, Num = Islet, X0 = p.PassX0 * 512, X1 = (p.PassX1 + 1) * 512 - 1, Z0 = GrottoOutZ0, Z1 = GrottoOutZ0 + 511, Y0 = FloorY - 300, Y1 = FloorY + 1500, Info = GrottoOutInfo.ToArray() });
        model.Zones.Add(new SceneZoneModel { Type = 0, Num = Camp, X0 = p.GapX0 * 512, X1 = (p.GapX1 + 1) * 512 - 1, Z0 = TunnelDoorZ0, Z1 = TunnelDoorZ1, Y0 = FloorY - 300, Y1 = FloorY + 1500, Info = TunnelDoorInfo.ToArray() });

        var placed = Place(model, GrottoThings(), propEntity, texts);
        int Tagged(string tag) => placed.First(t => t.P.Tag == tag).Actor;
        var wheels = Enumerable.Range(0, Valves.Length).Select(i => Tagged($"wheel{i}")).ToArray();
        int board = Tagged("board"), boiler = Tagged("boiler"), grate = Tagged("grate");
        var sample = (int s) => s >= 0 ? $"sample({s});\n" : "";

        // the wheels: turned by the track (a half turn open, back shut, a twist and back for a wrong one); open on every visit once solved
        string Opened(string then) => $"void comportement_0()\n{{\n    if ({CampOpen} <= var_game({DottieCave}))\n    {{\n{then}    }}\n    set_comportement(comportement_1);\n}}\n\nvoid comportement_1()\n{{\n}}\n";
        foreach (var w in wheels)
        {
            model.Actors[w].Move = 3; model.Actors[w].SRot = WheelTurn;
            texts[w] = (Opened("        beta(2048);\n"),
                $"label(0);\nstop();\nlabel(1);\n{sample(sounds.Squeak)}angle(1024);\nangle(2048);\nlabel(5);\nstop();\n" +
                $"label(2);\nangle(1024);\nangle(0);\nlabel(6);\nstop();\nlabel(3);\n{sample(sounds.Squeak)}angle(768);\nangle(0);\nlabel(7);\nstop();\n");
        }
        // the grate: swung open on its hinge (turned to 3072: open along the doorway's west side, into the cave), then its box the open
        // one's (GrateOpen). Swung in steps (beta, a tenth of a second each): turned by angle() it stopped part way round from 0 down to
        // 3072 in the tests, its closed box still across the doorway
        model.Actors[grate].Move = 3;
        var swing = string.Concat(Enumerable.Range(1, GrateSteps).Select(k => $"beta({(4096 - 1024 * k / GrateSteps) & 4095});\nwait_nb_dizieme(1);\n"));
        texts[grate] = ($"void comportement_0()\n{{\n    if ({CampOpen} <= var_game({DottieCave}))\n    {{\n        body({DottieCaveProps.GrateOpen});\n        beta(3072);\n    }}\n    set_comportement(comportement_1);\n}}\n\nvoid comportement_1()\n{{\n}}\n",
            $"label(0);\nstop();\nlabel(1);\nwait_nb_dizieme(6);\n{sample(sounds.Creak)}{swing}body({DottieCaveProps.GrateOpen});\nlabel(2);\nstop();\n");
        // the boiler: its clunk and a puff off its knob (label 1: the right order), its steam hissing out at the valves (label 2: a wrong one)
        var knob = Point(BoilerAt.X, FloorY + 1650, BoilerAt.Z);
        var pipeEnd = Point(BoilerAt.X + 700, FloorY + 1750, BoilerAt.Z - 150);
        var valveSteam = Valves.Select(v => Point(v.X, FloorY + 500, ValveZ + 150)).ToArray();
        model.Actors[boiler].Move = 3;
        texts[boiler] = ($"void comportement_0()\n{{\n    swif (3 == l_track())\n    {{\n        flow_point({knob}, {SteamFlow});\n        flow_point({pipeEnd}, {SteamFlow});\n    }}\n" +
                         $"    swif (4 == l_track())\n    {{\n{string.Concat(valveSteam.Select(v => $"        flow_point({v}, {SteamFlow});\n"))}        flow_point({knob}, {SteamFlow});\n    }}\n}}\n",
            $"label(0);\nstop();\nlabel(1);\n{sample(sounds.Clunk)}wait_nb_dizieme(2);\nlabel(3);\nwait_nb_dizieme(10);\nlabel(5);\nstop();\n" +
            $"label(2);\n{sample(sounds.Hiss)}label(4);\nwait_nb_dizieme(8);\nlabel(6);\nstop();\n");

        // Twinsen's own script: the valves, the note, the grate, the boiler
        string Valve(int i)
        {
            var turn = i == Valves.Length - 1
                ? $"                    set_var_cube({StepVar}, {i + 1});\n                    set_var_game({DottieCave}, {CampOpen});\n                    set_track_obj({wheels[i]}, label_1);\n" +
                  $"                    set_track_obj({boiler}, label_1);\n                    set_track_obj({grate}, label_1);\n                    set_var_cube({BusyVar}, 1);\n                    set_track_obj({helper}, label_1);\n                    set_comportement(comportement_2);\n"
                : $"                    set_var_cube({StepVar}, {i + 1});\n                    set_track_obj({wheels[i]}, label_1);\n";
            return $@"            if ({CampOpen} <= var_game({DottieCave}))
            {{
                message({say(Line.ValvesDone)});
            }}
            else
            {{
                if (16 > var_game({HuntNotes}))
                {{
                    message({say(Line.ValveWhichOrder)});
                }}
                else
                {{
                    if ({i} == var_cube({StepVar}))
                    {{
{turn}                    }}
                    else
                    {{
                        set_var_cube({StepVar}, 0);
{string.Concat(wheels.Select(w => $"                        set_track_obj({w}, label_2);\n"))}                        set_track_obj({wheels[i]}, label_3);
                        set_track_obj({boiler}, label_2);
                        set_var_cube({BusyVar}, 1);
                        set_track_obj({helper}, label_1);
                        set_comportement(comportement_3);
                    }}
                }}
            }}
";
        }
        var heroLife = $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({CampOpen} <= var_game({DottieCave}))
    {{
        set_change_cube({CampSwitch}, 1);
    }}
    else
    {{
        set_change_cube({CampSwitch}, 0);
    }}
    swif (1 == action())
    {{
        if (0 == var_cube({BusyVar}))
        {{
            if ({ValveReach} > distance_message({wheels[0]}))
            {{
{Valve(0)}            }}
            else if ({ValveReach} > distance_message({wheels[1]}))
            {{
{Valve(1)}            }}
            else if ({ValveReach} > distance_message({wheels[2]}))
            {{
{Valve(2)}            }}
            else if ({BoardReach} > distance_message({board}))
            {{
                if (15 == var_game({HuntNotes}) && 1 <= var_game({DottieCave}))
                {{
                    message({say(Line.WallLead)});
                    {RaceTrackStory.NoteGiven(16)}
                }}
                else
                {{
                    message({say(Line.WallAgain)});
                }}
            }}
            else if ({BoilerReach} > distance_message({boiler}))
            {{
                message({say(Line.Boiler)});
            }}
            else if ({GrateReach} > distance_message({grate}))
            {{
                if ({CampOpen} > var_game({DottieCave}))
                {{
                    message({say(Line.GrateShut)});
                }}
            }}
        }}
    }}
}}

void comportement_2()
{{
    if (2 == l_track_obj({helper}))
    {{
        message({say(Line.Opened)});
        set_var_cube({BusyVar}, 0);
        set_comportement(comportement_1);
    }}
}}

void comportement_3()
{{
    if (2 == l_track_obj({helper}))
    {{
        message({say(Line.Wrong)});
        set_var_cube({BusyVar}, 0);
        set_comportement(comportement_1);
    }}
}}
";
        texts[0] = (heroLife, Stop);
        return Finish(model, Grotto, texts, "valve grotto", log);
    }

    // ---- Dottie's camp
    private static byte[]? BuildCamp(SceneStore store, SceneModel old, int propEntity, DottieCaveSounds.Made sounds, Func<Line, int> say, List<string> log)
    {
        var p = CampPlan;
        var model = old.Clone();
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        // (actor 1 the engine's penguin's slot, killed at every load: a placeholder)
        var helper = SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(p.PassMidX, FloorY, p.SouthEdge - 600));
        texts[helper] = (Still, Stop);
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (p.PassMidX, FloorY, TunnelDoorInfo[2] + 500, 2048);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(p.PassMidX, FloorY, p.SouthEdge));   // (point 0 unused)

        // the way out, back to the grotto: always
        model.Zones.Add(new SceneZoneModel { Type = 0, Num = Grotto, X0 = p.PassX0 * 512, X1 = (p.PassX1 + 1) * 512 - 1, Z0 = CampOutZ0, Z1 = CampOutZ0 + 511, Y0 = FloorY - 300, Y1 = FloorY + 1500, Info = CampOutInfo.ToArray() });

        var placed = Place(model, CampThings(), propEntity, texts);
        int Tagged(string tag) => placed.First(t => t.P.Tag == tag).Actor;
        int chest = Tagged("chest"), table = Tagged("table"), gramophone = Tagged("gramophone"), stove = Tagged("stove"), cot = Tagged("cot"), poster = Tagged("poster");
        var sample = (int s) => s >= 0 ? $"sample({s});\n" : "";
        // the chest: its lid lifts (its bodies in turn); open on every visit after
        model.Actors[chest].Move = 3;
        texts[chest] = ($"void comportement_0()\n{{\n    if ({ChestOpened} <= var_game({DottieCave}))\n    {{\n        body({DottieCaveProps.ChestOpen});\n    }}\n    set_comportement(comportement_1);\n}}\n\nvoid comportement_1()\n{{\n}}\n",
            $"label(0);\nstop();\nlabel(1);\n{sample(sounds.Creak)}body({DottieCaveProps.ChestHalf});\nwait_nb_dizieme(4);\nbody({DottieCaveProps.ChestOpen});\nwait_nb_dizieme(5);\nlabel(2);\nstop();\n");

        var heroLife = $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({ChestReach} > distance_message({chest}))
        {{
            if ({CampOpen} == var_game({DottieCave}))
            {{
                set_track_obj({chest}, label_1);
                set_comportement(comportement_2);
            }}
            else
            {{
                if ({ChestOpened} <= var_game({DottieCave}))
                {{
                    message({say(Line.ChestEmpty)});
                }}
                else
                {{
                    message({say(Line.ChestStuck)});
                }}
            }}
        }}
        else if ({TableReach} > distance_message({table}))
        {{
            message({say(Line.MapTable)});
        }}
        else if ({ThingReach} > distance_message({gramophone}))
        {{
            message({say(Line.Gramophone)});
        }}
        else if ({ThingReach} > distance_message({stove}))
        {{
            message({say(Line.Stove)});
        }}
        else if ({ThingReach} > distance_message({cot}))
        {{
            message({say(Line.Cot)});
        }}
        else if ({TableReach} > distance_message({poster}))
        {{
            message({say(Line.Poster)});
        }}
    }}
}}

void comportement_2()
{{
    if (2 == l_track_obj({chest}))
    {{
        message({say(Line.ChestLead)});
        found_object({FlaskSlot});
        set_var_game({FlaskSlot}, 1);
        set_var_game({FlaskDrinks}, {FlaskFull});
        set_var_game({DottieCave}, {ChestOpened});
        {RaceTrackStory.NoteGiven(17)}
        set_comportement(comportement_1);
    }}
}}
";
        texts[0] = (heroLife, Stop);
        return Finish(model, Camp, texts, "camp", log);
    }
}
