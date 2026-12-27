using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Chapter 6 of the story (docs/LBRA_WALKTHROUGH.md), the lava lake (Celebration Island before the statue, scene 95; its race in scene
// 223), round the souvenir seller's race that RaceTrackStory.ApplyCelebration builds:
//   - arrival: Lyra's word on the seller (Q_STALL 1), then Baldino's radio (the shared ring and answer, GroupB.Arrival);
//   - the seller (ApplyCelebration's script): his stall wrecked by the kangaroo, four statuettes to find (Q_STALL 2); with all four (6) his
//     challenge, "all four!" (7), and the lava lake's race;
//   - the four Dark Monk statuettes beside the lap, found in turn (Q_STALL 3-6), Twinsen's word at the fourth;
//   - won (ApplyCelebration's after-race controller): what he saw on Island CX (the game's 171/172, retold: IslandRetell), Twinsen,
//     Lyra, inc_chapter (7) and the ship to the Francos (scene 257).
// Group B's islands (chapters 6, 8, 9, 10) share: var 243, the chapter whose radio call has been answered; var 246, a group B race just
// finished (finish=, RaceCarEngineFile); a race won moves the chapter on (win=253, the next chapter).
internal static partial class RaceTrackStory
{
    // Q_STALL: 1 Lyra's word heard, 2 the seller told of his stall, 3-6 the statuettes found (one to four), 7 his "all four"
    public const int QStall = 218, StallTold = 2, AllFound = 6, StallDone = 7;
    // group B's shared variables (docs above)
    // (not 236 and 237: the game keeps which videos have been seen in their bits, PLAYACF.CPP FLAG_ACF2/3 -- 2026-11-04)
    public const int RadioAnswered = 243, RaceDoneB = 246;
    // (the chapter whose ringing was said -- group B's islands and the later ones (Volcano.cs RadioScript): once a chapter, not once each time
    // an outside scene starts -- the user, 2026-11-26, Celebration: "our radio rings when we first arrive on the island, but it's also being
    // triggered when we go into and out of the building". Unanswered, the call is still there in the inventory)
    public const int RadioRang = 295;
    private const int LavaChapter = 6, FrancosStart = 257, FrancosDock = 109, ShipSwitch = 236;
    // (how near Twinsen takes a statuette: past its picture's box, which stops him 1274 from its place on two sides)
    private const int StatuetteTake = 1600;

    // The lava lake's new lines, after the seller's own (SellerLines) at the end of Celebration Island's texts (file 8)
    internal enum LavaLine { LyraArrival, Ring, Baldino, Stall, Statuette, FourAlike, AllFour, Glasses, TwinsenDream, LyraShip, Kangaroo, LavaNever, Statuette5, SellerFive, SellerLooking,
        // (the harbour taxi's driver at the dock, chapters 6 and 7 -- 2026-11-19; in chapter 7 he sends Twinsen to the giant taxi, whose
        // lift-off is told -- 2026-12-03, RaceTrackStory.GiantTaxi)
        TaxiWaits, TaxiFrancos, GiantTaxiLift,
        // (the seller, with all four statuettes and at every challenge after: on to the start line by car, Twinsen's own drive there --
        // 2026-12-18, LavaLineDoor; and Twinsen's answers to his "another go?" after a race lost: ApplyCelebration's after-race controller)
        ToTheLine, RaceNow, RaceLater,
        // (where the four statuettes came down: the seller marks them on the holomap as he tells of them, then says something of one still
        // missing each time he's asked again; the kangaroo of the roof's, asked again -- 2026-12-27, RaceTrackStory.Hints)
        SellerMarks, HintJumps, HintTemple, HintLava, KangarooRoof }
    internal static readonly string[][] LavaLines =
    {
        new[]
        {
            "Here we are. The seller here won't even race until his stall is put right. You'll see why.",
            "Nous y voilà. Le vendeur d'ici ne veut même pas courir tant que son étal n'est pas remis en état. Tu vas voir pourquoi.",
            "Da wären wir. Der Verkäufer hier fährt kein Rennen, bevor sein Stand nicht wieder in Ordnung ist. Du wirst schon sehen, warum.",
            "Ya estamos. El vendedor de aquí no correrá hasta que su puesto esté arreglado. Ya verás por qué.",
            "Eccoci. Il venditore di qui non correrà finché la sua bancarella non sarà rimessa a posto. Vedrai perché.",
            "Cá estamos. O vendedor daqui nem corre enquanto a banca dele não estiver arrumada. Vais ver porquê.",
        },
        GroupB.Ring,
        new[]
        {
            "Baldino here! The lava lake: hot enough to melt tyres. Heat shields under the car, fitted. Don't stop on the lava. I mean it.",
            "Ici Baldino ! Le lac de lave : assez chaud pour faire fondre les pneus. Boucliers thermiques sous la voiture, posés. Ne t'arrête pas sur la lave. Je ne plaisante pas.",
            "Hier Baldino! Der Lavasee: heiß genug, um Reifen zu schmelzen. Hitzeschilde unter dem Wagen, montiert. Halt nicht auf der Lava an. Ich meine es ernst.",
            "¡Aquí Baldino! El lago de lava: lo bastante caliente para derretir neumáticos. Escudos térmicos bajo el coche, instalados. No te pares sobre la lava. Lo digo en serio.",
            "Qui Baldino! Il lago di lava: abbastanza caldo da sciogliere le gomme. Scudi termici sotto la macchina, montati. Non fermarti sulla lava. Dico sul serio.",
            "Fala o Baldino! O lago de lava: quente que chegue para derreter pneus. Escudos térmicos debaixo do carro, montados. Não pares em cima da lava. Estou a falar a sério.",
        },
        new[]
        {
            "Look at my stall! That kangaroo bounced into it and my souvenirs went everywhere. Four of them. Find them, and maybe I'll race you. Maybe.",
            "Regardez mon étal ! Ce kangourou a rebondi dedans et mes souvenirs sont partis partout. Quatre. Retrouvez-les, et peut-être que je ferai la course avec vous. Peut-être.",
            "Sieh dir meinen Stand an! Dieses Känguru ist hineingesprungen, und meine Souvenirs sind in alle Richtungen geflogen. Vier Stück. Finde sie, und vielleicht fahre ich ein Rennen mit dir. Vielleicht.",
            "¡Mire mi puesto! Ese canguro saltó encima y mis recuerdos salieron volando. Cuatro. Encuéntrelos, y a lo mejor le echo una carrera. A lo mejor.",
            "Guardi la mia bancarella! Quel canguro ci è saltato dentro e i miei souvenir sono volati dappertutto. Quattro. Li trovi, e forse farò una corsa con lei. Forse.",
            "Olhe para a minha banca! Aquele canguru saltou para cima dela e as minhas lembranças voaram para todo o lado. Quatro. Encontre-as, e talvez eu corra consigo. Talvez.",
        },
        new[]
        {
            "A little statue of the Dark Monk. Ugly, but someone will buy it.",
            "Une petite statue de Dark Monk. Laide, mais quelqu'un l'achètera.",
            "Eine kleine Statue von Dark Monk. Hässlich, aber irgendwer wird sie kaufen.",
            "Una estatuilla de Dark Monk. Fea, pero alguien la comprará.",
            "Una piccola statua di Dark Monk. Brutta, ma qualcuno la comprerà.",
            "Uma pequena estátua de Dark Monk. Feia, mas alguém a vai comprar.",
        },
        // (FourAlike, Glasses, TwinsenDream and LavaNever: Twinsen's own -- Zoe's till 2026-12-19, said with no Zoe on the island; the user, of
        // the seller's line, "there's a voice that sounds like Zoe ... but Zoe is no longer on celebration island")
        new[]
        {
            "Every one of these has the statue's face. Who'd want four?",
            "Elles ont toutes le visage de la statue. Qui en voudrait quatre ?",
            "Jede davon hat das Gesicht der Statue. Wer will denn vier davon?",
            "Todas tienen la cara de la estatua. ¿Quién querría cuatro?",
            "Hanno tutte la faccia della statua. Chi ne vorrebbe quattro?",
            "Todas têm a cara da estátua. Quem é que quer quatro?",
        },
        new[]
        {
            "All four! Now, about that race: beat me, and I'll tell you what I saw on Island CX.",
            "Les quatre ! Bon, pour cette course : battez-moi, et je vous dirai ce que j'ai vu sur l'îlot CX.",
            "Alle vier! Also, zu dem Rennen: Schlag mich, und ich erzähle dir, was ich auf dem Eiland CX gesehen habe.",
            "¡Las cuatro! Bueno, sobre esa carrera: gáneme, y le contaré lo que vi en el islote CX.",
            "Tutte e quattro! Allora, per quella corsa: mi batta, e le dirò cosa ho visto sull'isolotto CX.",
            "As quatro! Bem, quanto a essa corrida: vença-me, e conto-lhe o que vi na Ilhota CX.",
        },
        new[]
        {
            "Glasses... Just like in my dream.",
            "Des lunettes... Comme dans mon rêve.",
            "Eine Brille... Genau wie in meinem Traum.",
            "Gafas... Igual que en mi sueño.",
            "Occhiali... Proprio come nel mio sogno.",
            "Óculos... Tal como no meu sonho.",
        },
        new[]
        {
            "But that was only a dream... wasn't it?",
            "Mais ce n'était qu'un rêve... non ?",
            "Aber das war doch nur ein Traum... oder?",
            "Pero solo fue un sueño... ¿verdad?",
            "Ma era solo un sogno... o no?",
            "Mas foi só um sonho... não foi?",
        },
        new[]
        {
            "The Francos' refinery? That's our next stop anyway. Your taxi's waiting at the dock -- I've paid the driver.",
            "La raffinerie des knartas ? C'est notre prochaine étape, de toute façon. Ton taxi t'attend au quai -- j'ai payé le chauffeur.",
            "Die Raffinerie der Bifiden? Das ist sowieso unser nächster Halt. Dein Taxi wartet am Kai -- ich habe den Fahrer bezahlt.",
            "¿La refinería de los purlones? Es nuestra próxima parada de todos modos. Tu taxi te espera en el muelle: ya le he pagado al conductor.",
            "La raffineria dei Knartas? È comunque la nostra prossima tappa. Il tuo taxi ti aspetta al molo: ho già pagato l'autista.",
            "A refinaria dos knartas? É a nossa próxima paragem de qualquer forma. O teu táxi espera-te no cais -- já paguei ao condutor.",
        },
        new[]
        {
            "Boing! Sorry about the stall. Boing!",
            "Boing ! Désolé pour l'étal. Boing !",
            "Boing! Tut mir leid wegen des Stands. Boing!",
            "¡Boing! Perdón por lo del puesto. ¡Boing!",
            "Boing! Scusa per la bancarella. Boing!",
            "Boing! Desculpa lá a banca. Boing!",
        },
        // (LavaNever: Twinsen, after the dive into the lava -- the Imperial Hotel's dive, LavaDive)
        new[]
        {
            "Note to self: lava is never the answer.",
            "Note pour moi-même : la lave n'est jamais la solution.",
            "Merk dir: Lava ist nie die Lösung.",
            "Nota mental: la lava nunca es la respuesta.",
            "Nota per me: la lava non è mai la risposta.",
            "Nota para mim: a lava nunca é a resposta.",
        },
        // (Statuette5, SellerFive, SellerLooking: the fifth statuette, an easter egg -- RaceTrackStory.Eggs.Celebration.cs. The seller's both:
        // the second was Zoe's till 2026-12-19, said with no Zoe on the island -- the user, "there's a voice that sounds like Zoe which says
        // 'Put it down twinsen it's looking at me' but Zoe is no longer on celebration island")
        new[]
        {
            "A fifth Dark Monk statuette, right on the lip of the jump. The seller only lost four...",
            "Une cinquième statue de Dark Monk, juste au bord du tremplin. Le vendeur n'en a perdu que quatre...",
            "Eine fünfte Statuette von Dark Monk, direkt an der Kante der Schanze. Der Verkäufer hat doch nur vier verloren...",
            "Una quinta estatuilla de Dark Monk, justo en el borde del salto. El vendedor solo perdió cuatro...",
            "Una quinta statuetta di Dark Monk, proprio sul bordo del trampolino. Il venditore ne aveva perse solo quattro...",
            "Uma quinta estatueta de Dark Monk, mesmo na beira do salto. O vendedor só perdeu quatro...",
        },
        new[]
        {
            "Five? I only ever made four.",
            "Cinq ? Je n'en ai jamais fait que quatre.",
            "Fünf? Ich habe immer nur vier gemacht.",
            "¿Cinco? Yo solo hice cuatro.",
            "Cinque? Io ne ho fatte solo quattro.",
            "Cinco? Eu só fiz quatro.",
        },
        new[]
        {
            "Put it down, friend. Put it down. It's looking at me.",
            "Pose-la, l'ami. Pose-la. Elle me regarde.",
            "Leg sie weg, Freund. Leg sie weg. Sie sieht mich an.",
            "Déjala, amigo. Déjala. Me está mirando.",
            "Mettila giù, amico. Mettila giù. Mi sta guardando.",
            "Pousa-a, amigo. Pousa-a. Está a olhar para mim.",
        },
        // (the giant taxi's pilot, who flew Twinsen in from Otringal: Lyra's booked him for the Francos -- the user, 2026-11-19, "we'll
        // redesign one of the Taxi's that already take Twinsen from Otringal to Celebration Island and then on to the island of the francos".
        // Said by the harbour taxi's driver at the dock, his cab by him, until 2026-12-26)
        new[]
        {
            "Lyra's booked me for your next hop, champ -- the Francos, once your race here is run. I'll wait.",
            "Lyra m'a réservé pour ton prochain saut, champion -- chez les knartas, une fois ta course d'ici courue. J'attends.",
            "Lyra hat mich für deinen nächsten Sprung gebucht, Champion -- zu den Bifiden, sobald dein Rennen hier gefahren ist. Ich warte.",
            "Lyra me ha reservado para tu próximo salto, campeón: a los purlones, en cuanto hayas corrido tu carrera aquí. Te espero.",
            "Lyra mi ha prenotato per il tuo prossimo salto, campione: dai Knartas, appena avrai corso la tua gara qui. Ti aspetto.",
            "A Lyra reservou-me para o teu próximo salto, campeão -- os knartas, assim que a tua corrida aqui estiver corrida. Eu espero.",
        },
        new[]
        {
            "The Francos it is, champ -- and your car's coming too. Drive her aboard, up the ramp. Lyra's paid.",
            "Direction les knartas, champion -- et ta voiture vient aussi. Monte à bord avec elle, par la rampe. Lyra a payé.",
            "Auf zu den Bifiden, Champion -- und dein Auto kommt mit. Fahr damit an Bord, die Rampe hoch. Lyra hat bezahlt.",
            "A los purlones, campeón, y tu coche también viene. Sube a bordo con él, por la rampa. Lyra ya ha pagado.",
            "Si va dai Knartas, campione, e la macchina viene con te. Sali a bordo, su per la rampa. Lyra ha pagato.",
            "Os knartas, então, campeão -- e o carro também vai. Entra a bordo com ele, pela rampa. A Lyra já pagou.",
        },
        new[]
        {
            "The ramps fold up, the balloon swells, and the giant taxi lifts you and your car off Celebration Island, bound for the Francos.",
            "Les rampes se replient, le ballon se gonfle, et le taxi géant t'emporte, toi et ta voiture, loin de l'île de la Célébration, en route pour les knartas.",
            "Die Rampen klappen hoch, der Ballon bläht sich auf, und das Riesentaxi hebt dich samt Auto von der Insel der Feierlichkeiten -- Kurs auf die Bifiden.",
            "Las rampas se pliegan, el globo se hincha, y el taxi gigante os eleva a ti y a tu coche lejos de la isla de la Celebración, rumbo a los purlones.",
            "Le rampe si ripiegano, il pallone si gonfia, e il taxi gigante solleva te e la tua macchina dall'isola della Celebrazione, diretto dai Knartas.",
            "As rampas recolhem-se, o balão enche-se, e o táxi gigante leva-te a ti e ao teu carro da Ilha da Celebração, rumo aos knartas.",
        },
        new[]
        {
            "Drive up to the start line when you're ready, mister, and we're off!",
            "Venez en voiture jusqu'à la ligne de départ quand vous êtes prêt, monsieur, et c'est parti !",
            "Fahr zur Startlinie, wenn du bereit bist, mein Freund, und los geht's!",
            "Conduce hasta la línea de salida cuando estés listo, amigo, ¡y empezamos!",
            "Vai in macchina alla linea di partenza quando sei pronto, amico, e si parte!",
            "Vai de carro até à linha de partida quando estiveres pronto, amigo, e partimos!",
        },
        new[]
        {
            "Again -- right now!",
            "Encore -- tout de suite !",
            "Noch mal -- sofort!",
            "¡Otra vez, ahora mismo!",
            "Ancora, subito!",
            "Outra vez -- já!",
        },
        new[]
        {
            "Not just yet.",
            "Pas tout de suite.",
            "Noch nicht.",
            "Todavía no.",
            "Non ancora.",
            "Ainda não.",
        },
        // (SellerMarks, HintJumps, HintTemple, HintLava: the seller's; KangarooRoof)
        new[]
        {
            "I saw where they came down, mister. Here, I'll mark them on your Holomap.",
            "J'ai vu où elles sont retombées, monsieur. Tenez, je vous les marque sur votre Holomap.",
            "Ich habe gesehen, wo sie gelandet sind. Hier, ich markiere sie dir auf deiner Holokarte.",
            "Vi dónde cayeron, señor. Tenga, se las marco en su Holomapa.",
            "Ho visto dove sono cadute, signore. Ecco, gliele segno sulla sua Holomap.",
            "Eu vi onde elas caíram, amigo. Aqui tem, marco-as no seu Holomapa.",
        },
        new[]
        {
            "Two of them caught the wind over the race road, mister, right where it jumps the gaps. Nobody on foot is ever going to reach those.",
            "Deux d'entre elles ont pris le vent au-dessus de la piste, monsieur, là où elle saute dans le vide. À pied, personne ne les attrapera jamais.",
            "Zwei hat der Wind über die Rennstrecke getragen, genau dahin, wo sie über die Lücken springt. Zu Fuß kommt da nie jemand ran.",
            "A dos se las llevó el viento sobre la pista, señor, justo donde salta los huecos. A pie no las alcanzará nadie jamás.",
            "Due le ha prese il vento sopra la pista, signore, proprio dove salta i vuoti. A piedi non le raggiungerà mai nessuno.",
            "Duas apanharam o vento por cima da pista, amigo, mesmo onde ela salta os buracos. A pé, nunca ninguém lhes vai chegar.",
        },
        new[]
        {
            "One went straight up and landed on the temple's roof. I looked round the back for a way up, and I found one. My knees said no.",
            "Une est montée tout droit et a atterri sur le toit du temple. J'ai cherché par-derrière comment y grimper, et j'ai trouvé. Mes genoux ont dit non.",
            "Eine ist senkrecht hochgeflogen und auf dem Dach des Tempels gelandet. Auf der Rückseite habe ich einen Weg nach oben gesucht und auch gefunden. Meine Knie haben nein gesagt.",
            "Una subió recta y cayó en el tejado del templo. Busqué por detrás cómo subir, y lo encontré. Mis rodillas dijeron que no.",
            "Una è salita dritta ed è atterrata sul tetto del tempio. Ho cercato sul retro come salire, e l'ho trovato. Le mie ginocchia hanno detto di no.",
            "Uma subiu a direito e caiu no telhado do templo. Procurei por trás uma maneira de subir, e encontrei. Os meus joelhos disseram que não.",
        },
        new[]
        {
            "And one came down right in the middle of the lava lake, and it's still standing there! Watch the stones a while before you jump, mister. They come and go.",
            "Et une est tombée en plein milieu du lac de lave, et elle tient toujours debout ! Regardez bien les pierres avant de sauter, monsieur. Elles vont et viennent.",
            "Und eine ist mitten im Lavasee gelandet und steht immer noch da! Sieh dir die Steine eine Weile an, bevor du springst. Sie kommen und gehen.",
            "Y una cayó en medio del lago de lava, ¡y sigue ahí de pie! Fíjese un rato en las piedras antes de saltar, señor. Van y vienen.",
            "E una è caduta proprio in mezzo al lago di lava, ed è ancora lì in piedi! Guardi bene le pietre prima di saltare, signore. Vanno e vengono.",
            "E uma caiu mesmo no meio do lago de lava, e ainda lá está de pé! Olhe bem para as pedras antes de saltar, amigo. Vão e vêm.",
        },
        new[]
        {
            "Boing! I can see one from the top of my bounce! Up on the roof! Boing!",
            "Boing ! J'en vois une du haut de mon bond ! Là-haut, sur le toit ! Boing !",
            "Boing! Von ganz oben sehe ich eine! Da, auf dem Dach! Boing!",
            "¡Boing! ¡Desde lo alto de mi salto veo una! ¡Ahí arriba, en el tejado! ¡Boing!",
            "Boing! Dall'alto del mio salto ne vedo una! Lassù, sul tetto! Boing!",
            "Boing! Do cimo do meu salto vejo uma! Ali em cima, no telhado! Boing!",
        },
    };
    // the tourist kangaroo of scene 95 (BODY.HQR 308: entity 214), whose own line (185, retold by IslandRetell) waits for after the race
    private const int KangarooEntity = 214, KangarooText = 185;

    // The seller's answer before he is beaten (ApplyCelebration, scene 95): the stall, then with all four statuettes the race -- Twinsen
    // sent on to the start line, to drive up to it himself (LavaLineDoor). `lava`: the first of LavaLines' ids, `challenge` his own
    // challenge (a rematch).
    // (Till 2026-12-18 he took Twinsen there: change_cube into the race's scene, Twinsen at its start beside his car on pole -- the user,
    // "When Twinsen hands over the 4 statues on celebration island he gets teleported to the start line, we should stop this". The talk's
    // end, the seller's own script after this, sets var_cube(0) back and walks him back to his stall.)
    // (Asked again with some still missing, a word on where one of them came down, a different one each time: HintSaid, HintTurn, this visit's
    // -- 2026-12-27, RaceTrackStory.Hints. Till then he told of his stall over again, and nobody said where to look.)
    internal static string LavaSeller(int lava, int challenge) => $@"if ({AllFound} > var_game({QStall}))
                {{
                    message(170);
                    if ({StallTold} > var_game({QStall}))
                    {{
                        message({lava + (int)LavaLine.Stall});
                        set_var_game({QStall}, {StallTold});{StatuettesCounted()}{StatuettesInSlot()}
                        message({lava + (int)LavaLine.SellerMarks});
                    }}
                    else
                    {{
                        set_var_cube({HintSaid}, 0);{SellerHint(0, $"0 == var_game({StatuetteVars + 2}) || 0 == var_game({StatuetteVars + 3})", lava + (int)LavaLine.HintJumps)}{
                        SellerHint(1, $"0 == var_game({StatuetteVars})", lava + (int)LavaLine.HintTemple)}{SellerHint(2, $"0 == var_game({StatuetteVars + 1})", lava + (int)LavaLine.HintLava)}{
                        SellerHint(0, $"0 == var_game({StatuetteVars + 2}) || 0 == var_game({StatuetteVars + 3})", lava + (int)LavaLine.HintJumps)}{SellerHint(1, $"0 == var_game({StatuetteVars})", lava + (int)LavaLine.HintTemple)}
                    }}{StatuetteArrowsOn()}
                }}
                else
                {{
                    if ({AllFound} == var_game({QStall}))
                    {{
                        message({lava + (int)LavaLine.AllFour});
                        set_var_game({QStall}, {StallDone});
                        set_var_game({PagesSlot}, 0);
                    }}
                    else
                    {{
                        message({challenge});
                    }}
                    message({lava + (int)LavaLine.ToTheLine});
                }}";

    // (scene 95's own variables, free there: whether he has given a hint this time, whose turn is next -- 0 the jumps', 1 the roof's, 2 the
    // lava's -- and the kangaroo's turn)
    private const int HintTurn = 62, HintSaid = 63, KangarooTurn = 64;
    private static string SellerHint(int turn, string missing, int line) => $@"
                        if (0 == var_cube({HintSaid}) && {turn} == var_cube({HintTurn}))
                        {{
                            set_var_cube({HintTurn}, {(turn + 1) % 3});
                            if ({missing})
                            {{
                                message({line});
                                set_var_cube({HintSaid}, 1);
                            }}
                        }}";

    // The lava lake's start line, the way into the race (ApplyCelebration): a door over the grid in scene 95 -- from just ahead of the front
    // place back past the last car's -- into the race's scene (223, the same cube), at the same place, which the race's car takes with him
    // (OBJECT.CPP: a cube zone keeps the place within it; BuggyLeavingScene) -- the grid formed round him there (RACEMOD.CPP FormGrid). It
    // is shut but while he drives in from outside the start's ground, once the seller has had his four statuettes and until he is beaten.
    // (driven in from outside it: scene 95's own start is on the grid, the car put there as the scene starts on foot -- open while he was
    // in it, getting into his car there took him into the race. A helper over the grid's middle keeps whether he has driven out past
    // `away` of it since he last got in: var_cube LineDoorOut)
    // (the user, 2026-12-18: "If Twinsen loses the race on celebration island he seems unable to be able to restart it, and the race
    // marshall has vanished" -- the rematch sent him back to scene 95's start, which has no race, no marshal, and only the seller's talk
    // took him back. Now the line does, and a race lost asks first whether he wants it again at once: ApplyCelebration)
    internal const int LavaLineSwitch = 61;
    // (the cube variable: driven out of the start's ground since in the car -- free in scene 95)
    internal const int LineDoorOut = 60;
    // (from this far ahead of the front place -- the car braked past the line after a race isn't in it -- to this far past the last place,
    // this far either side of the places, from under the road to well over it; outside it by this much past its corners)
    private const int LineDoorIn = 300, LineDoorBack = 1500, LineDoorSide = 1700, LineDoorUnder = 600, LineDoorOver = 2500, LineDoorClear = 200;
    // the door and its helper (returned, with how far out of the start's ground is out of it: its life is LavaLineDoorLife's)
    internal static (int Helper, int Away) LavaLineDoor(SceneModel model, int raceScene, List<int[]> grid)
    {
        if (grid.Count == 0) throw new NotTheGames("the lava lake's grid has no places");
        if (model.Zones.Any(z => z.Type == 0 && z.Info.Length > 4 && z.Info[4] == LavaLineSwitch)) throw new NotTheGames($"switch {LavaLineSwitch} is another door's");
        // (grid: "<cube x> <cube z> <x> <y> <z> <beta>", the places in the start scene's cube; the cars face up the road from the line)
        int x0 = grid.Min(g => g[2]) - LineDoorSide, x1 = grid.Max(g => g[2]) + LineDoorSide;
        int y0 = grid.Min(g => g[3]) - LineDoorUnder, y1 = grid.Max(g => g[3]) + LineDoorOver;
        int zFront = grid.Min(g => g[4]), zBack = grid.Max(g => g[4]);
        // (the line ahead of the front place, by the way the cars face: -z for the lava lake's, beta 2005)
        var ahead = Math.Cos(grid[0][5] * Math.PI / 2048) < 0 ? -1 : 1;
        var (z0, z1) = ahead < 0 ? (zFront - LineDoorIn, zBack + LineDoorBack) : (zFront - LineDoorBack, zBack + LineDoorIn);
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = raceScene, X0 = x0, X1 = x1, Y0 = y0, Y1 = y1, Z0 = z0, Z1 = z1,
            Info = new[] { x0, y0, z0, 0, LavaLineSwitch, 0, 0, 0 },
        });
        var away = (int)Math.Ceiling(Math.Sqrt((double)(x1 - x0) * (x1 - x0) + (double)(z1 - z0) * (z1 - z0)) / 2) + LineDoorClear;
        return (SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper((x0 + x1) / 2, grid.Min(g => g[3]), (z0 + z1) / 2, 9)), away);
    }
    // the door's helper, each frame: whether he has driven out of the start's ground, and the door open once he has, while he drives and
    // `when` holds (null: always). `away`: LavaLineDoor's
    internal static string LavaLineDoorLife(int away, string? when) => $@"void comportement_0()
{{
    set_change_cube({LavaLineSwitch}, 0);
    set_var_cube({LineDoorOut}, 0);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({Driving} == comportement_hero())
    {{
        if ({away} < distance(0))
        {{
            set_var_cube({LineDoorOut}, 1);
        }}
    }}
    else
    {{
        set_var_cube({LineDoorOut}, 0);
    }}
    if (1 == var_cube({LineDoorOut}){(when is null ? "" : " && " + when)})
    {{
        set_change_cube({LavaLineSwitch}, 1);
    }}
    else
    {{
        set_change_cube({LavaLineSwitch}, 0);
    }}
}}
";

    // ... and after the race won, once the seller has told (ApplyCelebration's after-race controller): Twinsen, Lyra, the next chapter
    // -- back to scene 95's start, the taxi waiting at the dock (LavaLakeBeats: its driver sends Twinsen to the giant taxi, whose lift-off
    // opens a door into the Francos' start, scene 257, past what a change_cube can name); or, with the Francos neither in the folder nor to
    // come in this build (`francos`: ApplyCelebration), to the Francos' dock where the game's own taxi from Celebration lands (scene 109).
    // (Till 2026-12-11 the folder alone decided, and a whole build makes the lava lake before the Francos: every release sent the winner
    // straight to scene 109 -- the user, "We need to have the same Taxi that takes Twinsen from Otringal to Celebration island take him
    // from Celebration island to the island of the franco's after the race")
    internal static string LavaWon(int lava, bool francos) => $@"message_obj(0, {lava + (int)LavaLine.Glasses});
            message_obj(0, {lava + (int)LavaLine.TwinsenDream});
            message({lava + (int)LavaLine.LyraShip});
            if ({LavaChapter} == chapter())
            {{
                inc_chapter();
            }}
            change_cube({(francos ? CelebrationScene : FrancosDock)});";

    // Scene 95's beats (after ApplyCelebration has saved the seller): Lyra's word and the radio, and the four statuettes. `lava`: the first
    // of LavaLines' ids. `travels`: the build's doors put in once every track is built (null: the ship's door put in now).
    internal static List<string> LavaLakeBeats(string gameDirectory, RaceTrackReport? report, int lava, List<PendingTravel>? travels = null, bool francos = false)
    {
        var log = new List<string>();
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        int Say(LavaLine l) => lava + (int)l;
        var before = $"0 == var_game({SellerBeaten})";
        GroupB.EditScene(store, CelebrationScene, log, "Lyra's word on arrival (Q_STALL 1) and Baldino's call on the radio (variable 236)", model =>
            GroupB.Add(model, RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2, 9),
                GroupB.Arrival(before, LavaChapter, $"0 == var_game({QStall})", $"set_var_game({QStall}, 1);", Say(LavaLine.LyraArrival), Say(LavaLine.Ring), Say(LavaLine.Baldino))));
        // the kangaroo, until the seller is beaten: sorry about the stall
        GroupB.EditScene(store, CelebrationScene, log, "the kangaroo is sorry about the stall until the seller is beaten", model =>
        {
            var kangaroo = model.Actors.FindIndex(a => a.Entity == KangarooEntity);
            if (kangaroo < 1) throw new NotTheGames($"no kangaroo (entity {KangarooEntity})");
            return scripts =>
            {
                var life = scripts.GetText(kangaroo, ScriptKind.Life);
                scripts.SetText(kangaroo, ScriptKind.Life, Once(life, $"message({KangarooText});", $@"if ({before})
            {{
                if (1 == var_cube({KangarooTurn}) && {StallTold} <= var_game({QStall}) && 0 == var_game({StatuetteVars}))
                {{
                    message({Say(LavaLine.KangarooRoof)});
                    set_var_cube({KangarooTurn}, 0);
                }}
                else
                {{
                    message({Say(LavaLine.Kangaroo)});
                    set_var_cube({KangarooTurn}, 1);
                }}
            }}
            else
            {{
                message({KangarooText});
            }}"));
            };
        });
        // the taxi to the Francos (the user, 2026-11-19: "we'll redesign one of the Taxi's that already take Twinsen from Otringal to
        // Celebration Island and then on to the island of the francos"): the giant taxi that flew Twinsen and his car in waits off the
        // north shore; once the race is won (chapter 7) its lift-off
        // switches on a door into the Francos' start (scene 257: a change_cube names a scene up to 255 only) round the end of its flight
        // away (RaceTrackStory.GiantTaxi, 2026-12-03). (Till 2026-11-19 a ship: a door round the scene's start, switched on as chapter 7
        // began; till 2026-12-03 the driver flew him on foot -- the taxi's flight, then the door round him -- the car left behind.)
        if (francos || store.SceneExists(FrancosStart)) TaxiStand(gameDirectory, store, report, lava, travels, log, francos);
        else log.Add($"the taxi to the Francos: no scene {FrancosStart}, and the Island of the Francos isn't in this build: the won race takes Twinsen to the Francos' dock, scene {FrancosDock}");
        // the statuettes: all four there at once, found in any order -- on the temple's book, in the lava's middle, over two of the lap's jumps
        // (RaceTrackStory.CelebrationStatuettes; till 2026-11-27 four on the ground by the lap, one seen at a time)
        CelebrationStatuettes(gameDirectory, store, report, lava, before, log);
        return log;
    }

    // The taxi stand at Celebration Island's dock (LavaLakeBeats): the driver of the little cab to the Francos -- Otringal's harbour taxi's
    // (scene 87's actor 3, copied) -- by the lava lake's start line, TaxiSide cells to the side of the lap, on ground Twinsen walks to. The
    // way on with the car is the giant taxi, moored off the north shore, its pilot on it saying so (RaceTrackStory.GiantTaxi): Lyra's
    // booked it in chapter 6, and in chapter 7 (the race won) its lift-off switches the door on (set_change_cube(ShipSwitch, 1)), round
    // the end of its flight away (CelebrationTaxiDoor), and Twinsen comes out in his car on its deck at the Francos. The stand and its
    // door are put in once every track is built (`travels`: RaceTrackStory.Travels.cs) -- the statue track, built after this one, clears
    // scene 95's doors off its road (allstory14, 2026-11-05) and takes out anyone standing on it (the driver made the stand-in for those
    // it took out).
    // The driver is there once the first crossing to the Francos is flown (RaceTrackStory.GiantTaxi's TaxiLyraPaid; with the Francos in the
    // build, `francos`), when his cab is a way back there on foot, 5 zlitos: the game's own cab (scene 95's, entity CelebrationCab: parked
    // where the game parks it, Twinsen into it, its flight east and on to the Francos' village, scene 109, where the game flies it in). He
    // tells him the car's way is the giant taxi's, a hundred zlitos (CelebrationTaxiLines' CelebrationCabAsk). He's there till the statue
    // rises (variable 79): the dock is the statue's race's start too, the final's, chapter 14.
    // (Until 2026-12-26 he was there from chapter 6, his cab parked by him, sending Twinsen on to the giant taxi -- a second taxi beside
    // the one he had just landed in: the user, "Taking the giant taxi to celebration island spawns one of the other taxi's there, we
    // should remove the second one".)
    private const int TaxiDriverOf87 = 3, CelebrationCab = 197;
    private const double TaxiSide = 3;
    // The cab's own script where it takes the cab out as he didn't come by it: parked instead (its comportement_5) while his car waits on the
    // Francos, the ride home his way back; and once the first crossing is flown, from when the driver offers the ride, there but not seen
    // (its dock is the road, his car's if he brought it): the driver's comportement_5 for it, the fare paid, puts it at the dock
    private static string ParkedCab(string when) => $"if ({when})\n{{\nif (0 < var_game({CarWaitsFrancos}))\n{{\nset_comportement(comportement_5);\n}}\nelse if (0 < var_game({TaxiLyraPaid}))\n{{\nno_body();\nend_life();\n}}\nelse\n{{\nsuicide();\n}}\n}}";

    private static void TaxiStand(string gameDirectory, SceneStore store, RaceTrackReport? report, int lava, List<PendingTravel>? travels, List<string> log, bool francos = false)
    {
        var driver = Copy(store, OtringalHarbour, TaxiDriverOf87);
        if (driver is null) { log.Add($"the taxi to the Francos left out: no harbour taxi in scene {OtringalHarbour}"); return; }
        if (report is null || report.StartLine.Count == 0 || report.LapX.Length < 10) { log.Add("the taxi to the Francos left out: no lap by the dock"); return; }
        IslandFile ile;
        try { ile = IslandFile.Load(Path.Combine(gameDirectory, RaceTrackIsland.CelebrationLava.IleFile)); }
        catch (Exception e) when (e is IOException or InvalidDataException) { log.Add($"the taxi to the Francos left out: {e.Message}"); return; }
        // (the door round the giant taxi's flight away)
        Func<SceneModel, (SceneZoneModel Zone, (int X, int Y, int Z) Offset)> Door = CelebrationTaxiDoor;
        // (the cab on foot back to the Francos: its question -- the giant taxi's fare's lines with it -- the game's answers, and Twinsen's
        // own word when he's short)
        var cabAsk = francos ? CelebrationTaxiLinesAt(gameDirectory, log) : -1;
        var (toFrancos, nowhere, broke) = (TextIdOf(gameDirectory, CelebrationTexts, "The island of the Francos"),
            TextIdOf(gameDirectory, CelebrationTexts, "Nowhere, I'm staying right here."), TextIdOf(gameDirectory, CelebrationTexts, "Oh man, I don't have enough Zlitos."));
        Action<SceneScripts> Stand(SceneModel model)
        {
            var dock = (X: report.StartLine[0].X, Z: report.StartLine[0].Z);
            // (the lap's way from the dock: from its point nearest the start line to the one after)
            var i = Enumerable.Range(0, report.LapX.Length).OrderBy(k => (report.LapX[k] - dock.X) * (report.LapX[k] - dock.X) + (report.LapZ[k] - dock.Z) * (report.LapZ[k] - dock.Z)).First();
            var j = (i + 1) % report.LapX.Length;
            double ax = report.LapX[j] - report.LapX[i], az = report.LapZ[j] - report.LapZ[i], len = Math.Max(1e-6, Math.Sqrt(ax * ax + az * az));
            (ax, az) = (ax / len, az / len);
            var walk = new StatuetteGround(ile, model, dock.X, dock.Z);
            // (to whichever side of the lap there's ground nearer the wanted place)
            (double X, double Z, double Y)? best = null; var bestD = double.MaxValue;
            foreach (var sgn in new[] { 1, -1 })
            {
                double wx = dock.X - az * TaxiSide * sgn, wz = dock.Z + ax * TaxiSide * sgn;
                if (walk.Nearest(wx, wz, new()) is not { } c) continue;
                var d = (c.X - wx) * (c.X - wx) + (c.Z - wz) * (c.Z - wz);
                if (d < bestD) (bestD, best) = (d, c);
            }
            if (best is not { } at) throw new NotTheGames("no ground by the dock for the taxi's driver");
            Place(driver, model, Facing(at, dock.X, dock.Z));
            log.Add($"the taxi's driver at cell ({at.X:0.#}, {at.Z:0.#}) ({RaceTrackScenes.CubeLocal(at.X, model.CubeX)}, {(int)Math.Round(at.Y)}, {RaceTrackScenes.CubeLocal(at.Z, model.CubeY)}); the dock (the lava lake's start line) at ({dock.X:0.#}, {dock.Z:0.#})");
            if (travels is null)
            {
                var (door, _) = Door(model);
                (door.Info[0], door.Info[1], door.Info[2]) = FrancosTaxiLanding;
                model.Zones.Add(door);
            }
            var driverIndex = model.Actors.Count;
            var driverEdit = GroupB.Add(model, driver, "void comportement_0()\n{\n    suicide();\n}\n");
            Action<SceneScripts> cabEdit = scripts =>
            {
                if (cabAsk < 0 || toFrancos < 0 || nowhere < 0 || broke < 0) { log.Add("the taxi stand at Celebration Island's dock: no cab on foot back to the Francos (its lines aren't there)"); return; }
                var cabs = Enumerable.Range(1, scripts.ActorCount - 1).Where(a => model.Actors[a].Entity == CelebrationCab && scripts.GetText(a, ScriptKind.Life).Contains("change_cube(109)", StringComparison.Ordinal)).ToList();
                if (cabs.Count != 1) { log.Add($"the taxi stand at Celebration Island's dock: no cab on foot back to the Francos ({cabs.Count} game's cabs to the Francos' village in scene {CelebrationScene})"); return; }
                scripts.SetText(driverIndex, ScriptKind.Life, Talker($"{LavaChapter + 1} <= chapter() && 0 < var_game({TaxiLyraPaid}) && 0 == var_game({StatueRisenVar})", $@"            add_choice({nowhere});
            add_choice({toFrancos});
            ask_choice({cabAsk + CelebrationCabAsk});
            if ({toFrancos} == choice())
            {{
                if ({CabFare} > nb_gold_pieces())
                {{
                    message_obj(0, {broke});
                    message({cabAsk + CelebrationCabShort});
                }}
                else
                {{
                    give_gold_pieces({CabFare});
                    set_var_game(125, 1);
                    set_var_cube(3, {FrancosDock});
                    set_comportement_obj({cabs[0]}, comportement_5);
                    set_comportement(comportement_2);
                }}
            }}") + $@"
// (the cab parked where the game parks it: Twinsen into it -- hidden, the camera on it -- and its flight east, to the Francos' village)
void comportement_2()
{{
    set_comportement_obj(0, comportement_5);
    set_comportement(comportement_3);
}}

void comportement_3()
{{
}}
");
                // (the cab is there however he came. The game's own is only when he has just flown in by it: into the scene any other way --
                // out of the Dark Monk's temple with the red crystal, over from the next scene -- its script takes it out, and the driver
                // took the five zlitos, hid Twinsen in a cab that wasn't there and never gave him back: the full playthrough, 2026-12-24)
                var parked = Loose(Loose(scripts.GetText(cabs[0], ScriptKind.Life),
                    "if (0 == var_game(125) && 0 == var_game(126))\n{\nsuicide();\n}", ParkedCab("0 == var_game(125) && 0 == var_game(126)")),
                    "if (0 == var_game(126))\n{\nsuicide();\n}", ParkedCab("0 == var_game(126)"));
                scripts.SetText(cabs[0], ScriptKind.Life, parked);
                log.Add($"the taxi stand at Celebration Island's dock: from chapter 7, once the first crossing is flown, the driver flies Twinsen to the Francos' village on foot ({CabFare} zlitos) in the game's cab (actor {cabs[0]}), his car left on the Francos");
            };
            return scripts => { driverEdit(scripts); cabEdit(scripts); };
        }
        const string what = "the giant taxi to the Francos (chapter 7)";
        if (travels is not null) travels.Add(new(CelebrationScene, FrancosStart, ShipSwitch, what, Door, Stand, FrancosTaxiLanding));
        else GroupB.EditScene(store, CelebrationScene, log, $"{what}: a door into scene {FrancosStart} at the end of its flight away; the little cab's driver at the dock once it's flown", Stand);
    }

    // The ground of a scene's cube Twinsen can walk to from a place, cell by cell (island cells): a cell is ground to walk on if it is
    // over the sea's height, neither of its triangles is water, lava, gas, electric or a wall (Col, but for the cars' walls), its sides
    // rise no more than RiseMost, no decor's box stands on it, and no deadly cell touches it; he goes from a cell to the next (across a
    // side) where their heights are within StepMost. Each statuette goes on such a cell with nothing deadly within ClearCells (the pickup
    // reaches StatuetteTake, Twinsen comes from any side) and ActorGap from the scene's people. (The heights from walks up the lava
    // lake's SW hill, 2026-11-05: up 450 a cell he walks, into a side rising 640 a cell he stuck.)
    private sealed class StatuetteGround
    {
        private const double StepMost = 500, RiseMost = 560, ClearCells = 3, Apart = 8, DecorGap = 0.3, ActorGap = 3;
        private static readonly HashSet<int> Deadly = new() { 1, 2, 8, 9, 11, 13, 14, 15 };
        private readonly IslandFile ile;
        private readonly int x0, z0;
        private readonly double[,] height = new double[64, 64];
        private readonly bool[,] deadly = new bool[64, 64], walkable = new bool[64, 64];
        private readonly (int X, int Z)?[,] from = new (int, int)?[64, 64];
        private readonly int[,] steps = new int[64, 64];
        public int Reached { get; }

        private readonly List<(double X, double Z, int Y)> people;

        public StatuetteGround(IslandFile ile, SceneModel model, double fromX, double fromZ)
        {
            this.ile = ile;
            (x0, z0) = (model.CubeX * 64, model.CubeY * 64);
            // (the scene's actors: a statuette isn't put in anyone's lap -- the kangaroo's spot by the temple was the nearest to one)
            people = model.Actors.Skip(1).Select(a => (x0 + a.X / 512.0, z0 + a.Z / 512.0, a.Y)).ToList();
            var cube = ile.CubeAt(model.CubeX, model.CubeY);
            var boxes = cube?.Decors.Where(d => d.YMax > d.YMin).Select(d => (X0: d.XMin / 512.0, Z0: d.ZMin / 512.0, X1: d.XMax / 512.0, Z1: d.ZMax / 512.0, d.YMin, d.YMax)).ToList()
                        ?? new();
            for (var z = 0; z < 64; z++)
                for (var x = 0; x < 64; x++)
                {
                    var h = IslandOps.Altitude(ile, (x0 + x + 0.5) * 512, (z0 + z + 0.5) * 512) ?? 0;
                    height[x, z] = h;
                    var code = cube is { HasPolygons: true } ? new[] { 0, 1 }.Select(half => new IslandPolygon(cube.Polygon(x, z, half))).ToArray() : Array.Empty<IslandPolygon>();
                    deadly[x, z] = h < 200 || code.Any(p => Deadly.Contains(p.CodeJeu));
                    // (a bank walled for the cars only is open to Twinsen on foot: MAPTOOLS.CPP GiveTerrainCol, CJ_CAR_WALL)
                    var wall = code.Any(p => p.Col && p.CodeJeu != RaceTrackBuilder.CarWall)
                               || boxes.Any(b => x + 0.5 > b.X0 - DecorGap && x + 0.5 < b.X1 + DecorGap && z + 0.5 > b.Z0 - DecorGap && z + 0.5 < b.Z1 + DecorGap
                                                 && b.YMax > h + 100 && b.YMin < h + 1500);
                    // (the steepest of its sides and diagonals, a cell's width along)
                    var corners = new[] { (0, 0), (1, 0), (0, 1), (1, 1) }.Select(c => (double)(ile.HeightAt(x0 + x + c.Item1, z0 + z + c.Item2) ?? 0)).ToArray();
                    var rise = Math.Max(Math.Max(Math.Abs(corners[0] - corners[1]), Math.Abs(corners[2] - corners[3])), Math.Max(Math.Abs(corners[0] - corners[2]), Math.Abs(corners[1] - corners[3])));
                    rise = Math.Max(rise, Math.Max(Math.Abs(corners[0] - corners[3]), Math.Abs(corners[1] - corners[2])) / Math.Sqrt(2));
                    walkable[x, z] = !wall && rise <= RiseMost;
                }
            for (var z = 0; z < 64; z++)
                for (var x = 0; x < 64; x++)
                    walkable[x, z] &= x >= 2 && x < 62 && z >= 2 && z < 62 && !DeadlyWithin(x, z, 1);
            // (from the dock, or the nearest ground to walk on)
            int hx = Math.Clamp((int)Math.Floor(fromX) - x0, 0, 63), hz = Math.Clamp((int)Math.Floor(fromZ) - z0, 0, 63);
            (int X, int Z)? start = null;
            for (var r = 0; r <= 6 && start is null; r++)
                for (var dz = -r; dz <= r && start is null; dz++)
                    for (var dx = -r; dx <= r; dx++)
                        if (Math.Max(Math.Abs(dx), Math.Abs(dz)) == r && In(hx + dx, hz + dz) && walkable[hx + dx, hz + dz]) { start = (hx + dx, hz + dz); break; }
            if (start is not { } s) return;
            var queue = new Queue<(int X, int Z)>();
            from[s.X, s.Z] = s;
            queue.Enqueue(s);
            Reached = 1;
            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = cx + dx, nz = cz + dz;
                    if (!In(nx, nz) || !walkable[nx, nz] || from[nx, nz] is not null || Math.Abs(height[nx, nz] - height[cx, cz]) > StepMost) continue;
                    from[nx, nz] = (cx, cz);
                    steps[nx, nz] = steps[cx, cz] + 1;
                    queue.Enqueue((nx, nz));
                    Reached++;
                }
            }
        }

        private static bool In(int x, int z) => x >= 0 && x < 64 && z >= 0 && z < 64;

        private bool DeadlyWithin(int x, int z, double r)
        {
            var n = (int)Math.Ceiling(r);
            for (var dz = -n; dz <= n; dz++)
                for (var dx = -n; dx <= n; dx++)
                    if (dx * dx + dz * dz <= r * r + 1 && In(x + dx, z + dz) && deadly[x + dx, z + dz]) return true;
            return false;
        }

        // The cell nearest an island cell that Twinsen walks to, clear of anything deadly and Apart from those `placed`: its middle and height
        public (double X, double Z, double Y)? Nearest(double x, double z, List<(double X, double Z)> placed)
        {
            (double X, double Z, double Y)? best = null;
            var bestD = double.MaxValue;
            for (var cz = 0; cz < 64; cz++)
                for (var cx = 0; cx < 64; cx++)
                {
                    if (from[cx, cz] is null || DeadlyWithin(cx, cz, ClearCells)) continue;
                    double px = x0 + cx + 0.5, pz = z0 + cz + 0.5, d = (px - x) * (px - x) + (pz - z) * (pz - z);
                    if (d >= bestD || placed.Any(p => (p.X - px) * (p.X - px) + (p.Z - pz) * (p.Z - pz) < Apart * Apart)) continue;
                    var y = IslandOps.Altitude(ile, px * 512, pz * 512) ?? height[cx, cz];
                    if (people.Any(p => (p.X - px) * (p.X - px) + (p.Z - pz) * (p.Z - pz) < ActorGap * ActorGap && Math.Abs(p.Y - y) < 2000)) continue;
                    (bestD, best) = (d, (px, pz, y));
                }
            return best;
        }

        // How many cells' walk from the place it was asked from (island cells)
        public int Walk(double x, double z) => steps[(int)Math.Floor(x) - x0, (int)Math.Floor(z) - z0];
    }

    // ---- the dive into the lava (the user, 2026-11-03: "For celebrat.ile we have a jump over the lava, and inside the imperial hotel
    // (81: Otringal, the Imperial Hotel (room #51)) there's a hidden animation Twinsen can trigger if he does a running jump on the stairs,
    // it can trigger a dive into the pool. Let's use this hidden animation but instead have Twinsen dive into the lava, this will kill
    // Twinsen, but after he's lost a life and respawns let's have this refill all of his clover boxes (lives), and a text line from Zoe
    // scolding him saying "Lava is never the answer""): a zone over the lava just past the lap's first carried jump's lip -- Twinsen on
    // foot, jumping off the lip, comes down into it -- where the hotel's dive (the hero's animation 76) takes him and the lava has him
    // (his life points 0 as the dive ends: the game takes a clover and he goes on where he is -- KILL_OBJ marks him dead, which the
    // game's own death skips); back on his feet, after the life it cost: his own word (LavaNever; Zoe's till 2026-12-19), and his clovers filled to his boxes (the
    // race-track mode's clovers_fill=, variable LavaDived at 2: a script can't read how many boxes he has). (The scene started again with
    // the variable at 1 -- his last clover gone, a game reloaded -- has her word then.)
    public const int LavaDived = 228;
    // (the dive: the hero's track's labels DiveLabel -- the animation -- and DiveDone after it, added to his own track as the hotel's
    // hero plays it from his: an ANIM_OBJ from another actor doesn't take, his behaviour putting his own back each frame)
    private const int DiveAnim = 76, DiveZone = 99, DiveLabel = 150, DiveDone = 151;
    internal static List<string> LavaDive(SceneStore store, RaceTrackReport? report, int lava)
    {
        var log = new List<string>();
        if (report is null) { log.Add("the dive into the lava left out: no track"); return log; }
        // (the lap's first jump: a carried jump's lip and landing, else -- the lava lake's own, gaps in its raised road -- the points either
        // side of the first run of the raised road's points with no width, its first jump over the lava channel)
        int lipAt = -1, landAt = -1;
        if (report.ArcJumps.Count > 0) (_, lipAt, landAt, _, _, _) = report.ArcJumps[0];
        else
            for (var k = 1; k + 1 < report.Raised.Count && lipAt < 0; k++)
                if (report.Raised[k][3] == 0 && report.Raised[k - 1][3] > 0)
                {
                    var end = k;
                    while (end < report.Raised.Count && report.Raised[end][3] == 0) end++;
                    if (end < report.Raised.Count) { lipAt = k - 1; landAt = end; }
                }
        if (lipAt < 0 || landAt < 0 || lipAt >= report.Raised.Count || landAt >= report.Raised.Count) { log.Add("the dive into the lava left out: the jump's lip isn't on the raised road"); return log; }
        int[] lip = report.Raised[lipAt], land = report.Raised[landAt];
        double dx = land[0] - lip[0], dz = land[1] - lip[1], len = Math.Sqrt(dx * dx + dz * dz);
        if (len < 512) { log.Add("the dive into the lava left out: the jump has no gap"); return log; }
        dx /= len; dz /= len;
        // (2.5 cells past the lip, as wide as the road there, at the lava's height -- the channel's lava a floor Twinsen on foot stands on:
        // coming down into it off the end of the ramp he dives, standing on the lip he isn't in it)
        double cx = (lip[0] + dx * 2.5 * 512) / 512.0, cz = (lip[1] + dz * 2.5 * 512) / 512.0;
        var half = Math.Max(1.5, lip[3] / 512.0);
        var scene = GroupB.OutsideScene(store, RaceTrackIsland.CelebrationLava, cx, cz);
        if (scene < 0) { log.Add($"the dive into the lava left out: no scene at cell ({cx:0.#}, {cz:0.#})"); return log; }
        GroupB.EditScene(store, scene, log, $"the dive into the lava past the jump's lip, at cell ({cx:0.#}, {cz:0.#}): his word and the clovers filled after it", model =>
        {
            int x = RaceTrackScenes.CubeLocal(cx, model.CubeX), z = RaceTrackScenes.CubeLocal(cz, model.CubeY), r = (int)Math.Round(half * 512);
            // (the channel's lava a hand under the deck -- 1606 at the lava lake's first jump, its lip's deck 1700 -- which the island's
            // ground there doesn't have: up to just under the lip's height)
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = DiveZone, X0 = x - r, X1 = x + r, Z0 = z - r, Z1 = z + r, Y0 = lip[2] - 2500, Y1 = lip[2] - 60, Info = new int[8] });
            var helper = GroupB.Add(model, RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2, 4), $@"void comportement_0()
{{
    if (1 == var_game({LavaDived}))
    {{
        set_var_game({LavaDived}, 2);
        message_obj(0, {lava + (int)LavaLine.LavaNever});
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({DiveZone} == zone_obj(0) && {Driving} != comportement_hero())
    {{
        set_var_game({LavaDived}, 1);
        set_dir_obj(0, NO_MOVE);
        cinema_mode(1); // (the dive watched: the cut-scene bars, off as he is back -- the user, 2026-11-18)
        set_track_obj(0, label_{DiveLabel});
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    if ({DiveDone} == l_track_obj(0))
    {{
        set_life_point_obj(0, 0);
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    if (0 < life_point_obj(0))
    {{
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_var_game({LavaDived}, 2);
        message_obj(0, {lava + (int)LavaLine.LavaNever});
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
    if ({DiveZone} != zone_obj(0))
    {{
        set_comportement(comportement_1);
    }}
}}
");
            return scripts =>
            {
                helper(scripts);
                scripts.SetText(0, ScriptKind.Track, scripts.GetText(0, ScriptKind.Track).TrimEnd() + $@"

label({DiveLabel});
anim({DiveAnim});
wait_anim();

label({DiveDone});
stop();
");
            };
        });
        return log;
    }

    // ---- what group B's islands share -------------------------------------------------------------------------------------------------
    internal static class GroupB
    {
        public static readonly string[] Ring =
        {
            "The radio is ringing. Answer it from your inventory.",
            "La radio sonne. Réponds depuis ton inventaire.",
            "Das Funksprechgerät klingelt. Nimm den Anruf im Inventar an.",
            "La radio está sonando. Contesta desde tu inventario.",
            "La radio sta squillando. Rispondi dal tuo inventario.",
            "O rádio está a tocar. Atende a partir do inventário.",
        };

        // An island's arrival: while `when` holds as the scene starts, Lyra's line once (`notSaid` true until `setSaid` runs) -- once he's off
        // the taxi that brings him, free on his feet (HeroFreeVar: said while the harbour taxi still had him on Celebration Island, the
        // user, 2026-12-01: "this shouldn't happen until he's off the taxi") -- then -- with
        // the portable radio (item 26) -- "the radio is ringing" once a chapter (RadioRang), and answered from his inventory: Baldino's call
        // for the chapter (var 236 set to it).
        public static string Arrival(string when, int chapter, string notSaid, string setSaid, int lyra, int ring, int baldino) => $@"void comportement_0()
{{
    if ({when})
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
    if ({notSaid} && {Driving} != comportement_hero() && 1 == var_game({HeroFreeVar}))
    {{
        {setSaid}
        message({lyra});
    }}
    if (0 < var_game({Radio}) && {chapter} > var_game({RadioAnswered}) && {chapter} > var_game({RadioRang}) && 1 == var_game({HeroFreeVar}))
    {{
        set_var_game({RadioRang}, {chapter});
        message({ring});
    }}
    if (1 == use_inventory({Radio}) && {chapter} > var_game({RadioAnswered}))
    {{
        set_var_game({RadioAnswered}, {chapter});
        message({baldino});
    }}
}}
";

        // New lines at the end of a file of TEXT.HQR, in every language (the file's most used attribute). Returns the first id.
        public static int AddLines(string gameDirectory, int file, string[][] lines, List<string> log, string whose)
        {
            var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
            var text = HqrArchive.Open(textPath);
            var languages = Lba2TextBank.Languages(textPath);
            var first = NextId(text, languages, file);
            var hqr = File.ReadAllBytes(textPath);
            for (var lang = 0; lang < languages; lang++)
            {
                var words = lang < lines[0].Length ? lang : 0;
                var bank = Lba2TextBank.Load(text, lang, file);
                var attribute = bank.Texts.GroupBy(t => t.Attribute).OrderByDescending(g => g.Count()).Select(g => g.Key).DefaultIfEmpty(Lba2TextBank.NormalAttribute).First();
                AddTexts(bank, first, attribute, lines, words);
                hqr = bank.WriteInto(hqr);
            }
            File.WriteAllBytes(textPath, hqr);
            log.Add($"{whose} {lines.Length} lines are texts {first}-{first + lines.Length - 1} of text file {file}, in all {languages} languages");
            return first;
        }

        // A text said over its speaker's head, the game going on (its attribute's SayMessage bit, DIAL_SAY 8, for the ordinary line's DIAL_DEF 1;
        // the voice's resonance bits kept), in every language: the engine lets such a line through while Twinsen drives (MESSAGE.CPP
        // Dial_IsSayText)
        public static void MarkSay(string gameDirectory, int file, int id, List<string> log, string whose)
        {
            var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
            var text = HqrArchive.Open(textPath);
            var languages = Lba2TextBank.Languages(textPath);
            var hqr = File.ReadAllBytes(textPath);
            var marked = 0;
            for (var lang = 0; lang < languages; lang++)
            {
                var bank = Lba2TextBank.Load(text, lang, file);
                var t = bank.Find(id);
                if (t is null) continue;
                t.Attribute = (byte)((t.Attribute & ~0x07) | 0x08);
                hqr = bank.WriteInto(hqr);
                marked++;
            }
            File.WriteAllBytes(textPath, hqr);
            log.Add($"{whose}: text {id} of text file {file} said over the speaker's head, in {marked} languages");
        }

        // A scene edited and saved: `edit` changes its actors, then gives what it does to the scripts (read with those changes)
        public static void EditScene(SceneStore store, int scene, List<string> log, string what, Func<SceneModel, Action<SceneScripts>> edit)
        {
            try
            {
                if (!store.SceneExists(scene)) { log.Add($"scene {scene}: {what} left out: no such scene"); return; }
                var model = store.Load(scene);
                var scriptEdit = edit(model);
                var scripts = SceneScripts.Load(SceneSerializer.Write(model), scene);
                scriptEdit(scripts);
                var built = scripts.Build();
                if (!built.Ok) { log.Add($"scene {scene}: {what}: the scripts would not compile: {string.Join("; ", built.Errors)}"); return; }
                store.SaveMany(new List<SceneChange> { new(scene, SceneSerializer.Parse(SceneGame.Lba2, built.Record!), null) }, allowErrors: true);
                log.Add($"scene {scene}: {what}");
            }
            catch (Exception e) when (e is NotTheGames or ScriptCompileException or InvalidDataException or ArgumentException or SceneEditException)
            {
                log.Add($"scene {scene}: {what} left out: {e.Message}");
            }
        }

        // An actor added to a scene with a life script of its own (set once the scripts are read)
        public static Action<SceneScripts> Add(SceneModel model, SceneActorModel actor, string life)
        {
            actor.Life = new byte[] { 0 }; actor.Track = new byte[] { 0 };
            GiveVoice(actor);
            var index = SceneOps.AddActor(model, actor);
            return scripts =>
            {
                scripts.SetText(index, ScriptKind.Life, life);
                scripts.SetText(index, ScriptKind.Track, "label(0);\nstop();\n");
            };
        }

        // An island's outside scene whose cube holds an island cell (-1: none)
        public static int OutsideScene(SceneStore store, RaceTrackIsland island, double x, double z)
        {
            for (var s = island.FirstScene; s <= island.LastScene; s++)
            {
                if (!store.SceneExists(s)) continue;
                var m = store.Load(s);
                if (m.CubeMode == 1 && m.CubeX == (int)Math.Floor(x / 64) && m.CubeY == (int)Math.Floor(z / 64)) return s;
            }
            return -1;
        }

        // The flag marshal's place by the start line (RACEMOD.CPP marshal=: island cells and the height), or null
        public static (double X, double Z, double Y)? MarshalAt(RaceTrackReport report) =>
            report.Marshal is { Length: >= 10 } m ? (m[6] / 512.0, m[7] / 512.0, m[8]) : null;

        // Somewhere off the roads near an island cell, on ground (Chapters' OffRoad, with no search zones of Citadel's in the way)
        public static (double X, double Z, double Y)? OffRoadNear(RaceTrackReport report, double x, double z, double clear, double reach, Func<double, double, bool>? ok = null)
        {
            givers = new();
            return OffRoad(report, x, z, clear, reach, ok);
        }

        // ... and the island's outside scene it is in, and the way to face (towards `faceX`, `faceZ`); null when there's no such place
        public static (int Scene, (double X, double Z, double Y, int Beta) At)? Spot(SceneStore store, RaceTrackIsland island, RaceTrackReport report,
            double x, double z, double faceX, double faceZ, double clear = 1, double reach = 12)
        {
            if (OffRoadNear(report, x, z, clear, reach) is not { } o) return null;
            var scene = OutsideScene(store, island, o.X, o.Z);
            return scene < 0 ? null : (scene, Facing(o, faceX, faceZ));
        }

        // ... on ground near a height `nearY` (within 700: a person beside a start line on a mountain road, not at the cliff's foot)
        public static (int Scene, (double X, double Z, double Y, int Beta) At)? SpotAt(SceneStore store, RaceTrackIsland island, RaceTrackReport report,
            double x, double z, double nearY, double faceX, double faceZ, double clear = 1, double reach = 12, Func<double, double, bool>? ok = null)
        {
            if (report.GroundAfter is not { } ground) return null;
            for (var r = 0.0; r <= reach; r += 0.5)
            {
                var steps = r == 0 ? 1 : (int)Math.Ceiling(2 * Math.PI * r / 0.5);
                for (var k = 0; k < steps; k++)
                {
                    double a = 2 * Math.PI * k / steps, px = x + r * Math.Sin(a), pz = z + r * Math.Cos(a);
                    if (OffRoads(report, px, pz) < clear) continue;
                    // (and not by the cube's edge, where the scene's ground ends)
                    double cx = px - Math.Floor(px / 64) * 64, cz = pz - Math.Floor(pz / 64) * 64;
                    if (cx < 5 || cx > 59 || cz < 5 || cz > 59) continue;
                    var g = ground(px, pz);
                    if (g < 200 || Math.Abs(g - nearY) > 700) continue;
                    if (ok is not null && !ok(px, pz)) continue;
                    var scene = OutsideScene(store, island, px, pz);
                    if (scene >= 0) return (scene, Facing((px, pz, g), faceX, faceZ));
                }
            }
            return null;
        }

        // ... or, with no ground near (a start line on a raised road over the sea), beside a place at its own height `y`, out of the cars' way
        public static (int Scene, (double X, double Z, double Y, int Beta) At)? SpotBeside(SceneStore store, RaceTrackIsland island, RaceTrackReport report,
            double x, double z, double y, double faceX, double faceZ)
        {
            for (var r = 1.0; r <= 3; r += 0.5)
                for (var k = 0; k < 12; k++)
                {
                    double a = Math.PI * 2 * k / 12, px = x + r * Math.Sin(a), pz = z + r * Math.Cos(a);
                    if (report.InTheWay(px, pz, y - 200, y + 1500)) continue;
                    var scene = OutsideScene(store, island, px, pz);
                    if (scene >= 0) return (scene, Facing((px, pz, y), faceX, faceZ));
                }
            return null;
        }

        // An after-race controller (in each of an island's outside scenes): Twinsen out of his car after a race of the island (var 246), and
        // the race won -- its win moved the chapter on -- `won` is said and done. There in the chapter, and in the next while the finish
        // is still to be answered (var 246 1): the race's win raises the chapter at the line, so a scene entered again before Twinsen got
        // out of the car -- over a cube's edge, a saved game loaded -- found the chapter moved on and went without its prize and its way on
        // (findings_rest 10-1, 2026-11-05)
        public static string AfterRaceHere(int chapter) => $"({chapter} == chapter() || ({chapter + 1} == chapter() && 1 == var_game({RaceDoneB})))";

        public static string AfterRace(int chapter, string won) => $@"void comportement_0()
{{
    if ({AfterRaceHere(chapter)})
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
    if (1 == var_game({RaceDoneB}) && {Driving} != comportement_hero())
    {{
        set_var_game({RaceDoneB}, 0);
        if ({chapter} < chapter())
        {{
{won}
        }}
    }}
}}
";
    }
}
