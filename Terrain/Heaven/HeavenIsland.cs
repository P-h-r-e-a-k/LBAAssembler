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
//       - the lift (Action at it): its two buttons -- DOWN takes him back down to the platform; UP "Looks like it doesn't work from here"
//         (and after that, "Nothing. It really doesn't work from here.").
// The way up (the user, 2026-12-12: "The super up button for the lift should only work when Twinsen has gone down to the island of the
// wannies and not actually from the elevator platform"): the secret button at the lift's foot in the Wannies' hall, super up -- the game's
// ride up the shaft, and the platform's cab on up without stopping (RaceTrackStory.Heaven.cs, with the platform's panel: UP doesn't work
// from there either, DOWN to the undergas once the race is won). The ride either way: save_hero and no_body as he leaves, HeavenVar saying
// which way he went; restore_hero where he arrives.
internal static partial class HeavenIsland
{
    public const string FileStem = "HEAVEN", IleFile = FileStem + ".ILE", OblFile = FileStem + ".OBL";
    public const int Scene = 406, IslandByte = 10, Platform = 120;
    // (the Elevator Platform's text file: the cloud's lines with the platform's)
    public const int Texts = 3 + IslandByte;
    // The ride: 2 super up from the Wannies' hall (the platform sends its cab on up), 1 up from the platform (restore_hero in the cloud); 0
    // after.
    public const int HeavenVar = 354;
    // the scene's own variables: God met (1), his next line (0-2), the lift's UP tried (1)
    private const int GodMet = 1, GodNext = 2, UpTried = 3, GoDown = 4;
    // the safety net: a scenario zone over the whole cube from the sea up to well under the cloud's top (HeavenDesign.Floor) -- off the
    // edge past the rim's stops, he is put back where the lift lets him out before he reaches the sea
    private const int FallZone = 5, FallTop = 3600;
    // The cloud's sounds (the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add" -- its lift and its gates made none):
    //   - come up in the lift: the game's own lift's stop, sample 510 -- a second and a half of air let go, no note in it to sit against
    //     the music, which starts as he arrives with its own bell and harp;
    //   - the lift's way down: PlaceSounds' harp run down, on the cab's track as it sets off;
    //   - the gates: PlaceSounds' glint as he walks between the posts -- a scenario zone across the path there (GateZone: over the
    //     cloud's top, clear of the safety net under it), rung once each time he comes into it (GateRung, the scene's own variable).
    private const int LiftStopSample = 510, GateZone = 6, GateRung = 5, GateDeep = 350;
    // the platform's lift's landing (scene 120's point 1, where the game's ride down leaves him), facing west; the door zone's corner here
    private static readonly (int X, int Y, int Z, int Beta) Landing = (24528, 3181, 18736, 3072);
    private const int DoorCorner = 1024, DoorY = 30000, DontReadjust = 1;
    // where he comes out of the lift here (the platform's door zone into the cloud: RaceTrackStory.Heaven)
    public static int ArrivalX => U(HeavenDesign.Arrival.X);
    public static int ArrivalY => (int)HeavenDesign.Floor;
    public static int ArrivalZ => U(HeavenDesign.Arrival.Z);
    // how near Twinsen is for Action to reach God (his throne's front), the lift's buttons
    private const int NearGod = 2000, NearLift = 1500;

    internal enum Line { God1, God2, God3, God4, God5, LiftAsk, Up, Down, Neither, NoGo, StillNothing }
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
            "Nothing. It really doesn't work from here.",
            "Rien. Ça ne marche vraiment pas d'ici.",
            "Nichts. Von hier aus geht es wirklich nicht.",
            "Nada. De verdad que desde aquí no funciona.",
            "Niente. Da qui proprio non funziona.",
            "Nada. Daqui não funciona mesmo.",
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
        log.Add(HeavenMusic.Install(gameDirectory) ? $"the cloud's music: {HeavenMusic.MusicFile}" : $"The cloud's music left out: {HeavenMusic.MusicFile} couldn't be written");
        int Say(Line l) => first + (int)l;

        // ---- the scene
        var model = SceneSerializer.Parse(SceneGame.Lba2, scenes.Read(Platform + 1));
        model.Island = IslandByte; model.CubeX = HeavenDesign.CubeX; model.CubeY = HeavenDesign.CubeZ;
        // (its music its own -- HeavenMusic, a file of the game folder's played by RACEMOD.CPP scene_music= -- in place of the platform's;
        // the platform's wind kept)
        model.Music = -1;
        var keepZoe = model.Actors.Count > 1 && model.Actors[1].Entity == 14 && model.Actors[1].X == 0 && model.Actors[1].Z == 0;
        model.Actors.RemoveRange(keepZoe ? 2 : 1, model.Actors.Count - (keepZoe ? 2 : 1));
        model.Zones.Clear(); model.TrackPoints.Clear();
        foreach (var a in model.Actors) { a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 }; }
        var hero = model.Hero;
        hero.X = U(HeavenDesign.Arrival.X); hero.Z = U(HeavenDesign.Arrival.Z); hero.Y = (int)HeavenDesign.Floor; hero.Beta = HeavenDesign.Arrival.Beta;
        var texts = new Dictionary<int, (string Life, string Track)>();
        var sounds = PlaceSounds.InstallCloud(gameDirectory);
        log.Add(sounds.Gates >= 0 && sounds.LiftDown >= 0 ? $"the cloud's sounds: SAMPLES.HQR {sounds.Gates} (the gates' glint) and {sounds.LiftDown} (the lift's way down), the game's {LiftStopSample} as the lift comes up"
                                                         : "The cloud's own sounds left out: no SAMPLES.HQR");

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
        // (the throne's own shot, as he comes up to it: HeavenProps.ThroneCamera)
        model.Zones.Add(HeavenProps.ThroneCamera());
        // God on his throne, facing south down the path
        var godActor = SceneOps.BlankActor(SceneGame.Lba2, U(god.X), god.Y, U(god.Z), god.Entity);
        // (no collisions of his own: his box is in his throne's, and with them he was pushed out of it, behind its back)
        godActor.Body = god.Body; godActor.Anim = god.Anim; godActor.Beta = 0; godActor.Flags = 0x1000; godActor.Armor = 51; godActor.LifePoints = -1;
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
                    message_obj(0, {Say(Line.StillNothing)});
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
        if (cab >= 0) texts[cab] = (Still, sounds.LiftDown >= 0 ? HeavenProps.LiftTrack.Replace("label(1);\n", $"label(1);\nsample({sounds.LiftDown});\n") : HeavenProps.LiftTrack);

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
        // (the safety net, and its point: the lift's way out)
        var arrivalPoint = model.TrackPoints.Count;
        model.TrackPoints.Add(new SceneTrackPoint(ArrivalX, ArrivalY, ArrivalZ));
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = FallZone, X0 = 0, X1 = 32767, Y0 = 0, Y1 = FallTop, Z0 = 0, Z1 = 32767, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 1 } });
        // (the gates' zone: between the posts, GateDeep either side of their line)
        if (sounds.Gates >= 0)
            model.Zones.Add(new SceneZoneModel
            {
                Type = 2, Num = GateZone, X0 = U(HeavenDesign.Gates.X) - 1400, X1 = U(HeavenDesign.Gates.X) + 1400, Y0 = (int)HeavenDesign.Floor - 300, Y1 = (int)HeavenDesign.Floor + 2000,
                Z0 = U(HeavenDesign.Gates.Z) - GateDeep, Z1 = U(HeavenDesign.Gates.Z) + GateDeep, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 1 },
            });
        var gateLife = sounds.Gates >= 0 ? $@"
    if ({GateZone} == zone())
    {{
        if (0 == var_cube({GateRung}))
        {{
            set_var_cube({GateRung}, 1);
            sample({sounds.Gates});
        }}
    }}
    else
    {{
        if (1 == var_cube({GateRung}))
        {{
            set_var_cube({GateRung}, 0);
        }}
    }}" : "";
        // Twinsen's own life: come up in the lift, out of it (restore_hero: the platform's ride hid him; the camera his again -- the ride's
        // follows the platform's cab, and that carries over into the scene: he was under the picture's bottom); going down, to the door
        // zone; off the edge, back at the lift
        texts[0] = ($@"void comportement_0()
{{
    if (1 == var_game({HeavenVar}))
    {{
        set_var_game({HeavenVar}, 0);
        sample({LiftStopSample});
        restore_hero();
        cam_follow(0);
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
    if ({FallZone} == zone())
    {{
        beta({HeavenDesign.Arrival.Beta});
        pos_point({arrivalPoint});
    }}{gateLife}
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
