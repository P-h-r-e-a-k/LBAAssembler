using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.SkatePark;

namespace LBAAssembler.Terrain;

// The Wannies' mine skate park's people, each with a word for Twinsen (SkatePark.ParkPeople puts them in the park's two scenes and lists
// them, Talkers; every character answers Action): the coach on the lift landing -- his list of goals (the skate engine's, RACESKATE.CPP
// skate_goals=: game variable ParkPeople.GoalVar), the first given as he first speaks, then a word on the one going, and his thanks once
// all are done; the skaters as they ride past, near (a tip each on the board's tricks, the keys by the game's own names for them -- its
// keyboard menu's: Use weapon, Behavior action, Talk/Search, Sidestep); the people watching (the park's lore, and the goals' places
// hinted at across them -- the lava flown over, the cart track up on the rim -- never by the coach himself). Their lines are Wannies
// Island's (its text file: the park's scenes are island 6's). The park's story hookup is chapter 9's, outside chapters 0-7: logged only.
internal static partial class RaceTrackStory
{
    internal enum SkateLine
    {
        CoachHello, CoachGoal1, CoachGoal2, CoachGoal3, CoachGoal4, CoachGoal5, CoachGoal6, CoachGoal7, CoachGoal8, CoachGoal9, CoachGoal10, CoachDone,
        PlazaSkater, RailSkater, LedgeSkater, PitSkater, BowlSkater, VertSkater,
        TempleWatcher, LandingWatcher, MoatWatcher, SodaWatcher, DeckWatcher, VertWatcher, VertCheer, BowlWatcher,
    }
    internal static readonly string[][] SkateLines =
    {
        new[]
        {
            "So you're the one with the flying board. I used to dig this mine; now I coach it. Do my list and you'll ride like a Wannie. First: land a combo worth 500 points.",
            "Alors c'est toi, celui à la planche volante. Avant je creusais cette mine ; maintenant j'y suis entraîneur. Fais ma liste et tu rouleras comme un Wannie. D'abord : un combo de 500 points.",
            "Du bist also der mit dem fliegenden Brett. Früher habe ich in dieser Mine gegraben, jetzt bin ich hier Trainer. Schaff meine Liste, und du fährst wie ein Wannie. Zuerst: eine Kombo mit 500 Punkten.",
            "Así que tú eres el de la tabla voladora. Antes cavaba en esta mina; ahora soy el entrenador. Completa mi lista y patinarás como un Wannie. Primero: un combo de 500 puntos.",
            "Allora sei tu quello con la tavola volante. Una volta scavavo in questa miniera; adesso ci faccio l'allenatore. Completa la mia lista e andrai come un Wannie. Per prima cosa: una combo da 500 punti.",
            "Então és tu o da prancha voadora. Eu cavava nesta mina; agora sou o treinador. Cumpre a minha lista e vais andar como um Wannie. Primeiro: um combo de 500 pontos.",
        },
        new[]
        {
            "A combo worth 500 points. Pop, flip, grab, and chain them before you touch down: every trick adds to the score, and to the multiplier.",
            "Un combo de 500 points. Saute, fais tourner la planche, attrape-la, enchaîne avant de toucher le sol : chaque figure ajoute des points, et augmente le multiplicateur.",
            "Eine Kombo mit 500 Punkten. Abspringen, Brett drehen, greifen, und alles verketten, bevor du landest: Jeder Trick bringt Punkte und erhöht den Multiplikator.",
            "Un combo de 500 puntos. Salta, gira la tabla, agárrala y encadénalo todo antes de tocar el suelo: cada truco suma puntos y sube el multiplicador.",
            "Una combo da 500 punti. Salta, fai girare la tavola, afferrala, e concatena tutto prima di toccare terra: ogni trick aggiunge punti, e aumenta il moltiplicatore.",
            "Um combo de 500 pontos. Salta, roda a prancha, agarra-a e encadeia tudo antes de tocares no chão: cada truque soma pontos e sobe o multiplicador.",
        },
        new[]
        {
            "Grind a rail for a second and a half. Hold Sidestep as you reach it, then keep your balance with left and right.",
            "Glisse sur une rampe pendant une seconde et demie. Maintiens Esquive en arrivant dessus, puis garde l'équilibre avec gauche et droite.",
            "Grinde eine Stange anderthalb Sekunden lang. Halte Ausweichen, wenn du sie erreichst, und halte dann mit links und rechts das Gleichgewicht.",
            "Desliza por una barandilla durante segundo y medio. Mantén Esquivar al llegar a ella y guarda el equilibrio con izquierda y derecha.",
            "Fai un grind su un corrimano per un secondo e mezzo. Tieni premuto Scansare quando ci arrivi, poi tieni l'equilibrio con sinistra e destra.",
            "Desliza num corrimão durante segundo e meio. Mantém Esquivar ao chegar a ele e equilibra-te com esquerda e direita.",
        },
        new[]
        {
            "Jump the lava: off one side, over it, and down on the other, all in one air. Find something that throws you high.",
            "Saute par-dessus la lave : d'un bord, au-dessus, et de l'autre côté, d'un seul saut. Trouve quelque chose qui te lance haut.",
            "Spring über die Lava: von einer Seite rüber und auf der anderen runter, in einem Sprung. Such dir etwas, das dich hoch wirft.",
            "Salta la lava: desde un lado, por encima, y al otro lado, todo en un solo salto. Busca algo que te lance alto.",
            "Salta la lava: da un lato, sopra, e giù dall'altro, tutto in un solo salto. Trova qualcosa che ti lanci in alto.",
            "Salta a lava: de um lado, por cima, e para o outro, tudo num só salto. Procura algo que te atire alto.",
        },
        new[]
        {
            "Hold a manual for three seconds. Sidestep with forward on flat ground, then keep it balanced with forward and back.",
            "Tiens un manual pendant trois secondes. Esquive avec avant sur un sol plat, puis garde l'équilibre avec avant et arrière.",
            "Halte einen Manual drei Sekunden lang. Ausweichen mit vorwärts auf flachem Boden, dann mit vorwärts und rückwärts ausbalancieren.",
            "Aguanta un manual durante tres segundos. Esquivar con adelante en suelo llano, y luego equilíbralo con adelante y atrás.",
            "Tieni un manual per tre secondi. Scansare con avanti su terreno piano, poi tienilo in equilibrio con avanti e indietro.",
            "Aguenta um manual durante três segundos. Esquivar com frente em chão plano, e depois equilibra-o com frente e trás.",
        },
        new[]
        {
            "A metre and a half of air off the vert. Pump the walls on the way: crouch across the flat, and stand up through the curve. Then stand up once more just as you leave the coping, and it throws you.",
            "Un mètre et demi de hauteur au-dessus du vert. Pompe dans les courbes : accroupis-toi sur le plat, et relève-toi dans la courbe. Puis relève-toi encore juste en quittant le rebord, et il te lance.",
            "Anderthalb Meter Luft über der Vert-Rampe. Pump an den Wänden: Geh im Flachen in die Hocke und steh in der Rundung auf. Dann steh noch einmal auf, genau wenn du die Kante verlässt, und sie wirft dich.",
            "Metro y medio de aire sobre la rampa vertical. Bombea en las paredes: agáchate en el llano y levántate en la curva. Luego levántate otra vez justo al dejar el borde, y te lanza.",
            "Un metro e mezzo d'aria sulla rampa verticale. Pompa sulle pareti: accovacciati sul piano e rialzati nella curva. Poi rialzati ancora proprio mentre lasci il bordo, e ti lancia.",
            "Metro e meio de ar acima da rampa vertical. Bombeia nas paredes: agacha-te no plano e levanta-te na curva. Depois levanta-te outra vez mesmo ao deixar a borda, e ela atira-te.",
        },
        new[]
        {
            "Grind the old cart track for four seconds. The miners laid it along the rim, and the rim's a long way up.",
            "Glisse sur la vieille voie des wagonnets pendant quatre secondes. Les mineurs l'ont posée le long du bord, et le bord est haut.",
            "Grinde vier Sekunden lang über die alten Lorenschienen. Die Bergleute haben sie am Rand verlegt, und der Rand ist hoch oben.",
            "Desliza por la vieja vía de las vagonetas durante cuatro segundos. Los mineros la tendieron por el borde, y el borde está muy alto.",
            "Fai un grind sui vecchi binari dei carrelli per quattro secondi. I minatori li hanno posati lungo il bordo, e il bordo è molto in alto.",
            "Desliza nos velhos carris das vagonetas durante quatro segundos. Os mineiros assentaram-nos ao longo da borda, e a borda é bem alta.",
        },
        new[]
        {
            "An Invert. Roll up the vert slowly, and as you reach the coping, hold Talk/Search with forward.",
            "Un Invert. Monte le vert lentement, et en arrivant au rebord, maintiens Dialogue/Fouille avec avant.",
            "Ein Invert. Fahr langsam die Vert-Rampe hoch, und an der Kante halte Dialog/Suchen mit vorwärts.",
            "Un Invert. Sube la rampa vertical despacio y, al llegar al borde, mantén Diálogo/Búsqueda con adelante.",
            "Un Invert. Sali piano sulla rampa verticale e, arrivato al bordo, tieni premuto Dialogo/Scavo con avanti.",
            "Um Invert. Sobe a rampa vertical devagar e, ao chegar à borda, mantém Diálogo/Procura com frente.",
        },
        new[]
        {
            "Six tricks in one combo. A revert or a manual keeps a line alive between walls.",
            "Six figures en un seul combo. Un revert ou un manual garde l'enchaînement en vie entre deux murs.",
            "Sechs Tricks in einer Kombo. Ein Revert oder ein Manual hält die Linie zwischen zwei Wänden am Leben.",
            "Seis trucos en un solo combo. Un revert o un manual mantienen viva la línea entre paredes.",
            "Sei trick in una sola combo. Un revert o un manual tengono viva la linea tra una parete e l'altra.",
            "Seis truques num só combo. Um revert ou um manual mantêm a linha viva entre paredes.",
        },
        new[]
        {
            "A combo worth 10,000 points. Long lines, big spins, no bails. Make the whole Pit one combo.",
            "Un combo de 10 000 points. De longues lignes, de grandes rotations, pas de chute. Fais de toute la Fosse un seul combo.",
            "Eine Kombo mit 10.000 Punkten. Lange Linien, große Drehungen, kein Sturz. Mach die ganze Grube zu einer Kombo.",
            "Un combo de 10.000 puntos. Líneas largas, giros grandes, sin caídas. Haz de todo el Foso un solo combo.",
            "Una combo da 10.000 punti. Linee lunghe, grandi rotazioni, nessuna caduta. Fai di tutta la Fossa una sola combo.",
            "Um combo de 10.000 pontos. Linhas longas, grandes rotações, sem quedas. Faz do Fosso inteiro um só combo.",
        },
        new[]
        {
            "The last one: the McTwist. Off the vert, spin a backside 540 holding a mute grab. Land that and I've nothing left to teach you.",
            "Le dernier : le McTwist. Au-dessus du vert, un 540 backside en tenant un mute grab. Réussis ça et je n'aurai plus rien à t'apprendre.",
            "Die letzte: der McTwist. Über der Vert-Rampe ein Backside 540 mit Mute Grab. Steh das, und ich kann dir nichts mehr beibringen.",
            "El último: el McTwist. Sobre la rampa vertical, un 540 backside con un mute grab. Clava eso y no tendré nada más que enseñarte.",
            "L'ultimo: il McTwist. Sulla rampa verticale, un 540 backside tenendo un mute grab. Chiudilo e non avrò più niente da insegnarti.",
            "O último: o McTwist. Acima da rampa vertical, um 540 backside com um mute grab. Acerta isso e não terei mais nada para te ensinar.",
        },
        new[]
        {
            "That's my whole list, done. Nobody's managed that since the mine closed. The Pit's yours.",
            "Toute ma liste, terminée. Personne n'avait réussi ça depuis la fermeture de la mine. La Fosse est à toi.",
            "Meine ganze Liste, geschafft. Das hat seit der Schließung der Mine keiner mehr hingekriegt. Die Grube gehört dir.",
            "Toda mi lista, completada. Nadie lo había logrado desde que cerró la mina. El Foso es tuyo.",
            "Tutta la mia lista, completata. Nessuno ci era riuscito da quando hanno chiuso la miniera. La Fossa è tua.",
            "A minha lista toda, cumprida. Ninguém o tinha conseguido desde que a mina fechou. O Fosso é teu.",
        },
        new[]
        {
            "Hold Behavior action to crouch, and let it go to pop an ollie. The longer you crouch, the higher you go.",
            "Maintiens Action du Comportement pour t'accroupir, et relâche pour faire un ollie. Plus tu restes accroupi, plus tu montes.",
            "Halte Verhaltensauswahl, um in die Hocke zu gehen, und lass los für einen Ollie. Je länger du hockst, desto höher springst du.",
            "Mantén Acción del comportamiento para agacharte y suéltala para hacer un ollie. Cuanto más te agachas, más alto subes.",
            "Tieni premuto Azione Comportamento per accovacciarti e rilascia per un ollie. Più resti accovacciato, più in alto vai.",
            "Mantém Ação do Comportamento para te agachares e larga para fazer um ollie. Quanto mais te agachas, mais alto sobes.",
        },
        new[]
        {
            "Hold Sidestep as you reach a rail and you lock on. Lean with left and right, or you'll be eating concrete.",
            "Maintiens Esquive en arrivant sur une rampe et tu t'accroches. Penche-toi avec gauche et droite, sinon tu vas manger du béton.",
            "Halte Ausweichen, wenn du eine Stange erreichst, und du rastest ein. Gleich mit links und rechts aus, sonst küsst du den Beton.",
            "Mantén Esquivar al llegar a una barandilla y te enganchas. Inclínate con izquierda y derecha, o acabarás comiendo hormigón.",
            "Tieni premuto Scansare quando arrivi a un corrimano e ti agganci. Bilanciati con sinistra e destra, o finirai a mangiare cemento.",
            "Mantém Esquivar ao chegar a um corrimão e prendes-te a ele. Inclina-te com esquerda e direita, ou vais comer betão.",
        },
        new[]
        {
            "Use weapon with a direction flicks the board off your feet. Tap it and it comes back round to you. Hold it, and let go just as the board comes flat: that's your own catch, and it pays more. Let go too soon and you land on whatever's under you.",
            "Utilisation arme avec une direction fait partir la planche sous tes pieds. Un petit coup et elle revient toute seule. Maintiens, et relâche juste quand la planche revient à plat : là, c'est toi qui la rattrapes, et ça rapporte plus. Relâche trop tôt et tu atterris sur ce qu'il y a sous toi.",
            "Waffengebrauch mit einer Richtung flippt das Brett von deinen Füßen. Tipp es an, und es kommt von selbst zurück. Halte es, und lass los, genau wenn das Brett wieder flach liegt: Das ist dein eigener Catch, und der bringt mehr. Lässt du zu früh los, landest du auf dem, was gerade unter dir ist.",
            "Usar arma con una dirección hace saltar la tabla de tus pies. Un toque y vuelve sola. Mantenla, y suelta justo cuando la tabla vuelva a estar plana: esa la atrapas tú, y vale más. Suelta demasiado pronto y aterrizas sobre lo que tengas debajo.",
            "Utilizzazione arma con una direzione fa partire la tavola da sotto i piedi. Un colpetto e torna da sola. Tienila premuta, e rilascia proprio quando la tavola torna piatta: quella presa è tua, e rende di più. Rilascia troppo presto e atterri su quello che hai sotto.",
            "Utilizar arma com uma direção faz a prancha saltar-te dos pés. Um toque e ela volta sozinha. Mantém, e larga mesmo quando a prancha voltar a ficar plana: essa apanhas tu, e rende mais. Larga cedo demais e aterras no que estiver por baixo de ti.",
        },
        new[]
        {
            "Press Sidestep just before you land back on a wall. That's a revert: your combo keeps going to the next wall.",
            "Appuie sur Esquive juste avant de retomber sur un mur. C'est un revert : ton combo continue jusqu'au mur suivant.",
            "Drück Ausweichen kurz bevor du wieder auf einer Wand landest. Das ist ein Revert: Deine Kombo läuft bis zur nächsten Wand weiter.",
            "Pulsa Esquivar justo antes de volver a caer en una pared. Eso es un revert: tu combo sigue hasta la siguiente pared.",
            "Premi Scansare subito prima di riatterrare su una parete. È un revert: la tua combo continua fino alla parete successiva.",
            "Carrega em Esquivar mesmo antes de voltares a cair numa parede. Isso é um revert: o teu combo continua até à parede seguinte.",
        },
        new[]
        {
            "Hold Talk/Search in the air to grab the board; a direction with it picks the grab. The longer you hold it, the more it pays.",
            "Maintiens Dialogue/Fouille en l'air pour attraper la planche ; une direction choisit la prise. Plus tu la tiens, plus ça rapporte.",
            "Halte Dialog/Suchen in der Luft, um das Brett zu greifen; eine Richtung dazu wählt den Grab. Je länger du hältst, desto mehr bringt es.",
            "Mantén Diálogo/Búsqueda en el aire para agarrar la tabla; una dirección elige el agarre. Cuanto más lo aguantes, más puntos.",
            "Tieni premuto Dialogo/Scavo in aria per afferrare la tavola; una direzione sceglie la presa. Più la tieni, più rende.",
            "Mantém Diálogo/Procura no ar para agarrar a prancha; uma direção escolhe a pega. Quanto mais tempo a seguras, mais rende.",
        },
        new[]
        {
            "Spin with left and right in the air. Lean into it while you crouch and the pop throws you round faster. Stop turning before the ground and land with the board straight, forward or backward: land it crooked and it slides out. Steer against the slide and you might save it.",
            "Tourne avec gauche et droite en l'air. Penche-toi dans le sens du tour pendant que tu es accroupi, et l'impulsion te lance plus vite. Arrête de tourner avant le sol et pose la planche droite, en avant ou en arrière : de travers, elle dérape. Braque contre la glissade et tu peux la rattraper.",
            "Dreh dich in der Luft mit links und rechts. Lehn dich schon in der Hocke hinein, dann wirft dich der Absprung schneller herum. Hör vor dem Boden auf zu drehen und lande mit geradem Brett, vorwärts oder rückwärts: Schief gelandet rutscht es weg. Lenk gegen das Rutschen, dann rettest du es vielleicht.",
            "Gira con izquierda y derecha en el aire. Inclínate hacia el giro mientras estás agachado y el salto te lanza más rápido. Deja de girar antes del suelo y aterriza con la tabla recta, hacia delante o hacia atrás: torcida, derrapa. Gira contra el derrape y quizá lo salves.",
            "Gira con sinistra e destra in aria. Piegati nel senso del giro mentre sei accovacciato e lo stacco ti lancia più veloce. Smetti di girare prima del suolo e atterra con la tavola dritta, in avanti o all'indietro: storta, scivola via. Sterza contro la scivolata e forse la salvi.",
            "Roda com esquerda e direita no ar. Inclina-te para o lado da volta enquanto estás agachado e o salto lança-te mais depressa. Para de rodar antes do chão e aterra com a prancha direita, para a frente ou para trás: torta, ela derrapa. Vira contra a derrapagem e talvez a salves.",
        },
        new[]
        {
            "This was the deepest mine on the island once. Then the seam ran out, and the skaters moved in.",
            "C'était la mine la plus profonde de l'île. Puis le filon s'est épuisé, et les skaters se sont installés.",
            "Das war mal die tiefste Mine der Insel. Dann war die Ader erschöpft, und die Skater sind eingezogen.",
            "Esta fue la mina más profunda de la isla. Luego se agotó la veta y llegaron los skaters.",
            "Questa era la miniera più profonda dell'isola. Poi il filone si è esaurito, e sono arrivati gli skater.",
            "Esta foi a mina mais funda da ilha. Depois o filão esgotou-se e os skaters mudaram-se para cá.",
        },
        new[]
        {
            "The coach dug half these tunnels himself. Now he just shouts at skaters. He's good at both.",
            "L'entraîneur a creusé la moitié de ces tunnels lui-même. Maintenant il crie sur les skaters. Il est doué pour les deux.",
            "Der Trainer hat die Hälfte dieser Tunnel selbst gegraben. Jetzt schreit er nur noch Skater an. In beidem ist er gut.",
            "El entrenador cavó él mismo la mitad de estos túneles. Ahora solo grita a los skaters. Se le dan bien las dos cosas.",
            "L'allenatore ha scavato da solo metà di questi tunnel. Adesso urla agli skater e basta. È bravo in tutte e due le cose.",
            "O treinador cavou sozinho metade destes túneis. Agora só grita com os skaters. É bom nas duas coisas.",
        },
        new[]
        {
            "The lava only burns if you stop on it. The good ones don't ride across it. They fly over it.",
            "La lave ne brûle que si tu t'arrêtes dessus. Les bons ne la traversent pas. Ils volent par-dessus.",
            "Die Lava verbrennt dich nur, wenn du auf ihr anhältst. Die Guten fahren nicht durch. Sie fliegen drüber.",
            "La lava solo quema si te paras encima. Los buenos no la cruzan rodando. Vuelan por encima.",
            "La lava brucia solo se ti fermi sopra. I bravi non la attraversano. Ci volano sopra.",
            "A lava só queima se parares em cima dela. Os bons não a atravessam. Voam por cima dela.",
        },
        new[]
        {
            "That machine takes your money and gives you warm soda. It's the most reliable thing in the whole mine.",
            "Cette machine prend ton argent et te donne du soda tiède. C'est la chose la plus fiable de toute la mine.",
            "Der Automat nimmt dein Geld und gibt dir lauwarme Limo. Das Zuverlässigste in der ganzen Mine.",
            "Esa máquina se queda tu dinero y te da refresco caliente. Es lo más fiable de toda la mina.",
            "Quella macchinetta si prende i tuoi soldi e ti dà una bibita tiepida. È la cosa più affidabile di tutta la miniera.",
            "Aquela máquina fica com o teu dinheiro e dá-te refrigerante morno. É a coisa mais fiável da mina inteira.",
        },
        new[]
        {
            "Drop off the Deck onto the Big Wall and it throws you halfway to the ceiling.",
            "Descends de la Plateforme par le Grand Mur et il te renvoie à mi-hauteur du plafond.",
            "Spring vom Deck auf die Große Wand, und sie wirft dich halb bis an die Decke.",
            "Lánzate desde la Plataforma por el Gran Muro y te mandará a medio camino del techo.",
            "Buttati dalla Piattaforma sul Grande Muro e ti lancerà a metà strada dal soffitto.",
            "Atira-te da Plataforma pela Grande Parede e ela atira-te a meio caminho do teto.",
        },
        new[]
        {
            "Ride up the vert slowly and press Talk/Search at the top: a stall. Hold it there and the crowd goes wild.",
            "Monte le vert lentement et appuie sur Dialogue/Fouille en haut : un stall. Tiens-le et la foule s'emballe.",
            "Fahr langsam die Vert-Rampe hoch und drück oben Dialog/Suchen: ein Stall. Halt ihn, und die Menge tobt.",
            "Sube la rampa vertical despacio y pulsa Diálogo/Búsqueda arriba: un stall. Aguántalo y el público se vuelve loco.",
            "Sali piano sulla rampa verticale e premi Dialogo/Scavo in cima: uno stall. Tienilo e la folla impazzisce.",
            "Sobe a rampa vertical devagar e carrega em Diálogo/Procura lá em cima: um stall. Aguenta-o e o público vai à loucura.",
        },
        new[]
        {
            "Higher! Higher! Oh. Sorry, I thought you were skating.",
            "Plus haut ! Plus haut ! Oh. Pardon, je croyais que tu skatais.",
            "Höher! Höher! Oh. Entschuldigung, ich dachte, du fährst gerade.",
            "¡Más alto! ¡Más alto! Oh. Perdona, creía que estabas patinando.",
            "Più in alto! Più in alto! Oh. Scusa, credevo che stessi skatando.",
            "Mais alto! Mais alto! Oh. Desculpa, pensei que estavas a andar de skate.",
        },
        new[]
        {
            "See the old cart track up on the rim? The best skaters grind it from one end to the other.",
            "Tu vois la vieille voie des wagonnets, là-haut sur le bord ? Les meilleurs skaters glissent dessus d'un bout à l'autre.",
            "Siehst du die alten Lorenschienen oben am Rand? Die besten Skater grinden sie von einem Ende zum anderen.",
            "¿Ves la vieja vía de las vagonetas allá arriba, en el borde? Los mejores skaters la recorren deslizando de punta a punta.",
            "Vedi i vecchi binari dei carrelli lassù sul bordo? I migliori skater ci fanno il grind da un capo all'altro.",
            "Vês os velhos carris das vagonetas lá em cima na borda? Os melhores skaters deslizam neles de uma ponta à outra.",
        },
    };

    // The coach: his first word gives the first goal (the variable to 1, the engine's first); then a word on the goal going; all done, his
    // thanks
    private static string CoachTalk(Func<SkateLine, int> say)
    {
        var v = ParkPeople.GoalVar;
        var talk = new System.Text.StringBuilder();
        talk.Append($@"            if (0 == var_game({v}))
            {{
                message({say(SkateLine.CoachHello)});
                set_var_game({v}, 1);
            }}
");
        for (var k = 1; k <= ParkPeople.Goals.Length; k++)
            talk.Append($@"            else if ({k} == var_game({v}))
            {{
                message({say(SkateLine.CoachGoal1 + (k - 1))});
            }}
");
        talk.Append($@"            else
            {{
                message({say(SkateLine.CoachDone)});
            }}");
        return Talker("0 <= chapter()", talk.ToString());
    }

    private static void SkateParkTalk(string gameDirectory, SceneStore store, List<string> log)
    {
        if (ParkPeople.Talkers.Count == 0) { log.Add("the skate park's people: none listed (no park in this build, or it was built in another run) -- no lines"); return; }
        if (ParkPeople.Goals.Length != SkateLine.CoachDone - SkateLine.CoachGoal1) throw new InvalidOperationException("the skate park: the coach has a line for each goal");
        var first = GroupB.AddLines(gameDirectory, WanniesTexts, SkateLines, log, "The skate park's (the coach, the skaters, the people watching)");
        int Say(SkateLine l) => first + (int)l;
        foreach (var group in ParkPeople.Talkers.GroupBy(t => t.Scene))
            GroupB.EditScene(store, group.Key, log, $"the skate park's people, a word each ({string.Join(", ", group.Select(t => t.Who))})", _ => scripts =>
            {
                foreach (var (_, actor, who, reach) in group)
                    scripts.SetText(actor, ScriptKind.Life, who == "Coach" ? CoachTalk(Say)
                        : Talker("0 <= chapter()", $"            message({Say(Enum.Parse<SkateLine>(who))});", reach));
            });
        log.Add("the skate park's story hookup (chapter 9, the Wannies') is outside the story's chapters 0-7: the park is open to ride with the Hoverboard, no part in the story yet");
    }
}
