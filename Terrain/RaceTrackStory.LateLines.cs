using System.IO;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Lines of Citadel Island's put in last of all its texts, so none before them moves (RaceTrackService.Story, after RaphWalkerLine):
//
//   - Raph answering from his car wherever it has stopped (the user, 2026-12-29: "Raph doesn't always respond when stopped whilst driving
//     around the track we should fix this so he always responds to Twinsen"). Until then only the start line's scene had anyone to answer
//     for him -- the game's own Raph, unseen in the car -- and only by day, stopped for Twinsen himself: anywhere else on the track the car
//     went by, and stopped for the townsman, or back at his laps in the evening after the lighthouse, he said nothing. Now each scene's copy
//     of his car talks for him; when it does is the race-track mode's to say (RACEMOD.CPP parade_talk=: ParadeAsked), which stops the car
//     for Twinsen in all of them. By day his word on the Wizard (CitadelLater.RaphBusy), in the evening RaphEvening.
//   - the thief cornered in the sewers, punched (the user, 2026-12-29: "The thief in the sewers does he have a text line when punched?"): he
//     said nothing. And no punch hurts him: he has the gloves to give back.
//   - Zoe on Twinsen's arm, the lighthouse ahead (the issue on GitHub of 2026-12-29, "twinsen teleport then drown during cut scene"): from
//     Raph won over (var 56 at 3) the two walk from the start line's scene through the yard by the house to the lighthouse. The game has a walk of
//     its own for it, by its own road, in the scenes round about -- 45 with its film, 47, 48, 50 --, and it was still in them: gone north,
//     he was led on by scene 48's, set down in the sea off the yard as that lies now, drowned, and the scene begun again held him on
//     her arm, neither the keys nor the car his, for good. Those are out here; the engine lets the two go no other way (arm_walk=, the
//     game's own line of hers for it), and pressing Action, which does nothing on her arm, has her say where they are going.
//   - the Esmer herald, once Twinsen has paid him the town circuit's entry (the user, 2026-12-29: "After Twinsen pays the race entry fee on
//     Citadel we should tell him that he needs to set a race qualifying lap once he has his race overalls"): that a qualifying lap comes
//     before the race, how it is driven and what it is for -- its time sets the order of the grid. Said as he pays, last of all, and each
//     time he is talked to till the race is won; while the overalls are still in the museum, that they come first.
internal static partial class RaceTrackStory
{
    private static readonly string[] RaphEvening =
    {
        "I'm not going to bed till I've beaten your time, Twinsen! You go home, though: you look worn out.",
        "Je n'irai pas me coucher avant d'avoir battu ton temps, Twinsen ! Toi, rentre chez toi : tu as l'air épuisé.",
        "Ich gehe erst ins Bett, wenn ich deine Zeit geschlagen habe, Twinsen! Aber geh du ruhig nach Hause: Du siehst erschöpft aus.",
        "¡No pienso acostarme hasta que haya batido tu tiempo, Twinsen! Pero tú vete a casa: pareces agotado.",
        "Non vado a letto finché non avrò battuto il tuo tempo, Twinsen! Tu però va' a casa: sembri sfinito.",
        "Só vou para a cama quando bater o teu tempo, Twinsen! Mas tu vai para casa: pareces exausto.",
    };
    private static readonly string[] ThiefPunched =
    {
        "Ow! There's no need for that! Just ask me nicely, and we can talk about your gloves.",
        "Aïe ! Pas la peine de cogner ! Demande-le-moi gentiment, et on pourra parler de tes gants.",
        "Au! Das muss doch nicht sein! Frag mich einfach nett, dann können wir über deine Handschuhe reden.",
        "¡Ay! ¡No hace falta pegar! Pídemelo con educación y hablamos de tus guantes.",
        "Ahi! Non c'è bisogno di picchiare! Chiedimelo con gentilezza e parliamo dei tuoi guanti.",
        "Ai! Não é preciso bater! Pede-me com jeitinho e falamos das tuas luvas.",
    };
    private static readonly string[] ZoeReminds =
    {
        "We'll go there later, Twinsen! Raph and the Weather Wizard are waiting for us at the lighthouse: down the path past our house, then along the beach.",
        "Plus tard, Twinsen ! Raph et le Mage Météo nous attendent au phare : on descend le chemin devant chez nous, puis on longe la plage.",
        "Später, Twinsen! Raph und der Wettermagier warten am Leuchtturm auf uns: den Weg an unserem Haus vorbei hinunter und dann am Strand entlang.",
        "¡Luego, Twinsen! Raph y el Mago Meteo nos esperan en el faro: bajamos por el camino, pasamos nuestra casa y seguimos por la playa.",
        "Più tardi, Twinsen! Raph e il Mago Metereologo ci aspettano al faro: giù per il sentiero, oltre casa nostra, e poi lungo la spiaggia.",
        "Mais tarde, Twinsen! O Raph e o Mago do Tempo estão esperando por nós no farol: é descer o caminho, passar pela nossa casa e seguir pela praia.",
    };
    private static readonly string[] HeraldQualifyOutfit =
    {
        "Once you have your racing overalls, come back and set a qualifying lap: drive over the start line and once round the circuit. The faster your lap, the further forward you start the race.",
        "Une fois que tu auras ta combinaison de course, reviens faire un tour de qualification : passe la ligne de départ et boucle un tour du circuit. Plus ton tour est rapide, plus tu partiras devant.",
        "Sobald du deinen Rennoverall hast, komm zurück und fahr eine Qualifikationsrunde: über die Startlinie und einmal um die Strecke. Je schneller deine Runde, desto weiter vorn startest du ins Rennen.",
        "Cuando tengas tu mono de carreras, vuelve y haz una vuelta de clasificación: cruza la línea de salida y da una vuelta al circuito. Cuanto más rápida sea tu vuelta, más adelante saldrás en la carrera.",
        "Quando avrai la tua tuta da corsa, torna qui e fai un giro di qualifica: passa la linea di partenza e completa un giro del circuito. Più veloce sarà il tuo giro, più avanti partirai in gara.",
        "Quando tiveres o teu macacão de corrida, volta e faz uma volta de qualificação: passa a linha de partida e dá uma volta ao circuito. Quanto mais rápida for a tua volta, mais à frente partes para a corrida.",
    };
    private static readonly string[] HeraldQualify =
    {
        "Before the race, every driver sets a qualifying lap: drive over the start line and once round the circuit. The faster your lap, the further forward you start the race.",
        "Avant la course, chaque pilote fait un tour de qualification : passe la ligne de départ et boucle un tour du circuit. Plus ton tour est rapide, plus tu partiras devant.",
        "Vor dem Rennen fährt jeder Fahrer eine Qualifikationsrunde: über die Startlinie und einmal um die Strecke. Je schneller deine Runde, desto weiter vorn startest du ins Rennen.",
        "Antes de la carrera, cada piloto hace una vuelta de clasificación: cruza la línea de salida y da una vuelta al circuito. Cuanto más rápida sea tu vuelta, más adelante saldrás en la carrera.",
        "Prima della gara, ogni pilota fa un giro di qualifica: passa la linea di partenza e completa un giro del circuito. Più veloce sarà il tuo giro, più avanti partirai in gara.",
        "Antes da corrida, cada piloto faz uma volta de qualificação: passa a linha de partida e dá uma volta ao circuito. Quanto mais rápida for a tua volta, mais à frente partes para a corrida.",
    };
    // (the scenes that walk goes through, the lighthouse's last; Zoe's "No, not through there. First Let's go over to the lighthouse and
    // visit the Weather Wizard." of the game; the game variable of the quest and its value on the way; the scenes with the game's own walk)
    private static readonly int[] ArmWay = { 42, 49, 46 };
    private const int ZoeNotThere = 449, OnTheWay = 3;
    private static readonly int[] OldWalk = { 45, 47, 48, 50 };
    // (the race file's line for it: RACEMOD.CPP arm_walk=)
    internal static string ArmWalkLine(int reminds) => $"arm_walk={KeeperPlot} {OnTheWay} {ZoeNotThere} {reminds} {string.Join(' ', ArmWay)}\n";
    // (an actor's armour from which nothing hurts him: OBJECT.CPP HitObj)
    private const int CantBeHurt = 51;

    internal static (List<string> Log, RaceTrackService.StoryInfo? Info) LateLines(string gameDirectory, RaceTrackService.StoryInfo? info, RaceTrackScenes.Result townScenes)
    {
        var log = new List<string>();
        if (info is null) return (log, info);
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var first = NextId(text, languages, CitadelTexts);
        var lines = new[] { RaphEvening, ThiefPunched, ZoeReminds, HeraldQualifyOutfit, HeraldQualify };
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < languages; lang++)
        {
            var bank = Lba2TextBank.Load(text, lang, CitadelTexts);
            AddTexts(bank, first, bank.Find(0)?.Attribute ?? Lba2TextBank.NormalAttribute, lines, lang < RaphEvening.Length ? lang : 0);
            hqr = bank.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        int evening = first, punched = first + 1, reminds = first + 2, qualifyOutfit = first + 3, qualify = first + 4;

        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var changes = new List<SceneChange>();
        void Edit(int scene, string what, Action<SceneModel, SceneScripts> edit)
        {
            try
            {
                if (!store.SceneExists(scene)) throw new NotTheGames("no such scene");
                // (a scene changed twice here: from its first change on)
                var before = changes.FindIndex(c => c.Scene == scene);
                var model = before >= 0 ? changes[before].Model : store.Load(scene);
                var scripts = SceneScripts.Load(SceneSerializer.Write(model), scene);
                edit(model, scripts);
                var built = scripts.Build();
                if (!built.Ok) throw new NotTheGames(string.Join("; ", built.Errors.Take(2)));
                // (the scripts' scene is the model as it was before the edit: its actors' own fields put over it)
                var made = SceneSerializer.Parse(SceneGame.Lba2, built.Record!);
                for (var a = 0; a < made.Actors.Count; a++) (made.Actors[a].CoulObj, made.Actors[a].Armor) = (model.Actors[a].CoulObj, model.Actors[a].Armor);
                if (before >= 0) changes[before] = new SceneChange(scene, made, null);
                else changes.Add(new SceneChange(scene, made, null));
                log.Add($"scene {scene}: {what}");
            }
            catch (Exception e) when (e is NotTheGames or ScriptCompileException or InvalidDataException or ArgumentException or SceneEditException)
            { log.Add($"WARNING: scene {scene}: {what} left out: {e.Message}"); }
        }

        // Raph's car, each scene's copy of it: his line in every behaviour it has (scene 42's hides once he is off to the lighthouse)
        var cars = townScenes.Drivers.FirstOrDefault(d => d.Driver.Name == "Raph").Actors;
        if (cars is { Count: > 0 } && info.RaphBusy >= 0)
        {
            // (chapter 1's alone: from chapter 2 on the town circuit's race runs, without his laps -- the copies are put away, and with no
            // parade to say when they are asked every press of Action on the island would be answered by them)
            var talk = $@"
    swif (1 == action())
    {{
        if (1 == chapter())
        {{
            if ({KeeperSpell} <= var_game({KeeperPlot}))
            {{
                message({evening});
            }}
            else
            {{
                message({info.RaphBusy});
            }}
        }}
    }}";
            foreach (var (scene, actor) in cars.OrderBy(c => c.Key))
                Edit(scene, $"Raph answers from his car (actor {actor})", (model, scripts) =>
                {
                    var life = scripts.GetText(actor, ScriptKind.Life);
                    scripts.SetText(actor, ScriptKind.Life, life.Contains("void comportement_", StringComparison.Ordinal)
                        ? Regex.Replace(life, @"void comportement_\d+\(\)\s*\{", m => m.Value + talk)
                        : $"void comportement_0()\n{{{talk}\n}}\n");
                    GiveVoice(model.Actors[actor], store);
                });
        }
        else log.Add("Raph's answers from his car left out: no copies of it, or no line of his");

        // the thief in the sewers' far room: the one whose script gives the gloves
        Edit(FarSewer, "the thief punched: his line, and no harm to him", (model, scripts) =>
        {
            var gives = $"found_object({GlovesSlot});";
            var thief = Enumerable.Range(1, Math.Max(0, scripts.ActorCount - 1)).FirstOrDefault(a => scripts.GetText(a, ScriptKind.Life).Contains(gives, StringComparison.Ordinal));
            if (thief == 0) throw new NotTheGames("no thief with the gloves");
            var life = scripts.GetText(thief, ScriptKind.Life);
            var waits = Regex.Matches(life, @"void comportement_\d+\(\)\s*\{").LastOrDefault(m => m.Index < life.IndexOf(gives, StringComparison.Ordinal)) ?? throw new NotTheGames("the thief's behaviour with the gloves");
            var at = waits.Index + waits.Length;
            scripts.SetText(thief, ScriptKind.Life, life[..at] + $@"
    swif (0 == hit_by())
    {{
        message({punched});
    }}" + life[at..]);
            model.Actors[thief].Armor = Math.Max(model.Actors[thief].Armor, CantBeHurt);
        });

        // the herald at the town circuit's start line: the qualifying lap, after all he has to say of the entry (the overalls last of it)
        Edit(townScenes.StartScene, "the herald tells of the qualifying lap, the entry paid", (_, scripts) =>
        {
            var paid = $"set_var_game({EntryPaid}, 1);";
            var herald = Enumerable.Range(1, Math.Max(0, scripts.ActorCount - 1)).FirstOrDefault(a => scripts.GetText(a, ScriptKind.Life).Contains(paid, StringComparison.Ordinal));
            if (herald == 0) throw new NotTheGames("no herald who takes the entry");
            var life = scripts.GetText(herald, ScriptKind.Life);
            var outfit = Regex.Matches(life, $@"set_var_game\({OutfitTold}, 1\);\s*\}}").LastOrDefault() ?? throw new NotTheGames("the herald's word on the overalls");
            var at = outfit.Index + outfit.Length;
            scripts.SetText(herald, ScriptKind.Life, life[..at] + $@"
            if (0 == var_game({WonVar}) && 0 < var_game({EntryPaid}))
            {{
                if (0 == var_game({Citadel.CitadelOveralls.OverallsSlot}))
                {{
                    message({qualifyOutfit});
                }}
                else
                {{
                    message({qualify});
                }}
            }}" + life[at..]);
        });

        // the game's own walk to the lighthouse, out of the scenes it went through (its test of the quest's variable never true)
        var onTheWay = $"{OnTheWay} == var_game({KeeperPlot})";
        foreach (var scene in OldWalk)
            Edit(scene, "the game's own walk to the lighthouse with Zoe left out", (_, scripts) =>
            {
                var life = scripts.GetText(0, ScriptKind.Life);
                if (!life.Contains(onTheWay, StringComparison.Ordinal)) throw new NotTheGames("no walk in Twinsen's script");
                scripts.SetText(0, ScriptKind.Life, life.Replace(onTheWay, $"255 == var_game({KeeperPlot})", StringComparison.Ordinal));
            });
        if (changes.Count > 0) store.SaveMany(changes, allowErrors: true);
        log.Add($"Raph's evening line, the thief's, punched, Zoe's on Twinsen's arm and the herald's two of the qualifying lap: texts {evening} to {qualify} of Citadel Island's");
        return (log, info with { ZoeReminds = reminds, RaphTalks = cars is { Count: > 0 } && info.RaphBusy >= 0, TiredKeep = (info.TiredKeep ?? Array.Empty<int>()).Append(evening).ToArray() });
    }
}
