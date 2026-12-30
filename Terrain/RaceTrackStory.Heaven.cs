using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Heaven;

namespace LBAAssembler.Terrain;

// The Elevator Platform's lift and its two buttons, and the Wannies' end of it (the user's secret ideas: "Lift has two buttons up/down - up
// goes to hidden cloud area with God sat there", "Perhaps hidden dialogue that's only triggered if Twinsen tries to go back up again 'Up, or
// super up'", "'Looks like it doesn't work from here', 'A secret button, push it, who wouldn't'"; the user, 2026-12-12: "The super up button
// for the lift should only work when Twinsen has gone down to the island of the wannies and not actually from the elevator platform" -- the
// cloud: Heaven/HeavenIsland, scene 406):
//   - the platform (scene 120): Action at the lift's door (the game's own landing, its point 1, where its ride comes down -- the game's own
//     lift up to the Francos is never on in the story: chapter 6 alone, or game variable 160), on foot, the panel -- UP, DOWN, neither:
//       - UP: "Looks like it doesn't work from here." (and after that, "Nothing. It really doesn't work from here.");
//       - DOWN: once the race is won (the chapter past 8) down to the undergas, as the win takes him (Wannies Island, scene 98); before it,
//         the monkey monster's note taped over the button;
//     Its front doors, by the start line, are the way down too, as in the game: once the race is won he walks in and rides down (until
//     2026-12-27 they were on only for someone who had just ridden up -- "after going up to see God and back down Twinsen appears unable to
//     get back into the elevator to go down to the wannies", the user -- and their zone began at the game's floor, the build's being 380
//     lower there, its box cut down under the start straight: walked under, not into). Before it, Action there is the panel's too;
//   - the Wannies' hall at the lift's foot (scene 123, ElevatorFoot): its two buttons up (actors 14 and 15, the game's way back up -- kept
//     after the race is won: the game has them only with game variable 160, which no chapter of the story's sets): the first time "Hang on,
//     a secret button! Push it? Who wouldn't.", then every time "Up, or super up?" -- up: the game's ride; super up: the game's ride up the
//     shaft to the platform (HeavenIsland.HeavenVar 2), and on up from there in its cab without stopping: the game's ride to the Francos',
//     retold (its cab, actor 3, with Twinsen in it -- body 176 -- from point 11, ten seconds of its climb), into the cloud (HeavenVar 1:
//     restore_hero there). Twinsen's own life hides him for it (no_body and set_dir work on the actor whose script runs them: his,
//     comportement RideUp, switched to as he comes out of the game's ride);
//   - back from the cloud (its lift's DOWN): out at the platform's landing, facing west, by the cloud's own door zone (HeavenIsland).
internal static partial class RaceTrackStory
{
    private const int PlatformLanding = 1, PlatformCab = 3, CabClimbFrom = 11, CabBody = 176, NearPanel = 1500;
    // (the way into the cloud: a door zone -- a script's change_cube takes scenes up to 255 -- high over the sea in the cube's corner, out of
    // every car's reach; Twinsen's own life puts him on its corner when the cab's climb is done, the scene's variable CabUp)
    private const int CabUp = 60, UpDoorCorner = 1024, UpDoorY = 30000;
    // (the comportements added: Twinsen's, hidden for the ride and waiting; the cab's, the climb and the change into the cloud)
    private const int RideUp = 5, RideWait = 6, CabClimb = 4, CabArrive = 5;
    // (the panel's UP tried: the scene's variable)
    private const int PanelUpTried = 61;
    // (the front doors: the game's zone and its way down, both in the same place; how low they start now, under the floor there)
    private const int FrontDoors = 1, FrontDoorsSwitch = 1, FrontDoorsLow = 3400;
    // (the panel's post: off the landing, on the walkway by the lift's door)
    private const int PanelOffX = 150, PanelOffZ = -300;
    // (the Wannies' hall at the lift's foot: its two buttons up, actors 14 and 15 -- the game's; the secret button found: a game variable)
    private static readonly int[] HallButtons = { 14, 15 };
    internal const int HeavenButton = 355;
    // (the cab setting off up into the cloud: the game's own lift's start, sample 506 -- its lifts' clunk and hum, which the platform's
    // ride never played; the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add", the cloud's lift's sounds)
    private const int CabSetOffSample = 506;

    internal enum PanelLine { Ask, Up, Down, Neither, Taped, NoGo, StillNothing }
    internal static readonly string[][] PanelLines =
    {
        new[]
        {
            "The lift's panel: UP and DOWN.",
            "Le panneau de l'ascenseur : HAUT et BAS.",
            "Das Bedienfeld des Aufzugs: AUF und AB.",
            "El panel del ascensor: ARRIBA y ABAJO.",
            "Il pannello dell'ascensore: SU e GIÙ.",
            "O painel do elevador: CIMA e BAIXO.",
        },
        new[] { "Up", "Haut", "Auf", "Arriba", "Su", "Cima" },
        new[] { "Down", "Bas", "Ab", "Abajo", "Giù", "Baixo" },
        new[] { "Neither, thanks.", "Ni l'un ni l'autre, merci.", "Keins von beiden, danke.", "Ninguno, gracias.", "Nessuno dei due, grazie.", "Nenhum, obrigado." },
        new[]
        {
            "A note is taped over the DOWN button: \"RACE FIRST. -- M.\"",
            "Un mot est scotché sur le bouton BAS : « COURSE D'ABORD. -- M. »",
            "Über dem AB-Knopf klebt ein Zettel: „ERST RENNEN. -- M.“",
            "Hay una nota pegada sobre el botón ABAJO: «PRIMERO CARRERA. -- M.»",
            "Sul pulsante GIÙ è attaccato un biglietto: «PRIMA LA CORSA. -- M.»",
            "Há um bilhete colado no botão BAIXO: «PRIMEIRO A CORRIDA. -- M.»",
        },
        HeavenIsland.Lines[(int)HeavenIsland.Line.NoGo],
        HeavenIsland.Lines[(int)HeavenIsland.Line.StillNothing],
    };

    internal enum HallLine { SecretButton, UpOrSuperUp, Up, SuperUp }
    internal static readonly string[][] HallLines =
    {
        new[]
        {
            "Hang on, a secret button! Push it? Who wouldn't.",
            "Attends, un bouton secret ! Appuyer dessus ? Qui ne le ferait pas.",
            "Moment, ein geheimer Knopf! Draufdrücken? Wer würde das nicht.",
            "¡Un momento, un botón secreto! ¿Pulsarlo? ¿Quién no lo haría?",
            "Aspetta, un pulsante segreto! Premerlo? Chi non lo farebbe.",
            "Espera, um botão secreto! Carregar nele? Quem não carregaria.",
        },
        new[] { "Up, or super up?", "Haut, ou super haut ?", "Auf, oder super auf?", "¿Arriba, o superarriba?", "Su, o super su?", "Cima, ou super cima?" },
        new[] { "Up", "Haut", "Auf", "Arriba", "Su", "Cima" },
        new[] { "Super up", "Super haut", "Super auf", "Superarriba", "Super su", "Super cima" },
    };

    // ... into a built game folder on its own (ScriptRoundTrip's heaveninstall, for testing without a whole story build)
    internal static List<string> InstallHeavenLift(string gameDirectory)
    {
        var log = new List<string>();
        HeavenLift(gameDirectory, new SceneStore(SceneGame.Lba2, gameDirectory), log);
        return log;
    }

    // The platform's lift's panel (scene 120) and the hall's buttons at its foot (scene 123); called with the Elevator Platform's other beats
    // (ApplyElevator)
    private static void HeavenLift(string gameDirectory, SceneStore store, List<string> log)
    {
        var first = GroupB.AddLines(gameDirectory, ElevatorTexts, PanelLines, log, "the Elevator Platform lift's panel");
        int Say(PanelLine l) => first + (int)l;
        GroupB.EditScene(store, PlatformScene, log, "the lift's panel: UP doesn't work from here, DOWN to the undergas once the race is won; the cab on up into the cloud (scene " + HeavenIsland.Scene + ") after the Wannies' super up", model =>
        {
            if (model.TrackPoints.Count <= CabClimbFrom || model.Actors.Count <= PlatformCab || model.Actors[PlatformCab].Entity != 257)
            {
                log.Add("the Elevator Platform lift's panel left out: the game's lift (its cab, actor 3, entity 257; points 1 and 11) isn't there");
                return _ => { };
            }
            var landing = model.TrackPoints[PlatformLanding];
            var doors = 0;
            foreach (var z in model.Zones)
                if ((z.Type == 2 && z.Num == FrontDoors) || (z.Type == 0 && z.Num == WanniesArrival)) { z.Y0 = Math.Min(z.Y0, FrontDoorsLow); doors++; }
            if (doors != 2) log.Add($"WARNING: the Elevator Platform's lift's front doors: {doors} of the game's two zones there");
            // (the panel itself, modelled -- the cloud's things' entity, HeavenProps: its UP and DOWN lamps -- on the walkway beside the door)
            if (HeavenProps.PlatformPanelActor(gameDirectory, landing.X + PanelOffX, landing.Y, landing.Z + PanelOffZ, 0) is { } panelProp) SceneOps.AddActor(model, panelProp);
            // (the door zone into the cloud, and its corner's point: he comes out at the cloud's arrival, by its lift)
            var upPoint = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(UpDoorCorner, UpDoorY, UpDoorCorner));
            SceneOps.AddZone(model, new SceneZoneModel
            {
                Type = 0, Num = HeavenIsland.Scene, X0 = UpDoorCorner, X1 = UpDoorCorner + 511, Y0 = UpDoorY, Y1 = UpDoorY + 1000, Z0 = UpDoorCorner, Z1 = UpDoorCorner + 511,
                Info = new[] { HeavenIsland.ArrivalX, HeavenIsland.ArrivalY, HeavenIsland.ArrivalZ, 0, 0, 0, 0, 1 },
            });
            var panel = GroupB.Add(model, RaceTrackScenes.InvisibleHelper(landing.X, landing.Y, landing.Z), $@"void comportement_0()
{{
    if ({ElevatorChapter} < chapter() && {Driving} != comportement_hero())
    {{
        set_change_cube({FrontDoorsSwitch}, 1);
    }}
    else
    {{
        set_change_cube({FrontDoorsSwitch}, 0);
    }}
    swif (1 == action())
    {{
        if (({NearPanel} > distance(0) || {FrontDoors} == zone_obj(0)) && {Driving} != comportement_hero())
        {{
            add_choice({Say(PanelLine.Up)});
            add_choice({Say(PanelLine.Down)});
            add_choice({Say(PanelLine.Neither)});
            bulle(0);
            ask_choice({Say(PanelLine.Ask)});
            bulle(1);
            if ({Say(PanelLine.Up)} == choice())
            {{
                if (0 == var_cube({PanelUpTried}))
                {{
                    set_var_cube({PanelUpTried}, 1);
                    message_obj(0, {Say(PanelLine.NoGo)});
                }}
                else
                {{
                    message_obj(0, {Say(PanelLine.StillNothing)});
                }}
            }}
            else if ({Say(PanelLine.Down)} == choice())
            {{
                if ({ElevatorChapter} < chapter())
                {{
                    change_cube({WanniesArrival});
                }}
                else
                {{
                    bulle(0);
                    message({Say(PanelLine.Taped)});
                    bulle(1);
                }}
            }}
        }}
    }}
}}
");
            // (and at the wheel: RaceTrackStory.LiftCar.cs)
            var atWheel = LiftCarPlatform(model, landing, Say(PanelLine.Taped));
            return scripts =>
            {
                panel(scripts);
                atWheel(scripts);
                // (Twinsen's: out of the game's ride up from the Wannies (its comportement 3, his every frame on the platform after it) after
                // super up, hidden, still, the bars on, the cab sent on up with him in it)
                var hero = Loose(scripts.GetText(0, ScriptKind.Life), "void comportement_3()\n{", $@"void comportement_3()
{{
    if (2 == var_game({HeavenIsland.HeavenVar}))
    {{
        set_var_game({HeavenIsland.HeavenVar}, 0);
        set_comportement(comportement_{RideUp});
    }}").TrimEnd() + $@"

void comportement_{RideUp}()
{{
    save_hero();
    no_body();
    set_dir(NO_MOVE);
    cinema_mode(1);
    set_comportement_obj({PlatformCab}, comportement_{CabClimb});
    set_comportement(comportement_{RideWait});
}}

void comportement_{RideWait}()
{{
    if (1 == var_cube({CabUp}))
    {{
        set_var_cube({CabUp}, 0);
        beta({HeavenDesign.Arrival.Beta});
        pos_point({upPoint});
    }}
}}
";
                scripts.SetText(0, ScriptKind.Life, hero);
                // (the cab's: the game's climb -- its track's label 20, ten seconds -- then into the cloud)
                var cab = scripts.GetText(PlatformCab, ScriptKind.Life).TrimEnd() + $@"

void comportement_{CabClimb}()
{{
    pos_point({CabClimbFrom});
    beta(0);
    sample({CabSetOffSample});
    set_track(label_20);
    body({CabBody});
    cam_follow({PlatformCab});
    set_comportement(comportement_{CabArrive});
}}

void comportement_{CabArrive}()
{{
    if (21 == l_track())
    {{
        set_var_game({HeavenIsland.HeavenVar}, 1);
        set_var_cube({CabUp}, 1);
        set_comportement(comportement_{CabClimb + 2});
    }}
}}

void comportement_{CabClimb + 2}()
{{
}}
";
                scripts.SetText(PlatformCab, ScriptKind.Life, cab);
            };
        });

        // The hall at the lift's foot: its buttons up kept once the race is won, the secret button and super up at them
        var hall = GroupB.AddLines(gameDirectory, WanniesTexts, HallLines, log, "the Wannies' lift's super up");
        int Hall(HallLine l) => hall + (int)l;
        GroupB.EditScene(store, ElevatorFoot, log, "the lift's buttons up: kept after the race is won, \"Up, or super up?\" at them", _ => scripts =>
        {
            scripts.SetText(0, ScriptKind.Life, Loose(scripts.GetText(0, ScriptKind.Life), "else if (0 == var_game(160) || 8 > chapter())",
                $"else if (8 > chapter() || (0 == var_game(160) && {ElevatorChapter + 1} > chapter()))"));
            foreach (var button in HallButtons)
            {
                var text = scripts.GetText(button, ScriptKind.Life);
                if (!text.Contains("change_cube(98)")) throw new NotTheGames($"the hall's lift button (actor {button})");
                scripts.SetText(button, ScriptKind.Life, Loose(text, "void comportement_2()\n{\n    if (11 == l_track())\n    {", $@"void comportement_2()
{{
    if (11 == l_track())
    {{
        if ({ElevatorChapter} < chapter())
        {{
            if (0 == var_game({HeavenButton}))
            {{
                set_var_game({HeavenButton}, 1);
                message_obj(0, {Hall(HallLine.SecretButton)});
            }}
            add_choice({Hall(HallLine.Up)});
            add_choice({Hall(HallLine.SuperUp)});
            ask_choice_obj(0, {Hall(HallLine.UpOrSuperUp)});
            if ({Hall(HallLine.SuperUp)} == choice())
            {{
                set_var_game({HeavenIsland.HeavenVar}, 2);
            }}
        }}"));
            }
        });
        LiftCarHall(gameDirectory, store, log);
    }
}
