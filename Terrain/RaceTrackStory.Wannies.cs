using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Chapter 9 of the story (docs/LBRA_WALKTHROUGH.md), Wannies Island (PLATFORM, outside scenes 96-99; Twinsen comes down the elevator into
// scene 98):
//   - arrival: Lyra's word (Q_GLOVE 1), then Baldino's call on the radio (GroupB.Arrival, in every outside scene: var 236 9);
//   - the Wannie miner (a Wannie of the game's, scene 96's actor 2, copied) by the start: no glove, no driving (Q_GLOVE 2), Twinsen's word;
//   - the old Wannie (scene 96's actor 3, copied) on the ground by the miner, watching the frog across the lava: the glove's just inside
//     its mouth;
//   - the glove (Wannie's glove, item 11) at the frog's mouth on the lap: Twinsen, on foot or driving, within reach of it (Q_GLOVE 3).
//     The race-track mode's frog opens and shuts on its own clock, which no script can read: the glove is there whether the mouth is open
//     or not (the engine would need to give the mouth's state to the scripts, a game variable, for "grab it while it's open");
//   - the miner again: his glove back, to the grid (item 11 0; Q_GLOVE 4: the start line's gate, RaceCarEngineFile);
//   - the race (finish= 246, win= chapter 10). Won: Lyra, the Fragment of the Wannies (item 34), the old Wannie's clue, and the tunnel to
//     Mosquibees Island (scene 102).
internal static partial class RaceTrackStory
{
    // Q_GLOVE: 1 Lyra's word heard, 2 the miner has told, 3 the glove found, 4 the glove given back (the start line's gate)
    public const int QGlove = 220, MinerTold = 2, GloveFound = 3, GloveBack = 4;
    // (the game variable the engine keeps at 1 while the giant frog's mouth is open, 0 shut: frog_var=, the story file's)
    // (119: free in the game and the build -- 199 was Bu's lap record's egg, EggBu, 2026-11-14)
    public const int FrogOpenVar = 119;
    private const int WanniesChapter = 9, WanniesTexts = 3 + 6, WannieGlove = 11, WanniesFragment = 34, MosquibeesArrival = 102;
    private const int WannieScene = 96, MinerActor = 2, OldWannieActor = 3;
    // the elevator's foot, where the Elevator Platform's elevator comes down (the game's scene), and its four laser barriers
    private const int ElevatorFoot = 123;
    private static readonly int[] ElevatorFootBarriers = { 10, 11, 12, 13 };
    // ... and the game's two guards on the deck outside it (scene 98)
    private static readonly int[] ElevatorDeckGuards = { 4, 5 };

    // (the last three: the easter eggs' -- kiss the frog, heigh-ho: RaceTrackStory.Eggs.Wannies)
    internal enum WanniesLine { LyraArrival, Ring, Baldino, Miner, TwinsenGloves, OldWannie, MinerThanks, LyraFragment, OldWannieClue, KissShould, KissNo, OffToWork }
    internal static readonly string[][] WanniesLines =
    {
        new[]
        {
            "The Wannies' race is off. Their best driver won't drive.",
            "La course des Blafards est annulée. Leur meilleur pilote refuse de conduire.",
            "Das Rennen der Bleichlinge fällt aus. Ihr bester Fahrer will nicht fahren.",
            "La carrera de los Macilentos se ha suspendido. Su mejor piloto no quiere conducir.",
            "La corsa dei Pallidi è annullata. Il loro miglior pilota non vuole guidare.",
            "A corrida dos Blafards foi cancelada. O melhor piloto deles não quer conduzir.",
        },
        GroupB.Ring,
        new[]
        {
            "Baldino here! The frog track! A lighter car for the frog's mouth, and a tighter steering rack for the tower's spiral. Don't get eaten.",
            "Ici Baldino ! Le circuit de la grenouille ! Une voiture plus légère pour la gueule de la grenouille, et une direction plus serrée pour la spirale de la tour. Ne te fais pas manger.",
            "Hier Baldino! Die Froschstrecke! Ein leichterer Wagen für das Froschmaul und eine straffere Lenkung für die Spirale am Turm. Lass dich nicht fressen.",
            "¡Aquí Baldino! ¡El circuito de la rana! Un coche más ligero para la boca de la rana, y una dirección más firme para la espiral de la torre. Que no te coman.",
            "Qui Baldino! La pista della rana! Una macchina più leggera per la bocca della rana, e uno sterzo più stretto per la spirale della torre. Non farti mangiare.",
            "Fala o Baldino! A pista da rã! Um carro mais leve para a boca da rã, e uma direção mais apertada para a espiral da torre. Não te deixes comer.",
        },
        new[]
        {
            "No glove, no driving. Safety first! They say that on Citadel too, I hear. I lost it by the frog. The frog keeps snapping at me.",
            "Pas de gant, pas de conduite. La sécurité d'abord ! C'est ce qu'on dit à la Citadelle aussi, paraît-il. Je l'ai perdu près de la grenouille. Elle n'arrête pas de vouloir me croquer.",
            "Kein Handschuh, kein Fahren. Sicherheit geht vor! Das sagt man auf der Zitadelle auch, habe ich gehört. Ich habe ihn beim Frosch verloren. Der Frosch schnappt dauernd nach mir.",
            "Sin guante, no conduzco. ¡La seguridad es lo primero! Dicen que en la Ciudadela también, he oído. Lo perdí junto a la rana. La rana no para de intentar morderme.",
            "Niente guanto, niente guida. Prima la sicurezza! Dicono così anche alla Cittadella, ho sentito. L'ho perso vicino alla rana. La rana continua a cercare di mordermi.",
            "Sem luva, não conduzo. A segurança primeiro! Também se diz isso na Cidadela, ouvi dizer. Perdi-a ao pé da rã. A rã não para de me tentar abocanhar.",
        },
        new[]
        {
            "Gloves again. Everyone on these islands loses their gloves.",
            "Encore des gants. Tout le monde perd ses gants, sur ces îles.",
            "Schon wieder Handschuhe. Auf diesen Inseln verliert jeder seine Handschuhe.",
            "Guantes otra vez. Todo el mundo pierde los guantes en estas islas.",
            "Ancora guanti. Su queste isole tutti perdono i guanti.",
            "Luvas outra vez. Toda a gente perde as luvas nestas ilhas.",
        },
        new[]
        {
            "The frog opens its mouth every few seconds. Your glove's just inside. Be quick, dear.",
            "La grenouille ouvre la gueule toutes les quelques secondes. Ton gant est juste à l'intérieur. Fais vite, mon petit.",
            "Der Frosch öffnet alle paar Sekunden sein Maul. Dein Handschuh liegt gleich dahinter. Sei flink, mein Lieber.",
            "La rana abre la boca cada pocos segundos. Tu guante está justo dentro. Date prisa, querido.",
            "La rana apre la bocca ogni pochi secondi. Il tuo guanto è appena dentro. Fai presto, caro.",
            "A rã abre a boca de poucos em poucos segundos. A tua luva está mesmo lá dentro. Sê rápido, querido.",
        },
        new[]
        {
            "My glove! Right, you. To the grid.",
            "Mon gant ! Bon, toi. Sur la grille.",
            "Mein Handschuh! Also gut, du. Ab in die Startaufstellung.",
            "¡Mi guante! Muy bien, tú. A la parrilla.",
            "Il mio guanto! Bene, tu. In griglia.",
            "A minha luva! Muito bem, tu. Para a grelha.",
        },
        new[]
        {
            "The Fragment of the Wannies!",
            "Le Fragment des Blafards !",
            "Das Fragment der Bleichlinge!",
            "¡El Fragmento de los Macilentos!",
            "Il Frammento dei Pallidi!",
            "O Fragmento dos Blafards!",
        },
        new[]
        {
            "The black car's driver paid us to dig him a tunnel to Mosquibees Island. Paid in coins with the Dark Monk's face on them. The tunnel's finished: you may as well use it.",
            "Le pilote de la voiture noire nous a payés pour lui creuser un tunnel jusqu'à l'île des Mosquibees. Payés en pièces à l'effigie de Dark Monk. Le tunnel est fini : autant que tu t'en serves.",
            "Der Fahrer des schwarzen Wagens hat uns bezahlt, damit wir ihm einen Tunnel zur Insel der Moskibienos graben. Bezahlt mit Münzen, auf denen Dark Monks Gesicht ist. Der Tunnel ist fertig: Du kannst ihn ruhig benutzen.",
            "El piloto del coche negro nos pagó para que le caváramos un túnel hasta la isla de los Mosquibitas. Nos pagó con monedas con la cara de Dark Monk. El túnel está terminado: ya puedes usarlo.",
            "Il pilota della macchina nera ci ha pagati per scavargli un tunnel fino all'isola dei Moschibei. Pagati con monete con la faccia di Dark Monk. Il tunnel è finito: tanto vale che tu lo usi.",
            "O piloto do carro preto pagou-nos para lhe cavarmos um túnel até à ilha dos Mosquibees. Pagou com moedas com a cara de Dark Monk. O túnel está acabado: mais vale usá-lo.",
        },
        new[]
        {
            "Should I...?",
            "Est-ce que je devrais... ?",
            "Soll ich...?",
            "¿Debería...?",
            "Dovrei...?",
            "Será que devia...?",
        },
        new[]
        {
            "...No. Zoe would never let me forget it.",
            "...Non. Zoé ne me laisserait jamais l'oublier.",
            "...Nein. Das würde Zoe mich nie vergessen lassen.",
            "...No. Zoe nunca dejaría que lo olvidara.",
            "...No. Zoe non me lo farebbe mai dimenticare.",
            "...Não. A Zoe nunca me deixaria esquecer isso.",
        },
        new[]
        {
            "Off to work. Somebody has to dig the next tunnel.",
            "Au boulot. Il faut bien que quelqu'un creuse le prochain tunnel.",
            "Ab zur Arbeit. Irgendwer muss ja den nächsten Tunnel graben.",
            "A trabajar. Alguien tiene que cavar el próximo túnel.",
            "Al lavoro. Qualcuno dovrà pur scavare il prossimo tunnel.",
            "Ao trabalho. Alguém tem de cavar o próximo túnel.",
        },
    };

    private static List<string> ApplyWannies(string gameDirectory, RaceTrackReport report, RaceTrackScenes.Result scenes)
    {
        var log = new List<string>();
        var first = GroupB.AddLines(gameDirectory, WanniesTexts, WanniesLines, log, "Wannies Island's (chapter 9)");
        int Say(WanniesLine l) => first + (int)l;
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var originals = RaceTrackService.OriginalScenes(store);
        var island = RaceTrackIsland.Wannies;
        var when = $"{WanniesChapter} == chapter()";
        var oldWannie = Copy(originals, WannieScene, OldWannieActor);
        // the arrival and the radio, and after the race, in each outside scene
        var won = $@"            message({Say(WanniesLine.LyraFragment)});
            found_object({WanniesFragment});
            set_var_game({WanniesFragment}, 1);
            message({Say(WanniesLine.OldWannieClue)});
            change_cube({MosquibeesArrival});";
        // (heigh-ho, an easter egg: in the miners' scene the tunnel waits for their walk -- RaceTrackStory.Eggs.Wannies)
        // (Lucy's tart without its slot: the black car's case file's -- RaceTrackStory.CaseFile.cs)
        TartOff(store, log);
        // (the skate park's people, a word each, and its coach's goals: RaceTrackStory.SkatePark)
        SkateParkTalk(gameDirectory, store, log);
        var heighHo = HeighHoPlace(gameDirectory, store, originals, island, report, log);
        for (var s = island.FirstScene; s <= island.LastScene; s++)
            GroupB.EditScene(store, s, log, "Lyra's word on arrival (Q_GLOVE 1), Baldino's call on the radio, and after the race won the fragment, the old Wannie's clue and the tunnel", model =>
            {
                var arrival = GroupB.Add(model, RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2, 9),
                    GroupB.Arrival(when, WanniesChapter, $"0 == var_game({QGlove})", $"set_var_game({QGlove}, 1);", Say(WanniesLine.LyraArrival), Say(WanniesLine.Ring), Say(WanniesLine.Baldino)));
                var after = GroupB.Add(model, RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2, oldWannie?.CoulObj ?? 9),
                    GroupB.AfterRace(WanniesChapter, HeighHoWon(won, heighHo, s)));
                return scripts => { arrival(scripts); after(scripts); };
            });

        // the miner on the ground by the foot of the elevator, where Twinsen comes down (scene 98's start: the start line is on the raised
        // road over the pier, where no one stands on foot), facing it
        var arrival = originals.Load(WanniesArrival);
        double ax = arrival.CubeX * 64 + arrival.Hero.X / 512.0, az = arrival.CubeY * 64 + arrival.Hero.Z / 512.0;
        var miner = Copy(originals, WannieScene, MinerActor);
        var minerSpot = GroupB.SpotAt(store, island, report, ax + 2, az + 2, arrival.Hero.Y, ax, az);
        if (miner is not null && minerSpot is { } m)
            GroupB.EditScene(store, m.Scene, log, $"the Wannie miner at cell ({m.At.X:0.#}, {m.At.Z:0.#}): no glove, no driving; his glove back (Q_GLOVE 2, 4)", model =>
            {
                Place(miner, model, m.At);
                return GroupB.Add(model, miner, Talker(when, $@"            if ({GloveFound} == var_game({QGlove}))
            {{
                message({Say(WanniesLine.MinerThanks)});
                set_var_game({WannieGlove}, 0);
                set_var_game({QGlove}, {GloveBack});
            }}
            else if ({GloveBack} > var_game({QGlove}))
            {{
                message({Say(WanniesLine.Miner)});
                if ({MinerTold} > var_game({QGlove}))
                {{
                    set_var_game({QGlove}, {MinerTold});
                    message_obj(0, {Say(WanniesLine.TwinsenGloves)});
                }}
            }}
            else
            {{
                message({Say(WanniesLine.MinerThanks)});
            }}"));
            });
        else log.Add("the Wannie miner left out: no room off the road by the start line");
        // the elevator's foot (the game's own room, ElevatorFoot): its laser barriers (actors 10-13) between the elevator's cage and the door
        // out are switched off by levers behind the guard post's counter, which the game has the magic ball thrown at -- and the story's
        // Twinsen has no ball (FLAG_BALLE_MAGIQUE, var_game 1): he came down the elevator and was shut in the room (the scripted playthrough
        // by inputs, 2026-11-07). Without a ball, the barriers are off -- and come down or driven in at the wheel, from which none is thrown
        // (RaceTrackStory.LiftCar.cs).
        GroupB.EditScene(store, ElevatorFoot, log, "the elevator's foot: its laser barriers off while Twinsen has no magic ball to throw at their levers, and while he is at the wheel", _ => scripts =>
        {
            foreach (var barrier in ElevatorFootBarriers)
                scripts.SetText(barrier, ScriptKind.Life, Loose(scripts.GetText(barrier, ScriptKind.Life), "void comportement_0()\n{",
                    "void comportement_0()\n{\n    if (0 == var_game(1) || " + Driving + " == comportement_hero())\n    {\n        no_body();\n        end_life();\n    }"));
        });
        // ... and the deck round the elevator's foot outside (WanniesArrival): the game's two guards there (actors 4 and 5) go for Twinsen
        // on sight and hit him till he is dead -- the game's Twinsen fights them with the ball; the story's has none, and the deck is where he
        // walks between the elevator, the miner, the old Wannie and the ladder up to his car (the playthrough by inputs, 2026-11-07: killed
        // there on the way to the ladder). They aren't there in the story's chapters, ball or not: the ball is still on his attic's shelf and
        // the story's museum has it thrown -- with it, they were back on the deck (the audit of 2026-11-28; the user, 2026-11-27: "This
        // isn't a world where people hate Twinsen, the only mystery is the black car")
        GroupB.EditScene(store, WanniesArrival, log, "the elevator's deck: its two guards gone", _ => scripts =>
        {
            foreach (var guard in ElevatorDeckGuards)
            {
                var text = scripts.GetText(guard, ScriptKind.Life);
                if (!text.Contains("3000 > distance_message(0)")) throw new NotTheGames($"the deck's guard (actor {guard})");
                scripts.SetText(guard, ScriptKind.Life, Loose(text, "void comportement_0()\n{", "void comportement_0()\n{\n    if (8 < chapter())\n    {\n        suicide();\n    }"));
            }
        });
        // (the easter eggs: heigh-ho's miners, and kiss the frog -- RaceTrackStory.Eggs.Wannies)
        HeighHo(store, originals, heighHo, Say(WanniesLine.OffToWork), log);
        KissTheFrog(store, island, report, when, Say(WanniesLine.KissShould), Say(WanniesLine.KissNo), log);

        // the frog: the glove at its mouth, the old Wannie on the ground under it
        if (report.Frogs.Count == 0) { log.Add("the glove and the old Wannie left out: no frog on the lap"); return log; }
        var frog = report.Frogs[0];
        var frogScene = GroupB.OutsideScene(store, island, frog.X, frog.Z);
        if (frogScene >= 0)
            GroupB.EditScene(store, frogScene, log, $"Wannie's glove (item {WannieGlove}) at the frog's mouth, cell ({frog.X:0.#}, {frog.Z:0.#}), {frog.Y:0} (Q_GLOVE 3)", model =>
            {
                // (the glove itself, seen -- and only to be grabbed while the mouth is open: the engine's frog_var=, FrogOpenVar -- the user,
                // 2026-11-13, "The glove stays invisible in the frog's mouth, and the frog's timing")
                // (just inside the mouth -- its lip is where the jaw shuts, the frog's own place -- on its floor)
                var glove = Citadel.CitadelProps.Actor(Citadel.CitadelProps.WannieGloveProp, RaceTrackScenes.CubeLocal(frog.X + frog.Tx * 1.5, model.CubeX), (int)Math.Round(frog.Y) + 200,   /* (the mouth's floor rises from the lip: 180 up 1.5 cells in) */
                    RaceTrackScenes.CubeLocal(frog.Z + frog.Tz * 1.5, model.CubeY), RaceTrackMath.Turn(Math.Atan2(-frog.Tx, -frog.Tz)));
                return GroupB.Add(model, glove, $@"void comportement_0()
{{
    if ({when} && {GloveFound} > var_game({QGlove}))
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if ({MinerTold} == var_game({QGlove}) && 1500 > distance(0) && 1 == var_game({FrogOpenVar}))
    {{
        found_object({WannieGlove});
        set_var_game({WannieGlove}, 1);
        set_var_game({QGlove}, {GloveFound});
        suicide();
    }}
}}
");
            });
        else log.Add("Wannie's glove left out: the frog is in no outside scene");
        if (oldWannie is not null && OldWannieSpot(store, island, report, minerSpot, frog) is { } w)
            GroupB.EditScene(store, w.Scene, log, $"the old Wannie on the deck by the miner at cell ({w.At.X:0.#}, {w.At.Z:0.#}), watching the frog: the glove's just inside its mouth", model =>
            {
                Place(oldWannie, model, w.At);
                return GroupB.Add(model, oldWannie, Talker(when, $"            message({Say(WanniesLine.OldWannie)});"));
            });
        else log.Add("the old Wannie left out: no room off the road by the miner");
        return log;
    }

    // The old Wannie's place: on the ground by the miner, where Twinsen walks off the elevator, looking out across the lava at the frog.
    // (Under the frog, where she stood first, no one could reach her: the lap passes over scene 96 only at the frog's height, 3000 and more
    // above her, Twinsen can't get out of his car outside scene 98 -- his car's own actor is there -- and on foot scene 98's west edge into
    // 96 is lava: the scripted playthrough, chapter 9, 2026-11-05.) Two cells and more from the miner, in his scene.
    private static (int Scene, (double X, double Z, double Y, int Beta) At)? OldWannieSpot(SceneStore store, RaceTrackIsland island,
        RaceTrackReport report, (int Scene, (double X, double Z, double Y, int Beta) At)? minerSpot, FrogInfo frog)
    {
        if (minerSpot is not { } m) return null;
        foreach (var (dx, dz) in new[] { (-3.0, 0.0), (0.0, 3.0), (0.0, -3.0), (3.0, 0.0), (-3.0, 3.0), (-3.0, -3.0), (3.0, 3.0), (3.0, -3.0) })
        {
            if (GroupB.SpotAt(store, island, report, m.At.X + dx, m.At.Z + dz, m.At.Y, frog.X, frog.Z, 1, 2) is not { } w) continue;
            if (w.Scene != m.Scene || Math.Pow(w.At.X - m.At.X, 2) + Math.Pow(w.At.Z - m.At.Z, 2) < 2 * 2) continue;
            return w;
        }
        return null;
    }
}
