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
//   - the rematch (the user, 2026-12-20: "After Twinsen wins the boxing match, let's have the casino owner offer him the chance to fight
//     again, and tell Twinsen he'll pay him 50 zilitos if he loses the fight, but if he wins Twinsen has to pay him 100 zilitos. This gives
//     Twinsen another option to bet on the fight"): Bruno won, Golum offers it on Twinsen's next word with him (Q_REMATCH 2) -- Twinsen
//     leaves 100 with him (3), the same bout in the same ring (4; the engine's, on Q_REMATCH: BOXRING.TXT's rematch line); lost (5): his 100
//     back and Golum's 50; won (6): Golum keeps the 100. Again as often as he likes (2). Q_GRID, the story's, never goes back. Twinsen's
//     form (Q_REMATCH_FORM: 2 after the first win, one up for a rematch lost, one down for one won) sets the bookie's odds
//     (RaceTrackStory.Bookie).
internal static partial class RaceTrackStory
{
    public const int QGrid = 336, GridRickTold = 1, GridBoxOffered = 2, GridBoxPaid = 3, GridBoxOn = 4, GridBoxLost = 5, GridBoxWon = 6, GridLiftTold = 7,
                     GridPokerOffered = 8, GridPokerOn = 9, GridPokerLost = 10, GridPokerWon = 11, GridOnList = 12;
    // the bout's stake, back doubled; the fixer's buy-in and blinds; his table's ask (BowlingAlley.PokerAskVar's value) -- the buy-in 500,
    // not 1,000 (the user, 2026-12-11: "Let's change the buy-ins for the poker tables, to 50/200/500")
    public const int BoutStake = 100, FixerBuyIn = 500, FixerSmall = 10, FixerBig = 20, FixerTable = 3;
    // his table rigged for Twinsen (BOWLMAP pokerhead's fifth number, RACEMOD.CPP PkRigDeal and PkThinkRigged -- the user, 2026-12-14: "Let's
    // rig the poker game that Twinsen has to win to make it easy for him to win by making sure he gets good cards and "The Fixer" bets on bad
    // hands"; "We should aim to have Twinsen beat the fixer in an average of 5 hands"): of the hands the Fixer's seven cards would beat
    // Twinsen's at the river, this many in a hundred dealt the other way round -- Twinsen's best in about four hands of five, the Fixer
    // betting big on his bad cards; the console's pokersim measures it
    public const int FixerRig = 60;
    // the rematch: its variable (the bout's values on it: GridBoxOffered to GridBoxWon; 0 not offered yet) and Twinsen's form for the
    // bookie's odds (0 his best, RematchFormMost his worst); what Twinsen leaves with Golum (kept if he wins), and Golum's pay if he loses
    public const int QRematch = 385, QRematchForm = 386;
    public const int RematchHeld = 100, RematchPay = 50, RematchFormStart = 2, RematchFormMost = 6;

    internal enum GridLine
    {
        ReceptionGuests, RickKnows, TwinsenWhereAlley, RickCantSay, RickAgain,
        GolumHello, GolumOffer, GolumAsk, TwinsenFight, TwinsenNoFight, GolumBruno, GolumShort, GolumSuitYourself, GolumLost, GolumWon,
        GolumAfter, GolumBlackCar, BrunoLine,
        FixerHello, FixerOffer, FixerAsk, TwinsenDealMe, TwinsenNotNow, FixerShort, FixerLost, FixerWon, FixerAfter,
        // (the Casino's ring, 2026-12-01: Golum waiting on the bout, Bruno after it, the crowd round the ring -- RaceTrackStory.CasinoRing)
        GolumWaiting, BrunoAgain, BrunoDown,
        CrowdBruno, CrowdTenOnBruno, CrowdOnRabbit, CrowdGolumWins, CrowdCoronation, CrowdShoulders, CrowdTable, CrowdMisses, CrowdNose, CrowdGuard,
        CrowdLost, CrowdWon,
        // (the rematch, 2026-12-20: Golum's offer and deal, his word after it; the crowd's)
        GolumRematchOffer, GolumRematchAsk, TwinsenFightAgain, GolumRematchOn, GolumRematchShort, GolumRematchLost, GolumRematchWon,
        CrowdRematchLost, CrowdRematchWon,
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
            "Bruno's waiting for you in the ring downstairs -- I've had my best table cleared for it. Ten rounds, rabbit. Watch his fists: duck his jabs, hit him when he's open -- and don't go down three times.",
            "Bruno t'attend sur le ring, en bas -- j'ai fait dégager ma meilleure table pour ça. Dix rounds, lapin. Surveille ses poings : baisse-toi sous ses directs, frappe quand il se découvre -- et ne va pas trois fois au tapis.",
            "Bruno wartet unten im Ring auf dich -- ich hab dafür meinen besten Tisch räumen lassen. Zehn Runden, Hase. Achte auf seine Fäuste: duck dich unter seinen Geraden weg, schlag zu, wenn er offen ist -- und geh nicht dreimal zu Boden.",
            "Bruno te espera abajo, en el ring: he hecho despejar mi mejor mesa para ello. Diez asaltos, conejo. Vigila sus puños: agáchate bajo sus directos, golpea cuando se descubra... y no caigas a la lona tres veces.",
            "Bruno ti aspetta di sotto, sul ring: ho fatto sgomberare il mio tavolo migliore apposta. Dieci round, coniglio. Occhio ai suoi pugni: abbassati sotto i suoi diretti, colpisci quando si scopre... e non andare al tappeto tre volte.",
            "O Bruno está à tua espera no ringue, lá em baixo -- mandei desocupar a minha melhor mesa para isso. Dez assaltos, coelho. Atenção aos punhos dele: baixa-te sob os diretos, bate quando ele se descobrir... e não vás ao tapete três vezes.",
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
        // (where the robot is kept the town tells him, not Golum: the user, 2026-12-11, "After Twinsen learns the bowling alley is guarded by
        // the "killer blue robot" from the Casino owner he should ask people if they know where he can find the killer blue robot. Twinsen
        // should be told it's kept behind the prison as a security measure to prevent people escaping" -- RaceTrackStory.Openers'
        // TwinsenSeekLift and its answers)
        new[]
        {
            "Well, well. Nobody beats Bruno. Double your money, as promised. And a deal's a deal: the way into the bowling alley is a hidden elevator, guarded by a killer blue robot. Find the robot, and you've found the elevator.",
            "Tiens, tiens. Personne ne bat Bruno. Le double de ta mise, comme promis. Et marché conclu : on entre au bowling par un ascenseur caché, gardé par un robot bleu tueur. Trouve le robot, et tu auras trouvé l'ascenseur.",
            "Sieh mal an. Niemand schlägt Bruno. Das Doppelte deines Einsatzes, wie versprochen. Und abgemacht ist abgemacht: In die Bowlingbahn kommt man über einen versteckten Aufzug, bewacht von einem mörderischen blauen Roboter. Find den Roboter, dann hast du den Aufzug.",
            "Vaya, vaya. Nadie gana a Bruno. El doble de tu dinero, como prometí. Y lo prometido es deuda: a la bolera se entra por un ascensor oculto, vigilado por un robot azul asesino. Encuentra al robot y habrás encontrado el ascensor.",
            "Bene, bene. Nessuno batte Bruno. Il doppio dei tuoi soldi, come promesso. E i patti sono patti: alla sala da bowling si entra da un ascensore nascosto, sorvegliato da un robot blu assassino. Trova il robot e avrai trovato l'ascensore.",
            "Ora, ora. Ninguém vence o Bruno. O dobro do teu dinheiro, como prometido. E o prometido é devido: entra-se no bowling por um elevador escondido, guardado por um robô azul assassino. Encontra o robô e terás encontrado o elevador.",
        },
        new[]
        {
            "Find the killer blue robot, rabbit, and you've found the elevator. Mind it: it doesn't like visitors.",
            "Trouve le robot bleu tueur, lapin, et tu auras trouvé l'ascenseur. Attention à lui : il n'aime pas les visites.",
            "Find den blauen Killerroboter, Hase, dann hast du den Aufzug. Pass auf ihn auf: Er mag keinen Besuch.",
            "Encuentra al robot azul asesino, conejo, y habrás encontrado el ascensor. Cuidado con él: no le gustan las visitas.",
            "Trova il robot blu assassino, coniglio, e avrai trovato l'ascensore. Attento a lui: non gli piacciono le visite.",
            "Encontra o robô azul assassino, coelho, e terás encontrado o elevador. Cuidado com ele: não gosta de visitas.",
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
            "A place in the race? Sure, I can get you on the grid -- all you have to do is beat me at poker. Texas hold'em, head to head, winner takes all. The buy-in is 500 zlitos. If that's too much, try one of the other tables and come back to me. I'll be here.",
            "Une place dans la course ? Bien sûr, je peux te mettre sur la grille -- il te suffit de me battre au poker. Texas hold'em, en tête-à-tête, le gagnant rafle tout. La mise d'entrée est de 500 zlitos. Si c'est trop, essaie une des autres tables et reviens me voir. Je serai là.",
            "Ein Platz im Rennen? Klar, ich bring dich ins Starterfeld -- du musst mich nur beim Poker schlagen. Texas Hold'em, Mann gegen Mann, der Gewinner kriegt alles. Der Einsatz ist 500 Zlitos. Wenn dir das zu viel ist, versuch's an einem der anderen Tische und komm dann wieder. Ich bin hier.",
            "¿Una plaza en la carrera? Claro, puedo meterte en la parrilla: solo tienes que ganarme al póquer. Texas hold'em, mano a mano, el ganador se lo lleva todo. La entrada es de 500 zlitos. Si es demasiado, prueba en una de las otras mesas y vuelve a verme. Aquí estaré.",
            "Un posto nella gara? Certo, posso metterti in griglia: devi solo battermi a poker. Texas hold'em, testa a testa, chi vince prende tutto. L'entrata è di 500 zlitos. Se è troppo, prova a uno degli altri tavoli e poi torna da me. Sarò qui.",
            "Um lugar na corrida? Claro, posso pôr-te na grelha -- só tens de me ganhar ao póquer. Texas hold'em, cara a cara, o vencedor leva tudo. A entrada é de 500 zlitos. Se for demais, experimenta uma das outras mesas e volta a falar comigo. Eu estarei aqui.",
        },
        new[] { "Sit down for 500 zlitos?", "T'asseoir pour 500 zlitos ?", "Für 500 Zlitos Platz nehmen?", "¿Te sientas por 500 zlitos?", "Ti siedi per 500 zlitos?", "Sentas-te por 500 zlitos?" },
        new[] { "Deal me in", "Distribue-moi", "Teil mir aus", "Repárteme", "Dammi le carte", "Dá-me cartas" },
        new[] { "Not now", "Pas maintenant", "Jetzt nicht", "Ahora no", "Non ora", "Agora não" },
        new[]
        {
            "Five hundred zlitos, or no game. Try the other tables -- and come back to me.",
            "Cinq cents zlitos, ou pas de partie. Essaie les autres tables -- et reviens me voir.",
            "Fünfhundert Zlitos, oder kein Spiel. Versuch's an den anderen Tischen -- und komm wieder.",
            "Quinientos zlitos, o no hay partida. Prueba en las otras mesas... y vuelve a verme.",
            "Cinquecento zlitos, o niente partita. Prova agli altri tavoli... e torna da me.",
            "Quinhentos zlitos, ou não há jogo. Experimenta as outras mesas... e volta a falar comigo.",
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
        new[]
        {
            "What are you waiting for, rabbit? Bruno's in the ring downstairs -- and my guests are getting restless.",
            "Qu'est-ce que tu attends, lapin ? Bruno est sur le ring, en bas -- et mes invités s'impatientent.",
            "Worauf wartest du, Hase? Bruno steht unten im Ring -- und meine Gäste werden unruhig.",
            "¿A qué esperas, conejo? Bruno está en el ring, abajo... y mis invitados se impacientan.",
            "Cosa aspetti, coniglio? Bruno è sul ring, di sotto... e i miei ospiti si stanno spazientendo.",
            "Estás à espera de quê, coelho? O Bruno está no ringue, lá em baixo -- e os meus convidados estão a ficar impacientes.",
        },
        new[] { "Bruno win. Rabbit go see boss.", "Bruno gagner. Lapin aller voir patron.", "Bruno gewinnen. Hase gehen zu Boss.", "Bruno ganar. Conejo ir ver jefe.", "Bruno vincere. Coniglio andare da capo.", "Bruno ganhar. Coelho ir ver chefe." },
        new[] { "Bruno... see... stars. Rabbit hit hard.", "Bruno... voir... étoiles. Lapin frapper fort.", "Bruno... sieht... Sterne. Hase schlägt hart.", "Bruno... ver... estrellas. Conejo pegar fuerte.", "Bruno... vedere... stelle. Coniglio colpire forte.", "Bruno... ver... estrelas. Coelho bater forte." },
        new[] { "Bruno! Bruno! Bruno!", "Bruno ! Bruno ! Bruno !", "Bruno! Bruno! Bruno!", "¡Bruno! ¡Bruno! ¡Bruno!", "Bruno! Bruno! Bruno!", "Bruno! Bruno! Bruno!" },
        new[] { "A tip? Here's one: ten zlitos on the kangaroo!", "Un conseil ? En voilà un : dix zlitos sur le kangourou !", "Ein Tipp? Hier ist einer: zehn Zlitos auf das Känguru!", "¿Un consejo? Ahí va uno: ¡diez zlitos al canguro!", "Un consiglio? Eccone uno: dieci zlitos sul canguro!", "Um conselho? Aqui vai um: dez zlitos no canguru!" },
        new[] { "My money's on you, rabbit. Don't let me down!", "Je mise sur toi, lapin. Ne me déçois pas !", "Mein Geld steht auf dich, Hase. Enttäusch mich nicht!", "Mi dinero va por ti, conejo. ¡No me falles!", "I miei soldi sono su di te, coniglio. Non deludermi!", "O meu dinheiro está em ti, coelho. Não me desiludas!" },
        new[] { "Golum always wins. Even when his fighter loses, he wins.", "Golum gagne toujours. Même quand son boxeur perd, il gagne.", "Golum gewinnt immer. Selbst wenn sein Boxer verliert, gewinnt er.", "Golum siempre gana. Incluso cuando su púgil pierde, él gana.", "Golum vince sempre. Anche quando il suo pugile perde, lui vince.", "O Golum ganha sempre. Mesmo quando o pugilista dele perde, ele ganha." },
        new[] { "I haven't seen a crowd like this since the Emperor's coronation!", "Je n'ai pas vu une foule pareille depuis le couronnement de l'Empereur !", "So eine Menge hab ich seit der Krönung des Kaisers nicht mehr gesehen!", "¡No veía tanta gente desde la coronación del Emperador!", "Non vedevo una folla così dall'incoronazione dell'Imperatore!", "Não via uma multidão assim desde a coroação do Imperador!" },
        new[] { "Watch his shoulders, rabbit! When he winds up, get out of the way!", "Regarde ses épaules, lapin ! Quand il arme son coup, écarte-toi !", "Achte auf seine Schultern, Hase! Wenn er ausholt, geh ihm aus dem Weg!", "¡Fíjate en sus hombros, conejo! ¡Cuando prepare el golpe, apártate!", "Guarda le sue spalle, coniglio! Quando carica il colpo, spostati!", "Olha para os ombros dele, coelho! Quando ele preparar o golpe, sai da frente!" },
        new[] { "Golum closed his best table for this. He never closes a table!", "Golum a fermé sa meilleure table pour ça. Il ne ferme jamais une table !", "Golum hat dafür seinen besten Spieltisch geschlossen. Er schließt nie einen Tisch!", "Golum ha cerrado su mejor mesa para esto. ¡Él nunca cierra una mesa!", "Golum ha chiuso il suo tavolo migliore per questo. Non chiude mai un tavolo!", "O Golum fechou a melhor mesa dele para isto. Ele nunca fecha uma mesa!" },
        new[] { "Hit him after he misses, kid! That's when he's open!", "Frappe-le quand il rate, petit ! C'est là qu'il se découvre !", "Schlag zu, wenn er danebenhaut, Kleiner! Dann ist er offen!", "¡Pégale cuando falle, chico! ¡Ahí es cuando se descubre!", "Colpiscilo quando manca il colpo, ragazzo! È lì che si scopre!", "Bate-lhe quando ele falhar, miúdo! É aí que ele se descobre!" },
        new[] { "Bruno broke the last fellow's nose. And the one before that.", "Bruno a cassé le nez du dernier gars. Et de celui d'avant.", "Bruno hat dem Letzten die Nase gebrochen. Und dem davor auch.", "Bruno le rompió la nariz al último tipo. Y al de antes.", "Bruno ha rotto il naso all'ultimo tizio. E a quello prima.", "O Bruno partiu o nariz ao último tipo. E ao de antes." },
        new[] { "Don't punch into his guard, rabbit -- he'll hit back before you know it!", "Ne frappe pas dans sa garde, lapin -- il te rendra le coup avant que tu comprennes !", "Schlag nicht in seine Deckung, Hase -- er schlägt zurück, ehe du dich versiehst!", "No golpees su guardia, conejo... ¡te devolverá el golpe antes de que te des cuenta!", "Non colpire la sua guardia, coniglio: ti restituirà il colpo prima che tu te ne accorga!", "Não batas na guarda dele, coelho -- ele devolve-te o golpe antes que dês por isso!" },
        new[] { "Ha! Nobody beats Bruno. Better luck next time, rabbit.", "Ha ! Personne ne bat Bruno. Plus de chance la prochaine fois, lapin.", "Ha! Niemand schlägt Bruno. Mehr Glück beim nächsten Mal, Hase.", "¡Ja! Nadie vence a Bruno. Más suerte la próxima vez, conejo.", "Ah! Nessuno batte Bruno. Più fortuna la prossima volta, coniglio.", "Ah! Ninguém vence o Bruno. Mais sorte para a próxima, coelho." },
        new[] { "You beat Bruno! Nobody beats Bruno! Wait till Golum hears about this...", "Tu as battu Bruno ! Personne ne bat Bruno ! Attends que Golum l'apprenne...", "Du hast Bruno geschlagen! Niemand schlägt Bruno! Warte, bis Golum davon hört ...", "¡Has vencido a Bruno! ¡Nadie vence a Bruno! Espera a que Golum se entere...", "Hai battuto Bruno! Nessuno batte Bruno! Aspetta che lo sappia Golum...", "Venceste o Bruno! Ninguém vence o Bruno! Espera até o Golum saber disto..." },
        new[]
        {
            "Bruno's still sore, rabbit, and my guests want to see him win. So: a rematch, and a little deal between us. Lie down for Bruno, and I'll pay you 50 zlitos. Beat him again, and you pay me 100. You leave the 100 with me before you climb in.",
            "Bruno a encore mal partout, lapin, et mes clients veulent le voir gagner. Alors : une revanche, et un petit arrangement entre nous. Tu te couches devant Bruno, et je te paie 50 zlitos. Tu le bats encore, et c'est toi qui me paies 100. Tu me laisses les 100 avant de monter sur le ring.",
            "Bruno tut noch alles weh, Hase, und meine Gäste wollen ihn gewinnen sehen. Also: eine Revanche, und ein kleiner Handel unter uns. Geh für Bruno zu Boden, und ich zahle dir 50 Zlitos. Schlägst du ihn wieder, zahlst du mir 100. Die 100 lässt du bei mir, bevor du in den Ring steigst.",
            "Bruno todavía está dolorido, conejo, y mis invitados quieren verlo ganar. Así que: una revancha, y un pequeño trato entre nosotros. Déjate ganar por Bruno y te pago 50 zlitos. Vuelve a ganarle y me pagas tú 100. Me dejas los 100 antes de subir al ring.",
            "Bruno è ancora tutto dolorante, coniglio, e i miei ospiti vogliono vederlo vincere. Quindi: una rivincita, e un piccolo accordo tra noi. Fatti battere da Bruno e ti pago 50 zlitos. Battilo di nuovo e sarai tu a pagarmi 100. I 100 li lasci a me prima di salire sul ring.",
            "O Bruno ainda está todo dorido, coelho, e os meus convidados querem vê-lo ganhar. Por isso: uma desforra, e um pequeno acordo entre nós. Deixa-te perder com o Bruno e pago-te 50 zlitos. Volta a vencê-lo e és tu que me pagas 100. Deixas-me os 100 antes de subires ao ringue.",
        },
        new[] { "A rematch with Bruno? 100 zlitos left with me.", "Une revanche contre Bruno ? 100 zlitos laissés chez moi.", "Eine Revanche gegen Bruno? 100 Zlitos bleiben bei mir.", "¿Una revancha con Bruno? Me dejas 100 zlitos.", "Una rivincita con Bruno? Mi lasci 100 zlitos.", "Uma desforra com o Bruno? Deixas-me 100 zlitos." },
        new[] { "I'll fight him again!", "Je l'affronte encore !", "Ich kämpfe noch mal gegen ihn!", "¡Pelearé otra vez con él!", "Lo affronto di nuovo!", "Volto a lutar com ele!" },
        new[]
        {
            "Your 100 stays with me till it's over. Bruno's in the ring downstairs -- and they're taking bets on the floor, if you're the betting sort.",
            "Tes 100 restent chez moi jusqu'à la fin. Bruno t'attend sur le ring en bas -- et on prend les paris dans la salle, si ça te tente.",
            "Deine 100 bleiben bei mir, bis es vorbei ist. Bruno wartet unten im Ring -- und im Saal werden Wetten angenommen, falls du gern wettest.",
            "Tus 100 se quedan conmigo hasta que acabe. Bruno está en el ring de abajo... y en la sala se aceptan apuestas, si eres de apostar.",
            "I tuoi 100 restano a me finché non è finita. Bruno è sul ring di sotto... e in sala si accettano scommesse, se ti piace scommettere.",
            "Os teus 100 ficam comigo até acabar. O Bruno está no ringue lá em baixo -- e na sala aceitam-se apostas, se fores de apostar.",
        },
        new[]
        {
            "No 100 zlitos, no rematch. I need to know you can pay up if you win.",
            "Pas de 100 zlitos, pas de revanche. Je dois être sûr que tu pourras payer si tu gagnes.",
            "Keine 100 Zlitos, keine Revanche. Ich muss wissen, dass du zahlen kannst, wenn du gewinnst.",
            "Sin 100 zlitos no hay revancha. Tengo que saber que podrás pagar si ganas.",
            "Niente 100 zlitos, niente rivincita. Devo sapere che puoi pagare se vinci.",
            "Sem 100 zlitos, não há desforra. Preciso de saber que podes pagar se ganhares.",
        },
        new[]
        {
            "Ha! Bruno's back on top, and my guests are happy. Your 100 back, and the 50 I promised. A pleasure doing business, rabbit.",
            "Ha ! Bruno est de nouveau au sommet, et mes clients sont contents. Tes 100 te reviennent, plus les 50 promis. Un plaisir de faire affaire avec toi, lapin.",
            "Ha! Bruno ist wieder obenauf, und meine Gäste sind zufrieden. Deine 100 zurück, und die versprochenen 50. Ein Vergnügen, mit dir Geschäfte zu machen, Hase.",
            "¡Ja! Bruno vuelve a estar en lo más alto y mis invitados están contentos. Te devuelvo tus 100, más los 50 prometidos. Un placer hacer negocios contigo, conejo.",
            "Ah! Bruno è di nuovo in cima e i miei ospiti sono contenti. Ecco i tuoi 100, più i 50 promessi. Un piacere fare affari con te, coniglio.",
            "Ah! O Bruno está outra vez por cima, e os meus convidados estão contentes. Os teus 100 de volta, mais os 50 prometidos. Um prazer fazer negócio contigo, coelho.",
        },
        new[]
        {
            "Again?! You'll ruin me, rabbit. A deal's a deal: the 100 is mine. Come back whenever you want another go.",
            "Encore ?! Tu vas me ruiner, lapin. Marché conclu : les 100 sont à moi. Reviens quand tu veux remettre ça.",
            "Schon wieder?! Du ruinierst mich noch, Hase. Abgemacht ist abgemacht: Die 100 gehören mir. Komm wieder, wann immer du noch eine Runde willst.",
            "¡¿Otra vez?! Me vas a arruinar, conejo. Lo prometido es deuda: los 100 son míos. Vuelve cuando quieras otro combate.",
            "Di nuovo?! Mi rovinerai, coniglio. I patti sono patti: i 100 sono miei. Torna quando vuoi un'altra sfida.",
            "Outra vez?! Vais arruinar-me, coelho. O prometido é devido: os 100 são meus. Volta quando quiseres outra luta.",
        },
        new[] { "Bruno's back on top! So the rabbit's first win was just luck.", "Bruno est de retour ! Alors la première victoire du lapin, c'était de la chance.", "Bruno ist zurück! Der erste Sieg des Hasen war also nur Glück.", "¡Bruno ha vuelto! Así que la primera victoria del conejo fue pura suerte.", "Bruno è tornato! Allora la prima vittoria del coniglio è stata solo fortuna.", "O Bruno está de volta! Então a primeira vitória do coelho foi só sorte." },
        new[] { "The rabbit's done it again! Golum's face -- I'd pay to see it.", "Le lapin a encore gagné ! La tête de Golum -- je paierais pour la voir.", "Der Hase hat's schon wieder geschafft! Golums Gesicht -- das würde ich zu gern sehen.", "¡El conejo lo ha vuelto a hacer! Pagaría por ver la cara de Golum.", "Il coniglio ce l'ha fatta di nuovo! Pagherei per vedere la faccia di Golum.", "O coelho voltou a conseguir! Pagava para ver a cara do Golum." },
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
                        set_var_game({QGrid}, {GridBoxPaid});
                    }}
                }}
                else
                {{
                    message({GridSay(GridLine.GolumSuitYourself)});
                }}
            }}
            else if ({GridBoxPaid} == var_game({QGrid}))
            {{
                message({GridSay(GridLine.GolumWaiting)});
            }}
            else if ({GridLiftTold} <= var_game({QGrid}) && {GridBoxPaid} == var_game({QRematch}))
            {{
                message({GridSay(GridLine.GolumWaiting)});
            }}
            else if ({GridLiftTold} <= var_game({QGrid}))
            {{
                if (0 == var_game({QRematch}))
                {{
                    message({GridSay(GridLine.GolumAfter)});
                    message({GridSay(GridLine.GolumBlackCar)});
                    {Clue(ClueCasino)}
                    message({GridSay(GridLine.GolumRematchOffer)});
                    set_var_game({QRematch}, {GridBoxOffered});
                    set_var_game({QRematchForm}, {RematchFormStart});
                }}
                else if ({GridOnList} > var_game({QGrid}))
                {{
                    message({GridSay(GridLine.GolumAfter)});
                }}
                add_choice({GridSay(GridLine.TwinsenFightAgain)});
                add_choice({GridSay(GridLine.TwinsenNoFight)});
                ask_choice({GridSay(GridLine.GolumRematchAsk)});
                if ({GridSay(GridLine.TwinsenFightAgain)} == choice())
                {{
                    if ({RematchHeld} > nb_gold_pieces())
                    {{
                        message({GridSay(GridLine.GolumRematchShort)});
                    }}
                    else
                    {{
                        give_gold_pieces({RematchHeld});
                        message({GridSay(GridLine.GolumRematchOn)});
                        set_var_game({QRematch}, {GridBoxPaid});
                    }}
                }}
                else
                {{
                    message({GridSay(GridLine.GolumSuitYourself)});
                }}
            }}
            else if ({GridBoxOn} != var_game({QGrid}))
            {{
                message({GridSay(GridLine.GolumHello)});
            }}";
    // (his watch's word due: the bout over, won or lost -- RaceTrackStory.Golum walks Twinsen in to him first)
    private static string GolumWatchDue() => $"{GridBoxWon} == var_game({QGrid}) || {GridBoxLost} == var_game({QGrid}) || {GridBoxWon} == var_game({QRematch}) || {GridBoxLost} == var_game({QRematch})";
    // (every frame of his life, not on Action: the bout's end -- a lost one counted, once, for the bookie's odds: RaceTrackStory.Bookie QBoutsLost;
    // and a rematch's: his 100 back and Golum's 50, or the 100 kept -- Twinsen's form one worse or one better, for the bookie)
    private static string GolumWatch() => $@"    if ({GridBoxLost} == var_game({QGrid}))
    {{
        message({GridSay(GridLine.GolumLost)});
        add_var_game({QBoutsLost}, 1);
        set_var_game({QGrid}, {GridBoxOffered});
    }}
    if ({GridBoxWon} == var_game({QGrid}))
    {{
        message({GridSay(GridLine.GolumWon)});
        add_gold_pieces({2 * BoutStake});
        set_var_game({QGrid}, {GridLiftTold});
    }}
    if ({GridBoxLost} == var_game({QRematch}))
    {{
        message({GridSay(GridLine.GolumRematchLost)});
        add_gold_pieces({RematchHeld + RematchPay});
        if ({RematchFormMost} > var_game({QRematchForm}))
        {{
            add_var_game({QRematchForm}, 1);
        }}
        set_var_game({QRematch}, {GridBoxOffered});
    }}
    if ({GridBoxWon} == var_game({QRematch}))
    {{
        message({GridSay(GridLine.GolumRematchWon)});
        if (0 < var_game({QRematchForm}))
        {{
            sub_var_game({QRematchForm}, 1);
        }}
        set_var_game({QRematch}, {GridBoxOffered});
    }}
";

    // Bruno, Golum's fighter: a kangaroo in boxing gloves and shorts (BoxingAnims.Entity, the kangaroos', its body BoxingAnims.BrunoBody) --
    // in the Casino's ring (RaceTrackStory.CasinoRing: his places for the bout, BOXRING.TXT)
    private const int BrunoBody = BoxingAnims.BrunoBody;

    // The fixer at the bowling alley's empty poker table (RaceTrackStory.BowlingTalk gives him this): his offer, the 500 zlitos, the match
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
