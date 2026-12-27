using System.IO;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The story's ways from island to island, once every track of a build is built (RaceTrackService.Build, after its tracks; BuildFiles itself
// when it builds one track alone).
//   - Its doors into scenes past 255 (a change_cube names a scene up to 255 only): the lava lake's ship to the Francos (scene 95 into 257,
//     chapter 6 to 7), the volcano ferryman's boat to Island CX (130 into 343, chapter 11 to 12), the soldiers' transport from Island CX to
//     the palace (343 into the palace race's start, chapter 12 to 13). Each island's story asks for its door (PendingTravel) and it is put
//     in here, at the end: the island it goes to may be built after the one it leaves -- the volcano before Island CX Mk2, whose start
//     scene its track's build makes ("no Island CX start scene in the folder: the ferryman's boat goes nowhere", allstory14, 2026-11-05)
//     -- and a later track on the same scene clears doors from its road -- the statue track's, on scene 95 too, took the lava lake's ship
//     as "a door under the road's surface" (in the other weather's file: the lava lake's road isn't the statue's). Where Twinsen comes out
//     is the scene's start as it is then, after its own track has put it on the grid.
//   - Then every travel the story's scenes make is looked at in the finished folder (CheckTravels), and any that goes nowhere is said in
//     the build's log as a WARNING: a change_cube to a scene the folder hasn't got, a set_change_cube(n, 1) with no door n in its scene, a
//     door into a scene that isn't there -- each only where the game's own scene didn't already have it so.
//   - And the game's own ways that would take Twinsen past a chapter, or into a place he can't get out of, shut in the story
//     (RetailTravels): Otringal's prison and harbour taxi, the Francos' taxis, the Desert's ferry office, Johnny Rocket's ring.
internal static partial class RaceTrackStory
{
    // A door a story asks for: in `Scene`, into `Target`, off until the story's script switches it on (set_change_cube(`Switch`, 1)).
    // `Door` makes it from the scene as it is once every track is built (its start may have moved since: the statue track's grid is scene
    // 95's start, where the lava lake's ship waits): the zone's box and, from the target's start, how far Twinsen comes out from it (the
    // zone's corner is that far before the place round which it was put: he comes out where he stood in it, from its corner). `What`: for
    // the log. `Stand`: people put in the scene first, who switch the door on (the taxi at Celebration Island's dock: put in once every
    // track is built, as the door is -- the statue track, built after the lava lake, takes anyone standing on its road out of scene 95).
    // `Landing`: where in the target he comes out instead (cube-local) -- the giant taxi's deck at the Francos, where the descent begins,
    // so that the scene's camera opens on it, not on the start line far off (2026-12-03)
    public sealed record PendingTravel(int Scene, int Target, int Switch, string What, Func<SceneModel, (SceneZoneModel Zone, (int X, int Y, int Z) Offset)> Door,
        Func<SceneModel, Action<SceneScripts>>? Stand = null, (int X, int Y, int Z)? Landing = null);

    // A door round a place in a scene (cube-local), `reach` either way, from height `y0` to `y1`, into `target`, Twinsen coming out at
    // the target's start raised by `dy`: the zone (its landing still to add the target's start to) and that offset
    public static (SceneZoneModel Zone, (int X, int Y, int Z) Offset) DoorRound(int x, int z, int reach, int y0, int y1, int target, int zoneSwitch, int dy)
    {
        static int Clamp(int v) => Math.Clamp(v, 0, IslandFile.CubeSize - 1);
        (int X, int Y, int Z) offset = (-(x - Clamp(x - reach)), dy, -(z - Clamp(z - reach)));
        return (new SceneZoneModel
        {
            Type = 0, Num = target, X0 = Clamp(x - reach), X1 = Clamp(x + reach), Z0 = Clamp(z - reach), Z1 = Clamp(z + reach), Y0 = y0, Y1 = y1,
            Info = new[] { offset.X, offset.Y, offset.Z, 0, zoneSwitch, 0, 0, 0 },
        }, offset);
    }

    // The game's own ways shut, the doors asked for put in, then the check. `story`: the build's islands with the story (none: nothing
    // looked at).
    public static List<string> Travels(string gameDirectory, IReadOnlyList<PendingTravel> pending, IReadOnlyCollection<RaceTrackIsland> story)
    {
        var log = new List<string>();
        if (story.Count == 0 && pending.Count == 0) return log;
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var changes = new Dictionary<int, SceneModel>();
        // (the people a door's story puts in first, saved before any scene here is read)
        // (not where the door would go nowhere: the taxi's driver at Celebration Island sending Twinsen to a taxi with no way on)
        foreach (var p in pending)
            if (p.Stand is not null && store.SceneExists(p.Target)) GroupB.EditScene(store, p.Scene, log, $"{p.What}: its people", p.Stand);
        RetailTravels(gameDirectory, store, changes, story, log);
        SceneModel Model(int scene) => changes.TryGetValue(scene, out var m) ? m : changes[scene] = store.Load(scene);
        foreach (var p in pending)
        {
            if (!store.SceneExists(p.Target)) { log.Add($"WARNING: the story's travel {p.What} (scene {p.Scene} into scene {p.Target}) goes nowhere: no scene {p.Target} in the folder"); continue; }
            if (!store.SceneExists(p.Scene)) { log.Add($"WARNING: the story's travel {p.What}: no scene {p.Scene} to put its door in"); continue; }
            var model = Model(p.Scene);
            var zoneSwitch = p.Switch;
            if (!SetsChangeCube(model, p.Scene, zoneSwitch)) { log.Add($"WARNING: the story's travel {p.What}: nothing in scene {p.Scene} switches its door on (set_change_cube({zoneSwitch}, 1)) -- left out"); continue; }
            var to = store.Load(p.Target).Hero;
            var (zone, offset) = p.Door(model);
            zone.Num = p.Target;
            if (p.Landing is { } land) (zone.Info[0], zone.Info[1], zone.Info[2]) = land;
            else (zone.Info[0], zone.Info[1], zone.Info[2]) = (to.X + offset.X, to.Y + offset.Y, to.Z + offset.Z);
            zone.Info[4] = zoneSwitch;
            try { SceneOps.AddZone(model, zone); }
            catch (SceneEditException e) { log.Add($"WARNING: the story's travel {p.What}: {e.Message}"); continue; }
            log.Add($"scene {p.Scene}: {p.What}: a door ({zone.X0}..{zone.X1}, {zone.Y0}..{zone.Y1}, {zone.Z0}..{zone.Z1}) into scene {p.Target} (switch {zoneSwitch}), Twinsen out at ({zone.Info[0]},{zone.Info[1]},{zone.Info[2]})");
        }
        if (changes.Count > 0) store.SaveMany(changes.Select(c => new SceneChange(c.Key, c.Value, null)).ToList(), allowErrors: true);
        if (story.Count > 0) log.AddRange(CheckTravels(store));
        return log;
    }

    // ---- The game's own ways, shut in the story ------------------------------------------------------------------------------------
    // (the review of allstory14, 2026-11-05: E:\dump\TEMP\sweep\findings_island2.md #2, findings_island4.md #1, #2, #5, findings_rest.md 8-2)
    //   - Otringal's prison: the race-track mode holds variable 83 at 4 (RaceTrackIsland.Otringal's HeldVars: the space port's guard gone,
    //     the arrest in scene 86 skipped, the halls' doors 10 and 11 shut), and scene 84 starts Twinsen in his cell while it is 4 or under --
    //     its way out needs 5, which the hold undoes: a door into the prison is a door into a cell for good. Scene 90's (the town's) doors
    //     into the prison's entrance (scene 83, switches 1 and 2) and into the prison itself (84) are taken out.
    //   - Otringal's harbour taxi (scene 87, Leontine): 100 zlitos to Celebration Island in chapter 5, past the race, the Fragment and
    //     Johnny Rocket's flight (inc_chapter) -- in chapter 5 and before, the driver won't go (OtringalTaxiLines).
    //   - Johnny Rocket in his hotel room (scene 79): the game's dissidents' quest gives the Dissidents' Ring (item 16) there -- the
    //     story's ring is the Mosquibees' hide-out's (chapter 10), and item 16 is Dottie's flask -- he isn't there (and Twinsen's arrival
    //     in the room, which waits on him, doesn't play).
    //   - The Francos' taxis (scene 109): 5 zlitos to Otringal or Celebration Island -- islands of chapters 5 and 6, from chapter 7's.
    //     With Celebration Island in the story, to Celebration Island only, on foot, 5 zlitos with either driver (the game's first took
    //     none), till the statue rises, and back from its dock (LavaLake's TaxiStand); his car waits on the Francos (CarWaitsFrancos), and
    //     nobody in the village is talked to from the car. Without it, gone: the Francos are left by the Elevator Platform's way, the race's.
    //   - The Desert's ferry office (scene 40) and the harbour (scene 65): a ticket back to Citadel Island whenever Twinsen has none, as
    //     the town circuit's office sells one to the Desert from its win on (the user, 2026-11-17: "We need to allow Twinsen to buy ferry
    //     tickets both to and from Citadel Island after he's won the Citadel 2 race") -- the clerk there in every chapter (the game's
    //     takes him away in its own chapter 4, the story's Emerald Moon), and the ferry boarding with it. (Till then the clerk sold none
    //     before chapter 4 and none boarded: DesertFerryLines, its line, is kept in the island's texts, unsaid.)
    //   - Island CX Mk2's copies of the game's Island CX outside (scenes 340-343): its door into scene 179 (walked into from scene 340's
    //     side, x 256, in chapter 12: on to the game's own Island CX, scene 110) taken out, and the Action spot (zone 1) whose ride goes to
    //     scene 176 (on to the Mosquibees' throne room and scene 110) shut from chapter 12 -- both reached in headless runs of the
    //     2026-11-05 build. (Its doors into scene 181 are RetireQuests'.)
    private static readonly string[][] OtringalTaxiLines =
    {
        new[]
        {
            "Celebration? Not today, mac: the Cup's got every cab parked till the race is run.",
            "La Célébration ? Pas aujourd'hui, mon vieux : avec la Coupe, tous les taxis restent au garage tant que la course n'est pas courue.",
            "Zur Insel der Feierlichkeiten? Heute nicht, Kumpel: Wegen des Pokals bleibt jedes Taxi stehen, bis das Rennen gefahren ist.",
            "¿La Celebración? Hoy no, amigo: con la Copa, todos los taxis se quedan aparcados hasta que se corra la carrera.",
            "La Celebrazione? Oggi no, amico: con la Coppa, tutti i taxi restano fermi finché la corsa non è corsa.",
            "A Celebração? Hoje não, amigo: com a Taça, os táxis ficam todos parados até a corrida estar corrida.",
        },
        // (the Cup's winner flown to Celebration Island by it -- the user, 2026-11-19: "Getting to Celebration Island, we'll redesign one of
        // the Taxi's that already take Twinsen from Otringal to Celebration Island and then on to the island of the francos" -- in Johnny
        // Rocket's place: there's no landing for his spaceship there)
        new[]
        {
            "The Cup's winner? The Cup pays your fare, champ. Celebration Island it is -- hop in.",
            "Le vainqueur de la Coupe ? C'est la Coupe qui paie ta course, champion. Direction l'île de la Célébration -- monte.",
            "Der Sieger des Pokals? Der Pokal zahlt deine Fahrt, Champion. Auf zur Insel der Feierlichkeiten -- steig ein.",
            "¿El ganador de la Copa? La Copa paga tu carrera, campeón. A la isla de la Celebración: sube.",
            "Il vincitore della Coppa? La corsa la paga la Coppa, campione. Si va all'isola della Celebrazione: sali.",
            "O vencedor da Taça? A Taça paga a tua viagem, campeão. Ilha da Celebração, então -- entra.",
        },
        // (the giant taxi, the car's way too -- L26, RaceTrackStory.GiantTaxi: the driver sends the Cup's winner to it; and its lift-off)
        new[]
        {
            "The Cup's winner -- and your car too? Then it's the big taxi you want, moored at the quay where the old ship used to stand. Drive her aboard, champ: the Cup pays.",
            "Le vainqueur de la Coupe -- et ta voiture avec ? Alors c'est le grand taxi qu'il te faut, amarré au quai où se dressait le vieux navire. Monte à bord avec elle, champion : c'est la Coupe qui paie.",
            "Der Sieger des Pokals -- und dein Auto auch? Dann brauchst du das große Taxi, am Kai festgemacht, wo früher das alte Schiff stand. Fahr damit an Bord, Champion: Der Pokal zahlt.",
            "¿El ganador de la Copa, y con su coche? Entonces lo que quieres es el taxi grande, amarrado en el muelle donde antes estaba el viejo barco. Sube a bordo con el coche, campeón: paga la Copa.",
            "Il vincitore della Coppa -- e anche la macchina? Allora ti serve il taxi grande, ormeggiato alla banchina dove un tempo c'era la vecchia nave. Salici sopra con la macchina, campione: paga la Coppa.",
            "O vencedor da Taça -- e com o carro? Então é o táxi grande que queres, atracado no cais onde antes estava o velho navio. Entra a bordo com ele, campeão: a Taça paga.",
        },
        new[]
        {
            "The ramps fold up, the balloon swells, and the giant taxi lifts you and your car into the sky, bound for Celebration Island.",
            "Les rampes se replient, le ballon se gonfle, et le taxi géant vous emporte dans le ciel, toi et ta voiture, en route pour l'île de la Célébration.",
            "Die Rampen klappen hoch, der Ballon bläht sich auf, und das Riesentaxi trägt dich samt Auto in den Himmel -- Kurs auf die Insel der Feierlichkeiten.",
            "Las rampas se pliegan, el globo se hincha, y el taxi gigante os eleva al cielo a ti y a tu coche, rumbo a la isla de la Celebración.",
            "Le rampe si ripiegano, il pallone si gonfia, e il taxi gigante porta in cielo te e la tua macchina, diretto all'isola della Celebrazione.",
            "As rampas dobram-se, o balão enche, e o táxi gigante leva-te a ti e ao teu carro pelos céus, a caminho da Ilha da Celebração.",
        },
        // (the way down for the car: the race's road is raised, its rail holding a car on it everywhere but where the wheel's jump lands, and
        // nothing said so -- the full playthrough, 2026-12-24. Then the widened footbridge, the casino's lane and the harbour path)
        new[]
        {
            "Wondering how to get her down here? The race road has no rail where the racers land, off that roulette wheel. Then it's the footbridge, round the casino, and down to the quay.",
            "Tu te demandes comment la faire descendre ici ? La route de la course n'a pas de rail là où les pilotes atterrissent, après la roulette. Ensuite, la passerelle, le tour du casino, et tu descends au quai.",
            "Du fragst dich, wie du es hier herunterbekommst? Die Rennstrecke hat kein Geländer, wo die Fahrer nach dem Rouletterad landen. Dann über die Fußgängerbrücke, um das Kasino herum und hinunter zum Kai.",
            "¿Te preguntas cómo bajarlo hasta aquí? La pista no tiene barrera donde aterrizan los pilotos, después de la ruleta. Luego, la pasarela, la vuelta al casino, y a bajar al muelle.",
            "Ti chiedi come farla scendere fin qui? La pista non ha barriera dove atterrano i piloti, dopo la ruota della roulette. Poi la passerella, il giro del casinò, e giù fino alla banchina.",
            "Queres saber como o trazer cá para baixo? A pista não tem barreira onde os pilotos aterram, depois da roleta. A seguir é a ponte pedonal, a volta ao casino, e descer até ao cais.",
        },
        // (the giant taxi's pilot at its wheel, to Twinsen on foot -- 2026-12-26: before the Cup is won, and to its winner)
        new[]
        {
            "Room on my deck for you and your car, mac. But nobody flies till the Cup's run, not even me.",
            "Il y a de la place sur mon pont pour toi et ta voiture, mon vieux. Mais personne ne vole avant que la Coupe soit courue, même pas moi.",
            "Auf meinem Deck ist Platz für dich und dein Auto, Kumpel. Aber bis der Pokal gefahren ist, fliegt hier keiner, nicht mal ich.",
            "En mi cubierta hay sitio para ti y tu coche, amigo. Pero aquí no vuela nadie hasta que se corra la Copa, ni siquiera yo.",
            "Sul mio ponte c'è posto per te e la tua macchina, amico. Ma finché la Coppa non è corsa non vola nessuno, nemmeno io.",
            "No meu convés há lugar para ti e para o teu carro, amigo. Mas até a Taça estar corrida ninguém voa, nem sequer eu.",
        },
        new[]
        {
            "The Cup's winner! Your fare's paid, champ. Drive your car up the ramp, stop on the deck, and leave the rest to me.",
            "Le vainqueur de la Coupe ! Ta course est payée, champion. Monte la rampe en voiture, arrête-toi sur le pont, et laisse-moi faire le reste.",
            "Der Sieger des Pokals! Deine Fahrt ist bezahlt, Champion. Fahr dein Auto die Rampe hoch, halt auf dem Deck an und überlass mir den Rest.",
            "¡El ganador de la Copa! Tu viaje está pagado, campeón. Sube la rampa con el coche, para en la cubierta y déjame el resto a mí.",
            "Il vincitore della Coppa! La tua corsa è pagata, campione. Sali la rampa con la macchina, fermati sul ponte e al resto ci penso io.",
            "O vencedor da Taça! A tua viagem está paga, campeão. Sobe a rampa com o carro, para no convés e deixa o resto comigo.",
        },
    };
    private static readonly string[][] DesertFerryLines =
    {
        new[]
        {
            "No crossings to Citadel while the Cup's in town, sir. The ferries are all booked for the race crowd.",
            "Pas de traversée pour la Citadelle tant que la Coupe est en ville, monsieur. Les ferries sont tous réservés pour le public de la course.",
            "Keine Überfahrten zur Zitadelleninsel, solange der Pokal in der Stadt ist, mein Herr. Die Fähren sind alle für die Rennzuschauer ausgebucht.",
            "No hay travesías a la Ciudadela mientras la Copa esté en la ciudad, señor. Los ferris están todos reservados para el público de la carrera.",
            "Niente traversate per la Cittadella finché la Coppa è in città, signore. I traghetti sono tutti prenotati per il pubblico della corsa.",
            "Não há travessias para a Cidadela enquanto a Taça estiver na cidade, senhor. Os ferries estão todos reservados para o público da corrida.",
        },
    };
    private const int PrisonState = 12, PrisonAfter = 6;   // (a scene variable scene 84 never sets -- its scripts use 0 to 3 -- and variable 83 as after the breakout)
    private const int PrisonEntrance = 83, Prison = 84, OtringalTown = 90, OtringalHarbour = 87, JohnnyRoom = 79, FrancosVillage = 109,
                      DesertFerryOffice = 40, DesertHarbour = 65, CxRetailWay = 179, CxRetailRide = 176;

    private static void RetailTravels(string gameDirectory, SceneStore store, Dictionary<int, SceneModel> changes, IReadOnlyCollection<RaceTrackIsland> story, List<string> log)
    {
        void Edit(int scene, string what, Func<SceneModel, Action<SceneScripts>> edit)
        {
            try
            {
                if (!store.SceneExists(scene)) throw new NotTheGames($"no scene {scene}");
                var model = SceneSerializer.Parse(SceneGame.Lba2, SceneSerializer.Write(changes.TryGetValue(scene, out var had) ? had : store.Load(scene)));
                var scriptEdit = edit(model);
                var scripts = SceneScripts.Load(SceneSerializer.Write(model), scene);
                scriptEdit(scripts);
                var built = scripts.Build();
                if (!built.Ok) { log.Add($"WARNING: scene {scene}: {what}: left out, the scripts would not compile: {string.Join("; ", built.Errors)}"); return; }
                changes[scene] = SceneSerializer.Parse(SceneGame.Lba2, built.Record!);
                log.Add($"scene {scene}: {what}");
            }
            catch (Exception e) when (e is NotTheGames or ScriptCompileException or InvalidDataException or ArgumentException or SceneEditException)
            {
                log.Add($"WARNING: scene {scene}: {what} left out: {(e is NotTheGames ? "the script isn't the game's own: " : "")}{e.Message}");
            }
        }
        // (the actors whose life scripts have `sign` in them: the build may have taken actors out before them, so not by their numbers; and
        // not by what they say -- IslandRetell gives a retold line a new text)
        static List<int> ActorsWith(SceneScripts scripts, string sign, int count = 1)
        {
            var found = Enumerable.Range(1, Math.Max(0, scripts.ActorCount - 1)).Where(a => scripts.GetText(a, ScriptKind.Life).Contains(sign, StringComparison.Ordinal)).ToList();
            if (found.Count != count) throw new NotTheGames($"{found.Count} actors whose scripts have \"{sign}\", not {count}");
            return found;
        }
        static int ActorWith(SceneScripts scripts, string sign) => ActorsWith(scripts, sign)[0];

        if (story.Contains(RaceTrackIsland.Otringal))
        {
            // (the town's doors into the prison kept since 2026-11-15 -- the user: "Our work on the elevator into the bowling area appears
            // to have removed the door entry zone"; they were taken out on 2026-11-05 -- and the prison as long after the game's breakout
            // instead: every test of its scripts on variable 83, held at 4 by the race-track mode (4 or under: Twinsen in his cell, the guards
            // on watch), worked out here as if it were 6 and put back as a test always true or always false (on a scene variable the prison
            // never sets, so 0) -- not a variable set at the start: the actors' scripts run before Twinsen's on the first frame)
            Edit(Prison, $"the prison (scene {Prison}) as long after the breakout -- Twinsen walks in free, its guards gone, the gate's barrier off: its tests of variable 83 (held at 4) as if it were {PrisonAfter}", _ => scripts =>
            {
                string Always(bool yes) => yes ? $"0 <= var_cube({PrisonState})" : $"0 > var_cube({PrisonState})";
                var test = new System.Text.RegularExpressions.Regex(@"(-?\d+) (==|!=|<=|>=|<|>) var_game\(83\)");
                var changed = 0;
                for (var a = 0; a < scripts.ActorCount; a++)
                {
                    var life = scripts.GetText(a, ScriptKind.Life);
                    var done = test.Replace(life, m =>
                    {
                        var n = int.Parse(m.Groups[1].Value);
                        return Always(m.Groups[2].Value switch
                        {
                            "==" => n == PrisonAfter, "!=" => n != PrisonAfter, "<=" => n <= PrisonAfter, ">=" => n >= PrisonAfter, "<" => n < PrisonAfter, _ => n > PrisonAfter,
                        });
                    });
                    if (done.Contains("var_game(83)", StringComparison.Ordinal)) throw new NotTheGames($"actor {a} reads variable 83 other than in a test");
                    if (done == life) continue;
                    scripts.SetText(a, ScriptKind.Life, done);
                    changed++;
                }
                if (changed == 0) throw new NotTheGames("no test of variable 83 in the prison");
                // (the electric barriers -- actors 26 and 27, their switches on the wall 19 and 18 -- as the game has them: off only when he
                // starts by their door's zone, else on until the switch is hit. Until 2026-11-22 the gate's (27) was rewritten off from the
                // start, "so the way back out is open" -- the user: "some of the retail fire bars seem to have been removed ... there's
                // actually a switch on the wall he can use to remove them")
            });
            var taxi = AddIslandTexts(gameDirectory, RaceTrackIsland.Otringal.IslandByte, OtringalTaxiLines, log, "Otringal's harbour taxi");
            if (taxi >= 0)
                Edit(OtringalHarbour, "the harbour taxi: the Cup's winner sent to the giant taxi with his car (RaceTrackStory.GiantTaxi); before that the Cup's cabs stay parked", _ => scripts =>
                {
                    var driver = ActorWith(scripts, "set_var_cube(2, 95)");
                    var life = scripts.GetText(driver, ScriptKind.Life);
                    scripts.SetText(driver, ScriptKind.Life, AtStart(life, "comportement_3", $@"    if (21 == l_track() && 5 == chapter() && {FeeTold} <= var_game({QFee}) && {FeeDone} > var_game({QFee}))
    {{
        message({taxi + 2});
        message({taxi + 4});
        restore_l_track();
        set_var_cube(0, 0);
        set_comportement(comportement_1);
        return;
    }}
    if (21 == l_track() && 6 > chapter())
    {{
        message({taxi});
        restore_l_track();
        set_var_cube(0, 0);
        set_comportement(comportement_1);
        return;
    }}
"));
                });
            // (the giant taxi moored at the quay where the harbour boat stood -- RaceTrackStory.GiantTaxi; at Celebration Island and the Francos below)
            if (taxi >= 0)
                Edit(OtringalHarbour, "the giant taxi moored at the quay where the harbour boat stood: the Cup's winner's car driven aboard, the lift-off to Celebration Island (chapter 5 won: Q_FEE 5, inc_chapter)", OtringalGiantTaxi(taxi + 3, TaxiPilot(store), taxi + 5, taxi + 6));
            Edit(JohnnyRoom, "Johnny Rocket's room: no Dissidents' Ring (item 16, Dottie's flask in the story) -- he isn't there, and Twinsen's arrival that waits on him doesn't play", _ => scripts =>
            {
                var johnny = ActorWith(scripts, "found_object(16)");
                scripts.SetText(johnny, ScriptKind.Life, AtStart(scripts.GetText(johnny, ScriptKind.Life), "comportement_0", @"    if (99 > chapter())
    {
        suicide();
    }
"));
                scripts.SetText(0, ScriptKind.Life, Once(scripts.GetText(0, ScriptKind.Life), "if (3 == var_game(124))", "if (3 == var_game(124) && 99 < chapter())"));
            });
        }
        // (the giant taxi at Celebration Island's north shore, from chapter 6 -- flown in from Otringal; in chapter 7 on to the Francos with
        // the car, by the door its lift-off switches on (LavaLake's TaxiStand asks for it) -- and at the Francos' start from chapter 7:
        // RaceTrackStory.GiantTaxi. Put in here, once every track is built: the statue track takes anyone standing on its road out of
        // scene 95)
        if ((story.Contains(RaceTrackIsland.Otringal) || story.Contains(RaceTrackIsland.CelebrationLava)) && store.SceneExists(CelebrationTaxiScene))
        {
            var lift = CelebrationLiftLine(gameDirectory, store);
            // (from chapter 7, both ways with the car, the fare asked -- but the first crossing to the Francos, Lyra's)
            var celebrationFare = lift >= 0 ? CelebrationTaxiLinesAt(gameDirectory, log) : -1;
            var francosFare = lift >= 0 && store.SceneExists(FrancosStart) ? FrancosTaxiLinesAt(gameDirectory, log) : -1;
            Edit(CelebrationTaxiScene, "the giant taxi off Celebration Island's north shore, from chapter 6: coming in with the car on its deck, down onto its mooring, the car let go" +
                (lift >= 0 ? $"; from chapter 7 the car driven aboard, the fare ({TaxiFare} zlitos; Lyra's the first time, variable {TaxiLyraPaid}), the lift-off and the door into scene {FrancosStart} (switch {ShipSwitch})" : " (no lift-off on to the Francos: none in the folder)"),
                CelebrationGiantTaxi(lift, celebrationFare, TaxiPilot(store), TextIdOf(gameDirectory, CelebrationTexts, LavaLines[(int)LavaLine.TaxiWaits][0]), TextIdOf(gameDirectory, CelebrationTexts, LavaLines[(int)LavaLine.TaxiFrancos][0])));
            if (lift >= 0 && store.SceneExists(FrancosStart))
                Edit(FrancosStart, "the giant taxi beside the loop's bend south of the refinery, from chapter 7: coming in from Celebration Island with the car on its deck, down onto its mooring, the car let go" +
                    (francosFare >= 0 ? $"; the car driven aboard, the fare ({TaxiFare} zlitos), the lift-off and on to Celebration Island (scene {CelebrationTaxiScene}) in the car" : ""), FrancosGiantTaxi(francosFare, TaxiPilot(store)));
        }
        // (De La Fontaine's airship between the Francos and the Elevator Platform, Twinsen and his car aboard -- RaceTrackStory.GasShip)
        if (story.Contains(RaceTrackIsland.Knartas))
            GasShips(gameDirectory, store, Edit, story.Contains(RaceTrackIsland.Elevator), log);
        // (the game's little cab between the Francos' village and Celebration Island's dock, on foot, 5 zlitos -- RaceTrackStory.GiantTaxi's
        // header: Celebration Island's cab flown in as the game flies it, Twinsen out of it, and his car waiting on the Francos)
        if (story.Contains(RaceTrackIsland.Knartas) && story.Contains(RaceTrackIsland.CelebrationLava) && store.SceneExists(CelebrationTaxiScene))
            Edit(CelebrationTaxiScene, $"the game's little cab from the Francos flown in to the dock (variable 124 isn't needed for it), Twinsen let go at its end; and his car not made again at the start line while it waits on the Francos (variable {CarWaitsFrancos})", _ => scripts =>
            {
                var cab = ActorWith(scripts, "change_cube(109)");
                // (the game's own arrival, its two drivers' cab bodies, flown or skipped with Esc (variable 249) -- before its test of
                // variable 124, the game's cab service at Celebration Island begun, which the story never sets: the cab waited for it, and
                // Twinsen, hidden for the flight, with it)
                var life = AtStart(scripts.GetText(cab, ScriptKind.Life), "comportement_0", @"    if (0 == var_game(79) && 0 == var_game(122) && 0 == var_game(124))
    {
        if (1 == var_game(125) || 1 == var_game(126))
        {
            set_camera(133, 1);
            beta(3072);
            if (0 == var_game(249))
            {
                if (1 == var_game(125))
                {
                    body(140);
                }
                else
                {
                    body(145);
                }
                set_track(label_10);
            }
            else
            {
                pos_point(6);
                set_camera(50, 0);
                restore_hero();
                cam_follow(0);
                camera_center(0);
                if (1 == var_game(125))
                {
                    body(143);
                }
                else
                {
                    body(144);
                }
                set_track(label_11);
            }
            set_comportement(comportement_4);
            return;
        }
    }
");
                // (at its flight's end the game set its driver going, whose first move gave Twinsen back his controls -- the drivers are
                // gone, their actors' numbers another's: Twinsen given them back here)
                var landed = Regex.Match(life, @"void comportement_4\(\)[\s\S]*?(?=void comportement_5\(\))");
                if (!landed.Success) throw new NotTheGames("no landing in the cab's script");
                var given = Regex.Replace(landed.Value, @"set_comportement_obj\(\d+, comportement_0\);", "set_dir_obj(0, MOVE_MANUAL);\ncinema_mode(0);\nset_camera(133, 0);");
                if (given == landed.Value) throw new NotTheGames("no driver set going at the cab's landing");
                // (and the view put back behind him as he is given back: the game's dock shot, camera zone 133, that took over from the
                // flight's low one over the sea (zone 50) as the camera came back to him, reaches the statue track's road and is gone --
                // the flight's stayed, far out over the water, till he walked off its edge)
                var behind = Regex.Replace(given, @"cam_follow\(0\);", "cam_follow(0);\ncamera_center(0);");
                if (behind == given) throw new NotTheGames("no camera given back at the cab's landing");
                given = behind;
                scripts.SetText(cab, ScriptKind.Life, life[..landed.Index] + given + life[(landed.Index + landed.Length)..]);
                var car = ActorWith(scripts, "init_buggy(1)");
                scripts.SetText(car, ScriptKind.Life, Loose(scripts.GetText(car, ScriptKind.Life), $"else if (0 == var_game({RaceTrackScenes.GridCarVar}))\n{{\ninit_buggy(1);",
                    $"else if (0 == var_game({RaceTrackScenes.GridCarVar}))\n{{\nif (1 == var_game({CarWaitsFrancos}) && {FinalChapter} > chapter())\n{{\ninit_buggy(0);\n}}\nelse\n{{\ninit_buggy(1);\n}}"));
            });
        if (story.Contains(RaceTrackIsland.CxTowerMk2))
            foreach (var scene in RaceTrackIsland.CxTowerMk2.MoreScenes.Prepend(RaceTrackIsland.CxTowerMk2.FirstScene))
                Edit(scene, $"Island CX Mk2: no door into scene {CxRetailWay} (on to the game's Island CX, scene 110), and the Action spot's ride to scene {CxRetailRide} (the Mosquibees' throne room and scene 110) shut", model =>
                {
                    for (var z = model.Zones.Count - 1; z >= 0; z--)
                        if (model.Zones[z].Type == 0 && model.Zones[z].Num == CxRetailWay) SceneOps.DeleteZone(model, z);
                    return scripts =>
                    {
                        var hero = scripts.GetText(0, ScriptKind.Life);
                        if (!hero.Contains($"change_cube({CxRetailRide});", StringComparison.Ordinal)) return;
                        var ride = new Regex(@"if \(1 == zone\(\)\)(\s*\{\s*set_dir\(NO_MOVE\);)");
                        if (!ride.IsMatch(hero)) throw new NotTheGames($"no Action spot (zone 1) before the ride to scene {CxRetailRide}");
                        scripts.SetText(0, ScriptKind.Life, ride.Replace(hero, $"if (1 == zone() && {CxChapter} > chapter())$1"));
                    };
                });
        // (the Francos' cab drivers: to Celebration Island only, on foot, 5 zlitos -- the user, 2026-12-14, "The small yellow taxi already
        // spawns at the island of the franco's at its original location, this should be okay to ferry twinsen around"; Otringal, chapter
        // 5's, isn't offered: the Francos are left by the Elevator Platform's way. None once the statue has risen (variable 79): the
        // game's cab at Celebration Island's dock is gone then, and the final has its own way there)
        if (story.Contains(RaceTrackIsland.Knartas))
            Edit(FrancosVillage, story.Contains(RaceTrackIsland.CelebrationLava)
                ? $"the Francos' two cab drivers fly Twinsen to Celebration Island only (not Otringal), 5 zlitos each (the game's first took none), till the statue rises; his car waits on the Francos (variable {CarWaitsFrancos})"
                : "the Francos' two taxis (to Otringal and Celebration Island) gone: the Francos are left by the Elevator Platform's way", _ => scripts =>
            {
                foreach (var taxi in ActorsWith(scripts, "set_var_cube(2, 87)", 2))
                {
                    var life = scripts.GetText(taxi, ScriptKind.Life);
                    if (!story.Contains(RaceTrackIsland.CelebrationLava))
                    {
                        scripts.SetText(taxi, ScriptKind.Life, AtStart(life, "comportement_0", "    suicide();\n"));
                        continue;
                    }
                    life = AtStart(life, "comportement_0", $"    if (0 < var_game({StatueRisenVar}))\n    {{\n        suicide();\n    }}\n");
                    life = Loose(life, "add_choice(1);", "");
                    if (!life.Contains("give_gold_pieces(5);", StringComparison.Ordinal)) life = Loose(life, "if (1 == choice())", "give_gold_pieces(5);\nif (1 == choice())");
                    life = Regex.Replace(life, @"set_var_game\((125|126), 1\);", $"set_var_game($1, 1);\nset_var_game({CarWaitsFrancos}, 1);");
                    if (!life.Contains($"set_var_game({CarWaitsFrancos}, 1);", StringComparison.Ordinal)) throw new NotTheGames("no boarding in the cab driver's script");
                    scripts.SetText(taxi, ScriptKind.Life, life);
                }
                // (back in the village, the car is on this island again for Celebration Island's sake; and nobody's talked to from the car:
                // the drivers' question was asked and left out, Twinsen driving, and the answer the game went on with was the last one
                // chosen -- once, a flight paid for)
                if (story.Contains(RaceTrackIsland.CelebrationLava))
                {
                    var hero = AtStart(scripts.GetText(0, ScriptKind.Life), "comportement_0", $"    set_var_game({CarWaitsFrancos}, 0);\n");
                    hero = Loose(hero, "swif (1 == action())\n{\nif (0 == var_cube(0))", $"swif (1 == action())\n{{\nif (0 == var_cube(0) && {Driving} != comportement_hero())");
                    scripts.SetText(0, ScriptKind.Life, hero);
                }
            });
        // (Citadel's ferry office: the ticket seller and Mrs. Brune were gone from chapter 4, the game's own -- its Twinsen doesn't sail any
        // more by then, a dinosaur's his --, so back on Citadel Island with the Desert's race won there was no ticket and no way off it,
        // the user, 2026-12-27: "leaves Twinsen stuck on citadel island with his car as the person in the ferry ticket office has gone")
        if (story.Contains(RaceTrackIsland.Citadel))
            Edit(FerryOffice, "Citadel's ferry office staffed in every chapter: the ticket seller and Mrs. Brune, gone from chapter 4 in the game's", _ => scripts =>
            {
                foreach (var a in new[] { ActorWith(scripts, "found_object(13)"), 3 })
                {
                    var life = scripts.GetText(a, ScriptKind.Life);
                    var gone = new Regex(@"if \(4 <= chapter\(\)\)\s*\{\s*suicide\(\);\s*\}\s*else\s*(?=\{)");
                    if (gone.Matches(life).Count != 1) throw new NotTheGames("no leaving from chapter 4 in the script");
                    scripts.SetText(a, ScriptKind.Life, gone.Replace(life, "if (0 <= chapter())\n"));
                }
            });
        if (story.Contains(RaceTrackIsland.Desert))
        {
            // (its line kept in the island's texts, unsaid: the lines added after it keep their numbers)
            AddIslandTexts(gameDirectory, RaceTrackIsland.Desert.IslandByte, DesertFerryLines, log, "the Desert's ferry office");
            Edit(DesertFerryOffice, "the ferry office's clerk there in every chapter, selling a ticket back to Citadel Island whenever Twinsen has none", _ => scripts =>
            {
                var clerk = ActorWith(scripts, "found_object(13)");
                scripts.SetText(clerk, ScriptKind.Life, Loose(scripts.GetText(clerk, ScriptKind.Life), "if (4 == chapter())\n{\nsuicide();\n}", ""));
                // (and Twinsen's Action at the counter, the game's before its chapter 4 only)
                scripts.SetText(0, ScriptKind.Life, Loose(scripts.GetText(0, ScriptKind.Life), "swif (4 > chapter() && 1 == action())", "swif (1 == action())"));
            });
        }
    }

    // `text` put at the start of a script's comportement (`name`), before what it does
    private static string AtStart(string life, string name, string text)
    {
        var m = Regex.Match(life, $@"void {name}\(\)\s*\{{\r?\n");
        if (!m.Success) throw new NotTheGames($"no {name}");
        return life[..(m.Index + m.Length)] + text + life[(m.Index + m.Length)..];
    }

    // Whether a script of the scene switches door `zoneSwitch` on
    private static bool SetsChangeCube(SceneModel model, int scene, int zoneSwitch)
    {
        var on = new Regex($@"\bset_change_cube\({zoneSwitch},\s*1\)");
        return LifeTexts(model, scene).Any(t => on.IsMatch(t));
    }

    // (each actor's life script, decompiled; `each` hears which actor's comes next)
    private static IEnumerable<string> LifeTexts(SceneModel model, int scene, Action<int, string>? each = null)
    {
        SceneScripts scripts;
        try { scripts = SceneScripts.Load(SceneSerializer.Write(model), scene); }
        catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or InvalidOperationException or SceneFormatException) { yield break; }
        for (var a = 0; a < scripts.ActorCount; a++)
        {
            string text;
            try { text = scripts.GetText(a, ScriptKind.Life); }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or InvalidOperationException) { continue; }
            each?.Invoke(a, text);
            yield return text;
        }
    }

    private static readonly Regex ChangeCubeCall = new(@"(?<!set_)\bchange_cube\((\d+)\)"), DoorOn = new(@"\bset_change_cube\((\d+),\s*1\)");

    // Every way out of a scene the build changed that goes nowhere -- a change_cube to a scene the folder hasn't got, a door switched on
    // (set_change_cube(n, 1)) that the scene hasn't got, a door into a scene that isn't there -- where the game's own scene hadn't it so
    // already. Lines for the log, each a WARNING; one line when all is well.
    private static List<string> CheckTravels(SceneStore store)
    {
        var log = new List<string>();
        var originals = RaceTrackService.OriginalScenes(store);
        if (ReferenceEquals(originals, store)) { log.Add("the story's travels not looked at: no original SCENE.HQR kept beside the folder's to tell the build's changes by"); return log; }
        var count = store.SceneCount;
        int looked = 0, bad = 0;
        // (the game's own scripts, as its scenes have them: a door one of them switches on that the build took off a road -- the race
        // track's road clearing's, RaceTrackScenes -- or that the story shut is said, not warned of; so are those of a scene the build made
        // as a copy of one of the game's, Island CX Mk2's)
        HashSet<string>? retail = null;
        HashSet<string> RetailLives()
        {
            if (retail is not null) return retail;
            retail = new HashSet<string>();
            for (var s = 0; s < originals.SceneCount; s++)
                if (originals.SceneExists(s))
                    foreach (var a in originals.Load(s).Actors) retail.Add(Convert.ToBase64String(a.Life));
            return retail;
        }
        for (var scene = 0; scene < count; scene++)
        {
            if (!store.SceneExists(scene)) continue;
            byte[] record;
            try { record = store.LoadRecord(scene); }
            catch (InvalidDataException e) { log.Add($"WARNING: the story's travels: scene {scene} can't be read ({e.Message})"); continue; }
            byte[]? had;
            try { had = originals.SceneExists(scene) ? originals.LoadRecord(scene) : null; }
            catch (InvalidDataException e) { log.Add($"WARNING: the story's travels: the original scene {scene} can't be read ({e.Message})"); had = null; }
            if (had is not null && had.AsSpan().SequenceEqual(record)) continue;
            looked++;
            var model = store.Load(scene);
            var now = Dangling(model, scene, store.SceneExists);
            // (a scene the build made: the game's scene it is a copy of, where it is one -- RaceTrackIsland.CopiesScene, CopiesScenes)
            var from = had is not null ? scene : CopiedFrom(scene);
            var old = from >= 0 && originals.SceneExists(from) ? originals.Load(from) : null;
            var before = old is null ? new HashSet<string>() : Dangling(old, from, originals.SceneExists).Select(d => d.Key).ToHashSet();
            var gameLines = old is null ? new HashSet<string>() : LifeTexts(old, from).SelectMany(t => ChangeCubeCall.Matches(t).Concat(DoorOn.Matches(t))).Select(m => m.Value).ToHashSet();
            foreach (var d in now.Where(d => !before.Contains(d.Key)))
            {
                if (d.Actor >= 0 && (gameLines.Contains(d.Line) || RetailLives().Contains(Convert.ToBase64String(model.Actors[d.Actor].Life))))
                {
                    log.Add($"the story's travels: scene {scene}: the game's own {d.What} (its door taken out by the build)");
                    continue;
                }
                log.Add($"WARNING: the story's travels: scene {scene}: {d.What}");
                bad++;
            }
        }
        log.Add(bad == 0 ? $"the story's travels: every change_cube and door of the {looked} scenes the build changed goes to a scene in the folder"
                         : $"WARNING: the story's travels: {bad} way{(bad == 1 ? "" : "s")} out of the {looked} scenes the build changed go{(bad == 1 ? "es" : "")} nowhere (above)");
        return log;
    }

    // The game's scene a scene the build made is a copy of (-1: none): the lava lake's 223 of 95, the old moon's of the Emerald Moon's,
    // Island CX Mk2's four of Island CX's outside
    private static int CopiedFrom(int scene)
    {
        foreach (var island in RaceTrackIsland.All)
        {
            if (island.CopiesScene is { } one && (scene == island.FirstScene || island.MoreScenes.Contains(scene))) return one;
            if (island.CopiesScenes is { } many && scene >= island.FirstScene && scene < island.FirstScene + many.Count) return many.First + scene - island.FirstScene;
        }
        return -1;
    }

    // A scene's ways out that go nowhere: what (for the log), the script's words (empty for a zone), the actor whose script it is (-1: a
    // zone) and what it is without the actor (the build may have taken actors out before it)
    private static List<(string What, string Line, int Actor, string Key)> Dangling(SceneModel model, int scene, Func<int, bool> exists)
    {
        var found = new List<(string What, string Line, int Actor, string Key)>();
        var doors = model.Zones.Where(z => z.Type == 0).ToList();
        var actor = 0;
        foreach (var text in LifeTexts(model, scene, (a, _) => actor = a))
        {
            foreach (Match m in ChangeCubeCall.Matches(text))
                if (int.Parse(m.Groups[1].Value) is var to && !exists(to)) found.Add(($"change_cube({to}) (actor {actor}): no scene {to}", m.Value, actor, m.Value));
            foreach (Match m in DoorOn.Matches(text))
                if (int.Parse(m.Groups[1].Value) is var n && !doors.Any(z => z.Info.Length > 4 && z.Info[4] == n)) found.Add(($"set_change_cube({n}, 1) (actor {actor}): the scene has no door {n}", m.Value, actor, m.Value));
        }
        foreach (var z in doors.Where(z => z.Num >= 0 && !exists(z.Num)))
        {
            var what = $"a door (switch {(z.Info.Length > 4 ? z.Info[4] : 0)}) into scene {z.Num}, which isn't there";
            found.Add((what, "", -1, what));
        }
        return found.DistinctBy(f => f.What).ToList();
    }
}
