using System.IO;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Everyone answers Action (the user, 2026-12-26: "Do a full game sweep for any NPCs that don't have dialogue"). The sweep -- ScriptRoundTrip
// talksweep, then the engine's talktest beside each person in the running game -- found who stood there with nothing to say: most were
// enemies in the first game, at peace in the story and so left with no part, or had said their one line as Twinsen came by. Each has a line
// here: one of the island's own where one fits, else a new one. Their scripts keep what they do; the answer goes in front of it, in every
// behaviour (or in those named). Applied once every scene of a story build is made (RaceTrackService); whoever isn't there -- an island not
// built, a scene changed -- is left out, and the log says so.
internal static partial class RaceTrackStory
{
    // (an answer's reach, and how squarely Twinsen faces who he asks: angle_obj, 1024 a quarter turn)
    private const int AnswerReach = 1500, AnswerFacing = 700;
    // (one press, one answer, where several of them stand together: the first in reach sets the scene's turn, given back when Action is let
    // go. The variable is one no script of the scene uses, out of these; the race file's own are 46, 79)
    private const int FirstTurnVar = 60, LastTurnVar = 77;

    // Who (a scene's actors, all of one entity: checked, a scene's order can change), what each says -- a script's statements, `{0}` the
    // first new line's id, `{1}` the second's -- and the new lines; `Only` the behaviours that answer (null: all), `When` what must
    // hold besides.
    private sealed record Quiet(int Scene, int[] Actors, int Entity, string Say, string[][]? New = null, int[]? Only = null, string When = "", int Reach = AnswerReach);

    private static string Said(int text) => $"message({text});";
    private const string NewLine = "message({0});";

    // (English, French, German, Spanish, Italian, Portuguese)
    private static readonly string[]
        SupsRacing =
        {
            "Nothing to worry about, Twinsunian. We only came for the racing.",
            "Rien à craindre, Twinsunien. Nous ne sommes venus que pour les courses.",
            "Keine Sorge, Twinsunier. Wir sind nur wegen der Rennen hier.",
            "Nada que temer, twinsiano. Solo hemos venido por las carreras.",
            "Niente paura, Twinsuniano. Siamo venuti solo per le corse.",
            "Nada a temer, twinsuniano. Só viemos pelas corridas.",
        },
        SupsArrived =
        {
            "Good day, Twinsunian. We've come for the Cup. Where does one sit?",
            "Bonjour, Twinsunien. Nous venons pour la Coupe. Où peut-on s'asseoir ?",
            "Guten Tag, Twinsunier. Wir sind zum Pokal gekommen. Wo setzt man sich hin?",
            "Buenos días, twinsiano. Hemos venido por la Copa. ¿Dónde se sienta uno?",
            "Buongiorno, Twinsuniano. Siamo venuti per la Coppa. Dove ci si siede?",
            "Bom dia, twinsuniano. Viemos pela Taça. Onde é que uma pessoa se senta?",
        },
        RacingPage =
        {
            "Shh. I'm on the racing page.",
            "Chut. J'en suis à la page des courses.",
            "Pst. Ich bin gerade bei der Rennseite.",
            "Chsss. Estoy con la página de las carreras.",
            "Shhh. Sto leggendo la pagina delle corse.",
            "Chiu. Estou na página das corridas.",
        },
        ZoeMoonNext =
        {
            "Home already? The Emerald Moon's next, Twinsen! They won't hold the race for you for ever.",
            "Déjà rentré ? La prochaine course, c'est sur la Lune d'Emeraude, Twinsen ! Ils ne t'attendront pas éternellement.",
            "Schon zu Hause? Als Nächstes kommt der Smaragdmond, Twinsen! Die warten mit dem Rennen nicht ewig auf dich.",
            "¿Ya en casa? ¡Ahora toca la Luna Esmeralda, Twinsen! No te van a esperar para siempre.",
            "Già a casa? La prossima è la Luna di Smeraldo, Twinsen! Non ti aspetteranno in eterno.",
            "Já em casa? A seguir é a Lua de Esmeralda, Twinsen! Não vão ficar à tua espera para sempre.",
        },
        StaffOnly =
        {
            "Staff only past here, sir. And mind the wet floor.",
            "Au-delà, c'est réservé au personnel, monsieur. Et attention, le sol est mouillé.",
            "Ab hier nur für Personal, mein Herr. Und Vorsicht, der Boden ist nass.",
            "A partir de aquí, solo personal, señor. Y cuidado, el suelo está mojado.",
            "Da qui in poi solo il personale, signore. E attento al pavimento bagnato.",
            "Daqui para a frente só o pessoal, senhor. E cuidado com o chão molhado.",
        },
        FavouriteSong =
        {
            "Shhh. This is my favourite song.",
            "Chut. C'est ma chanson préférée.",
            "Psst. Das ist mein Lieblingslied.",
            "Chsss. Es mi canción favorita.",
            "Shhh. È la mia canzone preferita.",
            "Chiu. É a minha música preferida.",
        },
        AtTheDentist =
        {
            "I told the mine I was at the dentist.",
            "J'ai dit à la mine que j'étais chez le dentiste.",
            "In der Mine habe ich gesagt, ich sei beim Zahnarzt.",
            "En la mina he dicho que estaba en el dentista.",
            "Alla miniera ho detto che ero dal dentista.",
            "Na mina disse que estava no dentista.",
        },
        SixMonthsAtSea =
        {
            "Six months at sea, pal. Don't stand in front of the stage.",
            "Six mois en mer, mon vieux. Ne reste pas devant la scène.",
            "Sechs Monate auf See, Kumpel. Stell dich nicht vor die Bühne.",
            "Seis meses en el mar, amigo. No te pongas delante del escenario.",
            "Sei mesi in mare, amico. Non metterti davanti al palco.",
            "Seis meses no mar, amigo. Não fiques à frente do palco.",
        },
        BarsOpen =
        {
            "Bar's open, love. The show's better, though.",
            "Le bar est ouvert, mon chou. Mais le spectacle est meilleur.",
            "Die Bar ist offen, Schätzchen. Aber die Show ist besser.",
            "El bar está abierto, cariño. Pero el espectáculo es mejor.",
            "Il bar è aperto, tesoro. Ma lo spettacolo è meglio.",
            "O bar está aberto, querido. Mas o espetáculo é melhor.",
        },
        LongWayDown =
        {
            "Careful up here, sir. It's a long way down.",
            "Attention, monsieur. C'est haut, ici.",
            "Vorsicht hier oben, mein Herr. Es geht weit hinunter.",
            "Cuidado aquí arriba, señor. Hay una buena caída.",
            "Attento quassù, signore. È un bel salto fino in fondo.",
            "Cuidado aqui em cima, senhor. É uma grande queda.",
        },
        EmperorsWord =
        {
            "No visitors without the Emperor's word, sir. Nothing personal.",
            "Pas de visiteurs sans l'accord de l'Empereur, monsieur. Rien de personnel.",
            "Keine Besucher ohne das Wort des Kaisers, mein Herr. Nichts Persönliches.",
            "Nada de visitas sin permiso del Emperador, señor. No es nada personal.",
            "Niente visite senza il permesso dell'Imperatore, signore. Niente di personale.",
            "Não há visitas sem licença do Imperador, senhor. Nada de pessoal.",
        },
        BestView =
        {
            "Best view of the track in the whole city. Don't tell the sergeant.",
            "La meilleure vue sur le circuit de toute la ville. Pas un mot au sergent.",
            "Die beste Aussicht auf die Strecke in der ganzen Stadt. Kein Wort zum Feldwebel.",
            "La mejor vista del circuito de toda la ciudad. Ni una palabra al sargento.",
            "La vista migliore sul circuito di tutta la città. Non una parola al sergente.",
            "A melhor vista da pista em toda a cidade. Nem uma palavra ao sargento.",
        },
        TheSolo =
        {
            "WHAT? Can't hear you! It's the solo!",
            "QUOI ? J'entends rien ! C'est le solo !",
            "WAS? Ich hör nichts! Das ist das Solo!",
            "¿QUÉ? ¡No te oigo! ¡Es el solo!",
            "COSA? Non ti sento! C'è l'assolo!",
            "O QUÊ? Não te oiço! É o solo!",
        },
        AfterTheShow =
        {
            "Requests after the show, honey.",
            "Les demandes, c'est après le spectacle, mon chou.",
            "Musikwünsche nach der Show, Süßer.",
            "Las peticiones, después del espectáculo, cielo.",
            "Le richieste dopo lo spettacolo, tesoro.",
            "Os pedidos são depois do espetáculo, querido.",
        },
        MyRunUp =
        {
            "Not while I'm on my run-up!",
            "Pas pendant mon élan !",
            "Nicht, wenn ich Anlauf nehme!",
            "¡No mientras tomo carrerilla!",
            "Non mentre prendo la rincorsa!",
            "Não enquanto estou a ganhar balanço!",
        },
        BetterPay =
        {
            "We take our orders from FunFrock now. The pay's better.",
            "C'est FunFrock qui donne les ordres, maintenant. Il paie mieux.",
            "Wir bekommen unsere Befehle jetzt von FunFrock. Er zahlt besser.",
            "Ahora recibimos órdenes de Funfrock. Paga mejor.",
            "Adesso prendiamo ordini da Funfrock. Paga meglio.",
            "Agora recebemos ordens de Funfrock. Paga melhor.",
        },
        NoRunning =
        {
            "No running in the halls! Racing's fine. Running isn't.",
            "On ne court pas dans les couloirs ! En voiture, oui. A pied, non.",
            "Auf den Gängen wird nicht gerannt! Rennen fahren, ja. Rennen, nein.",
            "¡No se corre por los pasillos! En coche, sí. A pie, no.",
            "Non si corre nei corridoi! In macchina sì. A piedi no.",
            "Não se corre nos corredores! De carro, sim. A pé, não.",
        },
        ForShow =
        {
            "Don't mind the whip, sir. It's mostly for show.",
            "Ne faites pas attention au fouet, monsieur. C'est surtout pour la galerie.",
            "Stört Euch nicht an der Peitsche, mein Herr. Die ist vor allem zur Schau.",
            "No haga caso del látigo, señor. Es más que nada de adorno.",
            "Non faccia caso alla frusta, signore. È soprattutto per scena.",
            "Não ligue ao chicote, senhor. É sobretudo para o espetáculo.",
        },
        GotTheRing =
        {
            "You've got the ring, racer. Show it at the grid, and come and find me after the race.",
            "Tu as la bague, pilote. Montre-la à la grille, et viens me trouver après la course.",
            "Du hast den Ring, Rennfahrer. Zeig ihn an der Startaufstellung, und such mich nach dem Rennen.",
            "Ya tienes el anillo, piloto. Enséñalo en la parrilla y ven a buscarme después de la carrera.",
            "Hai l'anello, pilota. Mostralo alla griglia e vieni a cercarmi dopo la corsa.",
            "Já tens o anel, piloto. Mostra-o na grelha e vem procurar-me depois da corrida.",
        },
        TempleSteps =
        {
            "They told us to polish the temple steps. All of them.",
            "On nous a dit d'astiquer les marches du temple. Toutes.",
            "Wir sollen die Tempelstufen polieren. Alle.",
            "Nos han mandado sacar brillo a los escalones del templo. A todos.",
            "Ci hanno detto di lucidare i gradini del tempio. Tutti.",
            "Mandaram-nos polir os degraus do templo. Todos.",
        },
        FrontRow =
        {
            "Front row! I've been here since yesterday.",
            "Au premier rang ! Je suis là depuis hier.",
            "Erste Reihe! Ich bin seit gestern hier.",
            "¡Primera fila! Llevo aquí desde ayer.",
            "Prima fila! Sono qui da ieri.",
            "Primeira fila! Estou aqui desde ontem.",
        },
        RealLava =
        {
            "Mind your step. That's real lava, that is.",
            "Regarde où tu marches. C'est de la vraie lave, ça.",
            "Pass auf, wo du hintrittst. Das ist echte Lava.",
            "Mira dónde pisas. Esa lava es de verdad.",
            "Guarda dove metti i piedi. Quella è lava vera.",
            "Vê onde pões os pés. Aquilo é lava a sério.",
        };

    // (the Cup's first race is chapter 2's: the Sups in town have just come for it, and from chapter 3 on follow the races. Not the Esmers'
    // welcome to it, text 1445: a line has one voice, theirs)
    private const string SupsSay = "if (3 > chapter())\n{\n    message({1});\n}\nelse\n{\n    message({0});\n}";
    // (the palace's gate opens to him in chapter 13: they wish him a pleasant stay from then on, text 565)
    private const string PalaceGuardSays = "if (13 > chapter())\n{\n    message({0});\n}\nelse\n{\n    message(565);\n}";

    private static readonly Quiet[] quiets =
    {
        // Citadel Island: the visiting Sups, Zoe at home before the Emerald Moon's race (ZoeAtHome below)
        new(42, new[] { 6 }, 30, SupsSay, new[] { SupsRacing, SupsArrived }), new(47, new[] { 14 }, 30, SupsSay, new[] { SupsRacing, SupsArrived }),
        new(49, new[] { 12 }, 30, SupsSay, new[] { SupsRacing, SupsArrived }), new(48, new[] { 20 }, 30, NewLine, new[] { SupsArrived }),
        new(43, new[] { 16 }, 30, NewLine, new[] { RacingPage }),
        // Desert Island: the Hacienda's doorman, the shuttle's watchman ("Come back when you've won something")
        new(32, new[] { 3 }, 49, NewLine, new[] { StaffOnly }), new(67, new[] { 32 }, 57, Said(1066)),
        // The Emerald Moon, Stella Entities: the doormen and the dancers say again what they said as he came by, and the guests and the bar
        new(390, new[] { 35, 36 }, 297, Said(789)), new(390, new[] { 37 }, 297, Said(790), Only: new[] { 1 }), new(390, new[] { 38 }, 302, Said(791)),
        new(390, new[] { 58 }, 297, Said(819)), new(390, new[] { 59, 60 }, 0, Said(798)), new(395, new[] { 12 }, 0, Said(799)),
        new(390, new[] { 47, 52 }, 294, NewLine, new[] { FavouriteSong }), new(390, new[] { 48 }, 299, NewLine, new[] { AtTheDentist }),
        new(390, new[] { 49, 50 }, 298, NewLine, new[] { SixMonthsAtSea }), new(390, new[] { 51 }, 295, NewLine, new[] { SixMonthsAtSea }),
        new(390, new[] { 61, 62 }, 0, NewLine, new[] { BarsOpen }),
        // Otringal: the police and the guards wish a pleasant stay (535, 530, 565), the Emperor's own; the way out of the casino offered on
        // the spot (352: a question only at his door, zone 31)
        new(86, new[] { 3, 4 }, 51, Said(535)), new(86, new[] { 5 }, 49, Said(530)), new(150, new[] { 5 }, 188, Said(530)),
        new(150, new[] { 6 }, 188, Said(565)), new(87, new[] { 9 }, 188, Said(565)), new(88, new[] { 6 }, 199, Said(565)),
        new(88, new[] { 2, 3 }, 192, PalaceGuardSays, new[] { EmperorsWord }), new(88, new[] { 17, 18 }, 201, NewLine, new[] { BestView }),
        new(169, new[] { 2 }, 317, Said(520)), new(170, new[] { 4 }, 318, NewLine, new[] { TheSolo }),
        new(402, new[] { 37 }, 204, Said(352), Only: new[] { 0 }, When: "31 != zone_obj(0)"),
        new(135, new[] { 37 }, 204, Said(352), Only: new[] { 0 }, When: "31 != zone_obj(0)"),
        // (the singer: not while she has the letter's line to say, her own script's, at the same reach)
        new(136, new[] { 28 }, 290, NewLine, new[] { AfterTheShow }, new[] { 1 }, "(2 != var_game(266) || 2 > var_game(276) || 4 <= var_game(276))", 2300),
        new(393, new[] { 7 }, 275, NewLine, new[] { MyRunUp }), new(393, new[] { 8 }, 297, NewLine, new[] { MyRunUp }),
        new(393, new[] { 24 }, 252, NewLine, new[] { MyRunUp }), new(393, new[] { 25 }, 204, NewLine, new[] { MyRunUp }),
        // The Emperor's palace, taken over by FunFrock: his Sups (184), the servants (313, 314), the dungeon's torturers (336). They are the
        // race's own people too (RaceTrackGuards): the engine moves them, and leaves them this script
        new(273, new[] { 8 }, 184, NewLine, new[] { BetterPay }), new(275, new[] { 6, 10 }, 184, NewLine, new[] { BetterPay }),
        new(279, new[] { 9 }, 184, NewLine, new[] { BetterPay }), new(280, new[] { 10 }, 184, NewLine, new[] { BetterPay }),
        new(284, new[] { 7, 11 }, 184, NewLine, new[] { BetterPay }), new(285, new[] { 13 }, 184, NewLine, new[] { BetterPay }),
        new(286, new[] { 7, 8 }, 184, NewLine, new[] { BetterPay }), new(288, new[] { 6, 9 }, 184, NewLine, new[] { BetterPay }),
        new(289, new[] { 6 }, 184, NewLine, new[] { BetterPay }),
        new(275, new[] { 7 }, 314, NewLine, new[] { NoRunning }), new(276, new[] { 13 }, 313, NewLine, new[] { NoRunning }),
        new(280, new[] { 14 }, 314, NewLine, new[] { NoRunning }), new(284, new[] { 8 }, 313, NewLine, new[] { NoRunning }),
        new(275, new[] { 14 }, 336, NewLine, new[] { ForShow }), new(276, new[] { 16 }, 336, NewLine, new[] { ForShow }),
        new(279, new[] { 14 }, 336, NewLine, new[] { ForShow }), new(280, new[] { 17 }, 336, NewLine, new[] { ForShow }),
        // Celebration Island: the Wannie on the temple's steps, a biker who came early for the last race
        new(95, new[] { 21 }, 133, NewLine, new[] { TempleSteps }), new(95, new[] { 47 }, 100, NewLine, new[] { FrontRow }),
        // The Wannies: off to the next tunnel (633), at the lava's edge, up on the lift
        new(98, new[] { 33, 34, 35 }, 223, Said(633), Only: new[] { 1 }), new(112, new[] { 4 }, 265, NewLine, new[] { RealLava }),
        new(123, new[] { 6 }, 57, NewLine, new[] { LongWayDown }),
        // The Mosquibees: their messenger, once he has given Twinsen the ring
        new(102, new[] { 29 }, 132, NewLine, new[] { GotTheRing }, new[] { 1 }, $"{RingFound} <= var_game({QPass})"),
        // The Francos: up on the lift
        new(140, new[] { 3 }, 57, NewLine, new[] { LongWayDown }),
    };

    private static string Answer(string say, string when, int reach, int turn)
    {
        var conditions = $"{reach} > distance(0) && {Driving} != comportement_hero() && {AnswerFacing} > angle_obj(0)";
        if (when.Length > 0) conditions += $" && {when}";
        if (turn >= 0) { conditions += $" && 0 == var_cube({turn})"; say = $"set_var_cube({turn}, 1);\n" + say; }
        var body = string.Join("\n", say.Split('\n').Select(l => "            " + l));
        var back = turn >= 0 ? $"    if (0 == action())\n    {{\n        set_var_cube({turn}, 0);\n    }}\n" : "";
        return $"{back}    swif (1 == action())\n    {{\n        if ({conditions})\n        {{\n{body}\n        }}\n    }}\n";
    }

    private static readonly Regex behaviourHead = new(@"^void comportement_(\d+)\(\)\r?\n\{\r?\n", RegexOptions.Multiline);

    // `answer` in front of what each behaviour does (of those named: `only`); a script with none gets one
    private static string WithAnswer(string life, string answer, int[]? only)
    {
        if (!behaviourHead.IsMatch(life)) return $"void comportement_0()\n{{\n{answer}}}\n";
        var put = 0;
        var with = behaviourHead.Replace(life, m =>
        {
            if (only is not null && !only.Contains(int.Parse(m.Groups[1].Value))) return m.Value;
            put++;
            return m.Value + answer;
        });
        return put > 0 ? with : throw new NotTheGames($"no behaviour {string.Join(", ", only ?? Array.Empty<int>())} in the script");
    }

    // Zoe at home in chapter 4, once the race on Desert Island is won: her script ended there (end_life), and she stood in the kitchen
    // without a word. She has a behaviour of her own instead.
    private static string ZoeAtHome(string life, string answer)
    {
        const string ends = "end_life();";
        var numbers = behaviourHead.Matches(life).Select(m => int.Parse(m.Groups[1].Value)).ToList();
        if (Regex.Matches(life, Regex.Escape(ends)).Count != 1 || numbers.Count == 0) throw new NotTheGames("Zoe's script isn't the one expected");
        var own = numbers.Max() + 1;
        return life.Replace(ends, $"set_comportement(comportement_{own});").TrimEnd() + $"\n\nvoid comportement_{own}()\n{{\n{answer}}}\n";
    }

    // Every silent person's answer into the built game's scenes, and the new lines into its islands' texts; the log's lines say who
    internal static List<string> EveryoneTalks(string gameDirectory)
    {
        const int ZoeScene = 0, ZoeActor = 4;
        var log = new List<string>();
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var answered = 0;
        // (a line's id in its island's file: said by several of an island's people, it is there once)
        var ids = new Dictionary<(int File, string[] Line), int>();
        int IdOf(int file, string[] line)
        {
            if (!ids.TryGetValue((file, line), out var id)) ids[(file, line)] = id = GroupB.AddLines(gameDirectory, file, new[] { line }, new List<string>(), "everyone talks:");
            return id;
        }
        string Words(string say, string[][]? lines, int file) =>
            lines is null ? say : Enumerable.Range(0, lines.Length).Aggregate(say, (s, i) => s.Replace($"{{{i}}}", IdOf(file, lines[i]).ToString()));

        foreach (var scene in quiets.GroupBy(q => q.Scene).OrderBy(g => g.Key))
        {
            var said = new List<string>();
            var done = 0;
            GroupB.EditScene(store, scene.Key, said, "everyone answers Action", model =>
            {
                var here = scene.SelectMany(q => q.Actors.Select(a => (Quiet: q, Actor: a))).Where(w =>
                {
                    if (w.Actor < model.Actors.Count && model.Actors[w.Actor].Entity == w.Quiet.Entity) return true;
                    log.Add($"WARNING: everyone talks: scene {scene.Key}'s actor {w.Actor} isn't entity {w.Quiet.Entity} -- left as it is");
                    return false;
                }).ToList();
                foreach (var (_, actor) in here) GiveVoice(model.Actors[actor], store);
                return scripts =>
                {
                    var turn = -1;
                    if (here.Count > 1)
                    {
                        var used = Enumerable.Range(0, model.Actors.Count).SelectMany(a => Regex.Matches(scripts.GetText(a, ScriptKind.Life), @"var_cube\((\d+)")).Select(m => int.Parse(m.Groups[1].Value)).ToHashSet();
                        turn = Enumerable.Range(FirstTurnVar, LastTurnVar - FirstTurnVar + 1).Reverse().Where(v => !used.Contains(v)).DefaultIfEmpty(-1).First();
                        if (turn < 0) throw new NotTheGames("no scene variable free for whose turn it is");
                    }
                    foreach (var (q, actor) in here)
                    {
                        var life = scripts.GetText(actor, ScriptKind.Life);
                        scripts.SetText(actor, ScriptKind.Life, WithAnswer(life, Answer(Words(q.Say, q.New, model.Island + 3), q.When, q.Reach, turn), q.Only));
                        if (!scripts.GetText(actor, ScriptKind.Track).Contains("label(")) scripts.SetText(actor, ScriptKind.Track, "label(0);\nstop();\n");
                        done++;
                    }
                };
            });
            if (said.Count == 1 && said[0] == $"scene {scene.Key}: everyone answers Action") answered += done;
            else log.AddRange(said.Select(l => "WARNING: " + l));
        }
        var zoe = new List<string>();
        GroupB.EditScene(store, ZoeScene, zoe, "Zoe talks at home before the Emerald Moon's race", model =>
        {
            if (model.Actors.Count <= ZoeActor || model.Actors[ZoeActor].Entity != RaceTrackPitCrew.ZoeEntity) throw new NotTheGames($"actor {ZoeActor} isn't Zoe");
            GiveVoice(model.Actors[ZoeActor], store);
            return scripts => scripts.SetText(ZoeActor, ScriptKind.Life,
                ZoeAtHome(scripts.GetText(ZoeActor, ScriptKind.Life), Answer(Said(IdOf(model.Island + 3, ZoeMoonNext)), "", AnswerReach, -1)));
        });
        log.AddRange(zoe);
        log.Insert(0, $"everyone talks: {answered} people who had nothing to say to Action now do, with {ids.Count} new lines in the islands' texts");
        return log;
    }
}
