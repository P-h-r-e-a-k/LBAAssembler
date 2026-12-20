using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The Casino's bookmaker: bets on Golum's bout, on Twinsen or against him (the user, 2026-12-11: "Let's add somebody into the Casino who
// takes bets on the outcome of the boxing match, Twinsen should also be able to bet both for and against himself, this is intentionally
// designed as a way for the user to increase their money"). The jackpot room's host -- gone from Golum's throne room upstairs
// (RaceTrackStory.Golum) -- stands on the Casino's floor south of its middle table, facing it, a step south of where the ring's steps
// leave Twinsen after the bout. Added to the Casino (CasinoScene) before the story's scenes are saved, so the ring's copy
// (CasinoRing.Install, "the Casino as the story leaves it") has him too, in the same place with the same script:
//   - the bout paid for (Q_GRID 3) and no bet down: his offer at the odds of the day -- then the stake, 50 to 1,000 zlitos, taken there and
//     then (Q_BET, Q_BET_STAKE, and the odds it was taken at, Q_BET_ODDS);
//   - the odds move with Twinsen's record (the user, 2026-12-11: "the more bouts that Twinsen loses the higher the payout betting on
//     Twinsen gets and the reverse"): each bout lost (counted by Golum's word on it upstairs, Q_BOUTS_LOST) lengthens Twinsen's odds --
//     three, four, five, seven, ten to one -- and shortens Bruno's -- evens, one to two, three, four, five; a bet is paid at the odds it
//     was taken at;
//   - every frame, the bout's result on Q_GRID turns a bet down into a winning or a losing one (the ring's copy sees the result as the bout
//     ends, before Golum's word upstairs moves Q_GRID on);
//   - Action with a winning bet: paid; with a losing one: his word; and either way the bet's done with -- in the ring's copy or in the Casino;
//   - otherwise: no bout on (his word on the boss upstairs's kangaroo), or the bout won (nobody bets against the rabbit now).
// Both ways pay: on himself, once (the bout won, the story goes on) and more the more he's lost first; against himself -- the bout thrown,
// Golum's stake paid again for the next -- as often as he likes, less each time.
// And the rematches after the bout is won (RaceTrackStory.OtringalGrid's QRematch -- the user, 2026-12-20: "The person taking the bets should
// advise Twinsen of the current odds before Twinsen decides who he's betting on and how much to bet"): a rematch paid for, his offer at
// the odds of Twinsen's form (QRematchForm: one to four on him at his best, four to one at his worst, Bruno the other way round), said
// before the side and the stake are asked; the bet recorded and paid as the bout's. While one can be had (chapter 5, Golum upstairs), his
// word sends Twinsen to Golum for it.
internal static partial class RaceTrackStory
{
    // the bet: none; down on Twinsen or on Bruno; won on Twinsen or on Bruno, not yet paid; lost, not yet told -- and its stake in zlitos
    internal const int QBet = 349, BetNone = 0, BetOnTwinsen = 1, BetOnBruno = 2, BetWonTwinsen = 3, BetWonBruno = 4, BetLost = 5;
    internal const int QBetStake = 350;
    // the bouts Twinsen has lost (Golum's word on each: RaceTrackStory.OtringalGrid GolumWatch); the odds' step a bet was taken at
    internal const int QBoutsLost = 351, QBetOdds = 352;
    // the stakes on offer; the odds by bouts lost (the last step for that many and more), "A to B": a won bet pays back the stake and
    // A/B of it again (in whole zlitos, rounded down)
    private static readonly int[] BookieStakes = { 50, 100, 250, 500, 1000 };
    // (then the rematches' by Twinsen's form, 0 to RematchFormMost: their steps from RematchOdds on)
    private static readonly (int A, int B)[] OddsTwinsen = { (3, 1), (4, 1), (5, 1), (7, 1), (10, 1), (1, 4), (1, 3), (1, 2), (1, 1), (2, 1), (3, 1), (4, 1) },
                                             OddsBruno = { (1, 1), (1, 2), (1, 3), (1, 4), (1, 5), (4, 1), (3, 1), (2, 1), (1, 1), (1, 2), (1, 3), (1, 4) };
    private static readonly BookieLine[] OfferAtOdds = { BookieLine.Offer, BookieLine.Offer1, BookieLine.Offer2, BookieLine.Offer3, BookieLine.Offer4 };
    private const int RematchOdds = 5;
    private static readonly BookieLine[] RematchAtOdds = { BookieLine.RematchOffer0, BookieLine.RematchOffer1, BookieLine.RematchOffer2, BookieLine.RematchOffer3,
                                                           BookieLine.RematchOffer4, BookieLine.RematchOffer5, BookieLine.RematchOffer6 };
    // where he stands (the Casino's floor south of its middle table: clear of the ring's steps' reach and of the crowd's -- RaceTrackStory.
    // CasinoRing -- and of the ball game's south betting zone), facing north to the table; how near Twinsen talks to him
    private const int BookieX = 12032, BookieZ = 13568, BookieBeta = 2048, BookieReach = 1000;

    internal enum BookieLine
    {
        Idle, Offer, Ask, TwinsenOnMe, TwinsenOnBruno, TwinsenNoBet, HowMuch,
        Stake50, Stake100, Stake250, Stake500, Stake1000, TwinsenNeverMind,
        Short, TakenTwinsen, TakenBruno, NoBet, BetDown, PaidOut, LostBet, After,
        Offer1, Offer2, Offer3, Offer4,
        // (the rematches, 2026-12-20: his offer by Twinsen's form, and his word sending him up to Golum for one)
        RematchOffer0, RematchOffer1, RematchOffer2, RematchOffer3, RematchOffer4, RematchOffer5, RematchOffer6, RematchHint,
    }
    internal static readonly string[][] BookieLines =
    {
        new[]
        {
            "No bout on just now. When the boss upstairs puts his kangaroo in the ring, I take the bets.",
            "Pas de combat pour l'instant. Quand le patron, là-haut, met son kangourou sur le ring, c'est moi qui prends les paris.",
            "Gerade läuft kein Kampf. Wenn der Boss oben sein Känguru in den Ring schickt, nehme ich die Wetten an.",
            "Ahora mismo no hay combate. Cuando el jefe de arriba sube a su canguro al ring, yo acepto las apuestas.",
            "Al momento non c'è nessun incontro. Quando il capo di sopra manda il suo canguro sul ring, sono io a raccogliere le scommesse.",
            "Agora não há combate. Quando o patrão lá de cima põe o canguru dele no ringue, sou eu que aceito as apostas.",
        },
        new[]
        {
            "You're the rabbit who's fighting Bruno? Ha! Fancy a little something on it? Bruno pays evens. You... three to one.",
            "C'est toi, le lapin qui affronte Bruno ? Ha ! Un petit pari, ça te dit ? Bruno paie à égalité. Toi... à trois contre un.",
            "Du bist der Hase, der gegen Bruno antritt? Ha! Lust auf eine kleine Wette? Bruno zahlt eins zu eins. Du... drei zu eins.",
            "¿Tú eres el conejo que pelea contra Bruno? ¡Ja! ¿Te apetece apostar algo? Bruno paga a la par. Tú... tres a uno.",
            "Sei tu il coniglio che combatte contro Bruno? Ah! Ti va una scommessa? Bruno paga alla pari. Tu... tre a uno.",
            "És tu o coelho que vai lutar com o Bruno? Ha! Apetece-te uma apostazinha? O Bruno paga um para um. Tu... três para um.",
        },
        new[] { "Who's your money on?", "Sur qui tu mises ?", "Auf wen setzt du?", "¿Por quién apuestas?", "Su chi punti?", "Em quem apostas?" },
        new[] { "On me!", "Sur moi !", "Auf mich!", "¡Por mí!", "Su di me!", "Em mim!" },
        new[] { "On Bruno", "Sur Bruno", "Auf Bruno", "Por Bruno", "Su Bruno", "No Bruno" },
        new[] { "No bet", "Pas de pari", "Keine Wette", "No apuesto", "Niente scommessa", "Não aposto" },
        new[] { "How much?", "Combien ?", "Wie viel?", "¿Cuánto?", "Quanto?", "Quanto?" },
        new[] { "50 zlitos", "50 zlitos", "50 Zlitos", "50 zlitos", "50 zlitos", "50 zlitos" },
        new[] { "100 zlitos", "100 zlitos", "100 Zlitos", "100 zlitos", "100 zlitos", "100 zlitos" },
        new[] { "250 zlitos", "250 zlitos", "250 Zlitos", "250 zlitos", "250 zlitos", "250 zlitos" },
        new[] { "500 zlitos", "500 zlitos", "500 Zlitos", "500 zlitos", "500 zlitos", "500 zlitos" },
        new[] { "1,000 zlitos", "1 000 zlitos", "1.000 Zlitos", "1.000 zlitos", "1.000 zlitos", "1000 zlitos" },
        new[] { "Never mind", "Laisse tomber", "Schon gut", "Déjalo", "Lascia perdere", "Deixa estar" },
        new[]
        {
            "You haven't got that many zlitos, friend. A smaller bet, maybe?",
            "Tu n'as pas autant de zlitos, l'ami. Un pari plus petit, peut-être ?",
            "So viele Zlitos hast du nicht, Freund. Vielleicht eine kleinere Wette?",
            "No tienes tantos zlitos, amigo. ¿Una apuesta más pequeña, quizá?",
            "Non hai tutti questi zlitos, amico. Magari una scommessa più piccola?",
            "Não tens tantos zlitos, amigo. Uma aposta mais pequena, talvez?",
        },
        new[]
        {
            "On yourself! Win, and I pay you at the odds I gave you.",
            "Sur toi-même ! Si tu gagnes, je te paie à la cote que je t'ai donnée.",
            "Auf dich selbst! Gewinnst du, zahle ich dir die Quote, die ich dir genannt habe.",
            "¡Por ti mismo! Si ganas, te pago a la cuota que te he dado.",
            "Su te stesso! Se vinci, ti pago alla quota che ti ho dato.",
            "Em ti mesmo! Se ganhares, pago-te à cotação que te dei.",
        },
        new[]
        {
            "Against yourself? Ha! I didn't hear that, and neither did the boss. If Bruno wins, you're paid at the odds I gave you.",
            "Contre toi-même ? Ha ! Je n'ai rien entendu, et le patron non plus. Si Bruno gagne, tu es payé à la cote que je t'ai donnée.",
            "Gegen dich selbst? Ha! Das hab ich nicht gehört, und der Boss auch nicht. Gewinnt Bruno, zahle ich dir die Quote, die ich dir genannt habe.",
            "¿Contra ti mismo? ¡Ja! Yo no he oído nada, y el jefe tampoco. Si gana Bruno, te pago a la cuota que te he dado.",
            "Contro te stesso? Ah! Io non ho sentito niente, e il capo nemmeno. Se vince Bruno, ti pago alla quota che ti ho dato.",
            "Contra ti mesmo? Ha! Eu não ouvi nada, e o patrão também não. Se o Bruno ganhar, pago-te à cotação que te dei.",
        },
        new[]
        {
            "Suit yourself. The crowd's betting enough for both of us.",
            "Comme tu veux. La foule parie bien assez pour nous deux.",
            "Wie du willst. Die Menge wettet genug für uns beide.",
            "Como quieras. El público ya apuesta bastante por los dos.",
            "Come vuoi. La folla scommette abbastanza per tutti e due.",
            "Como quiseres. A multidão já aposta que chegue pelos dois.",
        },
        new[]
        {
            "Your bet's down. Now get up those steps, rabbit -- the crowd's waiting.",
            "Ton pari est enregistré. Maintenant, monte ces marches, lapin -- la foule attend.",
            "Deine Wette steht. Jetzt rauf die Stufen, Hase -- die Menge wartet.",
            "Tu apuesta está hecha. Ahora sube esos escalones, conejo: el público espera.",
            "La tua scommessa è fatta. Ora sali quei gradini, coniglio: la folla aspetta.",
            "A tua aposta está feita. Agora sobe esses degraus, coelho -- a multidão está à espera.",
        },
        new[]
        {
            "A winning ticket! Here you are, every zlito of it. Pleasure doing business.",
            "Un ticket gagnant ! Tiens, jusqu'au dernier zlito. Un plaisir de faire affaire avec toi.",
            "Ein Gewinnschein! Bitte sehr, bis auf den letzten Zlito. War mir ein Vergnügen.",
            "¡Un boleto ganador! Aquí tienes, hasta el último zlito. Un placer hacer negocios contigo.",
            "Una ricevuta vincente! Ecco qua, fino all'ultimo zlito. È un piacere fare affari con te.",
            "Um talão vencedor! Aqui tens, até ao último zlito. Foi um prazer fazer negócio contigo.",
        },
        new[]
        {
            "Bad luck, rabbit. The house keeps your stake -- it always does, in the end.",
            "Pas de chance, lapin. La maison garde ta mise -- elle finit toujours par la garder.",
            "Pech gehabt, Hase. Das Haus behält deinen Einsatz -- am Ende tut es das immer.",
            "Mala suerte, conejo. La casa se queda tu apuesta... al final, siempre se la queda.",
            "Sfortuna, coniglio. Il banco si tiene la tua puntata... alla fine, se la tiene sempre.",
            "Azar, coelho. A casa fica com a tua aposta -- no fim, fica sempre.",
        },
        new[]
        {
            "The rabbit who beat Bruno! You cost half this room a fortune. Nobody will bet against you now.",
            "Le lapin qui a battu Bruno ! Tu as coûté une fortune à la moitié de la salle. Plus personne ne pariera contre toi.",
            "Der Hase, der Bruno geschlagen hat! Du hast den halben Saal ein Vermögen gekostet. Keiner wettet mehr gegen dich.",
            "¡El conejo que venció a Bruno! Le has costado una fortuna a media sala. Ya nadie apostará contra ti.",
            "Il coniglio che ha battuto Bruno! Sei costato una fortuna a mezza sala. Ormai nessuno scommetterà più contro di te.",
            "O coelho que venceu o Bruno! Custaste uma fortuna a meia sala. Já ninguém aposta contra ti.",
        },
        // (his offer after one bout lost, two, three, four and more: the odds moved)
        new[]
        {
            "Back for more, rabbit? After last time, Bruno's down to one to two. You're four to one now.",
            "Tu en redemandes, lapin ? Après la dernière fois, Bruno est tombé à un contre deux. Toi, tu es à quatre contre un maintenant.",
            "Noch nicht genug, Hase? Nach dem letzten Mal steht Bruno nur noch eins zu zwei. Du stehst jetzt vier zu eins.",
            "¿Vuelves a por más, conejo? Después de la última vez, Bruno ha bajado a uno a dos. Tú estás ahora a cuatro a uno.",
            "Torni per un'altra dose, coniglio? Dopo l'ultima volta, Bruno è sceso a uno a due. Tu ora sei a quattro a uno.",
            "Voltaste para mais, coelho? Depois da última vez, o Bruno desceu para um para dois. Tu estás agora a quatro para um.",
        },
        new[]
        {
            "Twice on the canvas, rabbit... Bruno's one to three now. You? Five to one.",
            "Deux fois au tapis, lapin... Bruno est à un contre trois maintenant. Toi ? Cinq contre un.",
            "Zweimal auf den Brettern, Hase... Bruno steht jetzt eins zu drei. Du? Fünf zu eins.",
            "Dos veces en la lona, conejo... Bruno está ahora a uno a tres. ¿Tú? Cinco a uno.",
            "Due volte al tappeto, coniglio... Bruno ora è a uno a tre. Tu? Cinque a uno.",
            "Duas vezes no tapete, coelho... O Bruno está agora a um para três. Tu? Cinco para um.",
        },
        new[]
        {
            "Three times beaten! Bruno's one to four, and I'll give you seven to one.",
            "Battu trois fois ! Bruno est à un contre quatre, et toi, je te donne à sept contre un.",
            "Dreimal geschlagen! Bruno steht eins zu vier, und dir gebe ich sieben zu eins.",
            "¡Tres veces derrotado! Bruno está a uno a cuatro, y a ti te doy siete a uno.",
            "Battuto tre volte! Bruno è a uno a quattro, e a te do sette a uno.",
            "Três vezes derrotado! O Bruno está a um para quatro, e a ti dou-te sete para um.",
        },
        new[]
        {
            "Nobody bets on you any more, rabbit. Ten to one on you. Bruno? One to five -- hardly worth the bother.",
            "Plus personne ne parie sur toi, lapin. Dix contre un sur toi. Bruno ? Un contre cinq -- ça ne vaut presque pas la peine.",
            "Keiner wettet mehr auf dich, Hase. Zehn zu eins auf dich. Bruno? Eins zu fünf -- kaum der Mühe wert.",
            "Ya nadie apuesta por ti, conejo. Diez a uno por ti. ¿Bruno? Uno a cinco... apenas vale la pena.",
            "Nessuno punta più su di te, coniglio. Dieci a uno su di te. Bruno? Uno a cinque... quasi non ne vale la pena.",
            "Já ninguém aposta em ti, coelho. Dez para um em ti. O Bruno? Um para cinco -- quase não vale a pena.",
        },
        new[]
        {
            "Another rematch? Nobody bets against you any more, rabbit. You're one to four. Bruno? Four to one.",
            "Encore une revanche ? Plus personne ne parie contre toi, lapin. Tu es à un contre quatre. Bruno ? Quatre contre un.",
            "Noch eine Revanche? Keiner wettet mehr gegen dich, Hase. Du stehst eins zu vier. Bruno? Vier zu eins.",
            "¿Otra revancha? Ya nadie apuesta contra ti, conejo. Tú estás a uno a cuatro. ¿Bruno? Cuatro a uno.",
            "Un'altra rivincita? Nessuno scommette più contro di te, coniglio. Tu sei a uno a quattro. Bruno? Quattro a uno.",
            "Outra desforra? Já ninguém aposta contra ti, coelho. Estás a um para quatro. O Bruno? Quatro para um.",
        },
        new[]
        {
            "A rematch? You've got Bruno's measure, rabbit. You're one to three, Bruno three to one.",
            "Une revanche ? Tu as trouvé la faille de Bruno, lapin. Tu es à un contre trois, Bruno à trois contre un.",
            "Eine Revanche? Du hast Bruno durchschaut, Hase. Du stehst eins zu drei, Bruno drei zu eins.",
            "¿Una revancha? Le tienes tomada la medida a Bruno, conejo. Tú estás a uno a tres, Bruno a tres a uno.",
            "Una rivincita? Hai preso le misure a Bruno, coniglio. Tu sei a uno a tre, Bruno a tre a uno.",
            "Uma desforra? Já tens o Bruno estudado, coelho. Estás a um para três, o Bruno a três para um.",
        },
        new[]
        {
            "A rematch! You're the favourite now: one to two on you, two to one on Bruno.",
            "Une revanche ! C'est toi le favori maintenant : un contre deux sur toi, deux contre un sur Bruno.",
            "Eine Revanche! Jetzt bist du der Favorit: eins zu zwei auf dich, zwei zu eins auf Bruno.",
            "¡Una revancha! Ahora el favorito eres tú: uno a dos por ti, dos a uno por Bruno.",
            "Una rivincita! Ora il favorito sei tu: uno a due su di te, due a uno su Bruno.",
            "Uma desforra! Agora o favorito és tu: um para dois em ti, dois para um no Bruno.",
        },
        new[]
        {
            "A rematch, and nothing in it: evens on you, evens on Bruno.",
            "Une revanche, et rien ne vous sépare : à égalité sur toi, à égalité sur Bruno.",
            "Eine Revanche, und völlig offen: eins zu eins auf dich, eins zu eins auf Bruno.",
            "Una revancha, y muy igualada: a la par por ti, a la par por Bruno.",
            "Una rivincita, e tutto aperto: alla pari su di te, alla pari su Bruno.",
            "Uma desforra, e tudo em aberto: um para um em ti, um para um no Bruno.",
        },
        new[]
        {
            "Bruno's got his pride back, so he's the favourite again: one to two on Bruno, two to one on you.",
            "Bruno a retrouvé sa fierté, alors il redevient le favori : un contre deux sur Bruno, deux contre un sur toi.",
            "Bruno hat seinen Stolz zurück, also ist er wieder Favorit: eins zu zwei auf Bruno, zwei zu eins auf dich.",
            "Bruno ha recuperado el orgullo, así que vuelve a ser el favorito: uno a dos por Bruno, dos a uno por ti.",
            "Bruno ha ritrovato l'orgoglio, quindi è di nuovo il favorito: uno a due su Bruno, due a uno su di te.",
            "O Bruno recuperou o orgulho, por isso volta a ser o favorito: um para dois no Bruno, dois para um em ti.",
        },
        new[]
        {
            "Bruno's on form, rabbit. He's one to three. I'll give you three to one.",
            "Bruno est en forme, lapin. Il est à un contre trois. Toi, je te donne à trois contre un.",
            "Bruno ist in Form, Hase. Er steht eins zu drei. Dir gebe ich drei zu eins.",
            "Bruno está en forma, conejo. Él está a uno a tres. A ti te doy tres a uno.",
            "Bruno è in forma, coniglio. Lui è a uno a tre. A te do tre a uno.",
            "O Bruno está em forma, coelho. Ele está a um para três. A ti dou-te três para um.",
        },
        new[]
        {
            "Bruno's flattened you time and again. He's one to four now. Four to one on you -- if you've still got it in you.",
            "Bruno t'a mis au tapis encore et encore. Il est à un contre quatre maintenant. Quatre contre un sur toi -- si tu en as encore dans le ventre.",
            "Bruno hat dich immer wieder auf die Bretter geschickt. Er steht jetzt eins zu vier. Vier zu eins auf dich -- falls du es noch draufhast.",
            "Bruno te ha tumbado una y otra vez. Ahora está a uno a cuatro. Cuatro a uno por ti... si todavía te quedan fuerzas.",
            "Bruno ti ha mandato al tappeto più e più volte. Ora è a uno a quattro. Quattro a uno su di te... se hai ancora la forza.",
            "O Bruno já te deitou ao tapete vezes sem conta. Agora está a um para quatro. Quatro para um em ti -- se ainda tiveres força.",
        },
        new[]
        {
            "Fancy another go at Bruno? The boss upstairs is after a rematch. If you take it, come and see me before you climb in -- I'll give you the odds.",
            "Envie de retenter ta chance contre Bruno ? Le patron, là-haut, cherche une revanche. Si tu acceptes, passe me voir avant de monter sur le ring -- je te donnerai la cote.",
            "Lust auf noch eine Runde gegen Bruno? Der Boss oben will eine Revanche. Wenn du annimmst, komm zu mir, bevor du in den Ring steigst -- ich sag dir die Quoten.",
            "¿Te apetece otro combate con Bruno? El jefe de arriba busca una revancha. Si aceptas, ven a verme antes de subir al ring: te diré cómo están las apuestas.",
            "Ti va un'altra sfida con Bruno? Il capo di sopra cerca una rivincita. Se accetti, passa da me prima di salire sul ring: ti dirò le quote.",
            "Apetece-te outra luta com o Bruno? O patrão lá de cima quer uma desforra. Se aceitares, vem ter comigo antes de subires ao ringue -- digo-te como estão as apostas.",
        },
    };

    // the bookie's lines' first text id on Otringal's bank (installed with the grid's, before the people are given their scripts)
    private static int bookieFirst = -1;
    private static int BookieSay(BookieLine line) => bookieFirst + (int)line;
    private static void BookieTextsInstall(string gameDirectory, List<string> log) =>
        bookieFirst = AddIslandTexts(gameDirectory, RaceTrackIsland.Otringal.IslandByte, BookieLines, log, "the Casino's bookmaker");

    // The bookie on the Casino's floor (before the story's scenes are saved: the ring's copy is made from them)
    private static void CasinoBookie(IslandBeatsA b)
    {
        if (bookieFirst < 0 || !b.Store.SceneExists(CasinoScene)) { b.Log.Add("the Casino's bookmaker left out: no lines or no Casino"); return; }
        b.Edit(CasinoScene, $"the Casino's bookmaker (the jackpot room's host, entity {JackpotHostEntity}): bets on Golum's bout, for Twinsen or against him", model =>
        {
            var a = SceneOps.BlankActor(SceneGame.Lba2, BookieX, CasinoRing.Floor, BookieZ, JackpotHostEntity);
            a.Body = 0; a.Anim = 0; a.Beta = BookieBeta;
            // (solid, as the game's people: Twinsen stops at him -- CHECK_OBJ_COL, CHECK_BRICK_COL, OBJ_FALLABLE; the farm's people were 0x1000 and
            // walked through, the user, 2026-12-11)
            a.Flags = 0x0803; a.Armor = 51; a.LifePoints = -1; a.Move = 3;
            var index = model.Actors.Count;
            var add = IslandBeatsA.Add(model, a, Talker("0 <= chapter()", BookieTalk(), BookieReach, BookieRecord()));
            return scripts =>
            {
                add(scripts);
                scripts.SetText(index, ScriptKind.Track, "label(0);\nanim(0);\nstop();\n");
            };
        });
    }

    // (every frame: the bout's result -- or a rematch's -- turns a bet down into a won or a lost one)
    private static string BookieRecord() => $@"    if ({GridBoxWon} == var_game({QGrid}))
    {{
        if ({BetOnTwinsen} == var_game({QBet}))
        {{
            set_var_game({QBet}, {BetWonTwinsen});
        }}
        else if ({BetOnBruno} == var_game({QBet}))
        {{
            set_var_game({QBet}, {BetLost});
        }}
    }}
    if ({GridBoxLost} == var_game({QGrid}))
    {{
        if ({BetOnBruno} == var_game({QBet}))
        {{
            set_var_game({QBet}, {BetWonBruno});
        }}
        else if ({BetOnTwinsen} == var_game({QBet}))
        {{
            set_var_game({QBet}, {BetLost});
        }}
    }}
    if ({GridBoxWon} == var_game({QRematch}))
    {{
        if ({BetOnTwinsen} == var_game({QBet}))
        {{
            set_var_game({QBet}, {BetWonTwinsen});
        }}
        else if ({BetOnBruno} == var_game({QBet}))
        {{
            set_var_game({QBet}, {BetLost});
        }}
    }}
    if ({GridBoxLost} == var_game({QRematch}))
    {{
        if ({BetOnBruno} == var_game({QBet}))
        {{
            set_var_game({QBet}, {BetWonBruno});
        }}
        else if ({BetOnTwinsen} == var_game({QBet}))
        {{
            set_var_game({QBet}, {BetLost});
        }}
    }}
";

    // (Action by him: a won bet paid, a lost one told, a bet down reminded; the bout paid for, his offer; otherwise no bout on, or won)
    private static string BookieTalk() => $@"            if ({BetWonTwinsen} == var_game({QBet}) || {BetWonBruno} == var_game({QBet}))
            {{
                message({BookieSay(BookieLine.PaidOut)});
{BookiePay(BetWonTwinsen, OddsTwinsen)}{BookiePay(BetWonBruno, OddsBruno)}                set_var_game({QBet}, {BetNone});
                set_var_game({QBetStake}, 0);
            }}
            else if ({BetLost} == var_game({QBet}))
            {{
                message({BookieSay(BookieLine.LostBet)});
                set_var_game({QBet}, {BetNone});
                set_var_game({QBetStake}, 0);
            }}
            else if ({BetOnTwinsen} == var_game({QBet}) || {BetOnBruno} == var_game({QBet}))
            {{
                message({BookieSay(BookieLine.BetDown)});
            }}
            else if ({GridBoxPaid} == var_game({QGrid}) || {GridBoxPaid} == var_game({QRematch}))
            {{
                if ({GridBoxPaid} == var_game({QGrid}))
                {{
{BookieOffer(QBoutsLost, OfferAtOdds, 0)}                }}
                else
                {{
{BookieOffer(QRematchForm, RematchAtOdds, RematchOdds)}                }}
                add_choice({BookieSay(BookieLine.TwinsenOnMe)});
                add_choice({BookieSay(BookieLine.TwinsenOnBruno)});
                add_choice({BookieSay(BookieLine.TwinsenNoBet)});
                ask_choice({BookieSay(BookieLine.Ask)});
                if ({BookieSay(BookieLine.TwinsenOnMe)} == choice())
                {{
{BookieStake(BetOnTwinsen, BookieLine.TakenTwinsen)}                }}
                else if ({BookieSay(BookieLine.TwinsenOnBruno)} == choice())
                {{
{BookieStake(BetOnBruno, BookieLine.TakenBruno)}                }}
                else
                {{
                    message({BookieSay(BookieLine.NoBet)});
                }}
            }}
            else if ({GridLiftTold} <= var_game({QGrid}) && {OtringalChapter} == chapter())
            {{
                message({BookieSay(BookieLine.RematchHint)});
            }}
            else if ({GridBoxWon} <= var_game({QGrid}))
            {{
                message({BookieSay(BookieLine.After)});
            }}
            else
            {{
                message({BookieSay(BookieLine.Idle)});
            }}";

    // (his offer by the bouts lost -- or, a rematch's, by Twinsen's form: its line, and the odds' step it's taken at, from `first` on)
    private static string BookieOffer(int by, BookieLine[] lines, int first)
    {
        const string In = "                    ";
        var s = new System.Text.StringBuilder();
        for (var t = 0; t < lines.Length; t++)
        {
            var last = t == lines.Length - 1;
            s.Append(t == 0 ? $"{In}if ({t} == var_game({by}))\n" : last ? $"{In}else\n" : $"{In}else if ({t} == var_game({by}))\n");
            s.Append($"{In}{{\n{In}    message({BookieSay(lines[t])});\n{In}    set_var_game({QBetOdds}, {first + t});\n{In}}}\n");
        }
        return s.ToString();
    }

    // (a won bet's pay, by the odds' step it was taken at and its stake: the add's operand a constant)
    internal static int BookieReturn(int stake, (int A, int B) odds) => stake + stake * odds.A / odds.B;
    private static string BookiePay(int won, (int A, int B)[] odds)
    {
        var s = new System.Text.StringBuilder();
        s.Append($"                if ({won} == var_game({QBet}))\n                {{\n");
        for (var t = 0; t < odds.Length; t++)
        {
            s.Append($"                    if ({t} == var_game({QBetOdds}))\n                    {{\n");
            foreach (var stake in BookieStakes)
                s.Append($"                        if ({stake} == var_game({QBetStake}))\n                        {{\n                            add_gold_pieces({BookieReturn(stake, odds[t])});\n                        }}\n");
            s.Append("                    }\n");
        }
        s.Append("                }\n");
        return s.ToString();
    }

    // (the stake asked for, on a side: taken if his purse holds it)
    private static string BookieStake(int side, BookieLine taken)
    {
        var lines = new[] { BookieLine.Stake50, BookieLine.Stake100, BookieLine.Stake250, BookieLine.Stake500, BookieLine.Stake1000 };
        const string In = "                    ";
        var s = new System.Text.StringBuilder();
        foreach (var line in lines) s.Append($"{In}add_choice({BookieSay(line)});\n");
        s.Append($"{In}add_choice({BookieSay(BookieLine.TwinsenNeverMind)});\n");
        s.Append($"{In}ask_choice({BookieSay(BookieLine.HowMuch)});\n");
        for (var i = 0; i < lines.Length; i++)
        {
            var stake = BookieStakes[i];
            s.Append($@"{In}{(i == 0 ? "" : "else ")}if ({BookieSay(lines[i])} == choice())
{In}{{
{In}    if ({stake} <= nb_gold_pieces())
{In}    {{
{In}        give_gold_pieces({stake});
{In}        set_var_game({QBetStake}, {stake});
{In}        set_var_game({QBet}, {side});
{In}        message({BookieSay(taken)});
{In}    }}
{In}    else
{In}    {{
{In}        message({BookieSay(BookieLine.Short)});
{In}    }}
{In}}}
");
        }
        s.Append($"{In}else\n{In}{{\n{In}    message({BookieSay(BookieLine.NoBet)});\n{In}}}\n");
        return s.ToString();
    }
}
