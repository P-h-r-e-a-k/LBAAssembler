using System.IO;
using LBAAssembler.Characters;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Beacon;

// The workshop's scene: Twinsen in at the door, the door's zone back out to Beacon Head, the room's things, the clock's works, Old Tock and
// his wings.
//   - Old Tock (the game's bearded Mosquibee: entity TockEntity, his body BODY.HQR 318, his animations the game's -- 0 standing, 28 his
//     hands busy) at his bench's east end, facing along it; between talks he potters, now idle, now at work with his hands. As Twinsen comes
//     in he says over his head "Come in, come in. Mind the pendulum." (once a visit). Action near him: he turns to Twinsen and answers by
//     the quest's state (BeaconDesign.QuestVar), every state an answer, a second line in turn with the first where there is one:
//       0, 1  the wings on the stand are his, but for their mainspring -- the Glow-worm Light's keeper borrowed it; the quest set to 2;
//       2     where the spring is (or his grumble about the keeper);
//       3     "My spring! There." -- the watched scene (cinema bars, Twinsen held still): Tock turns to the stand and fits it, his hands at
//             work, the key's ratchet winding; the wings spring open off their stand and fly, flapping, up round the works and down
//             to hover over his bench; he turns back and tells Twinsen how to fly them; they are Twinsen's (gone from the room), the quest set to
//             4 (WingsMade);
//       4, 5  "Tick, tock. They'll hold, they'll hold." (or a word on oiling them; at 5, after the flight school, a word on his passing).
//     He turns back to his bench when the talk is over.
//   - The wings (TowerWorks: Tock's wings without their spring, on the dummy's back) while the quest is under 4; from 4 on, not there.
internal static partial class ClockTowerRoom
{
    // ---- Tock's lines (Beacon Head's text file), English, French, German, Spanish, Italian, Portuguese
    public enum Line { ComeIn, Ask1, Ask2, Reminder, Grumble, Spring, Instructions, TickTock, Oil, Graduated }
    internal static readonly string[][] Lines =
    {
        new[]   // ComeIn (said over his head as Twinsen comes in)
        {
            "Come in, come in. Mind the pendulum.",
            "Entre, entre. Attention au balancier.",
            "Komm rein, komm rein. Pass auf das Pendel auf.",
            "Pasa, pasa. Cuidado con el péndulo.",
            "Entra, entra. Attento al pendolo.",
            "Entra, entra. Cuidado com o pêndulo.",
        },
        new[]   // Ask1
        {
            "Wings for a wingless one? I've a pair right here. All but the mainspring.",
            "Des ailes pour quelqu'un qui n'en a pas ? J'en ai une paire juste ici. Il ne leur manque que le ressort moteur.",
            "Flügel für einen ohne Flügel? Ich habe hier ein Paar. Es fehlt nur die Zugfeder.",
            "¿Alas para alguien que no tiene? Aquí mismo tengo un par. Solo les falta el muelle real.",
            "Ali per chi non ne ha? Ne ho un paio proprio qui. Manca solo la molla motrice.",
            "Asas para quem não as tem? Tenho um par mesmo aqui. Só lhes falta a mola real.",
        },
        new[]   // Ask2
        {
            "The keeper of the Glow-worm Light borrowed my best spring to turn his lamp. Never brought it back.",
            "Le gardien du Phare aux Vers luisants m'a emprunté mon meilleur ressort pour faire tourner sa lampe. Il ne me l'a jamais rendu.",
            "Der Wärter vom Glühwürmchenlicht hat sich meine beste Feder geliehen, damit sich seine Lampe dreht. Zurückgebracht hat er sie nie.",
            "El guardián del Faro de las Luciérnagas me pidió prestado mi mejor muelle para hacer girar su lámpara. Nunca me lo devolvió.",
            "Il guardiano del Faro delle Lucciole si è fatto prestare la mia molla migliore per far girare la sua lampada. Non me l'ha mai restituita.",
            "O guardião do Farol dos Pirilampos pediu-me emprestada a minha melhor mola para fazer girar a lâmpada dele. Nunca ma devolveu.",
        },
        new[]   // Reminder
        {
            "The Glow-worm Light, out on the point. The keeper has my spring.",
            "Le Phare aux Vers luisants, là-bas sur la pointe. C'est le gardien qui a mon ressort.",
            "Das Glühwürmchenlicht, draußen auf der Landspitze. Der Wärter hat meine Feder.",
            "El Faro de las Luciérnagas, allá en la punta. El guardián tiene mi muelle.",
            "Il Faro delle Lucciole, laggiù sulla punta. La mia molla ce l'ha il guardiano.",
            "O Farol dos Pirilampos, lá na ponta. O guardião tem a minha mola.",
        },
        new[]   // Grumble
        {
            "'Only for a week,' he said. That was eleven winters ago. A clockmaker counts, you know.",
            "« Juste pour une semaine », qu'il m'a dit. C'était il y a onze hivers. Un horloger, ça compte, tu sais.",
            "„Nur für eine Woche“, hat er gesagt. Das war vor elf Wintern. Ein Uhrmacher zählt mit, weißt du.",
            "«Solo por una semana», me dijo. De eso hace once inviernos. Un relojero lleva la cuenta, ¿sabes?",
            "«Solo per una settimana», mi disse. Undici inverni fa. Un orologiaio tiene il conto, sai.",
            "«Só por uma semana», disse ele. Isso foi há onze invernos. Um relojoeiro conta, sabes.",
        },
        new[]   // Spring
        {
            "My spring! There.",
            "Mon ressort ! Voilà.",
            "Meine Feder! So.",
            "¡Mi muelle! Ya está.",
            "La mia molla! Ecco.",
            "A minha mola! Pronto.",
        },
        new[]   // Instructions
        {
            "Wind them up at the launch deck, run off the end, and flap with Action. Each flap unwinds them a little, so don't waste them.",
            "Remonte-les sur la plateforme d'envol, cours jusqu'au bout et bats des ailes avec Action. Chaque battement les détend un peu, alors ne les gaspille pas.",
            "Zieh sie auf der Startplattform auf, lauf über das Ende hinaus und schlag mit Aktion. Jeder Schlag entspannt sie ein wenig, also verschwende keinen.",
            "Dales cuerda en la plataforma de lanzamiento, corre hasta el final y aletea con Acción. Cada aleteo les quita un poco de cuerda, así que no los malgastes.",
            "Caricale sulla piattaforma di lancio, corri fino in fondo e batti le ali con Azione. Ogni battito le scarica un po', quindi non sprecarli.",
            "Dá-lhes corda na plataforma de lançamento, corre até ao fim e bate as asas com Ação. Cada batida tira-lhes um pouco de corda, por isso não as desperdices.",
        },
        new[]   // TickTock
        {
            "Tick, tock. They'll hold, they'll hold.",
            "Tic, tac. Elles tiendront, elles tiendront.",
            "Tick, tack. Die halten, die halten.",
            "Tic, tac. Aguantarán, aguantarán.",
            "Tic, tac. Reggeranno, reggeranno.",
            "Tique, taque. Hão de aguentar, hão de aguentar.",
        },
        new[]   // Oil
        {
            "Oil the hinges if they squeak. And if they don't squeak, oil them anyway.",
            "Huile les charnières si elles grincent. Et si elles ne grincent pas, huile-les quand même.",
            "Öl die Scharniere, wenn sie quietschen. Und wenn sie nicht quietschen, öl sie trotzdem.",
            "Engrasa las bisagras si chirrían. Y si no chirrían, engrásalas igualmente.",
            "Olia le cerniere se cigolano. E se non cigolano, oliale lo stesso.",
            "Oleia as dobradiças se chiarem. E se não chiarem, oleia-as na mesma.",
        },
        new[]   // Graduated
        {
            "Passed the course, did you? I heard the whistle from up here. Bring them back if a rib bends.",
            "Alors, tu as réussi le cours ? J'ai entendu le sifflet d'ici. Rapporte-les-moi si une baleine se tord.",
            "Den Kurs bestanden, was? Ich habe die Pfeife bis hier oben gehört. Bring sie zurück, wenn sich eine Rippe verbiegt.",
            "Has aprobado el curso, ¿eh? Oí el silbato desde aquí arriba. Tráemelas si se dobla una varilla.",
            "Hai superato il corso, eh? Ho sentito il fischietto fin quassù. Riportamele se si piega una stecca.",
            "Passaste no curso, foi? Ouvi o apito cá de cima. Traz-mas de volta se uma vareta entortar.",
        },
    };

    // ---- where things are (units) -- the bench, the stand and the rug: ClockTowerRoom.Floors.cs
    // the clock's movement and its pendulum on the north wall (TowerWorks' bodies' origin), the flat wheels' beam
    public const int MovementX = 6650, FlatGearsX = 6000;
    // Old Tock: at his bench's east end, side on to it, facing west along its top (TockRest), the wings' stand behind him -- not behind
    // the bench: a Mosquibee is short, and there the bench and the lamp on it hid all of him but his antennae (seen in the engine,
    // 2026-12-17); how near Twinsen must be to talk, and to hear the welcome
    public const int TockEntity = 219, TockBody = 318, TockIdle = 0, TockBusy = 28, TockRest = 3072;
    public static (int X, int Z) TockAt => (Bench.X + 1050, Bench.Z);
    // his walk (AddTockWalk: the game gives him none): its generic number; whose walk it is made from -- the keeper's, the throne room's
    // attendant's entity (its body BODY.HQR 359, a Mosquibee's bones as his for the first 19: legs, body, wings, eyes; past them his beard,
    // its antennae); where he potters to between talks -- before the clock shelves on the north wall, looking at them -- and where he stands
    // to fit the spring, behind the wings on the dummy's back, looking north at them
    public const int TockWalk = 1, KeeperEntity = 247, SharedBones = 19;
    public static (int X, int Z) ShelfSpot => (11000, 6150);
    public static (int X, int Z) FitSpot => (Stand.X, Stand.Z + 560);
    public const int TalkReach = 1500, WelcomeReach = 2600;
    // the wings on the dummy's back (TowerWorks.WingsAt over this point: their drum against the dummy's back)
    public static (int X, int Z) WingsOnStand => (Stand.X, Stand.Z + 230);

    // the room's cube variables: welcomed this visit, which of two lines next, the fitting's progress (1 the spring in: the wings fly; 2 they
    // are before the bench; 3 given)
    private const int Welcomed = 0, Turn = 1, Fitting = 2;

    // ---- what the room places
    public enum Kind { Prop, Backdrop }
    public sealed record Placement(Kind Kind, int Generic, int X, int Y, int Z, int Beta = 0);
    private static IEnumerable<Placement> PropPlacements()
    {
        yield return new Placement(Kind.Backdrop, TowerProps.ClockWindow, DoorX, FloorY, NorthFace + 2);
        yield return new Placement(Kind.Backdrop, TowerProps.DoorFrame, DoorX, FloorY, NorthFace + 4);
        yield return new Placement(Kind.Backdrop, TowerProps.ClockShelf, 11300, FloorY, NorthFace + 4);
        yield return new Placement(Kind.Backdrop, TowerProps.ClockShelfMid, 11300, FloorY, NorthFace + 4);
        yield return new Placement(Kind.Backdrop, TowerProps.ClockShelfTop, 11300, FloorY, NorthFace + 4);
        yield return new Placement(Kind.Prop, TowerProps.Longcase, 12950, FloorY, NorthFace + 360);
        yield return new Placement(Kind.Prop, TowerProps.Workbench, Bench.X, FloorY, Bench.Z);
        yield return new Placement(Kind.Prop, TowerProps.BenchTop, Bench.X, FloorY, Bench.Z);
        yield return new Placement(Kind.Prop, TowerProps.WingStand, Stand.X, FloorY, Stand.Z, 2048);
        yield return new Placement(Kind.Prop, TowerProps.Gallery, WestFace + 4, FloorY, 6900);
        yield return new Placement(Kind.Backdrop, TowerProps.CuckooB, WestFace + 2, FloorY, 7950, 1024);
        yield return new Placement(Kind.Prop, TowerProps.Cabinet, WestFace + 215, FloorY, 8800, 1024);
        yield return new Placement(Kind.Backdrop, TowerProps.Pegboard, WestFace + 2, FloorY, 10200, 1024);
        yield return new Placement(Kind.Backdrop, TowerProps.CuckooA, WestFace + 2, FloorY, 11500, 1024);
        yield return new Placement(Kind.Prop, TowerProps.Crates, 12400, FloorY, 11300);
    }

    // Old Tock: the game's bearded Mosquibee (entity TockEntity, its body BODY.HQR TockBody) -- else whichever entity has that body; his
    // walk given to it (`walks`: he has one)
    private static SceneActorModel? TockActor(string gameDirectory, SceneStore store, List<string> log, out bool walks)
    {
        walks = false;
        var entities = Lba2EntityTable.Parse(HqrArchive.Open(Path.Combine(gameDirectory, "RESS.HQR")).Read(44)).Entities;
        bool Bearded(Lba2EntityTable.Entity e) => e.Bodies.FirstOrDefault(b => b.Generic == 0) is { } b && b.Body == TockBody;
        var entity = entities.FirstOrDefault(e => e.Id == TockEntity && Bearded(e)) ?? entities.FirstOrDefault(Bearded);
        if (entity is null) { log.Add($"Old Tock's clock tower left out: no entity with the bearded Mosquibee's body (BODY.HQR {TockBody})"); return null; }
        var a = SceneOps.BlankActor(SceneGame.Lba2, TockAt.X, FloorY, TockAt.Z, entity.Id);
        a.Body = 0; a.Anim = TockIdle; a.Beta = TockRest; a.Flags = 0x1000 | NoPreClip; a.Armor = 51; a.LifePoints = -1; a.Move = 3; a.SRot = 18;
        a.CoulObj = RaceTrackStory.DefaultVoice;
        a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
        log.Add($"Old Tock: entity {entity.Id} (body BODY.HQR {TockBody}), at ({TockAt.X}, {TockAt.Z}) at his bench's end");
        walks = AddTockWalk(gameDirectory, entity.Id, log);
        return a;
    }

    // Old Tock's walk (the user, 2026-12-18, "Fix the rough edges": he only turned where he stood -- his entity has a standing, his busy
    // hands and one more, no walk): the keeper's walk (KeeperEntity's generic 1) for the bones the two Mosquibees share, his own standing
    // for his beard's (the keeper's antennae there), at ANIM.HQR's end as his entity's generic TockWalk. True when he has one (already, a
    // build run twice over the same files, or now).
    private static bool AddTockWalk(string gameDirectory, int tockEntity, List<string> log)
    {
        string ressPath = Path.Combine(gameDirectory, "RESS.HQR"), animPath = Path.Combine(gameDirectory, "ANIM.HQR"), bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        var entities = Lba2EntityTable.Parse(table).Entities;
        var tock = entities.FirstOrDefault(e => e.Id == tockEntity);
        if (tock is null) return false;
        if (tock.Anims.Any(a => a.Generic == TockWalk)) return true;
        var keeper = entities.FirstOrDefault(e => e.Id == KeeperEntity);
        if (keeper is null || !keeper.Anims.Any(a => a.Generic == 1) || !tock.Anims.Any(a => a.Generic == TockIdle))
        {
            log.Add($"Old Tock walks nowhere: no walk of the keeper's (entity {KeeperEntity}) to make his from");
            return false;
        }
        var bones = Palace.PalaceTorturers.Parts.Read(HqrArchive.Open(bodyPath).Read(TockBody)).Bones.Count;
        var anims = HqrArchive.Open(animPath);
        var walk = CharacterAnim.Read(anims.Read(keeper.Anims.First(a => a.Generic == 1).Anim), bones, TockWalk, "Old Tock's walk");
        var stand = CharacterAnim.Read(anims.Read(tock.Anims.First(a => a.Generic == TockIdle).Anim), bones, TockIdle, "Old Tock standing");
        foreach (var key in walk.Keys)
            for (var b = SharedBones; b < bones; b++) key.Bones[b] = stand.Keys[0].Bones[b];
        var index = HqrArchive.CountEntries(animPath);
        File.WriteAllBytes(animPath, HqrWriter.AppendEntry(File.ReadAllBytes(animPath), HqrWriter.StoredEntry(walk.Write(bones))));
        HqrWriter.ReplaceInFile(ressPath, 44, RaceTrackJumpAnim.WithAnim(table, tockEntity, TockWalk, index));
        log.Add($"Old Tock's walk: ANIM.HQR {index} ({walk.Keys.Count} keys, the keeper's for bones 0-{SharedBones - 1}, his standing beard), his entity {tockEntity}'s generic {TockWalk}");
        return true;
    }

    // ---- the scene
    private static byte[]? BuildScene(SceneStore store, int propEntity, int worksEntity, SceneActorModel tock, bool walks, TowerSounds.Made sounds, Func<Line, int> say, List<string> log)
    {
        var model = store.Load(Source).Clone();
        model.Island = MosquibeeIsland;
        // (no music: the clock's tick, and now and then a cuckoo -- TowerSounds)
        model.Music = -1;
        foreach (var slot in model.Ambient) { slot.Sample = -1; slot.Repeat = 1; slot.Round = 0; slot.Frequency = 4096; slot.Volume = 110; }
        if (sounds.Tick >= 0) { var t = model.Ambient[0]; t.Sample = sounds.Tick; t.Repeat = 0; t.Round = 0; t.Frequency = 4096; t.Volume = 70; }
        if (sounds.Cuckoo >= 0) { var c = model.Ambient[1]; c.Sample = sounds.Cuckoo; c.Repeat = 1; c.Round = 300; c.Frequency = 4096; c.Volume = 45; }
        model.SecondMin = 25; model.SecondEcart = 30;
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        // (actor 1 the engine's penguin's slot: an invisible helper, never a part of the room -- reference_actor1_penguin_slot)
        texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(DoorX, FloorY, NorthFace + 1500))] = (Still, Stop);
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (FromOutside.X, FromOutside.Y, FromOutside.Z, FromOutside.Beta);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        texts[0] = (Still, Stop);
        int Point(int x, int y, int z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, y, z));
        Point(DoorX, FloorY, NorthFace + 1500);   // (point 0 unused: a goto to it never arrives)

        // the door's zone: out onto Beacon Head before the tower's north door, walking north as he went (no turn); his height over the
        // zone's foot carried over, onto the ground there (BeaconDesign.GroundAt: ClockTowerFront's own height is only a little over it)
        var front = BeaconDesign.ClockTowerFront;
        var ground = (int)Math.Round(BeaconDesign.GroundAt(front.X, front.Z));
        const int zoneFoot = FloorY - 100;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = BeaconDesign.Scene, X0 = DoorZone.X0, X1 = DoorZone.X1, Z0 = DoorZone.Z0, Z1 = DoorZone.Z1, Y0 = zoneFoot, Y1 = FloorY + 1500,
            // (his place across the door kept about the front's x; from the zone's south edge, where he walks in, to the front's z)
            Info = new[] { front.X - 512, ground + 10 - (FloorY - zoneFoot), front.Z - (DoorZone.Z1 - DoorZone.Z0), 0, 0, 0, 0, 1 },
        });

        // the room's things
        var placed = 0;
        foreach (var p in PropPlacements())
        {
            var a = Citadel.CitadelProps.Actor(p.Generic, p.X, p.Y, p.Z, p.Beta);
            a.Entity = propEntity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            a.Flags |= NoPreClip;
            if (p.Kind == Kind.Backdrop) a.Flags |= ObjBackground;
            texts[SceneOps.AddActor(model, a)] = (Still, Stop);
            placed++;
        }
        // the works: the movement and its pendulum on the north wall, the flat wheels under the beams (each animated, never drawn into the
        // background: they move)
        SceneActorModel Works(int body, int anim, int x, int z, int beta = 0)
        {
            var a = Citadel.CitadelProps.Actor(body, x, FloorY, z, beta);
            a.Entity = worksEntity; a.Anim = anim; a.Flags |= NoPreClip; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            return a;
        }
        texts[SceneOps.AddActor(model, Works(TowerWorks.Movement, TowerWorks.Run, MovementX, NorthFace + 6))] = (Still, Stop);
        texts[SceneOps.AddActor(model, Works(TowerWorks.Pendulum, TowerWorks.Swing, MovementX, NorthFace + 6))] = (Still, Stop);
        texts[SceneOps.AddActor(model, Works(TowerWorks.FlatGears, TowerWorks.Turn, FlatGearsX, NorthFace + 6))] = (Still, Stop);

        // ---- Old Tock
        var tockActor = SceneOps.AddActor(model, tock);
        // the wings on their stand: a carrier, so its track can fly it (GERETRAK.CPP goto_point_3d moves a body only so)
        var wings = Works(TowerWorks.WingsUnwound, TowerWorks.Rest, WingsOnStand.X, WingsOnStand.Z);
        wings.Flags |= RaceTrackScenes.CarrierFlag; wings.Move = 3;
        var wingsActor = SceneOps.AddActor(model, wings);
        // (their flight: up off the stand, round under the works, down to hover over the bench's middle for Tock's instructions -- over the
        // bench and over his head, never where Twinsen stands: ended on the rug, they came down on him and pushed him aside, 2026-12-17)
        var y0 = FloorY;
        var flight = new[]
        {
            Point(WingsOnStand.X, y0 + 700, WingsOnStand.Z),
            Point(WingsOnStand.X - 500, y0 + 1500, WingsOnStand.Z - 700),
            Point(MovementX + 900, y0 + 1700, NorthFace + 1500),
            Point(Bench.X - 700, y0 + 1600, Bench.Z - 660),
            Point(Bench.X - 300, y0 + 1500, Bench.Z + 150),
            Point(Bench.X, y0 + 1250, Bench.Z),
        };
        var standBeta = BeaconDesign.BetaOf(new System.Numerics.Vector2(Stand.X - TockAt.X, Stand.Z - TockAt.Z));
        // (his walk's points: home at his bench's end, before the clock shelves, behind the wings on the dummy)
        var homePoint = Point(TockAt.X, y0, TockAt.Z);
        var shelfPoint = Point(ShelfSpot.X, y0, ShelfSpot.Z);
        var fitPoint = Point(FitSpot.X, y0, FitSpot.Z);

        string Two(string indent, Line first, Line second) =>
            $"{indent}if (0 == var_cube({Turn}))\n{indent}{{\n{indent}    set_var_cube({Turn}, 1);\n{indent}    message_obj({tockActor}, {say(first)});\n{indent}}}\n" +
            $"{indent}else\n{indent}{{\n{indent}    set_var_cube({Turn}, 0);\n{indent}    message_obj({tockActor}, {say(second)});\n{indent}}}\n";
        var q = BeaconDesign.QuestVar;
        var tockLife = $@"void comportement_0()
{{
    if (0 == var_cube({Welcomed}))
    {{
        if ({WelcomeReach} > distance(0))
        {{
            set_var_cube({Welcomed}, 1);
            message({say(Line.ComeIn)});
        }}
    }}
    swif (1 == action())
    {{
        if ({TalkReach} > distance(0))
        {{
            set_track(label_1);
            set_comportement(comportement_1);
        }}
    }}
}}
void comportement_1()
{{
    if (2 == l_track())
    {{
        if ({BeaconDesign.SpringGot} == var_game({q}))
        {{
            cinema_mode(1);
            set_dir_obj(0, NO_MOVE);
            message_obj({tockActor}, {say(Line.Spring)});
            set_track(label_3);
            set_comportement(comportement_3);
        }}
        else
        {{
            if ({BeaconDesign.SpringWanted} > var_game({q}))
            {{
                message_obj({tockActor}, {say(Line.Ask1)});
                message_obj({tockActor}, {say(Line.Ask2)});
                set_var_game({q}, {BeaconDesign.SpringWanted});
                set_var_cube({Turn}, 0);
            }}
            else
            {{
                if ({BeaconDesign.SpringWanted} == var_game({q}))
                {{
{Two("                    ", Line.Reminder, Line.Grumble)}                }}
                else
                {{
                    if ({BeaconDesign.WingsMade} == var_game({q}))
                    {{
{Two("                        ", Line.TickTock, Line.Oil)}                    }}
                    else
                    {{
{Two("                        ", Line.TickTock, Line.Graduated)}                    }}
                }}
            }}
            set_track(label_5);
            set_comportement(comportement_0);
        }}
    }}
}}
void comportement_3()
{{
    if (4 == l_track())
    {{
        set_var_cube({Fitting}, 1);
        set_comportement(comportement_4);
    }}
}}
void comportement_4()
{{
    if (2 == var_cube({Fitting}))
    {{
        set_track(label_1);
        set_comportement(comportement_5);
    }}
}}
void comportement_5()
{{
    if (2 == l_track())
    {{
        message_obj({tockActor}, {say(Line.Instructions)});
        set_var_game({q}, {BeaconDesign.WingsMade});
        set_var_cube({Fitting}, 3);
        set_var_cube({Turn}, 0);
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_track(label_5);
        set_comportement(comportement_0);
    }}
}}
";
        var winding = sounds.Winding >= 0 ? $"sample({sounds.Winding});\n" : "";
        // (his track: 0 pottering -- at his bench, then, walking, over to the clock shelves to tinker and back; 1 turned to Twinsen for a
        // talk, 2 when he is; 3 the spring fitted -- walked round behind the wings on the dummy, his hands at work, the key's ratchet -- 4 when
        // it is; 5 home to his bench after a talk, and pottering again. Without a walk he turns where he stands)
        var tockTrack = walks
            ? $"label(0);\nanim({TockIdle});\nangle({TockRest});\nwait_nb_dizieme(60);\nanim({TockBusy});\nwait_nb_dizieme(30);\nanim({TockIdle});\nwait_nb_dizieme(15);\n" +
              $"anim({TockWalk});\ngoto_point({shelfPoint});\nanim({TockIdle});\nangle(2048);\nwait_nb_dizieme(15);\nanim({TockBusy});\nwait_nb_dizieme(30);\nanim({TockIdle});\nwait_nb_dizieme(10);\n" +
              $"anim({TockWalk});\ngoto_point({homePoint});\ngoto(label_0);\n" +
              $"label(1);\nanim({TockIdle});\nface_twinsen(-1);\nlabel(2);\nstop();\n" +
              $"label(3);\nanim({TockWalk});\ngoto_point({fitPoint});\nanim({TockIdle});\nangle(2048);\nanim({TockBusy});\n{winding}wait_nb_dizieme(16);\n{winding}wait_nb_dizieme(16);\nanim({TockIdle});\nlabel(4);\nstop();\n" +
              $"label(5);\nanim({TockWalk});\ngoto_point({homePoint});\ngoto(label_0);\n"
            : $"label(0);\nanim({TockIdle});\nwait_nb_dizieme(70);\nanim({TockBusy});\nwait_nb_dizieme(30);\ngoto(label_0);\n" +
              $"label(1);\nanim({TockIdle});\nface_twinsen(-1);\nlabel(2);\nstop();\n" +
              $"label(3);\nanim({TockIdle});\nangle({standBeta});\nanim({TockBusy});\n{winding}wait_nb_dizieme(16);\n{winding}wait_nb_dizieme(16);\nanim({TockIdle});\nlabel(4);\nstop();\n" +
              $"label(5);\nanim({TockIdle});\nangle({TockRest});\ngoto(label_0);\n";
        texts[tockActor] = (tockLife, tockTrack);

        var wingsLife = $@"void comportement_0()
{{
    if ({BeaconDesign.WingsMade} <= var_game({q}))
    {{
        suicide();
    }}
    set_comportement(comportement_1);
}}
void comportement_1()
{{
    if (1 == var_cube({Fitting}))
    {{
        body({TowerWorks.WingsWound});
        anim({TowerWorks.Flap});
        set_track(label_1);
        set_comportement(comportement_2);
    }}
}}
void comportement_2()
{{
    if (9 == l_track())
    {{
        set_var_cube({Fitting}, 2);
        set_comportement(comportement_3);
    }}
}}
void comportement_3()
{{
    if (3 == var_cube({Fitting}))
    {{
        suicide();
    }}
}}
";
        var wingsTrack = "label(0);\nstop();\nlabel(1);\nspeed(900);\n" + string.Concat(flight.Select(p => $"goto_point_3d({p});\n")) + "label(9);\nstop();\n";
        texts[wingsActor] = (wingsLife, wingsTrack);

        // ---- the scripts
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"Old Tock's clock tower left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"Old Tock's clock tower left out: {e}")); return null; }
        log.Add($"Old Tock's clock tower: scene {Scene}, {placed} things placed, the works' 3, Old Tock actor {tockActor}, his wings actor {wingsActor}, {model.Actors.Count} actors, {model.TrackPoints.Count} points");
        return result.Record!;
    }
}
