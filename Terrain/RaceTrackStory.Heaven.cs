using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Heaven;

namespace LBAAssembler.Terrain;

// The Elevator Platform's lift and its two buttons (the user's secret ideas: "Lift has two buttons up/down - up goes to hidden cloud area
// with God sat there" -- the cloud: Heaven/HeavenIsland, scene 406): Action at the lift's door (the game's own landing, scene 120's point 1,
// where its ride comes down -- the game's own lift up to the Francos is never on in the story: chapter 6 alone, or game variable 160), on
// foot, the panel -- UP, DOWN, neither:
//   - UP: the game's own ride up the shaft (its cab, actor 3, with Twinsen in it -- body 176 -- from point 11, ten seconds of its climb:
//     the game's ride to the Francos', retold), into the cloud (HeavenIsland.HeavenVar 1: restore_hero there). Twinsen's own life hides him
//     for it (no_body and set_dir work on the actor whose script runs them: his, comportement RideUp, switched to by the panel's helper);
//   - DOWN: once the race is won (the chapter past 8) down to the undergas, as the win takes him (Wannies Island, scene 98); before it, the
//     monkey monster's note taped over the button;
//   - back from the cloud (its lift's DOWN): out at the landing, facing west, by the cloud's own door zone (HeavenIsland).
internal static partial class RaceTrackStory
{
    private const int PlatformLanding = 1, PlatformCab = 3, CabClimbFrom = 11, CabBody = 176, NearPanel = 1500;
    // (the way into the cloud: a door zone -- a script's change_cube takes scenes up to 255 -- high over the sea in the cube's corner, out of
    // every car's reach; Twinsen's own life puts him on its corner when the cab's climb is done, the scene's variable CabUp)
    private const int CabUp = 60, UpDoorCorner = 1024, UpDoorY = 30000;
    // (the comportements added: Twinsen's, hidden for the ride and waiting; the cab's, the climb and the change into the cloud)
    private const int RideUp = 5, RideWait = 6, CabClimb = 4, CabArrive = 5;

    internal enum PanelLine { Ask, Up, Down, Neither, Taped }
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
    };

    // ... into a built game folder on its own (ScriptRoundTrip's heaveninstall, for testing without a whole story build)
    internal static List<string> InstallHeavenLift(string gameDirectory)
    {
        var log = new List<string>();
        HeavenLift(gameDirectory, new SceneStore(SceneGame.Lba2, gameDirectory), log);
        return log;
    }

    // The platform's lift's panel (scene 120); called with the Elevator Platform's other beats (ApplyElevator)
    private static void HeavenLift(string gameDirectory, SceneStore store, List<string> log)
    {
        var first = GroupB.AddLines(gameDirectory, ElevatorTexts, PanelLines, log, "the Elevator Platform lift's panel");
        int Say(PanelLine l) => first + (int)l;
        GroupB.EditScene(store, PlatformScene, log, "the lift's panel: UP to the cloud (scene " + HeavenIsland.Scene + "), DOWN to the undergas once the race is won", model =>
        {
            if (model.TrackPoints.Count <= CabClimbFrom || model.Actors.Count <= PlatformCab || model.Actors[PlatformCab].Entity != 257)
            {
                log.Add("the Elevator Platform lift's panel left out: the game's lift (its cab, actor 3, entity 257; points 1 and 11) isn't there");
                return _ => { };
            }
            var landing = model.TrackPoints[PlatformLanding];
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
    swif (1 == action())
    {{
        if ({NearPanel} > distance(0) && {Driving} != comportement_hero())
        {{
            add_choice({Say(PanelLine.Up)});
            add_choice({Say(PanelLine.Down)});
            add_choice({Say(PanelLine.Neither)});
            bulle(0);
            ask_choice({Say(PanelLine.Ask)});
            bulle(1);
            if ({Say(PanelLine.Up)} == choice())
            {{
                set_comportement_obj(0, comportement_{RideUp});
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
            return scripts =>
            {
                panel(scripts);
                // (Twinsen's: hidden, still, the bars on, the cab sent up with him in it)
                var hero = scripts.GetText(0, ScriptKind.Life).TrimEnd() + $@"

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
    }
}
