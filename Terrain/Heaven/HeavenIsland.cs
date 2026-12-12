using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Polar;

namespace LBAAssembler.Terrain.Heaven;

// The cloud over the Elevator Platform where God sits (the user's secret ideas, E:/dump/LittleBigRacingAdventure/secretideas2.txt; the user,
// 2026-12-12: "It describes a new area for the elevator platform could you take a look for me please"):
//   "Elevator Platform: Elevator to the clouds and God
//      - Lift has two buttons up/down - up goes to hidden cloud area with God sat there "The Esmers put me up here so people wouldn't ask
//        questions about the Sendells"
//      - Perhaps hidden dialogue that's only triggered if Twinsen tries to go back up again "Up, or super up"
//      - "Looks like it doesn't work from here", "A secret button, push it, who wouldn't""
// An island of its own, as the Wannies' skate park is (SkatePark.ParkIsland):
//   - HEAVEN.ILE: its one cube's ground, the cloud (HeavenDesign, HeavenTerrain); HEAVEN.OBL its bodies (none but the empty one).
//   - RESS.HQR: its palette (HeavenPalette: the Elevator Platform's with the cloud's whites, blues and golds, a pale blue haze) and its sky
//     and sea (a clear blue sky, a sea of cloud tops), two entries at the file's end.
//   - ISLANDS.TXT: its scene drawn on HEAVEN (the engine's SceneIslandFile) in that palette under that sky -- island 10's otherwise, the
//     Elevator Platform's: its holomap, its text file (3 + 10).
//   - SCENE.HQR: the scene (Scene), the header of the platform's (120) -- its music and its wind -- nobody but Twinsen, the engine's Zoe
//     placeholder, God on his throne at the path's head, the lift's top at its foot, and their scripts:
//       - God (Action near him): the first time, his welcome and the user's line; after it, one more of his each time, round and round;
//       - the lift (Action at it): its two buttons -- DOWN takes him back down to the platform; UP the first time "Looks like it doesn't
//         work from here", after that a secret button, "Up, or super up?" -- up: nothing; super up: God's "Not that one!" and down he goes.
// The platform's lift's buttons (UP here, DOWN to the undergas once the race is won): RaceTrackStory.Heaven.cs. The ride either way:
// save_hero and no_body as he leaves, HeavenVar saying which way he went; restore_hero where he arrives.
internal static partial class HeavenIsland
{
    public const string FileStem = "HEAVEN", IleFile = FileStem + ".ILE", OblFile = FileStem + ".OBL";
    public const int Scene = 406, IslandByte = 10, Platform = 120;
    // (the Elevator Platform's text file: the cloud's lines with the platform's)
    public const int Texts = 3 + IslandByte;
    // The ride: 1 up from the platform (restore_hero in the cloud), 2 down from the cloud (restore_hero at the platform's lift); 0 after.
    public const int HeavenVar = 354;
    // the scene's own variables: God met (1), his next line (0-2), the lift's UP tried (1: the secret button found next time)
    private const int GodMet = 1, GodNext = 2, UpTried = 3, GoDown = 4;
    // the platform's lift's landing (scene 120's point 1, where the game's ride down leaves him), facing west; the door zone's corner here
    private static readonly (int X, int Y, int Z, int Beta) Landing = (24528, 3181, 18736, 3072);
    private const int DoorCorner = 1024, DoorY = 30000, DontReadjust = 1;
    // where he comes out of the lift here (the platform's door zone into the cloud: RaceTrackStory.Heaven)
    public static int ArrivalX => U(HeavenDesign.Arrival.X);
    public static int ArrivalY => (int)HeavenDesign.Floor;
    public static int ArrivalZ => U(HeavenDesign.Arrival.Z);
    // how near Twinsen is for Action to reach God (his throne's front), the lift's buttons
    private const int NearGod = 2000, NearLift = 1500;

    internal enum Line { God1, God2, God3, God4, God5, LiftAsk, Up, Down, Neither, NoGo, SecretButton, UpOrSuperUp, SuperUp, StillNothing, GodSuperUp }
    internal static readonly string[][] Lines =
    {
        new[]
        {
            "Ah, Twinsen. Come in, come in. Mind the edge, it's a long way down.",
            "Ah, Twinsen. Entre, entre. Attention au bord, c'est haut.",
            "Ah, Twinsen. Komm herein, komm herein. Pass am Rand auf, es geht tief hinunter.",
            "Ah, Twinsen. Pasa, pasa. Cuidado con el borde, la caída es larga.",
            "Ah, Twinsen. Entra, entra. Attento al bordo, è una lunga caduta.",
            "Ah, Twinsen. Entra, entra. Cuidado com a beira, a queda é grande.",
        },
        new[]
        {
            "The Esmers put me up here so people wouldn't ask questions about the Sendells.",
            "Les Esmers m'ont mis ici pour que les gens ne posent pas de questions sur les Sendell.",
            "Die Esmer haben mich hier oben hingesetzt, damit die Leute keine Fragen über die Sendells stellen.",
            "Los Esmer me pusieron aquí arriba para que la gente no hiciera preguntas sobre los Sendell.",
            "Gli Esmer mi hanno messo quassù perché la gente non facesse domande sui Sendell.",
            "Os Esmers puseram-me aqui em cima para as pessoas não fazerem perguntas sobre os Sendell.",
        },
        new[]
        {
            "Don't look so surprised. Somebody has to keep an eye on two planets, and the view is lovely.",
            "Ne fais pas cette tête. Il faut bien que quelqu'un surveille deux planètes, et la vue est magnifique.",
            "Schau nicht so überrascht. Irgendwer muss zwei Planeten im Auge behalten, und die Aussicht ist herrlich.",
            "No pongas esa cara. Alguien tiene que vigilar dos planetas, y las vistas son preciosas.",
            "Non fare quella faccia. Qualcuno deve pur tenere d'occhio due pianeti, e la vista è splendida.",
            "Não faças essa cara. Alguém tem de vigiar dois planetas, e a vista é linda.",
        },
        new[]
        {
            "Prayers? Mostly people asking me to fix their exhaust pipes. I'm not that sort of god.",
            "Des prières ? Surtout des gens qui me demandent de réparer leur pot d'échappement. Je ne suis pas ce genre de dieu.",
            "Gebete? Meistens Leute, die mich bitten, ihren Auspuff zu reparieren. So ein Gott bin ich nicht.",
            "¿Oraciones? Sobre todo gente que me pide que les arregle el tubo de escape. No soy esa clase de dios.",
            "Preghiere? Per lo più gente che mi chiede di aggiustare la marmitta. Non sono quel tipo di dio.",
            "Orações? Sobretudo gente a pedir-me que lhes arranje o tubo de escape. Não sou esse tipo de deus.",
        },
        new[]
        {
            "Who drives the black car? I couldn't possibly say. The Esmers made me promise, and they're very good at making people promise.",
            "Qui conduit la voiture noire ? Je ne saurais le dire. Les Esmers m'ont fait promettre, et ils savent très bien faire promettre les gens.",
            "Wer das schwarze Auto fährt? Das kann ich unmöglich sagen. Die Esmer haben es mir versprechen lassen, und darin sind sie sehr gut.",
            "¿Quién conduce el coche negro? No podría decirlo. Los Esmer me lo hicieron prometer, y se les da muy bien hacer prometer a la gente.",
            "Chi guida la macchina nera? Non potrei proprio dirlo. Gli Esmer me l'hanno fatto promettere, e sono bravissimi a far promettere la gente.",
            "Quem conduz o carro preto? Não posso dizer. Os Esmers fizeram-me prometer, e são muito bons a fazer as pessoas prometer.",
        },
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
            "Looks like it doesn't work from here.",
            "On dirait que ça ne marche pas d'ici.",
            "Sieht aus, als ginge das von hier aus nicht.",
            "Parece que desde aquí no funciona.",
            "Sembra che da qui non funzioni.",
            "Parece que daqui não funciona.",
        },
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
        new[] { "Super up", "Super haut", "Super auf", "Superarriba", "Super su", "Super cima" },
        new[]
        {
            "Nothing. It really doesn't work from here.",
            "Rien. Ça ne marche vraiment pas d'ici.",
            "Nichts. Von hier aus geht es wirklich nicht.",
            "Nada. De verdad que desde aquí no funciona.",
            "Niente. Da qui proprio non funziona.",
            "Nada. Daqui não funciona mesmo.",
        },
        new[]
        {
            "Not that one! That's the Esmers' button. Everything they make only goes one way: down.",
            "Pas celui-là ! C'est le bouton des Esmers. Tout ce qu'ils fabriquent ne va que dans un sens : vers le bas.",
            "Nicht den! Das ist der Knopf der Esmer. Alles, was sie bauen, geht nur in eine Richtung: abwärts.",
            "¡Ese no! Es el botón de los Esmer. Todo lo que fabrican va en una sola dirección: hacia abajo.",
            "Non quello! È il pulsante degli Esmer. Tutto ciò che costruiscono va in una sola direzione: giù.",
            "Esse não! É o botão dos Esmers. Tudo o que eles fazem só vai num sentido: para baixo.",
        },
    };

    // Cells to the scene's units (one cube: its own cells' x and z times 512)
    private static int U(double cells) => (int)Math.Round(cells * 512);

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"The cloud over the Elevator Platform left out: scene {Scene} is already another part of the build's"); return log; }
        if (Platform + 1 >= scenes.Count || scenes.IsEmpty(Platform + 1) || !File.Exists(Path.Combine(gameDirectory, HeavenTerrain.LookIsland + ".ILE")))
        { log.Add($"The cloud over the Elevator Platform left out: no Elevator Platform (scene {Platform}, {HeavenTerrain.LookIsland}.ILE)"); return log; }

        // ---- the look and the ground
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var palette = HeavenPalette.Build(HqrArchive.Open(ressPath).Read(HeavenPalette.Source));
        var design = HeavenDesign.Build();
        var terrain = HeavenTerrain.Build(gameDirectory, design, palette.Palette, IleFile);
        log.AddRange(terrain.Log);
        terrain.Island.ObjectPages.Clear();
        var ilePath = Path.Combine(gameDirectory, IleFile);
        terrain.Island.Save(ilePath);
        if (File.Exists(ilePath + ".bak")) File.Delete(ilePath + ".bak");
        File.WriteAllBytes(Path.Combine(gameDirectory, OblFile), PolarIsland.Hqr(new List<byte[]> { RaceTrackPipes.Write(new List<Vector3> { Vector3.Zero }, new List<LbaBodyStudio.Face>(), lit: false) }));
        var ress = HqrFile.Parse(File.ReadAllBytes(ressPath));
        var paletteEntry = ress.Count;
        ress.Add(palette.Xpl);
        var skyEntry = ress.Count;
        ress.Add(HeavenPalette.Sky(palette.Palette));
        File.WriteAllBytes(ressPath, ress.ToBytes());
        log.Add($"the cloud over the Elevator Platform: {IleFile} and {OblFile}; RESS.HQR {paletteEntry} its palette, {skyEntry} its sky");

        // ---- ISLANDS.TXT: the scene on the cloud's file, its palette and sky
        var islandsPath = Path.Combine(gameDirectory, "ISLANDS.TXT");
        var lines = File.Exists(islandsPath) ? File.ReadAllLines(islandsPath).Where(l => !l.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(FileStem)).ToList() : new List<string>();
        lines.Add("# the cloud over the Elevator Platform (LBA Assembler, Terrain/Heaven)");
        lines.Add($"scene {Scene} {FileStem}");
        lines.Add($"palette {FileStem} {paletteEntry}");
        lines.Add($"sky {FileStem} {skyEntry}");
        File.WriteAllLines(islandsPath, lines);

        // ---- the things and God (HeavenProps, HeavenGod), the lines into the platform's text file
        log.AddRange(HeavenProps.Install(gameDirectory));
        var propEntity = HeavenProps.Entity(gameDirectory);
        var god = HeavenGod.Install(gameDirectory);
        log.AddRange(god.Log);
        var first = RaceTrackStory.GroupB.AddLines(gameDirectory, Texts, Lines, log, "the cloud's (God's and its lift's)");
        int Say(Line l) => first + (int)l;

        // ---- the scene
        var model = SceneSerializer.Parse(SceneGame.Lba2, scenes.Read(Platform + 1));
        model.Island = IslandByte; model.CubeX = HeavenDesign.CubeX; model.CubeY = HeavenDesign.CubeZ;
        var keepZoe = model.Actors.Count > 1 && model.Actors[1].Entity == 14 && model.Actors[1].X == 0 && model.Actors[1].Z == 0;
        model.Actors.RemoveRange(keepZoe ? 2 : 1, model.Actors.Count - (keepZoe ? 2 : 1));
        model.Zones.Clear(); model.TrackPoints.Clear();
        foreach (var a in model.Actors) { a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 }; }
        var hero = model.Hero;
        hero.X = U(HeavenDesign.Arrival.X); hero.Z = U(HeavenDesign.Arrival.Z); hero.Y = (int)HeavenDesign.Floor; hero.Beta = HeavenDesign.Arrival.Beta;
        var texts = new Dictionary<int, (string Life, string Track)>();

        // the things (the lift's top, the throne, the gates ...): HeavenProps' places
        var tagged = new Dictionary<string, int>();
        foreach (var p in HeavenProps.Placements())
        {
            var a = Citadel.CitadelProps.Actor(p.Generic, p.X, p.Y, p.Z, p.Beta);
            a.Entity = propEntity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            if (p.Invisible) a.Flags |= RaceTrackScenes.InvisibleFlag;
            if (p.Carrier) a.Flags |= RaceTrackScenes.CarrierFlag;
            var index = SceneOps.AddActor(model, a);
            texts[index] = (Still, StopTrack);
            if (p.Tag is not null) tagged[p.Tag] = index;
        }
        // God on his throne, facing south down the path
        var godActor = SceneOps.BlankActor(SceneGame.Lba2, U(god.X), god.Y, U(god.Z), god.Entity);
        godActor.Body = god.Body; godActor.Anim = god.Anim; godActor.Beta = 0; godActor.Flags = 0x0803; godActor.Armor = 51; godActor.LifePoints = -1;
        godActor.CoulObj = RaceTrackStory.DefaultVoice;
        var godIndex = SceneOps.AddActor(model, godActor);
        texts[godIndex] = ($@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({NearGod} > distance(0))
        {{
            if (0 == var_cube({GodMet}))
            {{
                set_var_cube({GodMet}, 1);
                message({Say(Line.God1)});
                message({Say(Line.God2)});
            }}
            else if (0 == var_cube({GodNext}))
            {{
                set_var_cube({GodNext}, 1);
                message({Say(Line.God3)});
            }}
            else if (1 == var_cube({GodNext}))
            {{
                set_var_cube({GodNext}, 2);
                message({Say(Line.God4)});
            }}
            else
            {{
                set_var_cube({GodNext}, 0);
                message({Say(Line.God5)});
            }}
        }}
    }}
}}
", StopTrack);

        // the lift: its buttons (Action at its top), the ride down
        var liftIndex = SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(U(HeavenDesign.Lift.X), (int)HeavenDesign.Floor, U(HeavenDesign.Lift.Z)));
        var cab = tagged.TryGetValue(HeavenProps.LiftTag, out var c) ? c : -1;
        // (down: the cab sinks -- its track, when there is one -- then Twinsen's own life takes him to the door zone, out at the platform's
        // landing)
        var rideDown = cab >= 0 ? $"set_track_obj({cab}, label_1);\n                set_comportement(comportement_1);" : $"set_var_cube({GoDown}, 1);";
        texts[liftIndex] = ($@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({NearLift} > distance(0))
        {{
            add_choice({Say(Line.Up)});
            add_choice({Say(Line.Down)});
            add_choice({Say(Line.Neither)});
            bulle(0);
            ask_choice({Say(Line.LiftAsk)});
            bulle(1);
            if ({Say(Line.Down)} == choice())
            {{
                {rideDown}
            }}
            else if ({Say(Line.Up)} == choice())
            {{
                if (0 == var_cube({UpTried}))
                {{
                    set_var_cube({UpTried}, 1);
                    message_obj(0, {Say(Line.NoGo)});
                }}
                else
                {{
                    message_obj(0, {Say(Line.SecretButton)});
                    add_choice({Say(Line.Up)});
                    add_choice({Say(Line.SuperUp)});
                    bulle(0);
                    ask_choice({Say(Line.UpOrSuperUp)});
                    bulle(1);
                    if ({Say(Line.SuperUp)} == choice())
                    {{
                        message_obj({godIndex}, {Say(Line.GodSuperUp)});
                        {rideDown}
                    }}
                    else
                    {{
                        message_obj(0, {Say(Line.StillNothing)});
                    }}
                }}
            }}
        }}
    }}
}}
{(cab >= 0 ? $@"
void comportement_1()
{{
    if ({HeavenProps.LiftDown} == l_track_obj({cab}))
    {{
        set_var_cube({GoDown}, 1);
        set_comportement(comportement_0);
    }}
}}
" : "")}", StopTrack);
        if (cab >= 0) texts[cab] = (Still, HeavenProps.LiftTrack);

        // the way down: a door zone in the cube's far corner, into the platform's scene at its lift's landing (the game's own spot its ride
        // comes down to, scene 120's point 1), facing west; Twinsen put on its corner (his place in the zone is kept: on its corner, the
        // landing itself -- OBJECT.CPP's door)
        model.TrackPoints.Add(new SceneTrackPoint(DoorCorner, DoorY, DoorCorner));
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Platform, X0 = DoorCorner, X1 = DoorCorner + 511, Y0 = DoorY, Y1 = DoorY + 1000, Z0 = DoorCorner, Z1 = DoorCorner + 511,
            // (Info6 1, the file's ZONE_DONT_REAJUST_POS_TWINSEN -- DISKFUNC.CPP: kept at the landing's height -- the game sets him on the island's ground under it, and
            // under the platform's deck that is the sea: he drowned, 2026-12-12)
            Info = new[] { Landing.X, Landing.Y, Landing.Z, 0, 0, 0, DontReadjust, 1 },
        });
        // Twinsen's own life: come up in the lift, out of it (restore_hero: the platform's ride hid him); going down, to the door zone
        texts[0] = ($@"void comportement_0()
{{
    if (1 == var_game({HeavenVar}))
    {{
        set_var_game({HeavenVar}, 0);
        restore_hero();
        cinema_mode(0);
        set_dir(MOVE_MANUAL);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (1 == var_cube({GoDown}))
    {{
        set_var_cube({GoDown}, 0);
        beta({Landing.Beta});
        pos_point(0);
    }}
}}
", StopTrack);

        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The cloud over the Elevator Platform left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return log; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The cloud over the Elevator Platform left out: {e}")); return log; }
        var record = result.Record!;
        while (scenes.Count <= Scene + 1) scenes.Slots.Add(new HqrFile.Slot());
        scenes.SetStored(Scene + 1, record);
        var largest = BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0));
        if (record.Length > largest) { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, record.Length); scenes.SetStored(0, size); }
        File.WriteAllBytes(scenePath, scenes.ToBytes());
        log.Add($"the cloud over the Elevator Platform: scene {Scene}, island {IslandByte} on {IleFile}, cube ({HeavenDesign.CubeX}, {HeavenDesign.CubeZ}); God (actor {godIndex}), the lift (actor {liftIndex}{(cab >= 0 ? $", its cab {cab}" : "")}), {model.Actors.Count} actors");
        return log;
    }

    internal const string Still = "void comportement_0()\n{\n}\n", StopTrack = "label(0);\nstop();\n";
}
