using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's people: seven Francos who work its three floors, each with a word for Twinsen whatever the story's state (feedback_characters_always_talk).
// Their lines are the Francos' island's (its text file, 3 + 8: the farm's scenes are island 8's), added by the room's install.
internal static partial class FarmRoom
{
    // the Francos' island's text file
    private const int FrancoTexts = 3 + 8;
    // (how near Twinsen is for Action to have a word)
    private const int TalkReach = 1300;

    // (the people's own, then the clockwork hens' quest's -- HenLines, FarmRoom.Field.Lines.cs, in this order)
    public enum FarmLine
    {
        Manager, Milker, Gardener, EggCollector, Fertiliser, Mechanic, Mucker,
        ManagerAsk, ManagerRemind, ManagerThanks, ManagerAfter, FieldGist, FieldGo, FieldLend, FieldSown, FieldAllTen, FieldTalkRound, FieldTalkAfter, GardenerHens,
        // (the laser pistol's: PistolLines, FarmRoom.Pistol.cs)
        ManagerPistol, ManagerCrystal, ManagerPistolFits, ManagerNoCrystal, GateNoPistol, GateNoCrystal,
        // (the refinery's yard key: FarmRoom.YardKey.cs, 2026-12-28)
        ManagerKey, ManagerTurn, ManagerKeyHens, ManagerKeyAfter,
        // (... asked for before Mr. Kurtz has read the can, 2026-12-30)
        TwinsenGate, ManagerReason, ManagerWhose,
        // (Twinsen at the field's gate before the hens are his business, 2026-12-30)
        GateNotYet,
    }

    // English, French, German, Spanish, Italian, Portuguese
    internal static readonly string[][] Lines =
    {
        new[]
        {
            "Welcome to the farm, lad! Three floors of it, all dug by hand. Greens up here, the mechanical owls on the floor below, and the ants right down at the bottom. The stairs are in the north wall. And mind the eggs: they tick.",
            "Bienvenue à la ferme, mon garçon ! Trois étages, tous creusés à la main. Les légumes ici, les hiboux mécaniques à l'étage du dessous, et les fourmis tout en bas. L'escalier est dans le mur nord. Et attention aux œufs : ils font tic-tac.",
            "Willkommen auf dem Hof, mein Junge! Drei Stockwerke, alle von Hand gegraben. Das Gemüse hier oben, die mechanischen Eulen ein Stockwerk tiefer und die Ameisen ganz unten. Die Treppe ist in der Nordwand. Und Vorsicht mit den Eiern: Die ticken.",
            "¡Bienvenido a la granja, muchacho! Tres plantas, todas excavadas a mano. Las verduras aquí arriba, los búhos mecánicos en la planta de abajo y las hormigas en el fondo. La escalera está en la pared norte. Y cuidado con los huevos: hacen tictac.",
            "Benvenuto alla fattoria, ragazzo! Tre piani, tutti scavati a mano. Le verdure quassù, i gufi meccanici al piano di sotto e le formiche giù in fondo. Le scale sono nella parete nord. E attento alle uova: fanno tic-tac.",
            "Bem-vindo à quinta, rapaz! Três pisos, todos escavados à mão. Os legumes aqui em cima, as corujas mecânicas no piso de baixo e as formigas lá no fundo. As escadas estão na parede norte. E cuidado com os ovos: fazem tique-taque.",
        },
        new[]
        {
            "Our ants give the sweetest milk on Zeelich. They come in on their own at milking time, you only have to ring the bell. Just never stand at the front end: those jaws mean well, but they don't know their own strength.",
            "Nos fourmis donnent le lait le plus doux de Zeelich. Elles viennent toutes seules à l'heure de la traite, il suffit de sonner la cloche. Mais ne te mets jamais devant : leurs mâchoires sont gentilles, mais elles ne connaissent pas leur force.",
            "Unsere Ameisen geben die süßeste Milch auf Zeelich. Zur Melkzeit kommen sie von selbst, man muss nur die Glocke läuten. Stell dich bloß nie vorne hin: Ihre Kiefer meinen es gut, aber sie kennen ihre eigene Kraft nicht.",
            "Nuestras hormigas dan la leche más dulce de Zeelich. Vienen solas a la hora del ordeño, solo hay que tocar la campana. Pero nunca te pongas delante: sus mandíbulas tienen buena intención, pero no conocen su propia fuerza.",
            "Le nostre formiche danno il latte più dolce di Zeelich. Vengono da sole all'ora della mungitura, basta suonare la campana. Ma non metterti mai davanti: le loro mandibole hanno buone intenzioni, ma non conoscono la loro forza.",
            "As nossas formigas dão o leite mais doce de Zeelich. Vêm sozinhas à hora da ordenha, basta tocar o sino. Mas nunca te ponhas à frente delas: as mandíbulas têm boas intenções, mas não conhecem a própria força.",
        },
        new[]
        {
            "No sun reaches us down here, so we make our own. The purple lamps make the leaves think it's summer all year round. These lettuces have never seen a winter, lucky things.",
            "Le soleil ne descend jamais jusqu'ici, alors on fabrique le nôtre. Les lampes violettes font croire aux feuilles que c'est l'été toute l'année. Ces laitues n'ont jamais vu un hiver, les veinardes.",
            "Hier unten kommt keine Sonne hin, also machen wir uns unsere eigene. Die violetten Lampen lassen die Blätter glauben, es sei das ganze Jahr Sommer. Dieser Salat hat noch nie einen Winter gesehen, der Glückliche.",
            "Aquí abajo no llega el sol, así que fabricamos el nuestro. Las lámparas moradas hacen creer a las hojas que es verano todo el año. Estas lechugas nunca han visto un invierno, qué suerte tienen.",
            "Quaggiù il sole non arriva, così ce lo facciamo da soli. Le lampade viola fanno credere alle foglie che sia estate tutto l'anno. Queste lattughe non hanno mai visto un inverno, beate loro.",
            "O sol nunca chega cá abaixo, por isso fazemos o nosso. As lâmpadas roxas fazem as folhas acreditar que é verão o ano inteiro. Estas alfaces nunca viram um inverno, as sortudas.",
        },
        new[]
        {
            "Wind them up twice a day and they'll lay till their springs run down. The eggs are full of little cogs: the refinery buys them by the crate for spare parts. Whatever you do, don't try to fry one.",
            "On les remonte deux fois par jour et elles pondent jusqu'à ce que leur ressort soit détendu. Les œufs sont pleins de petits rouages : la raffinerie les achète à la caisse comme pièces détachées. Surtout, n'essaie pas d'en faire cuire un.",
            "Zweimal am Tag aufziehen, und sie legen, bis die Feder abgelaufen ist. Die Eier sind voller kleiner Zahnräder: Die Raffinerie kauft sie kistenweise als Ersatzteile. Und was du auch tust, versuch bloß nicht, eins zu braten.",
            "Se les da cuerda dos veces al día y ponen hasta que se les acaba el muelle. Los huevos están llenos de engranajes: la refinería los compra por cajas como piezas de repuesto. Hagas lo que hagas, no intentes freír uno.",
            "Si caricano due volte al giorno e depongono finché la molla non si scarica. Le uova sono piene di ingranaggi: la raffineria le compra a casse come pezzi di ricambio. Qualunque cosa tu faccia, non provare a friggerne uno.",
            "Dá-se-lhes corda duas vezes por dia e põem até a mola se esgotar. Os ovos estão cheios de rodinhas dentadas: a refinaria compra-os às caixas como peças sobresselentes. Faças o que fizeres, não tentes estrelar um.",
        },
        new[]
        {
            "Everything the ants leave behind comes up that lift, bucket by bucket, and I brew it into the best plant food on Zeelich. It smells awful and works wonders. The tomatoes never complain, so neither should you.",
            "Tout ce que les fourmis laissent derrière elles remonte par ce monte-charge, seau après seau, et j'en fais le meilleur engrais de Zeelich. Ça sent affreusement mauvais et ça fait des merveilles. Les tomates ne se plaignent jamais, alors toi non plus.",
            "Alles, was die Ameisen hinterlassen, kommt Eimer für Eimer mit diesem Aufzug herauf, und ich braue daraus das beste Pflanzenfutter auf Zeelich. Es stinkt fürchterlich und wirkt Wunder. Die Tomaten beschweren sich nie, also du bitte auch nicht.",
            "Todo lo que dejan las hormigas sube por ese elevador, cubo a cubo, y yo lo convierto en el mejor abono de Zeelich. Huele fatal y hace maravillas. Los tomates nunca se quejan, así que tú tampoco.",
            "Tutto quello che lasciano le formiche sale con quel montacarichi, secchio dopo secchio, e io ne faccio il miglior concime di Zeelich. Puzza da morire e fa miracoli. I pomodori non si lamentano mai, quindi neanche tu.",
            "Tudo o que as formigas deixam para trás sobe por aquele elevador, balde a balde, e eu transformo-o no melhor adubo de Zeelich. Cheira horrivelmente e faz maravilhas. Os tomates nunca se queixam, por isso tu também não.",
        },
        new[]
        {
            "These owls were built to keep watch, but they turned out to be far better at laying. A drop of oil, a quarter turn of the key, and out pops an egg. If one ever starts ticking backwards, come and fetch me quickly.",
            "Ces hiboux ont été construits pour monter la garde, mais ils se sont révélés bien meilleurs pour pondre. Une goutte d'huile, un quart de tour de clé, et hop, un œuf. Si l'un d'eux se met à faire tic-tac à l'envers, viens me chercher vite.",
            "Diese Eulen wurden gebaut, um Wache zu halten, aber im Eierlegen sind sie viel besser. Ein Tropfen Öl, eine Vierteldrehung am Schlüssel, und schon kommt ein Ei heraus. Wenn eine je rückwärts zu ticken anfängt, hol mich schnell.",
            "Estos búhos se construyeron para vigilar, pero resultaron mucho mejores poniendo huevos. Una gota de aceite, un cuarto de vuelta a la llave y, ¡zas!, sale un huevo. Si alguno empieza a hacer tictac al revés, ven a buscarme enseguida.",
            "Questi gufi sono stati costruiti per fare la guardia, ma si sono rivelati molto più bravi a deporre uova. Una goccia d'olio, un quarto di giro di chiave, e salta fuori un uovo. Se uno comincia a ticchettare al contrario, vieni a chiamarmi subito.",
            "Estas corujas foram construídas para vigiar, mas afinal são muito melhores a pôr ovos. Uma gota de óleo, um quarto de volta à chave, e sai um ovo. Se alguma começar a fazer tique-taque ao contrário, vem chamar-me depressa.",
        },
        new[]
        {
            "Somebody has to keep the ants' floor clean, and that somebody is me. I shovel it into the buckets down here and the lift carries it all the way up to the greens. Round and round, like the buckets. Lovely work, as long as you don't breathe.",
            "Il faut bien que quelqu'un garde l'étage des fourmis propre, et ce quelqu'un, c'est moi. Je pelle tout dans les seaux ici, et le monte-charge l'emporte jusqu'aux légumes tout en haut. Ça tourne et ça tourne, comme les seaux. Un travail charmant, tant qu'on ne respire pas.",
            "Irgendwer muss das Ameisenstockwerk sauber halten, und dieser Irgendwer bin ich. Ich schaufle hier unten alles in die Eimer, und der Aufzug trägt es ganz hinauf zum Gemüse. Immer rundherum, wie die Eimer. Herrliche Arbeit, solange man nicht atmet.",
            "Alguien tiene que mantener limpia la planta de las hormigas, y ese alguien soy yo. Aquí abajo lo echo todo a los cubos con la pala, y el elevador lo sube hasta las verduras. Vueltas y más vueltas, como los cubos. Un trabajo precioso, mientras no respires.",
            "Qualcuno deve tenere pulito il piano delle formiche, e quel qualcuno sono io. Quaggiù spalo tutto nei secchi e il montacarichi lo porta fino alle verdure, in cima. Gira e rigira, come i secchi. Un lavoro delizioso, basta non respirare.",
            "Alguém tem de manter limpo o piso das formigas, e esse alguém sou eu. Cá em baixo meto tudo nos baldes à pá, e o elevador leva-o lá para cima até aos legumes. Volta e mais volta, como os baldes. Um trabalho encantador, desde que não se respire.",
        },
    };

    // Who, on which floor, which of the game's Francos (entity and body), where (units) and facing (0 south, 1024 east, 2048 north, 3072
    // west), and the animation (0 standing)
    public sealed record Person(FarmLine Who, Level Level, int Entity, int Body, int X, int Z, int Beta, int Anim = 0, int Y = FloorY);

    // (the game's: the old Franco, Leontine's skipper (entity 194), the farm's manager by the door from the tunnels, facing it; the Franco
    // with the glass (127) the gardener; the Franco woman with the dish (189) the fertiliser mixer at the lift's head; the Franco with the
    // plates (126) -- his stack the egg trays -- the egg collector; the Franco from the Otringal gas station with his hammer (203, body
    // 149) the owls' mechanic; the bearded Franco bowler (163) the milker; the usually drunk Franco under his umbrella hat (131) the mucker
    // at the lift's foot -- ScriptRoundTrip entityof. The floors say where theirs stand (a property, not a field: the floors' spots are
    // fields of other files, a partial class's static fields across files start in no set order)
    public static Person[] Cast => new Person[]
    {
        new(FarmLine.Manager, Level.Grow, 194, 0, DoorX - 1000, NorthFace + 1900, 1536),
        new(FarmLine.Gardener, Level.Grow, GardenerEntity, 0, GardenerSpot.X, GardenerSpot.Z, GardenerSpot.Beta, GardenerIdle),
        new(FarmLine.Fertiliser, Level.Grow, 189, 0, FertiliserSpot.X, FertiliserSpot.Z, FertiliserSpot.Beta),
        new(FarmLine.EggCollector, Level.Owls, 126, 0, EggCollectorSpot.X, EggCollectorSpot.Z, EggCollectorSpot.Beta),
        new(FarmLine.Mechanic, Level.Owls, 203, 149, MechanicSpot.X, MechanicSpot.Z, MechanicSpot.Beta),
        new(FarmLine.Milker, Level.Ants, 163, 0, MilkerSpot.X, MilkerSpot.Z, MilkerSpot.Beta, Y: MilkerY),
        new(FarmLine.Mucker, Level.Ants, 131, 0, MuckerSpot.X, MuckerSpot.Z, MuckerSpot.Beta),
    };

    // What one says on Action. The manager carries the clockwork hens' quest (the story's Q_HENS, game variable HensVar -- the user,
    // 2026-12-14: "We should always create story line around the farm area"): nobody has asked (0), his welcome alone till Mr. Kurtz has read
    // the can, so there is one trail to follow (the user, 2026-12-30: the hens done first, nothing said a can of fuel was missing) -- then
    // Twinsen comes for the key to the yard, the hens are what it costs, and it is 1; asked (1), where the field is; all ten down (2, the
    // engine's: RACEHENS.CPP), his thanks and the Sup coin, and it is 3; after (3), a word on it. The gardener has heard, while it is 1. The
    // key: FarmRoom.YardKey.cs. With the ask -- or, asked already by the field's gardener, in his
    // reminder's place -- he gives Twinsen the farm's laser pistol, dead
    // without its red crystal, and says where red crystal is (PistolGiven, FarmRoom.Pistol.cs); till it works his reminder is the crystal's.
    // A pistol Twinsen has already (game variable PistolVar 2 or 3) is never given again: given anew it would lose its crystal.
    private static string WordsOf(FarmLine who, Func<FarmLine, int> say) => who switch
    {
        FarmLine.Manager => $@"            if (0 == var_game({HensVar}))
            {{
                if ({HensTime})
                {{
{KeyBeforeHens(say)}                    message({say(FarmLine.ManagerAsk)});
                    set_var_game({HensVar}, 1);
                    if (2 > var_game({PistolVar}))
                    {{
{PistolGiven(say)}                    }}
                    else
                    {{
                        if (2 == var_game({PistolVar}))
                        {{
                            message({say(FarmLine.ManagerNoCrystal)});
                        }}
                    }}
                }}
                else
                {{
                    message({say(FarmLine.Manager)});
                    if (1 == var_game({RaceTrackStory.GateShutVar}))
                    {{
{GateAsked(say)}                    }}
                }}
            }}
            else
            {{
                if (1 == var_game({HensVar}))
                {{
                    if (2 > var_game({PistolVar}))
                    {{
{PistolGiven(say)}                    }}
                    else
                    {{
                        if (2 == var_game({PistolVar}))
                        {{
                            message({say(FarmLine.ManagerNoCrystal)});
                        }}
                        else
                        {{
                            message({say(FarmLine.ManagerRemind)});
                        }}
                    }}
{KeyAfterHens(say)}                }}
                else
                {{
                    if (2 == var_game({HensVar}))
                    {{
                        message({say(FarmLine.ManagerThanks)});
                        set_var_game({HensVar}, 3);
{KeyForThanks(say)}                    }}
                    else
                    {{
{KeySince(say)}                    }}
                }}
            }}
",
        FarmLine.Gardener => $@"            if (1 == var_game({HensVar}))
            {{
                message({say(FarmLine.GardenerHens)});
            }}
            else
            {{
                message({say(FarmLine.Gardener)});
            }}
",
        _ => $"            message({say(who)});\n",
    };

    // A floor's people into its scene: their actors (each its life a word for Twinsen on Action, `say` its line's text); how many
    private const int PeopleArmour = 51;
    private static int AddPeople(Level level, SceneModel model, Dictionary<int, (string Life, string Track)> texts, Func<FarmLine, int> say)
    {
        var n = 0;
        foreach (var p in Cast.Where(p => p.Level == level))
        {
            var a = SceneOps.BlankActor(SceneGame.Lba2, p.X, p.Y, p.Z, p.Entity);
            // (solid -- Twinsen stops at them, and they at the walls -- and their shadows under them: they were 0x1000, no shadow and nothing
            // in their way, and the gardener's step aside took him through the grow floor -- the user, 2026-12-11, "an NPC with no
            // collision": CHECK_OBJ_COL, CHECK_BRICK_COL, OBJ_FALLABLE, as the game's people; and not walked over -- with the walk-over
            // armour Twinsen ran on through the gardener, pushing him across the floor before him, the engine 2026-12-12)
            a.Body = p.Body > 127 ? (sbyte)p.Body : p.Body; a.Anim = p.Anim; a.Beta = p.Beta; a.Flags = 0x0803;
            a.Armor = PeopleArmour; a.LifePoints = -1; a.Move = 0; a.CoulObj = RaceTrackStory.DefaultVoice;
            a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            texts[SceneOps.AddActor(model, a)] = ($@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({TalkReach} > distance(0))
        {{
{WordsOf(p.Who, say)}        }}
    }}
}}
", Stop);
            n++;
        }
        return n;
    }
}
