using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Beacon;

// Beacon Head's scene (408, BeaconDesign.Scene: the island's new cube, made by the island's build from the plateau's scene): its people
// and the flight school's course (the user, 2026-12-17: "we could have Twinsen have to get clockwork wings to take part in the
// flight-school"; docs/LBRA_WALKTHROUGH.md, "Beacon Head and the clockwork wings"):
//   - the flight instructor on the meadow by the landing deck, facing it: no wings, no lessons -- he sends Twinsen to Old Tock (the quest's
//     variable to AskedTock); once Tock has made the wings, the course; and each flight's result as it comes in (the engine's GlideResult,
//     put back to 0): passed (the first time his badge -- a clover box -- and the quest Graduated), a hoop missed, into the sea, off the deck;
//   - a cadet resting by the deck, a cadet at the launch's root on the crag (the starter: Action on the deck to set off), and two cadets
//     flying round over the cove (the game's own flying Mosquibee, entity 132, its flying animation 289, along loops of track points at
//     their own heights, as the throne room's own flier goes);
//   - the keeper of the Glow-worm Light by its door: before Tock wants his spring, the glow-worms; then the spring (SpringGot) and a clue
//     -- the black car in the cove one night;
//   - the clockwork wings on Twinsen's back (BackWings: an actor the engine puts there, RACEGLIDE.CPP glide_wings=) once they are his --
//     here, and folded in Old Tock's tower (glide_wear=), where Tock gives them;
//   - the course, for the engine: the game folder's BEACON.TXT (RACEGLIDE.CPP reads it as the skate park's SKATEPARK.TXT is read): the
//     launch's top, the hoops, the landing deck, where a splash puts him, the variables and the gold time.
internal static class BeaconScene
{
    public const string CourseFile = "BEACON.TXT";
    // the gold time (hundredths of a second): a clean, quick flight (RACEGLIDE's autopilot flies it in about 26 s)
    public const int GoldCs = 3000;
    // the flight's result as the engine sets it (RACEGLIDE.CPP): 1 flying, 2 passed, 3 a hoop missed, 4 the sea, 5 off the deck, 6 passed
    // under the gold time
    public const int Flying = 1, Passed = 2, Missed = 3, Sea = 4, OffDeck = 5, PassedGold = 6;
    // (Twinsen's behaviour in his car: no talking from the car)
    private const int Driving = 12;
    private const int TalkReach = 1500;
    // the game's Mosquibees: the flier (the throne room's, scene 104's actor 19: its flying animation), the throne room's guard (104's
    // actor 3), the throne room's attendant (104's actor 6), and the arrival's flier standing by the landing (105's actor 8) for the
    // resting cadet and the starter -- the throne room's flier would fly off in its idle animation, and the honey-pot Mosquibee (103's
    // actor 6, the bearded one) is Old Tock's look
    private const int RestingScene = 105, RestingActor = 8;
    private const int FlierScene = 104, FlierActor = 19, FlyAnim = 289, GuardScene = 104, GuardActor = 3, AttendantScene = 104, AttendantActor = 6;

    // places (cells of the cube, x east, z south) and facings
    private static readonly (float X, float Z, int Beta) Instructor = (31f, 37.2f, 3072), Resting = (31.6f, 39.4f, 2700), Starter = (55.2f, 12.7f, 3072),
        Keeper = (15.6f, 11.7f, 0), Reset = (31f, 31.6f, 0);
    // the fliers' loops over the cove (cells), each at its own height
    private static readonly (float X, float Z)[] LoopA = { (38, 4), (26, 4), (21, 12), (23, 22), (36, 25), (40, 15) };
    private static readonly (float X, float Z)[] LoopB = { (35, 18), (27, 20), (24, 10), (31, 3), (39, 8) };
    private const int LoopAHigh = 3600, LoopBHigh = 2700;

    public enum Line
    {
        NoWings, TryTock, SeeTock, HasWings, PassedFirst, PassedAgain, Gold, MissedHoop, Wet, OffTheDeck, Again,
        KeeperWorms, KeeperSpring, KeeperClue, KeeperLater,
        StarterNo, StarterGo,
        CadetHoop, CadetBreakfast,
    }

    public static readonly string[][] Lines =
    {
        new[]
        {
            "Wings, or no lessons! And no motors in my sky: that board of yours stays on the ground.",
            "Des ailes, ou pas de leçons ! Et pas de moteurs dans mon ciel : ta planche reste au sol.",
            "Flügel, oder keine Stunden! Und keine Motoren in meinem Himmel: Dein Brett bleibt am Boden.",
            "¡Alas, o no hay clases! Y nada de motores en mi cielo: esa tabla tuya se queda en el suelo.",
            "Ali, o niente lezioni! E niente motori nel mio cielo: quella tua tavola resta a terra.",
            "Asas, ou nada de aulas! E nada de motores no meu céu: essa tua prancha fica no chão.",
        },
        new[]
        {
            "Wingless? Try Old Tock in the clock tower. He's forever building wings for folk born without.",
            "Sans ailes ? Va voir le vieux Tock dans la tour de l'horloge. Il passe son temps à fabriquer des ailes pour ceux qui sont nés sans.",
            "Ohne Flügel? Versuch's beim alten Tock im Uhrturm. Der baut ständig Flügel für Leute, die ohne geboren sind.",
            "¿Sin alas? Prueba con el viejo Tock, en la torre del reloj. Siempre está construyendo alas para quien nació sin ellas.",
            "Senza ali? Prova dal vecchio Tock, nella torre dell'orologio. Costruisce sempre ali per chi è nato senza.",
            "Sem asas? Experimenta o velho Tock, na torre do relógio. Está sempre a construir asas para quem nasceu sem elas.",
        },
        new[]
        {
            "Old Tock's your Mosquibee. The clock tower, up on the rise to the west.",
            "C'est le vieux Tock qu'il te faut. La tour de l'horloge, sur la butte à l'ouest.",
            "Der alte Tock ist dein Mann. Der Uhrturm, oben auf der Anhöhe im Westen.",
            "El viejo Tock es tu Mosquibee. La torre del reloj, en lo alto de la loma, al oeste.",
            "Il vecchio Tock è il Mosquibee che fa per te. La torre dell'orologio, sull'altura a ovest.",
            "O velho Tock é o Mosquibee de que precisas. A torre do relógio, no alto da colina, a oeste.",
        },
        new[]
        {
            "Those are Tock's! Up to the launch on the crag, then. Action on the deck sets you off, Action flaps, the arrows steer. Every hoop in order, then land on this deck.",
            "Ce sont celles de Tock ! Monte donc à la piste d'envol sur le rocher. Action sur la piste pour t'élancer, Action pour battre des ailes, les flèches pour diriger. Tous les anneaux dans l'ordre, puis pose-toi sur cette plateforme.",
            "Das sind Tocks! Dann rauf zur Startrampe auf dem Felsen. Aktion auf der Rampe, und du startest, Aktion zum Flattern, die Pfeile zum Lenken. Alle Ringe der Reihe nach, dann lande auf dieser Plattform.",
            "¡Esas son de Tock! Sube entonces a la rampa de despegue del peñasco. Acción en la rampa para salir, Acción para aletear, las flechas para dirigir. Todos los aros en orden, y luego aterriza en esta plataforma.",
            "Quelle sono di Tock! Allora sali alla rampa di lancio sulla rupe. Azione sulla rampa per partire, Azione per battere le ali, le frecce per sterzare. Tutti gli anelli in ordine, poi atterra su questa piattaforma.",
            "Essas são do Tock! Então sobe à rampa de lançamento no penhasco. Ação na rampa para partires, Ação para bater as asas, as setas para dirigir. Todas as argolas por ordem, e depois aterra nesta plataforma.",
        },
        new[]
        {
            "All the hoops and on the deck! Here's your badge, cadet. Well flown.",
            "Tous les anneaux, et sur la plateforme ! Voici ton insigne, cadet. Beau vol.",
            "Alle Ringe und auf der Plattform! Hier ist dein Abzeichen, Kadett. Gut geflogen.",
            "¡Todos los aros y sobre la plataforma! Aquí tienes tu insignia, cadete. Buen vuelo.",
            "Tutti gli anelli e sulla piattaforma! Ecco il tuo distintivo, cadetto. Bel volo.",
            "Todas as argolas e na plataforma! Aqui tens o teu distintivo, cadete. Bem voado.",
        },
        new[]
        {
            "All the hoops and on the deck! Well flown, cadet.",
            "Tous les anneaux, et sur la plateforme ! Beau vol, cadet.",
            "Alle Ringe und auf der Plattform! Gut geflogen, Kadett.",
            "¡Todos los aros y sobre la plataforma! Buen vuelo, cadete.",
            "Tutti gli anelli e sulla piattaforma! Bel volo, cadetto.",
            "Todas as argolas e na plataforma! Bem voado, cadete.",
        },
        new[]
        {
            "What a time! You fly like the Queen's own guard.",
            "Quel temps ! Tu voles comme la garde de la Reine en personne.",
            "Was für eine Zeit! Du fliegst wie die Leibgarde der Königin.",
            "¡Menudo tiempo! Vuelas como la mismísima guardia de la Reina.",
            "Che tempo! Voli come la guardia personale della Regina.",
            "Que tempo! Voas como a própria guarda da Rainha.",
        },
        new[]
        {
            "You missed a hoop. The course is every hoop, in order. Again!",
            "Tu as manqué un anneau. Le parcours, c'est tous les anneaux, dans l'ordre. Recommence !",
            "Du hast einen Ring verpasst. Die Strecke heißt: alle Ringe, der Reihe nach. Noch mal!",
            "Te has saltado un aro. El recorrido son todos los aros, en orden. ¡Otra vez!",
            "Hai mancato un anello. Il percorso sono tutti gli anelli, in ordine. Di nuovo!",
            "Falhaste uma argola. O percurso são todas as argolas, por ordem. Outra vez!",
        },
        new[]
        {
            "Wet wings! Dry off and climb back up.",
            "Les ailes mouillées ! Sèche-toi et remonte là-haut.",
            "Nasse Flügel! Trockne dich ab und kletter wieder rauf.",
            "¡Alas mojadas! Sécate y vuelve a subir.",
            "Ali bagnate! Asciugati e risali lassù.",
            "Asas molhadas! Seca-te e volta a subir.",
        },
        new[]
        {
            "Down, but not on the deck! On the deck, cadet, every time.",
            "Posé, mais pas sur la plateforme ! Sur la plateforme, cadet, à chaque fois.",
            "Gelandet, aber nicht auf der Plattform! Auf der Plattform, Kadett, jedes Mal.",
            "¡Abajo, pero no en la plataforma! En la plataforma, cadete, siempre.",
            "A terra, ma non sulla piattaforma! Sulla piattaforma, cadetto, ogni volta.",
            "Em terra, mas não na plataforma! Na plataforma, cadete, sempre.",
        },
        new[]
        {
            "Fly it again whenever you like. Beat your best!",
            "Refais-le quand tu veux. Bats ton record !",
            "Flieg sie, so oft du willst. Schlag deine Bestzeit!",
            "Vuélalo otra vez cuando quieras. ¡Supera tu mejor tiempo!",
            "Rifallo quando vuoi. Batti il tuo record!",
            "Voa outra vez quando quiseres. Bate o teu melhor tempo!",
        },
        new[]
        {
            "The glow-worms keep the light for me now. Lovely and green, and they never need oiling.",
            "Ce sont les vers luisants qui gardent la lumière pour moi, maintenant. Joliment verts, et jamais besoin de les huiler.",
            "Die Glühwürmchen halten jetzt das Licht für mich. Schön grün, und nie muss man sie ölen.",
            "Ahora las luciérnagas mantienen la luz por mí. Verdes y preciosas, y nunca hay que engrasarlas.",
            "Ora sono le lucciole a tenere la luce per me. Verdi e bellissime, e non vanno mai oliate.",
            "Agora são os pirilampos que mantêm a luz por mim. Verdes e lindos, e nunca é preciso olear.",
        },
        new[]
        {
            "Tock's spring? I haven't needed it since the glow-worms moved in. They shine on their own: no turning, no winding. Take it, with my thanks.",
            "Le ressort de Tock ? Je n'en ai plus eu besoin depuis que les vers luisants se sont installés. Ils brillent tout seuls : rien à tourner, rien à remonter. Prends-le, et merci.",
            "Tocks Feder? Die brauche ich nicht mehr, seit die Glühwürmchen eingezogen sind. Die leuchten von selbst: nichts zu drehen, nichts aufzuziehen. Nimm sie, mit meinem Dank.",
            "¿El resorte de Tock? No lo necesito desde que llegaron las luciérnagas. Brillan solas: nada que girar, nada que dar cuerda. Llévatelo, y gracias.",
            "La molla di Tock? Non mi serve più da quando sono arrivate le lucciole. Brillano da sole: niente da girare, niente da caricare. Prendila, e grazie.",
            "A mola do Tock? Não preciso dela desde que os pirilampos se mudaram para cá. Brilham sozinhos: nada para rodar, nada para dar corda. Leva-a, e obrigado.",
        },
        new[]
        {
            "Strange thing, a few nights back: a black car, no lights, rolled onto a barge in the cove and slipped off towards Celebration.",
            "Drôle de chose, il y a quelques nuits : une voiture noire, tous feux éteints, est montée sur une barge dans la crique et a filé vers Celebration.",
            "Seltsame Sache, vor ein paar Nächten: Ein schwarzer Wagen, ohne Licht, rollte in der Bucht auf einen Lastkahn und glitt davon, Richtung Celebration.",
            "Algo raro, hace unas noches: un coche negro, sin luces, subió a una barcaza en la cala y se escabulló hacia Celebration.",
            "Una cosa strana, qualche notte fa: un'auto nera, a fari spenti, è salita su una chiatta nella caletta ed è scivolata via verso Celebration.",
            "Uma coisa estranha, há umas noites: um carro preto, sem luzes, subiu para uma barcaça na enseada e escapuliu-se na direção de Celebration.",
        },
        new[]
        {
            "Mind you don't fly into my light. The glow-worms hate a fuss.",
            "Fais attention à ne pas foncer dans ma lumière. Les vers luisants détestent qu'on les dérange.",
            "Pass auf, dass du nicht in mein Licht fliegst. Die Glühwürmchen hassen Aufregung.",
            "Cuidado no te estrelles contra mi luz. Las luciérnagas odian el jaleo.",
            "Attento a non volare contro la mia luce. Le lucciole odiano il trambusto.",
            "Cuidado para não voares contra a minha luz. Os pirilampos detestam confusões.",
        },
        new[]
        {
            "No wings, no flying. Captain's orders!",
            "Pas d'ailes, pas de vol. Ordre du capitaine !",
            "Keine Flügel, kein Fliegen. Befehl des Hauptmanns!",
            "Sin alas, no se vuela. ¡Órdenes del capitán!",
            "Niente ali, niente volo. Ordini del capitano!",
            "Sem asas, não se voa. Ordens do capitão!",
        },
        new[]
        {
            "Wound up? Action on the deck and off you go. Flap with Action, but mind the spring!",
            "Remonté ? Action sur la piste, et c'est parti. Bats des ailes avec Action, mais ménage le ressort !",
            "Aufgezogen? Aktion auf der Rampe, und los geht's. Flattern mit Aktion, aber denk an die Feder!",
            "¿Con cuerda? Acción en la rampa y adelante. Aletea con Acción, ¡pero cuida el resorte!",
            "Carico? Azione sulla rampa e via. Batti le ali con Azione, ma risparmia la molla!",
            "Com corda? Ação na rampa e lá vais tu. Bate as asas com Ação, mas poupa a mola!",
        },
        new[]
        {
            "Bzz! Watch the third hoop, it's further than it looks!",
            "Bzz ! Attention au troisième anneau, il est plus loin qu'il n'en a l'air !",
            "Bzz! Pass auf beim dritten Ring, der ist weiter weg, als er aussieht!",
            "¡Bzz! Ojo con el tercer aro, ¡está más lejos de lo que parece!",
            "Bzz! Occhio al terzo anello, è più lontano di quanto sembri!",
            "Bzz! Cuidado com a terceira argola, está mais longe do que parece!",
        },
        new[]
        {
            "The captain makes us fly the course a hundred times before breakfast.",
            "Le capitaine nous fait faire le parcours cent fois avant le petit-déjeuner.",
            "Der Hauptmann lässt uns die Strecke hundertmal vor dem Frühstück fliegen.",
            "El capitán nos hace volar el recorrido cien veces antes del desayuno.",
            "Il capitano ci fa volare il percorso cento volte prima di colazione.",
            "O capitão obriga-nos a voar o percurso cem vezes antes do pequeno-almoço.",
        },
    };

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(BeaconDesign.Scene)) { log.Add($"Beacon Head's people left out: no scene {BeaconDesign.Scene}"); return log; }
        var originals = RaceTrackService.OriginalScenes(store);
        SceneActorModel? Copy(int scene, int actor) => originals.SceneExists(scene) ? originals.Load(scene).Actors.ElementAtOrDefault(actor)?.Clone() : null;
        var guard = Copy(GuardScene, GuardActor);
        var attendant = Copy(AttendantScene, AttendantActor);
        var flier = Copy(FlierScene, FlierActor);
        var resting = Copy(RestingScene, RestingActor);
        if (guard is null || attendant is null || flier is null || resting is null) { log.Add("Beacon Head's people left out: the game's Mosquibees aren't in its scenes"); return log; }
        // (the throne room's flier has no body until its track's body(0): a track only starts in DoDir, which skips an actor with none -- there its life starts it)
        flier.Body = 0;
        var first = RaceTrackStory.GroupB.AddLines(gameDirectory, BeaconDesign.Texts, Lines, log, "Beacon Head's people's");
        int Say(Line l) => first + (int)l;
        var wingsActor = -1;
        // (Old Tock's wings on Twinsen's back, once they are his: BackWings)
        var wingsEntity = BackWings.Install(gameDirectory, log);
        RaceTrackStory.GroupB.EditScene(store, BeaconDesign.Scene, log, "Beacon Head's people: the flight instructor, the cadets, the keeper of the Glow-worm Light", model =>
        {
            var adds = new List<Action<SceneScripts>>();
            SceneActorModel Stood(SceneActorModel a, (float X, float Z, int Beta) at)
            {
                var b = a.Clone();
                b.X = (int)(at.X * 512); b.Z = (int)(at.Z * 512); b.Y = (int)Math.Round(BeaconDesign.GroundAt(b.X, b.Z)); b.Beta = at.Beta;
                return b;
            }
            adds.Add(RaceTrackStory.GroupB.Add(model, Stood(guard, Instructor), InstructorLife(Say)));
            adds.Add(RaceTrackStory.GroupB.Add(model, Stood(resting, Resting), Talker(Alternate(2, Say(Line.CadetHoop), Say(Line.CadetBreakfast)))));
            adds.Add(RaceTrackStory.GroupB.Add(model, Stood(resting, Starter), Talker($@"            if ({BeaconDesign.WingsMade} <= var_game({BeaconDesign.QuestVar}))
            {{
                message({Say(Line.StarterGo)});
            }}
            else
            {{
                message({Say(Line.StarterNo)});
            }}")));
            adds.Add(RaceTrackStory.GroupB.Add(model, Stood(attendant, Keeper), Talker(KeeperTalk(Say))));
            // the fliers: level loops at their own heights, the throne room's flier's way (goto_point, its flying animation)
            foreach (var (loop, high, start) in new[] { (LoopA, LoopAHigh, 0), (LoopB, LoopBHigh, 2) })
            {
                var points = loop.Select(p => SceneOps.AddTrackPoint(model, new SceneTrackPoint((int)(p.X * 512), high, (int)(p.Z * 512)))).ToList();
                var a = flier.Clone();
                var at = loop[start];
                a.X = (int)(at.X * 512); a.Z = (int)(at.Z * 512); a.Y = high; a.Beta = 0;
                a.Anim = FlyAnim;
                a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
                a.Move = 3;   // (its track)
                var index = SceneOps.AddActor(model, a);
                var order = points.Skip(start + 1).Concat(points.Take(start + 1));
                var track = $"label(0);\nbody(0);\nanim({FlyAnim});\n" + string.Concat(order.Select(p => $"goto_point({p});\n")) + "goto(label_0);\n";
                adds.Add(scripts => { scripts.SetText(index, ScriptKind.Life, "void comportement_0()\n{\n}\n"); scripts.SetText(index, ScriptKind.Track, track); });
            }
            if (wingsEntity >= 0)
            {
                // (out of sight until the engine puts it on his back)
                var w = Citadel.CitadelProps.Actor(BackWings.Folded, (int)(Reset.X * 512), -20000, (int)(Reset.Z * 512));
                w.Entity = wingsEntity; w.Armor = BackWings.WalkOver; w.Life = new byte[] { 0 }; w.Track = new byte[] { 0 };
                wingsActor = SceneOps.AddActor(model, w);
            }
            return scripts => { foreach (var a in adds) a(scripts); };
        });
        // (and in Old Tock's tower: they leave his bench for Twinsen's back as the quest reaches WingsMade)
        var towerWingsActor = -1;
        if (wingsEntity >= 0 && store.SceneExists(BeaconDesign.TowerScene))
            RaceTrackStory.GroupB.EditScene(store, BeaconDesign.TowerScene, log, "the clockwork wings on Twinsen's back in Old Tock's tower", model =>
            {
                var (dx, _, dz) = ClockTowerRoom.DoorArrival;
                var w = Citadel.CitadelProps.Actor(BackWings.Folded, dx, -20000, dz);
                w.Entity = wingsEntity; w.Armor = BackWings.WalkOver; w.Life = new byte[] { 0 }; w.Track = new byte[] { 0 };
                towerWingsActor = SceneOps.AddActor(model, w);
                return _ => { };
            });
        var sounds = BeaconSounds.Install(gameDirectory);
        File.WriteAllLines(Path.Combine(gameDirectory, CourseFile), CourseLines(wingsActor, towerWingsActor, sounds));
        log.Add($"Beacon Head's flight school: {CourseFile} -- the launch's top {BeaconDesign.LaunchTop}, {BeaconDesign.Hoops.Length} hoops, the landing deck's top {BeaconDesign.DeckTop}, gold under {GoldCs / 100.0:0.00} s; its sounds {(sounds.Flap >= 0 ? $"SAMPLES.HQR {sounds.Flap}-{sounds.Wind}" : "none (no SAMPLES.HQR)")}");
        return log;
    }

    // The engine's course (RACEGLIDE.CPP): BEACON.TXT
    public static IEnumerable<string> CourseLines(int wingsActor, int towerWingsActor, (int Flap, int Hoop, int Splash, int Land, int Wind) sounds)
    {
        int C(float cells) => (int)Math.Round(cells * 512);
        yield return $"glide_scene={BeaconDesign.Scene}";
        yield return $"glide_need={BeaconDesign.QuestVar} {BeaconDesign.WingsMade}";
        yield return $"glide_launch={C(BeaconDesign.LaunchTipX)} {C(BeaconDesign.LaunchZ) - BeaconDesign.LaunchHalf} {C(BeaconDesign.LaunchRootX) + 400} {C(BeaconDesign.LaunchZ) + BeaconDesign.LaunchHalf} {BeaconDesign.LaunchTop} 3072";
        for (var k = 0; k < BeaconDesign.Hoops.Length; k++)
        {
            var at = BeaconDesign.HoopAt(k);
            yield return $"glide_hoop={(int)at.X} {BeaconDesign.Hoops[k].Y} {(int)at.Y} {BeaconDesign.HoopRadius} {BeaconDesign.BetaOf(BeaconDesign.HoopWay(k))}";
        }
        yield return $"glide_deck={(int)BeaconDesign.Deck.X} {(int)BeaconDesign.Deck.Y} 1200 {BeaconDesign.DeckTop}";
        var (rx, rz) = (C(Reset.X), C(Reset.Z));
        yield return $"glide_reset={rx} {(int)Math.Round(BeaconDesign.GroundAt(rx, rz)) + 20} {rz} {Reset.Beta}";
        yield return $"glide_vars={BeaconDesign.ResultVar} {BeaconDesign.BestVar} {BeaconDesign.GoldVar} {GoldCs}";
        yield return "glide_flaps=12";
        if (wingsActor > 0) yield return $"glide_wings={wingsActor} {BackWings.Folded} {BackWings.Open} {BackWings.Flap}";
        if (wingsActor > 0 && towerWingsActor > 0) yield return $"glide_wear={BeaconDesign.TowerScene} {towerWingsActor}";
        // (the hall's doors: out of each exactly, facing out of the door -- HallOfQueens.DoorLines)
        foreach (var door in HallOfQueens.DoorLines()) yield return door;
        if (sounds.Flap >= 0) yield return $"glide_sounds={sounds.Flap} {sounds.Hoop} {sounds.Splash} {sounds.Land} {sounds.Wind}";
    }

    // ---- the scripts
    // Someone who says `talk` when Twinsen, on foot, presses Action near them
    private static string Talker(string talk, string extra = "") => $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
{extra}    swif (1 == action())
    {{
        if ({TalkReach} > distance(0) && {Driving} != comportement_hero())
        {{
{talk}
        }}
    }}
}}
";
    // Two lines in turn (a scene variable keeps whose turn it is)
    private static string Alternate(int sceneVar, int a, int b) => $@"            if (0 == var_cube({sceneVar}))
            {{
                message({a});
                set_var_cube({sceneVar}, 1);
            }}
            else
            {{
                message({b});
                set_var_cube({sceneVar}, 0);
            }}";

    // The instructor: a flight's result as it comes in, put back to 0; Action, by the quest
    private static string InstructorLife(Func<Line, int> say)
    {
        int q = BeaconDesign.QuestVar, r = BeaconDesign.ResultVar;
        var passed = $@"                if ({BeaconDesign.Graduated} > var_game({q}))
                {{
                    message({say(Line.PassedFirst)});
                    set_var_game({q}, {BeaconDesign.Graduated});
                    inc_clover_box();
                }}
                else
                {{
                    message({say(Line.PassedAgain)});
                }}";
        var result = $@"    if ({Passed} <= var_game({r}))
    {{
        if ({Passed} == var_game({r}) || {PassedGold} == var_game({r}))
        {{
{passed}
            if ({PassedGold} == var_game({r}))
            {{
                message({say(Line.Gold)});
            }}
        }}
        if ({Missed} == var_game({r}))
        {{
            message({say(Line.MissedHoop)});
        }}
        if ({Sea} == var_game({r}))
        {{
            message({say(Line.Wet)});
        }}
        if ({OffDeck} == var_game({r}))
        {{
            message({say(Line.OffTheDeck)});
        }}
        set_var_game({r}, 0);
    }}
";
        var talk = $@"            if ({BeaconDesign.Graduated} <= var_game({q}))
            {{
                message({say(Line.Again)});
            }}
            else
            {{
                if ({BeaconDesign.WingsMade} == var_game({q}))
                {{
                    message({say(Line.HasWings)});
                }}
                else
                {{
                    if (0 == var_game({q}))
                    {{
                        message({say(Line.NoWings)});
                        message({say(Line.TryTock)});
                        set_var_game({q}, {BeaconDesign.AskedTock});
                    }}
                    else
                    {{
                        message({say(Line.SeeTock)});
                    }}
                }}
            }}";
        return Talker(talk, result);
    }

    // The keeper: the glow-worms; Tock's spring once Tock wants it, and the black car; after, the car or his light in turn
    private static string KeeperTalk(Func<Line, int> say)
    {
        int q = BeaconDesign.QuestVar;
        return $@"            if ({BeaconDesign.SpringWanted} == var_game({q}))
            {{
                message({say(Line.KeeperSpring)});
                set_var_game({q}, {BeaconDesign.SpringGot});
                message({say(Line.KeeperClue)});
            }}
            else
            {{
                if ({BeaconDesign.SpringGot} <= var_game({q}))
                {{
{Alternate(1, say(Line.KeeperClue), say(Line.KeeperLater)).Replace("\n            ", "\n                    ").Replace("            if (0", "                    if (0")}
                }}
                else
                {{
                    message({say(Line.KeeperWorms)});
                }}
            }}";
    }
}
