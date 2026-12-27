using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The hovercraft hire on the Desert's beach (the user, 2026-11-20: "Let's add a hovercraft hire area at Twinsen's current location in-game.
// The hovercraft's will be at the shore edge near him. We should have an NPC there for Twinsen to hire from, let's charge 10 kashes";
// "Twinsen hiring the hovercraft should allow Twinsen to drive the hovercraft around in the sea. Twinsen should be able to use it to reach
// both the island across from the hacienda and the area where we've put the racers tomb"): scene 70 (cube (10,8)), on the sand between the
// track and the sea where the user stood (4746, 11896):
//   - the hire man (the Desert's beach man, scene 71's entity 177), and two hovercraft parked at the sand's edge (LBA1's hydroglider:
//     RaceTrackCharacterCars.InstallHovercraft, the racer's entity's body HovercraftGeneric);
//   - Action by him: "Fancy a hovercraft?" -- ten kashes, yes or no; paid, HireVar 1: the engine (RACEMOD.CPP hovercraft=) puts Twinsen in
//     his car at the water's edge (HireAt), the car the hovercraft, held on the sea and not drowned, his own car kept; given back on foot
//     within HireReach of there (or off the island), his own car where it was, and HireVar 0. The sea all round: the island across from the
//     hacienda are driven to and walked onto, and Kash's sea cave driven into -- on its water and up a ramp onto its ledge (SeaCaveRamp).
//   - (2026-12-14, the user: "For Twinsen's racing helmet let's have a water based time trial using the hydroglider and if Twinsen sets a new
//     fastest time on the time trial the hydroglider owner tells him about the cave and that there's the helmet in there") his buoy course
//     too, free (HydroCourse): asked with the hire -- "Run the buoy course", a hire or no -- he says the rules and whose record it is, and
//     Twinsen is put in a hydroglider at the hire point as for a hire, the run armed (HydroCourse.TrialVar 1; the engine's hydro_trial=).
//     The run over, its time and "New record!" or "The record stands" a moment on the screen, and the man calls the result from the beach
//     (his lines let through while Twinsen drives -- the hydroglider runs on, nobody holds it): Kash's record beaten, the legend of Kash
//     (HireKash -- no longer told at once to a helmet seeker, only his hint that the record is the way to it) and where the tomb is; his
//     own record beaten, his praise; not beaten, his encouragement, and the run armed again at once. Asked later, the record beaten and the
//     helmet still on the tomb, he says where the tomb is first.
//   - (2026-12-18, the user: "instead of allowing Twinsen to hire a hydroglider, let's first force Twinsen to drive the course. Let's have
//     the attendant ask him to test the course for him and to beat a time originally set by kash - similar to the current line, then as
//     now after Twinsen beats the time tell Twinsen about the cave. If Twinsen subsequently needs a hydroglider he may hire one, but only
//     after he's beaten the course") the course first: Kash's record standing, Action by him asks Twinsen to test it -- no choice, no hire
//     -- the rules and whose record it is the first time (HydroCourse.TestAskedVar), a word after, and Twinsen put in a hydroglider for
//     the run each time. The record beaten, his three choices as before: the course, a hire, no.
internal static partial class RaceTrackStory
{
    public const int HireVar = 275;
    private const int HireScene = 70, HireManFrom = 71, HireManEntity = 177, HirePrice = 10, HireReach = 2500, HireSeaY = 0;
    private static readonly (int X, int Y, int Z, int Beta) HireManAt = (5770, 170, 9848, 3584);
    // (the two along the shore's edge, well apart and clear of the hire point -- they stood 800 apart, one in the other: the user,
    // 2026-11-22, "the two hydroglyders at the hire point appear on top of each other, let's have them separated")
    private static readonly (int X, int Y, int Z, int Beta)[] ParkedHovercraft = { (6600, 90, 8000, 1536), (8800, 150, 10500, 1400) };
    // Kash's sea cave, behind the door on the sea north of the hire: driven into (drive_in=), the game's own way in -- its turtle raft,
    // Twinsen aboard ("on the raft", game variable 143) -- never called, so the raft goes as the game's own script has it
    private const int SeaCave = 113;
    // (and in the cave, the hovercraft drawn by a stand-in of its own entity, marked to be walked over -- where he drives it or where it's
    // parked: RACEMOD.CPP HoverRaftFrame. Placed at the raft's own place, actor 2's, till the engine moves it)
    private const int CaveRaft = 2;
    // (the room's own car: the island's car actor -- scene 64's, entity 152 -- on the ledge at the ramp's head, facing it; its life the game's
    // car's, less its getting in by standing on it: in by Action, out by Action, and the engine's init_buggy to keep it there)
    internal const int CarFrom = 64, CarEntity = 152;
    private static readonly (int X, int Y, int Z, int Beta) CaveCarAt = (4864, 768, 11776, 0);
    internal const string CaveCarLife = @"void comportement_0()
{
    init_buggy(0);
    if (12 == comportement_hero())
    {
        set_comportement(comportement_2);
    }
    else
    {
        set_comportement(comportement_1);
    }
}

void comportement_1()
{
    if (12 == comportement_hero())
    {
        set_var_cube(30, 1);
        set_comportement(comportement_2);
    }
    if (1 == action())
    {
        if (768 > angle_obj(0) && 1500 > distance(0))
        {
            set_var_cube(30, 1);
            set_dir_obj(0, MOVE_BUGGY_MANUAL);
            set_comportement(comportement_2);
        }
    }
}

void comportement_2()
{
    if (0 != var_cube(30))
    {
        if (0 == action())
        {
            set_var_cube(30, 0);
        }
    }
    else if (2 == action())
    {
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_1);
    }
    if (12 != comportement_hero())
    {
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_1);
    }
}
";
    // The hire scene's cube, (10, 8): its people and things seen from the cubes round it in world units (RACEMOD.CPP far_actor=)
    private const int HireCubeX = 10 * 32768, HireCubeZ = 8 * 32768;
    private static readonly (int X, int Z, int Beta) HireAt = (8074, 8824, 1536);

    // The story file's line (RACEMOD.CPP hovercraft=): the variable, the Desert (island 2), the racer's entity's bodies -- him in it, nobody in
    // it -- and its driving animation (generic 1), the sea's height, where the hire starts and how near it he gives it back
    internal static string HovercraftLine =>
        $"hovercraft={HireVar} {RaceTrackIsland.Desert.IslandByte} {RaceTrackBaldinoCar.RacerEntity} {RaceTrackCharacterCars.HovercraftDriveGeneric} {RaceTrackCharacterCars.HovercraftGeneric} 1 " +
        $"{HireSeaY} {HireScene} {HireAt.X} {HireAt.Z} {HireAt.Beta} {HireReach}\n" +
        // (the hire man standing, and the two hovercraft, from round the hire scene -- the user, 2026-11-22: "We need to make sure the
        // hydroglyder hire scene the actors are visible from neighbouring squares")
        $"far_actor={RaceTrackIsland.Desert.IslandByte} {HireScene} {HireManEntity} 0 0 {HireCubeX + HireManAt.X} {HireManAt.Y} {HireCubeZ + HireManAt.Z} {HireManAt.Beta}\n" +
        string.Concat(ParkedHovercraft.Select(h =>
            $"far_actor={RaceTrackIsland.Desert.IslandByte} {HireScene} {RaceTrackBaldinoCar.RacerEntity} {RaceTrackCharacterCars.HovercraftGeneric} -1 {HireCubeX + h.X} {h.Y} {HireCubeZ + h.Z} {h.Beta}\n")) +
        // (the man's buoy course: its trial, its gates -- RACEMOD.CPP hydro_trial=, hydro_gate=; HydroCourse)
        HydroCourse.Lines(RaceTrackIsland.Desert.IslandByte, HireScene, HireCubeX / IslandFile.CubeSize, HireCubeZ / IslandFile.CubeSize);

    private static void HovercraftHire(IslandBeatsA b, Func<DesertLine, int> say, int hydroFirst, string desert)
    {
        int Hydro(HydroLine line) => hydroFirst + (int)line;
        if (!b.Store.SceneExists(HireScene)) { b.Log.Add($"the hovercraft hire left out: no scene {HireScene}"); return; }
        var man = CopyOf(b.Originals, HireManFrom, HireManEntity);
        var racer = b.Store.Load(RaceTrackScenes.RacerScene).Actors.Skip(1).FirstOrDefault(a => a.Entity == RaceTrackScenes.RacerEntity && a.Body >= 0)
                    ?? b.Originals.Load(RaceTrackScenes.RacerScene).Actors.Skip(1).FirstOrDefault(a => a.Entity == RaceTrackScenes.RacerEntity);
        if (man is null) { b.Log.Add($"the hovercraft hire left out: no beach man (entity {HireManEntity}) in scene {HireManFrom}"); return; }
        int yes = say(DesertLine.HireYes), no = say(DesertLine.HireNo);
        b.Edit(HireScene, $"the hovercraft hire on the beach: its man, two hovercraft at the sand's edge, ten kashes a hire (variable {HireVar}), his buoy course free (variables {HydroCourse.TrialVar}, {HydroCourse.BestVar}; texts {hydroFirst}-{hydroFirst + HydroLines.Length - 1})", model =>
        {
            var edits = new List<Action<SceneScripts>>();
            (man.X, man.Y, man.Z, man.Beta) = HireManAt;
            man.Move = 0;
            var gear = $"{Citadel.CitadelOveralls.GearBoth} > var_game({Citadel.CitadelOveralls.GlovesSlot})";
            const int T = HydroCourse.TrialVar, Best = HydroCourse.BestVar;
            edits.Add(IslandBeatsA.Add(model, man, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({HydroCourse.Slow} <= var_game({T}) && {HydroCourse.OwnBeaten} >= var_game({T}))
    {{
        if ({HydroCourse.KashBeaten} == var_game({T}))
        {{
            message({Hydro(HydroLine.TrialBeaten)});
            message({say(DesertLine.HireKash)});
            if ({gear})
            {{
                message({Hydro(HydroLine.TrialCave)});
                message_obj(0, {Hydro(HydroLine.TwinsenThanks)});
            }}
            else
            {{
                message({Hydro(HydroLine.TrialWorthy)});
            }}
            set_var_game({T}, {HydroCourse.Told});
        }}
        else if ({HydroCourse.OwnBeaten} == var_game({T}))
        {{
            message({Hydro(HydroLine.TrialOwnBest)});
            set_var_game({T}, {HydroCourse.Told});
        }}
        else
        {{
            message({Hydro(HydroLine.TrialSlow)});
            message_obj(0, {Hydro(HydroLine.TwinsenAgain)});
            set_var_game({T}, {HydroCourse.Asked});
        }}
    }}
    swif (1 == action())
    {{
        if (1500 > distance(0) && {Driving} != comportement_hero())
        {{
            {HuntHydro()}if (2 == var_game({HireVar}))
            {{
                message({say(DesertLine.HireOut)});
            }}
            else if (0 == var_game({Best}))
            {{
                if ({HelmetTrail})
                {{
                    message({Hydro(HydroLine.TrialHint)});
                }}
                if (0 == var_game({HydroCourse.TestAskedVar}))
                {{
                    message({Hydro(HydroLine.TrialTest)});
                    message({Hydro(HydroLine.TrialRules)});
                    message({Hydro(HydroLine.TrialKash)});
                    message_obj(0, {Hydro(HydroLine.TwinsenReady)});
                    set_var_game({HydroCourse.TestAskedVar}, 1);
                }}
                else
                {{
                    message({Hydro(HydroLine.TrialAgain)});
                }}
                set_var_game({HireVar}, 1);
                set_var_game({T}, {HydroCourse.Asked});
            }}
            else
            {{
                if ({gear})
                {{
                    message({Hydro(HydroLine.TrialCave)});
                }}
                message({say(DesertLine.HireAsk)});
                add_choice({Hydro(HydroLine.ChoiceTrial)});
                add_choice({yes});
                add_choice({no});
                ask_choice({Hydro(HydroLine.TrialChoose)});
                if ({Hydro(HydroLine.ChoiceTrial)} == choice())
                {{
                    message({Hydro(HydroLine.TrialRules)});
                    message({Hydro(HydroLine.TrialOwnRecord)});
                    set_var_game({HireVar}, 1);
                    set_var_game({T}, {HydroCourse.Asked});
                }}
                else if ({yes} == choice())
                {{
                    if ({HirePrice} <= nb_gold_pieces())
                    {{
                        give_gold_pieces({HirePrice});
                        message({say(DesertLine.HireGo)});
                        set_var_game({HireVar}, 1);
                    }}
                    else
                    {{
                        message({say(DesertLine.HireNoMoney)});
                    }}
                }}
                else
                {{
                    message({say(DesertLine.HireLater)});
                }}
            }}
        }}
    }}
}}
"));
            if (racer is not null)
                foreach (var (x, y, z, beta) in ParkedHovercraft)
                {
                    var boat = racer.Clone();
                    (boat.X, boat.Y, boat.Z, boat.Beta) = (x, y, z, beta);
                    boat.Body = RaceTrackCharacterCars.HovercraftGeneric;
                    boat.Flags &= ~1u; boat.Move = 0;
                    edits.Add(IslandBeatsA.Add(model, boat, "void comportement_0()\n{\n}\n"));
                }
            return scripts => { foreach (var e in edits) e(scripts); };
        });
        // the cave driven into (the user, 2026-11-24: "We need to stop the scripting, have Twinsen back in the hydroglyder, and let's add a
        // small slope that Twinsen can use to park on land"): the hovercraft through its door and on its water (drive_in=, RACEMOD.CPP), up
        // the ramp onto the ledge (SeaCaveRamp) -- the turtle raft never called (no hover_door_var=; it goes, OnTheRaft 0, as the game's own
        // script has it). The hovercraft's stand-in, drawn where he drives it or where it's parked (RACEMOD.CPP HoverRaftFrame), and the
        // room's own car -- the island's car actor's (scene 64's, entity 152), parked on the ledge -- so that out of it there it stays,
        // and in again by it (BUGGY.CPP LeaveBuggy, InitBuggy)
        var islandCar = b.Store.SceneExists(CarFrom) ? b.Store.Load(CarFrom).Actors.FirstOrDefault(a => a.Entity == CarEntity) : null;
        if (racer is not null && b.Store.SceneExists(SeaCave))
            b.Edit(SeaCave, "Kash's sea cave: the hovercraft driven in, its stand-in and the room's own car on the ledge (RACEMOD.CPP drive_in=, HoverRaftFrame)", model =>
            {
                var raft = model.Actors.ElementAtOrDefault(CaveRaft);
                if (raft is null) { b.Log.Add($"the sea cave's hovercraft left out: no raft (actor {CaveRaft}) in scene {SeaCave}"); return _ => { }; }
                var boat = racer.Clone();
                (boat.X, boat.Y, boat.Z, boat.Beta) = (raft.X, raft.Y, raft.Z, raft.Beta);
                boat.Body = RaceTrackCharacterCars.HovercraftGeneric;
                boat.Flags = 0x1000 | 0x200;   // (no shadow; hidden -- the engine shows it)
                boat.Move = 0;
                boat.Armor = WalkOverArmour;   // (walked over, nothing stopped by it: RACEMOD.CPP RaceMod_NoCollide)
                var edits = new List<Action<SceneScripts>> { IslandBeatsA.Add(model, boat, "void comportement_0()\n{\n}\n") };
                if (islandCar is null) b.Log.Add($"the sea cave's own car left out: no car (entity {CarEntity}) in scene {CarFrom}");
                else
                {
                    var car = islandCar.Clone();
                    (car.X, car.Y, car.Z, car.Beta) = CaveCarAt;
                    edits.Add(IslandBeatsA.Add(model, car, CaveCarLife));
                }
                return scripts => { foreach (var e in edits) e(scripts); };
            });
    }

    // ---- the buoy course's lines (HydroCourse): the hire man's, Twinsen's answers and his choice -- texts of the Desert's file, in all six
    // languages (GroupB.AddLines)
    private enum HydroLine
    {
        TrialHint, TrialChoose, ChoiceTrial, TrialRules, TrialKash, TwinsenReady, TrialOwnRecord, TrialSlow, TwinsenAgain, TrialBeaten, TrialCave,
        TwinsenThanks, TrialWorthy, TrialOwnBest, TrialTest, TrialAgain,
    }
    private static readonly string[][] HydroLines =
    {
        // (asking after a helmet, Kash's record unbeaten: his hint -- the record is the way to it)
        new[]
        {
            "A racing helmet, eh? I know where the finest one on Twinsun lies. But I'll only tell a pilot who beats Kash's record round my buoys.",
            "Un casque de course, hein ? Je sais où repose le plus beau de tout Twinsun. Mais je ne le dirai qu'au pilote qui battra le record de Kash autour de mes bouées.",
            "Ein Rennhelm, was? Ich weiß, wo der schönste von ganz Twinsun liegt. Aber das verrate ich nur einem Fahrer, der Kashs Rekord um meine Bojen schlägt.",
            "Un casco de carreras, ¿eh? Sé dónde está el mejor de todo Twinsun. Pero solo se lo diré al piloto que bata el récord de Kash alrededor de mis boyas.",
            "Un casco da corsa, eh? So dove si trova il più bello di tutto Twinsun. Ma lo dirò solo al pilota che batterà il record di Kash intorno alle mie boe.",
            "Um capacete de corrida, hã? Eu sei onde está o melhor de todo o Twinsun. Mas só o digo ao piloto que bater o recorde do Kash à volta das minhas boias.",
        },
        // (the question the three answers go with: the course, a hire, no)
        new[]
        {
            "A hire for ten kashes, or a run round my buoy course for nothing. What'll it be?",
            "Une location pour dix kashes, ou un tour de mon parcours de bouées pour rien. Ce sera quoi ?",
            "Eine Miete für zehn Kashes oder eine Runde um meinen Bojenkurs umsonst. Was darf's sein?",
            "Un alquiler por diez kashes, o una vuelta a mi circuito de boyas gratis. ¿Qué va a ser?",
            "Un noleggio per dieci kashes, o un giro del mio percorso di boe gratis. Cosa scegli?",
            "Um aluguer por dez kashes, ou uma volta ao meu percurso de boias de graça. O que vai ser?",
        },
        new[]
        {
            "Run the buoy course",
            "Faire le parcours de bouées",
            "Den Bojenkurs fahren",
            "Correr el circuito de boyas",
            "Correre il percorso di boe",
            "Fazer o percurso de boias",
        },
        // (the rules)
        new[]
        {
            "Good lad! Out through the two buoys off the beach, then through every gate in turn -- the gold line on the water marks the next one -- and back in through the first two. The clock starts as you cross the line.",
            "Bravo, mon garçon ! Tu sors entre les deux bouées devant la plage, tu passes chaque porte dans l'ordre -- la ligne dorée sur l'eau marque la suivante -- et tu reviens entre les deux premières. Le chrono part quand tu franchis la ligne.",
            "Braver Junge! Raus zwischen den zwei Bojen vor dem Strand, dann der Reihe nach durch jedes Tor -- die goldene Linie auf dem Wasser zeigt dir das nächste -- und zwischen den ersten beiden wieder herein. Die Uhr läuft, sobald du die Linie überquerst.",
            "¡Buen chico! Sal entre las dos boyas frente a la playa, pasa por cada puerta en orden -- la línea dorada sobre el agua marca la siguiente -- y vuelve entre las dos primeras. El cronómetro arranca al cruzar la línea.",
            "Bravo ragazzo! Esci tra le due boe davanti alla spiaggia, passa ogni porta in ordine -- la linea dorata sull'acqua segna la prossima -- e rientra tra le prime due. Il cronometro parte quando superi la linea.",
            "Muito bem, rapaz! Sai entre as duas boias em frente à praia, passa cada porta pela ordem -- a linha dourada na água marca a seguinte -- e volta a entrar entre as duas primeiras. O cronómetro começa quando cruzares a linha.",
        },
        // (the record his to beat: Kash's, and Twinsen's answer)
        new[]
        {
            "Kash himself set the record round these buoys, and in all the years since, nobody's beaten it. Let's see what you've got.",
            "C'est Kash en personne qui a établi le record autour de ces bouées, et depuis toutes ces années, personne ne l'a battu. Montre-moi ce que tu vaux.",
            "Kash selbst hat den Rekord um diese Bojen aufgestellt, und in all den Jahren seitdem hat ihn keiner geschlagen. Zeig mal, was du kannst.",
            "El propio Kash estableció el récord alrededor de estas boyas, y en todos estos años nadie lo ha batido. A ver qué sabes hacer.",
            "Il record intorno a queste boe l'ha stabilito Kash in persona, e in tutti questi anni nessuno l'ha battuto. Vediamo cosa sai fare.",
            "Foi o próprio Kash que fez o recorde à volta destas boias, e em todos estes anos ninguém o bateu. Vamos lá ver o que vales.",
        },
        new[]
        {
            "Kash's record... I'll give it everything I've got!",
            "Le record de Kash... Je vais tout donner !",
            "Kashs Rekord... Ich gebe alles!",
            "El récord de Kash... ¡Voy a darlo todo!",
            "Il record di Kash... Darò il massimo!",
            "O recorde do Kash... Vou dar tudo o que tenho!",
        },
        // (... or, once he has beaten it, his own)
        new[]
        {
            "The record's yours now, Twinsen. Let's see if you can beat it!",
            "Le record est à toi maintenant, Twinsen. Voyons si tu peux le battre !",
            "Der Rekord gehört jetzt dir, Twinsen. Mal sehen, ob du ihn schlagen kannst!",
            "El récord es tuyo ahora, Twinsen. ¡A ver si puedes batirlo!",
            "Ora il record è tuo, Twinsen. Vediamo se riesci a batterlo!",
            "O recorde agora é teu, Twinsen. Vamos ver se o consegues bater!",
        },
        // (not beaten: his encouragement, the run armed again; Twinsen's answer)
        new[]
        {
            "Not quite -- the record stands! Take the gates tighter and keep her flat out between them. Cross the start line again whenever you're ready for another go.",
            "Pas tout à fait -- le record tient toujours ! Serre davantage les portes et reste à fond entre elles. Repasse la ligne de départ dès que tu es prêt pour un autre essai.",
            "Nicht ganz -- der Rekord steht! Nimm die Tore enger und bleib dazwischen voll auf dem Gas. Fahr wieder über die Startlinie, wann immer du für einen neuen Versuch bereit bist.",
            "¡Casi! El récord sigue en pie. Toma las puertas más cerradas y ve a fondo entre ellas. Vuelve a cruzar la línea de salida cuando quieras otro intento.",
            "Non ancora -- il record resiste! Prendi le porte più strette e vai a tutto gas tra l'una e l'altra. Ripassa la linea di partenza quando sei pronto per un altro tentativo.",
            "Quase -- o recorde continua de pé! Apanha as portas mais apertado e vai a fundo entre elas. Volta a cruzar a linha de partida quando quiseres tentar outra vez.",
        },
        new[]
        {
            "Not fast enough yet... One more go!",
            "Pas encore assez rapide... Encore un essai !",
            "Noch nicht schnell genug... Noch ein Versuch!",
            "Todavía no soy lo bastante rápido... ¡Otro intento!",
            "Non sono ancora abbastanza veloce... Ancora un tentativo!",
            "Ainda não fui rápido o bastante... Mais uma tentativa!",
        },
        // (Kash's record beaten: then the legend of Kash -- DesertLine.HireKash -- and where his tomb is, or his helmet seen on Twinsen)
        new[]
        {
            "You've done it! Kash's record, beaten at last -- I never thought I'd live to see the day. Now let me tell you about Kash.",
            "Tu l'as fait ! Le record de Kash, enfin battu -- je n'aurais jamais cru vivre assez longtemps pour voir ça. Laisse-moi te parler de Kash.",
            "Du hast es geschafft! Kashs Rekord, endlich geschlagen -- ich hätte nie gedacht, dass ich das noch erlebe. Lass mich dir von Kash erzählen.",
            "¡Lo has conseguido! El récord de Kash, batido por fin... nunca pensé que viviría para verlo. Deja que te hable de Kash.",
            "Ce l'hai fatta! Il record di Kash, battuto finalmente... non avrei mai pensato di vivere abbastanza per vederlo. Lascia che ti parli di Kash.",
            "Conseguiste! O recorde do Kash, batido finalmente -- nunca pensei viver para ver este dia. Deixa-me falar-te do Kash.",
        },
        // (where his tomb is -- said again when asked, the record beaten and the helmet still on the tomb)
        new[]
        {
            "His tomb's in the sea cave a little way up the coast, under the cliffs. Take her right in -- she'll carry you inside. The helmet's yours, Twinsen: you've earned it.",
            "Sa tombe est dans la grotte marine un peu plus loin sur la côte, sous les falaises. Entres-y avec l'hovercraft, il te portera jusqu'à l'intérieur. Le casque est à toi, Twinsen : tu l'as bien mérité.",
            "Sein Grab liegt in der Meeresgrotte ein Stück die Küste hinauf, unter den Klippen. Fahr einfach hinein -- das Hovercraft bringt dich bis nach drinnen. Der Helm gehört dir, Twinsen: Du hast ihn dir verdient.",
            "Su tumba está en la gruta marina un poco más arriba en la costa, bajo los acantilados. Entra directamente con el aerodeslizador: te llevará hasta dentro. El casco es tuyo, Twinsen: te lo has ganado.",
            "La sua tomba è nella grotta marina poco più su lungo la costa, sotto le scogliere. Entra direttamente con l'hovercraft: ti porterà fin dentro. Il casco è tuo, Twinsen: te lo sei guadagnato.",
            "O túmulo dele está na gruta marinha um pouco mais acima na costa, debaixo das falésias. Entra com o hovercraft -- ele leva-te lá para dentro. O capacete é teu, Twinsen: mereceste-o.",
        },
        new[]
        {
            "Kash's own helmet... Thank you. I'll wear it with pride.",
            "Le casque de Kash en personne... Merci. Je le porterai avec fierté.",
            "Kashs eigener Helm... Danke. Ich werde ihn mit Stolz tragen.",
            "El casco del mismísimo Kash... Gracias. Lo llevaré con orgullo.",
            "Il casco di Kash in persona... Grazie. Lo porterò con orgoglio.",
            "O capacete do próprio Kash... Obrigado. Vou usá-lo com orgulho.",
        },
        // (... the helmet already his: taken from the tomb before the record fell)
        new[]
        {
            "And that's his very helmet you're wearing! Kash would have been proud to see it on a racer like you.",
            "Et c'est son propre casque que tu portes ! Kash aurait été fier de le voir sur un pilote comme toi.",
            "Und das ist ja sein Helm, den du trägst! Kash wäre stolz gewesen, ihn an einem Fahrer wie dir zu sehen.",
            "¡Y el casco que llevas es el suyo! Kash habría estado orgulloso de verlo en un piloto como tú.",
            "E il casco che porti è proprio il suo! Kash sarebbe stato fiero di vederlo su un pilota come te.",
            "E esse capacete que usas é o dele! O Kash teria orgulho em vê-lo num piloto como tu.",
        },
        // (his own record beaten)
        new[]
        {
            "Faster still! You've beaten your own record -- Kash would be proud of you.",
            "Encore plus vite ! Tu as battu ton propre record -- Kash serait fier de toi.",
            "Noch schneller! Du hast deinen eigenen Rekord geschlagen -- Kash wäre stolz auf dich.",
            "¡Más rápido todavía! Has batido tu propio récord: Kash estaría orgulloso de ti.",
            "Ancora più veloce! Hai battuto il tuo stesso record: Kash sarebbe fiero di te.",
            "Ainda mais rápido! Bateste o teu próprio recorde -- o Kash teria orgulho em ti.",
        },
        // (Kash's record standing, the first time he's spoken to: the course to test -- no hire till it's beaten; then the rules, whose
        // record it is and Twinsen's answer)
        new[]
        {
            "Tell you what, young man: I need a pilot to test my buoy course for me, and you look just the type. Take a hydroglider -- it's on me.",
            "Tu sais quoi, jeune homme ? J'ai besoin d'un pilote pour tester mon parcours de bouées, et tu m'as l'air d'être celui qu'il me faut. Prends un hovercraft -- c'est pour moi.",
            "Weißt du was, junger Mann? Ich brauche einen Fahrer, der meinen Bojenkurs für mich testet, und du siehst ganz danach aus. Nimm ein Hovercraft -- das geht auf mich.",
            "¿Sabes qué, muchacho? Necesito un piloto que me pruebe el circuito de boyas, y tienes toda la pinta. Llévate un aerodeslizador -- invito yo.",
            "Sai cosa, giovanotto? Mi serve un pilota che collaudi il mio percorso di boe, e tu mi sembri proprio il tipo giusto. Prendi un hovercraft -- offro io.",
            "Sabes que mais, rapaz? Preciso de um piloto que me teste o percurso de boias, e tu tens mesmo ar disso. Leva um hovercraft -- é por minha conta.",
        },
        // (... and after, the record still standing: a word, and out again)
        new[]
        {
            "Back for another go at Kash's record? In you get -- out through the two buoys off the beach, and the clock starts as you cross the line.",
            "Tu reviens tenter le record de Kash ? Monte -- tu sors entre les deux bouées devant la plage, et le chrono part quand tu franchis la ligne.",
            "Wieder da für einen neuen Versuch an Kashs Rekord? Rein mit dir -- raus zwischen den zwei Bojen vor dem Strand, und die Uhr läuft, sobald du die Linie überquerst.",
            "¿Vuelves a por el récord de Kash? Sube -- sal entre las dos boyas frente a la playa, y el cronómetro arranca al cruzar la línea.",
            "Di nuovo qui per il record di Kash? Sali -- esci tra le due boe davanti alla spiaggia, e il cronometro parte quando superi la linea.",
            "Voltaste para mais uma tentativa ao recorde do Kash? Sobe -- sai entre as duas boias em frente à praia, e o cronómetro começa quando cruzares a linha.",
        },
    };
}
