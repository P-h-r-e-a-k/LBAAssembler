using System.IO;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Otringal's way onto the full grid (the user, 2026-11-30, SecretIdeas.txt's "Expand Otringal"; in place of Lyra's 30-zlito bribe by the
// pool, RaceTrackStory.OtringalDays):
//   - the marshal: "Sorry Twinsen, race is full, Why don't you visit the hotel" (Q_FEE 1); asked again -- and the town asked "Do you know how
//     I can get into the race" -- "Try asking at the hotel, that's where the rich and powerful hangout";
//   - the hotel's reception: "I'm sorry Twinsen I can't discuss guests, a pool pass is 50 zilitos" (the pool's day pass, OtringalNight);
//   - Rick in a Hawaiian shirt and shorts on the lounger by the pool: "I may know somebody who can help, if you're willing to take your life
//     in your hands. There's a bowling alley where the worst of the worst can be found ... I can't tell you where it is, try the owner of the
//     Casino, if anybody knows he will" (Q_GRID 1);
//   - Golum, the Casino's owner, on his throne upstairs among his gold: "Sure I can tell you where it is, but what's in it for me? ... beat my
//     best fighter in a boxing match ... 100 to take part, but if you win you get double" (2): Bruno, the bout there and then (4; RACEMOD.CPP
//     BoxFrame, box=); lost (5): "Not bad, come back and try again sometime, Bruno could always use an opponent like you"; won (6): his 200
//     and "There's a hidden elevator behind the prison guarded by a killer blue robot" (7) -- the lift by the prison works from then on;
//   - in the bowling alley, the fixer at the empty poker table: "I can get you on the grid all you have to do is beat me at poker ... Texas
//     hold'em, winner takes all, head to head, buy in is 1000, if that's too much try one of the other tables and come back to me" (8; the
//     match 9, RACEMOD.CPP's heads-up table); lost (10), again; won (11): "your name's on the grid, good luck in the race, black car bribed
//     me in old Sup coins, I should have known better" -- Q_FEE 2, on the list: qualifying as before (12).
internal static partial class RaceTrackStory
{
    public const int QGrid = 336, GridRickTold = 1, GridBoxOffered = 2, GridBoxOn = 4, GridBoxLost = 5, GridBoxWon = 6, GridLiftTold = 7,
                     GridPokerOffered = 8, GridPokerOn = 9, GridPokerLost = 10, GridPokerWon = 11, GridOnList = 12;
    // the bout's stake, back doubled; the fixer's buy-in and blinds; his table's ask (BowlingAlley.PokerAskVar's value)
    public const int BoutStake = 100, FixerBuyIn = 1000, FixerSmall = 25, FixerBig = 50, FixerTable = 3;

    internal enum GridLine
    {
        ReceptionGuests, RickKnows, TwinsenWhereAlley, RickCantSay, RickAgain,
        GolumHello, GolumOffer, GolumAsk, TwinsenFight, TwinsenNoFight, GolumBruno, GolumShort, GolumSuitYourself, GolumLost, GolumWon,
        GolumAfter, GolumBlackCar, BrunoLine,
        FixerHello, FixerOffer, FixerAsk, TwinsenDealMe, TwinsenNotNow, FixerShort, FixerLost, FixerWon, FixerAfter,
    }
    internal static readonly string[][] GridLines =
    {
        new[]
        {
            "I'm sorry, Twinsen, I can't discuss our guests. A pool pass is 50 zlitos, though.",
            "Je suis désolé, Twinsen, je ne peux pas parler de nos clients. Mais un laissez-passer pour la piscine, c'est 50 zlitos.",
            "Tut mir leid, Twinsen, über unsere Gäste darf ich nicht sprechen. Ein Pool-Pass kostet allerdings 50 Zlitos.",
            "Lo siento, Twinsen, no puedo hablar de nuestros huéspedes. Eso sí, un pase para la piscina cuesta 50 zlitos.",
            "Mi dispiace, Twinsen, non posso parlare dei nostri ospiti. Però un pass per la piscina costa 50 zlitos.",
            "Lamento, Twinsen, não posso falar dos nossos hóspedes. Mas um passe para a piscina custa 50 zlitos.",
        },
        new[]
        {
            "I may know somebody who can help, if you're willing to take your life in your hands. There's a bowling alley where the worst of the worst can be found. Maybe somebody there can help.",
            "Je connais peut-être quelqu'un qui peut t'aider, si tu es prêt à risquer ta peau. Il y a un bowling où l'on trouve la pire racaille qui soit. Quelqu'un là-bas pourra peut-être t'aider.",
            "Vielleicht kenne ich jemanden, der helfen kann, wenn du bereit bist, dein Leben aufs Spiel zu setzen. Es gibt eine Bowlingbahn, wo sich der übelste Abschaum herumtreibt. Vielleicht kann dir dort jemand helfen.",
            "Quizá conozca a alguien que pueda ayudarte, si estás dispuesto a jugarte el pellejo. Hay una bolera donde se junta lo peor de lo peor. Puede que alguien allí te ayude.",
            "Forse conosco qualcuno che può aiutarti, se sei disposto a rischiare la pelle. C'è una sala da bowling dove si trova il peggio del peggio. Forse lì qualcuno può aiutarti.",
            "Talvez conheça alguém que te possa ajudar, se estiveres disposto a arriscar a pele. Há um bowling onde se junta o pior do pior. Talvez alguém lá te possa ajudar.",
        },
        new[] { "Where is it?", "Où est-ce ?", "Wo ist die?", "¿Dónde está?", "Dov'è?", "Onde fica?" },
        new[]
        {
            "Sorry, Twinsen, I can't tell you where it is. Try the owner of the Casino: if anybody knows, he will.",
            "Désolé, Twinsen, je ne peux pas te dire où c'est. Essaie le patron du Casino : si quelqu'un le sait, c'est lui.",
            "Tut mir leid, Twinsen, ich kann dir nicht sagen, wo sie ist. Versuch's beim Besitzer des Casinos: Wenn es einer weiß, dann er.",
            "Lo siento, Twinsen, no puedo decirte dónde está. Prueba con el dueño del Casino: si alguien lo sabe, es él.",
            "Mi dispiace, Twinsen, non posso dirti dov'è. Prova dal proprietario del Casinò: se qualcuno lo sa, è lui.",
            "Desculpa, Twinsen, não te posso dizer onde fica. Experimenta o dono do Casino: se alguém sabe, é ele.",
        },
        new[]
        {
            "The Casino's owner, Twinsen. Upstairs, past his slot machines. If anybody knows, he will.",
            "Le patron du Casino, Twinsen. À l'étage, après ses machines à sous. Si quelqu'un le sait, c'est lui.",
            "Der Besitzer des Casinos, Twinsen. Oben, hinter seinen Spielautomaten. Wenn es einer weiß, dann er.",
            "El dueño del Casino, Twinsen. Arriba, pasadas sus tragaperras. Si alguien lo sabe, es él.",
            "Il proprietario del Casinò, Twinsen. Di sopra, oltre le sue slot machine. Se qualcuno lo sa, è lui.",
            "O dono do Casino, Twinsen. Lá em cima, depois das slot machines. Se alguém sabe, é ele.",
        },
        new[]
        {
            "Welcome to my Casino, rabbit. I'm Golum: everything you see is mine. Spend well -- and lose better.",
            "Bienvenue dans mon Casino, lapin. Je suis Golum : tout ce que tu vois m'appartient. Dépense bien -- et perds encore mieux.",
            "Willkommen in meinem Casino, Hase. Ich bin Golum: Alles, was du siehst, gehört mir. Gib gut aus -- und verlier noch besser.",
            "Bienvenido a mi Casino, conejo. Soy Golum: todo lo que ves es mío. Gasta bien... y pierde mejor.",
            "Benvenuto nel mio Casinò, coniglio. Sono Golum: tutto quello che vedi è mio. Spendi bene... e perdi meglio.",
            "Bem-vindo ao meu Casino, coelho. Sou o Golum: tudo o que vês é meu. Gasta bem... e perde melhor.",
        },
        new[]
        {
            "The bowling alley? Sure, I can tell you where it is -- but what's in it for me? I'll tell you what: beat my best fighter in a boxing match, and I'll tell you. But boxing isn't free either: 100 zlitos to take part. Win, and you get double.",
            "Le bowling ? Bien sûr que je peux te dire où il est -- mais qu'est-ce que j'y gagne ? Je te propose ceci : bats mon meilleur combattant dans un match de boxe, et je te le dirai. Mais la boxe n'est pas gratuite non plus : 100 zlitos pour participer. Si tu gagnes, tu touches le double.",
            "Die Bowlingbahn? Klar kann ich dir sagen, wo sie ist -- aber was hab ich davon? Ich sag dir was: Besieg meinen besten Kämpfer in einem Boxkampf, und ich sag's dir. Aber Boxen ist auch nicht umsonst: 100 Zlitos fürs Mitmachen. Gewinnst du, kriegst du das Doppelte.",
            "¿La bolera? Claro que puedo decirte dónde está... pero ¿qué gano yo? Te diré algo: vence a mi mejor luchador en un combate de boxeo y te lo diré. Pero el boxeo tampoco es gratis: 100 zlitos por participar. Si ganas, te llevas el doble.",
            "La sala da bowling? Certo che posso dirti dov'è... ma io cosa ci guadagno? Facciamo così: batti il mio miglior combattente in un incontro di boxe e te lo dirò. Ma anche la boxe non è gratis: 100 zlitos per partecipare. Se vinci, ti prendi il doppio.",
            "O bowling? Claro que te posso dizer onde fica... mas o que é que eu ganho com isso? Façamos assim: vence o meu melhor lutador num combate de boxe e eu digo-te. Mas o boxe também não é de graça: 100 zlitos para participar. Se ganhares, levas o dobro.",
        },
        new[] { "Fight Bruno for 100 zlitos?", "Affronter Bruno pour 100 zlitos ?", "Für 100 Zlitos gegen Bruno boxen?", "¿Pelear contra Bruno por 100 zlitos?", "Combattere contro Bruno per 100 zlitos?", "Lutar contra o Bruno por 100 zlitos?" },
        new[] { "I'll fight!", "Je me bats !", "Ich kämpfe!", "¡Peleo!", "Combatto!", "Eu luto!" },
        new[] { "Not today.", "Pas aujourd'hui.", "Heute nicht.", "Hoy no.", "Non oggi.", "Hoje não." },
        new[]
        {
            "Bruno! Fresh meat! Left and right to dodge him, rabbit -- Action to punch, when he's open.",
            "Bruno ! De la chair fraîche ! Gauche et droite pour l'esquiver, lapin -- Action pour frapper, quand il se découvre.",
            "Bruno! Frischfleisch! Links und rechts zum Ausweichen, Hase -- Aktion zum Schlagen, wenn er offen ist.",
            "¡Bruno! ¡Carne fresca! Izquierda y derecha para esquivarlo, conejo... Acción para golpear, cuando se descubra.",
            "Bruno! Carne fresca! Sinistra e destra per schivarlo, coniglio... Azione per colpire, quando si scopre.",
            "Bruno! Carne fresca! Esquerda e direita para te desviares, coelho... Ação para bater, quando ele se descobrir.",
        },
        new[]
        {
            "No zlitos, no fight. My machines downstairs are generous... sometimes.",
            "Pas de zlitos, pas de combat. Mes machines en bas sont généreuses... parfois.",
            "Keine Zlitos, kein Kampf. Meine Automaten unten sind großzügig ... manchmal.",
            "Sin zlitos no hay combate. Mis máquinas de abajo son generosas... a veces.",
            "Niente zlitos, niente incontro. Le mie macchinette di sotto sono generose... a volte.",
            "Sem zlitos, não há combate. As minhas máquinas lá em baixo são generosas... às vezes.",
        },
        new[]
        {
            "Suit yourself. Bruno's not going anywhere.",
            "Comme tu voudras. Bruno ne bouge pas d'ici.",
            "Wie du willst. Bruno läuft nicht weg.",
            "Como quieras. Bruno no se va a ninguna parte.",
            "Come vuoi. Bruno non va da nessuna parte.",
            "Como queiras. O Bruno não vai a lado nenhum.",
        },
        new[]
        {
            "Not bad! Come back and try again sometime -- Bruno could always use an opponent like you.",
            "Pas mal ! Reviens réessayer un de ces jours -- Bruno aurait bien besoin d'un adversaire comme toi.",
            "Nicht schlecht! Komm irgendwann wieder und versuch's noch mal -- Bruno könnte einen Gegner wie dich gut gebrauchen.",
            "¡Nada mal! Vuelve a intentarlo algún día: a Bruno siempre le viene bien un rival como tú.",
            "Niente male! Torna a riprovarci qualche volta: a Bruno serve sempre un avversario come te.",
            "Nada mal! Volta e tenta outra vez um dia destes -- ao Bruno dava sempre jeito um adversário como tu.",
        },
        new[]
        {
            "Well, well. Nobody beats Bruno. Double your money, as promised. And a deal's a deal: there's a hidden elevator behind the prison, guarded by a killer blue robot.",
            "Tiens, tiens. Personne ne bat Bruno. Le double de ta mise, comme promis. Et marché conclu : il y a un ascenseur caché derrière la prison, gardé par un robot bleu tueur.",
            "Sieh mal an. Niemand schlägt Bruno. Das Doppelte deines Einsatzes, wie versprochen. Und abgemacht ist abgemacht: Hinter dem Gefängnis gibt es einen versteckten Aufzug, bewacht von einem mörderischen blauen Roboter.",
            "Vaya, vaya. Nadie gana a Bruno. El doble de tu dinero, como prometí. Y lo prometido es deuda: hay un ascensor oculto detrás de la prisión, vigilado por un robot azul asesino.",
            "Bene, bene. Nessuno batte Bruno. Il doppio dei tuoi soldi, come promesso. E i patti sono patti: c'è un ascensore nascosto dietro la prigione, sorvegliato da un robot blu assassino.",
            "Ora, ora. Ninguém vence o Bruno. O dobro do teu dinheiro, como prometido. E o prometido é devido: há um elevador escondido atrás da prisão, guardado por um robô azul assassino.",
        },
        new[]
        {
            "The elevator behind the prison, rabbit. Mind the robot: it doesn't like visitors.",
            "L'ascenseur derrière la prison, lapin. Attention au robot : il n'aime pas les visites.",
            "Der Aufzug hinter dem Gefängnis, Hase. Pass auf den Roboter auf: Er mag keinen Besuch.",
            "El ascensor detrás de la prisión, conejo. Cuidado con el robot: no le gustan las visitas.",
            "L'ascensore dietro la prigione, coniglio. Attento al robot: non gli piacciono le visite.",
            "O elevador atrás da prisão, coelho. Cuidado com o robô: não gosta de visitas.",
        },
        new[]
        {
            "That black car's driver? Emptied one of my machines last night and never took the mask off. Nobody wins like that.",
            "Le pilote de la voiture noire ? Il a vidé une de mes machines hier soir sans jamais ôter son masque. Personne ne gagne comme ça.",
            "Der Fahrer des schwarzen Autos? Hat gestern Abend einen meiner Automaten geleert und die Maske nie abgenommen. So gewinnt keiner.",
            "¿El piloto del coche negro? Vació una de mis máquinas anoche sin quitarse la máscara. Nadie gana así.",
            "Il pilota dell'auto nera? Ieri sera ha svuotato una delle mie macchinette senza mai togliersi la maschera. Nessuno vince così.",
            "O piloto do carro preto? Esvaziou uma das minhas máquinas ontem à noite sem nunca tirar a máscara. Ninguém ganha assim.",
        },
        new[] { "Bruno fight. Bruno win.", "Bruno se battre. Bruno gagner.", "Bruno kämpfen. Bruno gewinnen.", "Bruno pelear. Bruno ganar.", "Bruno combattere. Bruno vincere.", "Bruno lutar. Bruno ganhar." },
        new[]
        {
            "You're not from around here, kid. Nobody comes down here by accident.",
            "Tu n'es pas d'ici, petit. Personne ne descend ici par hasard.",
            "Du bist nicht von hier, Kleiner. Hierher kommt keiner aus Versehen.",
            "Tú no eres de por aquí, chico. Nadie baja aquí por casualidad.",
            "Non sei di queste parti, ragazzo. Nessuno scende quaggiù per caso.",
            "Tu não és daqui, miúdo. Ninguém desce aqui por acaso.",
        },
        new[]
        {
            "A place in the race? Sure, I can get you on the grid -- all you have to do is beat me at poker. Texas hold'em, head to head, winner takes all. The buy-in is 1,000 zlitos. If that's too much, try one of the other tables and come back to me. I'll be here.",
            "Une place dans la course ? Bien sûr, je peux te mettre sur la grille -- il te suffit de me battre au poker. Texas hold'em, en tête-à-tête, le gagnant rafle tout. La mise d'entrée est de 1 000 zlitos. Si c'est trop, essaie une des autres tables et reviens me voir. Je serai là.",
            "Ein Platz im Rennen? Klar, ich bring dich ins Starterfeld -- du musst mich nur beim Poker schlagen. Texas Hold'em, Mann gegen Mann, der Gewinner kriegt alles. Der Einsatz ist 1.000 Zlitos. Wenn dir das zu viel ist, versuch's an einem der anderen Tische und komm dann wieder. Ich bin hier.",
            "¿Una plaza en la carrera? Claro, puedo meterte en la parrilla: solo tienes que ganarme al póquer. Texas hold'em, mano a mano, el ganador se lo lleva todo. La entrada es de 1.000 zlitos. Si es demasiado, prueba en una de las otras mesas y vuelve a verme. Aquí estaré.",
            "Un posto nella gara? Certo, posso metterti in griglia: devi solo battermi a poker. Texas hold'em, testa a testa, chi vince prende tutto. L'entrata è di 1.000 zlitos. Se è troppo, prova a uno degli altri tavoli e poi torna da me. Sarò qui.",
            "Um lugar na corrida? Claro, posso pôr-te na grelha -- só tens de me ganhar ao póquer. Texas hold'em, cara a cara, o vencedor leva tudo. A entrada é de 1000 zlitos. Se for demais, experimenta uma das outras mesas e volta a falar comigo. Eu estarei aqui.",
        },
        new[] { "Sit down for 1,000 zlitos?", "T'asseoir pour 1 000 zlitos ?", "Für 1.000 Zlitos Platz nehmen?", "¿Te sientas por 1.000 zlitos?", "Ti siedi per 1.000 zlitos?", "Sentas-te por 1000 zlitos?" },
        new[] { "Deal me in", "Distribue-moi", "Teil mir aus", "Repárteme", "Dammi le carte", "Dá-me cartas" },
        new[] { "Not now", "Pas maintenant", "Jetzt nicht", "Ahora no", "Non ora", "Agora não" },
        new[]
        {
            "A thousand zlitos, or no game. Try the other tables -- and come back to me.",
            "Mille zlitos, ou pas de partie. Essaie les autres tables -- et reviens me voir.",
            "Tausend Zlitos, oder kein Spiel. Versuch's an den anderen Tischen -- und komm wieder.",
            "Mil zlitos, o no hay partida. Prueba en las otras mesas... y vuelve a verme.",
            "Mille zlitos, o niente partita. Prova agli altri tavoli... e torna da me.",
            "Mil zlitos, ou não há jogo. Experimenta as outras mesas... e volta a falar comigo.",
        },
        new[]
        {
            "Better luck next time, kid. The grid's still full -- and my offer still stands.",
            "Plus de chance la prochaine fois, petit. La grille est toujours complète -- et mon offre tient toujours.",
            "Mehr Glück beim nächsten Mal, Kleiner. Das Starterfeld ist immer noch voll -- und mein Angebot steht noch.",
            "Mejor suerte la próxima vez, chico. La parrilla sigue llena... y mi oferta sigue en pie.",
            "Più fortuna la prossima volta, ragazzo. La griglia è ancora piena... e la mia offerta è sempre valida.",
            "Mais sorte para a próxima, miúdo. A grelha continua cheia... e a minha oferta mantém-se.",
        },
        new[]
        {
            "Your name's on the grid. Good luck in the race. That black car bribed me in old Sup coins -- I should have known better.",
            "Ton nom est sur la grille. Bonne chance pour la course. Cette voiture noire m'a soudoyé avec de vieilles pièces des Sups -- j'aurais dû me méfier.",
            "Dein Name steht im Starterfeld. Viel Glück im Rennen. Dieses schwarze Auto hat mich mit alten Sup-Münzen bestochen -- ich hätte es besser wissen müssen.",
            "Tu nombre está en la parrilla. Buena suerte en la carrera. Ese coche negro me sobornó con viejas monedas de los Sups... debí haberlo sabido.",
            "Il tuo nome è in griglia. Buona fortuna per la gara. Quell'auto nera mi ha corrotto con vecchie monete dei Sup... avrei dovuto saperlo.",
            "O teu nome está na grelha. Boa sorte na corrida. Aquele carro preto subornou-me com moedas antigas dos Sups -- devia ter desconfiado.",
        },
        new[]
        {
            "Your name's on the grid, kid. Now go and race.",
            "Ton nom est sur la grille, petit. Maintenant, va courir.",
            "Dein Name steht im Starterfeld, Kleiner. Jetzt geh und fahr.",
            "Tu nombre está en la parrilla, chico. Ahora ve a correr.",
            "Il tuo nome è in griglia, ragazzo. Ora vai a correre.",
            "O teu nome está na grelha, miúdo. Agora vai correr.",
        },
    };

    // the grid's lines' first text id on Otringal's bank (ApplyOtringal installs them before the people are given their scripts)
    private static int gridFirst = -1;
    private static int GridSay(GridLine line) => gridFirst + (int)line;
    private static void GridTextsInstall(string gameDirectory, List<string> log) =>
        gridFirst = AddIslandTexts(gameDirectory, RaceTrackIsland.Otringal.IslandByte, GridLines, log, "Otringal's way onto the grid");

    // Rick on the lounger by the pool (his Action answer: the `talk` of his placing, RaceTrackStory.Eggs.Otringal): the bowling alley, the
    // Casino's owner (Q_GRID 1); after, the owner again; once Twinsen's on the list, his old Casablanca line
    private static string RickPoolTalk(Func<OtringalLine, int> say) => $@"            if ({FeeFull} == var_game({QFee}) && {GridRickTold} > var_game({QGrid}))
            {{
                message({GridSay(GridLine.RickKnows)});
                message_obj(0, {GridSay(GridLine.TwinsenWhereAlley)});
                message({GridSay(GridLine.RickCantSay)});
                set_var_game({QGrid}, {GridRickTold});
            }}
            else if ({FeeFull} == var_game({QFee}) && {GridLiftTold} > var_game({QGrid}))
            {{
                message({GridSay(GridLine.RickAgain)});
            }}
            else
            {{
                message({say(OtringalLine.RickCup)});
            }}";

    // Golum on his throne (his Action answer: the `talk` of his placing in the throne room): the offer and the bout's stake; and as the bout
    // ends -- the engine's result on Q_GRID -- his word and his pay there and then (GolumWatch, his life's every frame)
    private static string GolumTalk(Func<OtringalLine, int> say) => $@"            if ({GridRickTold} <= var_game({QGrid}) && {GridBoxOffered} >= var_game({QGrid}))
            {{
                if ({GridRickTold} == var_game({QGrid}))
                {{
                    message({GridSay(GridLine.GolumOffer)});
                    set_var_game({QGrid}, {GridBoxOffered});
                }}
                add_choice({GridSay(GridLine.TwinsenFight)});
                add_choice({GridSay(GridLine.TwinsenNoFight)});
                ask_choice({GridSay(GridLine.GolumAsk)});
                if ({GridSay(GridLine.TwinsenFight)} == choice())
                {{
                    if ({BoutStake} > nb_gold_pieces())
                    {{
                        message({GridSay(GridLine.GolumShort)});
                    }}
                    else
                    {{
                        give_gold_pieces({BoutStake});
                        message({GridSay(GridLine.GolumBruno)});
                        set_var_game({QGrid}, {GridBoxOn});
                    }}
                }}
                else
                {{
                    message({GridSay(GridLine.GolumSuitYourself)});
                }}
            }}
            else if ({GridLiftTold} <= var_game({QGrid}))
            {{
                message({GridSay(GridLine.GolumAfter)});
                message({GridSay(GridLine.GolumBlackCar)});
                {Clue(ClueCasino)}
            }}
            else if ({GridBoxOn} != var_game({QGrid}))
            {{
                message({GridSay(GridLine.GolumHello)});
            }}";
    // (every frame of his life, not on Action: the bout's end)
    private static string GolumWatch() => $@"    if ({GridBoxLost} == var_game({QGrid}))
    {{
        message({GridSay(GridLine.GolumLost)});
        set_var_game({QGrid}, {GridBoxOffered});
    }}
    if ({GridBoxWon} == var_game({QGrid}))
    {{
        message({GridSay(GridLine.GolumWon)});
        add_gold_pieces({2 * BoutStake});
        set_var_game({QGrid}, {GridLiftTold});
    }}
";

    // Bruno, Golum's fighter: the monkey monster (BoxingAnims.Entity, the bowling alley's bruiser) by his boss's throne in `scene`, a word
    // when talked to; and the bout's places -- Bruno's and Twinsen's, facing each other in front of the throne -- for the engine: the game
    // folder's BOXRING.TXT (RACEMOD.CPP BoxLoad, BoxFrame), written once he's placed (his actor's number the scene's)
    private const int BrunoBody = 0;
    private static void BrunoInRoom(IslandBeatsA b, string gameDirectory, int scene, (int X, int Y, int Z, int Beta) stand,
                                    (int X, int Z, int Beta) bruno, (int X, int Z, int Beta) twinsen)
    {
        if (!b.Store.SceneExists(scene)) { b.Log.Add($"Bruno left out: no scene {scene}"); return; }
        b.Edit(scene, $"Bruno, Golum's fighter, by the throne: the bout's places (BOXRING.TXT)", model =>
        {
            var a = SceneOps.BlankActor(SceneGame.Lba2, stand.X, stand.Y, stand.Z, BoxingAnims.Entity);
            a.Body = BrunoBody; a.Anim = 0; a.Beta = stand.Beta; a.Flags = 0x1000; a.CoulObj = 9; a.Armor = 51; a.LifePoints = -1; a.Move = 0;
            var index = model.Actors.Count;
            var add = IslandBeatsA.Add(model, a, Talker("0 <= chapter()", $"            message({GridSay(GridLine.BrunoLine)});", 1500));
            File.WriteAllText(Path.Combine(gameDirectory, "BOXRING.TXT"),
                $"box {QGrid} {GridBoxOn} {GridBoxWon} {GridBoxLost} {scene} {index} {twinsen.X} {twinsen.Z} {twinsen.Beta} {bruno.X} {bruno.Z} {bruno.Beta} " +
                $"{BoxingAnims.Guard} {BoxingAnims.Wind} {BoxingAnims.Punch} {BoxingAnims.Hurt} {BoxingAnims.Fall}\n");
            b.Log.Add($"Bruno: scene {scene}'s actor {index}; the bout's places, Twinsen ({twinsen.X}, {twinsen.Z}), Bruno ({bruno.X}, {bruno.Z}) -- BOXRING.TXT");
            return add;
        });
    }

    // The fixer at the bowling alley's empty poker table (RaceTrackStory.BowlingTalk gives him this): his offer, the 1,000 zlitos, the match
    // (the engine seats Twinsen: BowlingAlley.PokerAskVar at FixerTable); its end on Q_GRID -- won, the list; lost, the offer again
    private static string FixerLife(int actor) => $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({GridPokerWon} == var_game({QGrid}))
    {{
        message({GridSay(GridLine.FixerWon)});
        {Clue(ClueCoins)}
        set_var_game({QFee}, {FeePaid});
        set_var_game({QGrid}, {GridOnList});
    }}
    if ({GridPokerLost} == var_game({QGrid}))
    {{
        message({GridSay(GridLine.FixerLost)});
        set_var_game({QGrid}, {GridPokerOffered});
    }}
    swif (1 == action())
    {{
        if (1300 > distance(0) && {Driving} != comportement_hero())
        {{
            if ({GridOnList} == var_game({QGrid}) || {FeePaid} <= var_game({QFee}))
            {{
                message({GridSay(GridLine.FixerAfter)});
            }}
            else if (5 == chapter() && {GridLiftTold} <= var_game({QGrid}) && {GridPokerOn} != var_game({QGrid}))
            {{
                if ({GridLiftTold} == var_game({QGrid}))
                {{
                    message({GridSay(GridLine.FixerOffer)});
                    set_var_game({QGrid}, {GridPokerOffered});
                }}
                add_choice({GridSay(GridLine.TwinsenDealMe)});
                add_choice({GridSay(GridLine.TwinsenNotNow)});
                ask_choice_obj({actor}, {GridSay(GridLine.FixerAsk)});
                if ({GridSay(GridLine.TwinsenDealMe)} == choice())
                {{
                    if ({FixerBuyIn} <= nb_gold_pieces())
                    {{
                        set_var_game({QGrid}, {GridPokerOn});
                        set_var_game({BowlingAlley.PokerAskVar}, {FixerTable});
                    }}
                    else
                    {{
                        message({GridSay(GridLine.FixerShort)});
                    }}
                }}
            }}
            else
            {{
                message({GridSay(GridLine.FixerHello)});
            }}
        }}
    }}
}}
";
}
