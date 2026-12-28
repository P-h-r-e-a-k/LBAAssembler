namespace LBAAssembler.Terrain;

// What is said in the Francos' refinery's halls (Terrain/FrancoRefinery; the plan of 2026-12-28): whoever works by a puzzle says how the
// steam runs there, never which wheel to turn; once a hall is passed they have another word for him. A text table of their own, at the end
// of the island's file. Each line in English, French, German, Spanish, Italian, Portuguese.
internal enum RefineryLine
{
    // the Pump Hall's pump man
    PumpCareful, PumpJoints, PumpDry,
    // the Boiler House's stoker and egg mechanic
    StokerSteam, StokerPawl, StokerDone, EggNone, EggCrates,
    // the Cracking Hall's still operator
    StillOrgan, StillCurtain, StillDone,
    // the Blending and Filling Hall's filling hand and blender; Twinsen at the Nose, and who calls down the tube
    HandBelt, HandPlank, BlenderNose, BlenderRung, NoseDrop, NoseNone, NoseHad, FontaineTube,
    // the mess room's two men off shift; the sample store's rack
    MessTea, MessWindow, MessAfter, SampleTags,
    // (the man off shift again, once De La Fontaine has been met)
    MessNap,
    // (Twinsen at the mess room's stove, its coffee into Dottie's flask or a mug: RaceTrackStory.CoffeeStops)
    MessPotFill, MessPotCup,
}

internal static partial class RaceTrackStory
{
    internal static readonly string[][] RefineryLines =
    {
        new[]
        {
            "Careful up here, sir. It's a long way down.",
            "Attention, monsieur. C'est haut, ici.",
            "Vorsicht hier oben, mein Herr. Es geht weit hinunter.",
            "Cuidado aquí arriba, señor. Hay una buena caída.",
            "Attento quassù, signore. È un bel salto fino in fondo.",
            "Cuidado aqui em cima, senhor. É uma grande queda.",
        },
        new[]
        {
            "Three joints leaking, and every wheel up there turns two of them. Whoever plumbed this place was paid by the pipe.",
            "Trois joints qui fuient, et chaque volant là-haut en commande deux. Celui qui a fait cette plomberie était payé au tuyau.",
            "Drei undichte Verbindungen, und jedes Rad da oben bedient zwei davon. Wer hier die Rohre verlegt hat, wurde pro Rohr bezahlt.",
            "Tres juntas con fugas, y cada volante de ahí arriba mueve dos de ellas. Al que hizo esta fontanería le pagaban por tubo.",
            "Tre giunti che perdono, e ogni volante lassù ne comanda due. Chi ha fatto questo impianto era pagato a tubo.",
            "Três juntas a verter, e cada volante lá em cima mexe em duas delas. Quem fez esta canalização era pago ao tubo.",
        },
        new[]
        {
            "Dry as a bone. You've a feel for it, sir.",
            "Sec comme un os. Vous avez le coup de main, monsieur.",
            "Knochentrocken. Sie haben ein Händchen dafür, mein Herr.",
            "Seco como un hueso. Tiene usted buena mano, señor.",
            "Asciutto come un osso. Ha la mano giusta, signore.",
            "Seco como um osso. O senhor tem jeito para isto.",
        },
        new[]
        {
            "Steam does the lifting here. But it can only be in one place at a time.",
            "Ici, c'est la vapeur qui soulève tout. Mais elle ne peut être qu'à un seul endroit à la fois.",
            "Hier macht der Dampf die schwere Arbeit. Aber er kann immer nur an einem Ort sein.",
            "Aquí es el vapor el que levanta el peso. Pero solo puede estar en un sitio a la vez.",
            "Qui è il vapore a sollevare tutto. Ma può stare in un posto solo alla volta.",
            "Aqui é o vapor que levanta tudo. Mas só pode estar num sítio de cada vez.",
        },
        new[]
        {
            "Once you're up, look for the pawl wheel. Hang the lift on its pawl and she stops blowing.",
            "Une fois là-haut, cherche le volant du cliquet. Accroche le monte-charge à son cliquet et elle cesse de souffler.",
            "Wenn du oben bist, such das Rad für die Sperrklinke. Häng den Aufzug an die Klinke, dann hört sie auf zu blasen.",
            "Cuando estés arriba, busca el volante del trinquete. Cuelga el elevador de su trinquete y dejará de soplar.",
            "Quando sei su, cerca il volante del nottolino. Aggancia il montacarichi al nottolino e lei smette di soffiare.",
            "Quando estiveres lá em cima, procura o volante do trinco. Prende o elevador ao trinco e ela deixa de soprar.",
        },
        new[]
        {
            "There she hangs, sweet as you like. Up or down, just give her the word.",
            "La voilà accrochée, un vrai bonheur. Pour monter ou descendre, tu n'as qu'à demander.",
            "Da hängt er, wie es sich gehört. Rauf oder runter, sag ihm nur Bescheid.",
            "Ahí está colgado, que da gusto verlo. Para subir o bajar, solo tienes que pedirlo.",
            "Eccolo lì, appeso che è un piacere. Su o giù, basta chiedere.",
            "Lá está ele pendurado, que é um gosto. Para cima ou para baixo, é só pedires.",
        },
        new[]
        {
            "Farm eggs. Best little cogs on Zeelich. No crate today: hens loose, they tell me.",
            "Des œufs de la ferme. Les meilleurs petits engrenages de Zeelich. Pas de caisse aujourd'hui : les poules se sont échappées, paraît-il.",
            "Eier vom Bauernhof. Die besten kleinen Zahnräder auf Zeelich. Heute keine Kiste: Die Hühner sind los, heißt es.",
            "Huevos de la granja. Los mejores engranajes pequeños de Zeelich. Hoy no hay caja: dicen que las gallinas andan sueltas.",
            "Uova della fattoria. I migliori ingranaggi piccoli di Zeelich. Oggi niente cassa: dicono che le galline sono scappate.",
            "Ovos da quinta. As melhores rodinhas dentadas de Zeelich. Hoje não há caixa: dizem-me que as galinhas andam à solta.",
        },
        new[]
        {
            "Crates are coming again. Somebody sorted those hens out.",
            "Les caisses arrivent de nouveau. Quelqu'un a remis ces poules au pas.",
            "Es kommen wieder Kisten. Jemand hat diese Hühner zur Vernunft gebracht.",
            "Vuelven a llegar cajas. Alguien ha metido en vereda a esas gallinas.",
            "Le casse arrivano di nuovo. Qualcuno ha rimesso in riga quelle galline.",
            "As caixas voltaram a chegar. Alguém pôs aquelas galinhas na ordem.",
        },
        new[]
        {
            "Mind the organ: five pipes, one after another. Walk with the tune, never against it.",
            "Attention à l'orgue : cinq tuyaux, l'un après l'autre. Marche avec la mélodie, jamais contre elle.",
            "Achtung vor der Orgel: fünf Pfeifen, eine nach der anderen. Geh mit der Melodie, nie gegen sie.",
            "Cuidado con el órgano: cinco tubos, uno tras otro. Camina con la melodía, nunca contra ella.",
            "Attento all'organo: cinque canne, una dopo l'altra. Cammina con la melodia, mai contro.",
            "Cuidado com o órgão: cinco tubos, um a seguir ao outro. Caminha com a melodia, nunca contra ela.",
        },
        new[]
        {
            "The curtain? Steam is like a queue, love. Stop the back of it first.",
            "Le rideau ? La vapeur, c'est comme une file d'attente, mon chou. Arrête d'abord ceux de derrière.",
            "Der Vorhang? Dampf ist wie eine Schlange vor dem Laden, mein Lieber. Halt zuerst die Hinteren auf.",
            "¿La cortina? El vapor es como una cola, cielo. Para primero a los de atrás.",
            "La tenda? Il vapore è come una coda, tesoro. Ferma prima chi sta in fondo.",
            "A cortina? O vapor é como uma fila, querido. Para primeiro os de trás.",
        },
        new[]
        {
            "Hark at her: not a whistle. You've a good ear, love.",
            "Écoute-moi ça : pas un sifflement. Tu as l'oreille, mon chou.",
            "Hör sie dir an: kein einziger Pfiff. Du hast ein gutes Ohr, mein Lieber.",
            "Escúchala: ni un silbido. Tienes buen oído, cielo.",
            "Senti che roba: neanche un fischio. Hai orecchio, tesoro.",
            "Ouve só: nem um assobio. Tens bom ouvido, querido.",
        },
        new[]
        {
            "Don't cross while she's running: the drums stop for nobody. And don't just stop her, either. The filler has to breathe somewhere.",
            "Ne traverse pas pendant qu'elle tourne : les fûts ne s'arrêtent pour personne. Et ne l'arrête pas comme ça non plus. La remplisseuse doit bien respirer quelque part.",
            "Geh nicht rüber, solange es läuft: Die Fässer halten für niemanden an. Und halt es auch nicht einfach an. Der Abfüller muss ja irgendwo Luft holen.",
            "No cruces mientras esté en marcha: los bidones no se paran por nadie. Y tampoco la pares sin más. La llenadora tiene que respirar por algún sitio.",
            "Non attraversare mentre gira: i fusti non si fermano per nessuno. E non fermarlo neanche così e basta. La riempitrice deve pur respirare da qualche parte.",
            "Não atravesses com ela a andar: os bidões não param para ninguém. E também não a pares sem mais nem menos. A enchedora tem de respirar por algum lado.",
        },
        new[]
        {
            "I've put a plank over her. Should have done that years ago.",
            "J'ai mis une planche par-dessus. J'aurais dû le faire il y a des années.",
            "Ich habe eine Planke darübergelegt. Das hätte ich schon vor Jahren tun sollen.",
            "Le he puesto un tablón encima. Tendría que haberlo hecho hace años.",
            "Ci ho messo sopra un'asse. Avrei dovuto farlo anni fa.",
            "Pus-lhe uma prancha por cima. Devia ter feito isso há anos.",
        },
        new[]
        {
            "The boss comes down for one thing only: trouble with his blend. That's his Nose. One sniff of anything of his and it rings upstairs.",
            "Le patron ne descend que pour une chose : un problème avec son mélange. Ça, c'est son Nez. Une seule goutte de ce qui est à lui, et ça sonne là-haut.",
            "Der Chef kommt nur aus einem Grund herunter: Ärger mit seiner Mischung. Das da ist seine Nase. Riecht sie etwas von ihm, klingelt es oben.",
            "El jefe solo baja por una cosa: problemas con su mezcla. Esa es su Nariz. Huele algo suyo y suena arriba.",
            "Il capo scende per una cosa sola: guai con la sua miscela. Quello è il suo Naso. Una sola annusata a qualcosa di suo e di sopra suona.",
            "O chefe só desce por uma coisa: problemas com a mistura dele. Aquilo é o Nariz dele. Cheira qualquer coisa dele e toca lá em cima.",
        },
        new[]
        {
            "It rang, and he answered. His door is open. That doesn't happen often.",
            "Ça a sonné, et il a répondu. Sa porte est ouverte. Ça n'arrive pas souvent.",
            "Es hat geklingelt, und er hat geantwortet. Seine Tür steht offen. Das kommt nicht oft vor.",
            "Ha sonado, y él ha contestado. Su puerta está abierta. Eso no pasa a menudo.",
            "Ha suonato, e lui ha risposto. La sua porta è aperta. Non capita spesso.",
            "Tocou, e ele respondeu. A porta dele está aberta. Isso não acontece muitas vezes.",
        },
        new[]
        {
            "One drop from the can...",
            "Une goutte du bidon...",
            "Ein Tropfen aus dem Kanister ...",
            "Una gota del bidón...",
            "Una goccia dalla tanica...",
            "Uma gota da lata...",
        },
        new[]
        {
            "It sniffs fuel. I've none to give it.",
            "Il renifle le carburant. Je n'en ai pas à lui donner.",
            "Sie riecht an Treibstoff. Ich habe keinen für sie.",
            "Olfatea combustible. No tengo nada que darle.",
            "Annusa carburante. Non ne ho da dargli.",
            "Fareja combustível. Não tenho nenhum para lhe dar.",
        },
        new[]
        {
            "The lamp is red. It knows whose fuel this is.",
            "La lampe est rouge. Il sait à qui est ce carburant.",
            "Die Lampe ist rot. Sie weiß, wem dieser Treibstoff gehört.",
            "La lámpara está roja. Sabe de quién es este combustible.",
            "La lampada è rossa. Sa di chi è questo carburante.",
            "A lâmpada está vermelha. Sabe de quem é este combustível.",
        },
        new[]
        {
            "Who has my racing blend down there? Bring it up. Now.",
            "Qui a mon mélange de course, là en bas ? Apportez-le-moi. Tout de suite.",
            "Wer hat da unten meine Rennmischung? Heraufbringen. Sofort.",
            "¿Quién tiene ahí abajo mi mezcla de carreras? Que la suba. Ahora mismo.",
            "Chi ha la mia miscela da corsa, laggiù? La porti su. Subito.",
            "Quem é que tem a minha mistura de corrida aí em baixo? Tragam-na cá acima. Já.",
        },
        new[]
        {
            "The boss hasn't been down for his tea since that night.",
            "Le patron n'est plus descendu prendre son thé depuis cette nuit-là.",
            "Der Chef ist seit jener Nacht nicht mehr zum Tee heruntergekommen.",
            "El jefe no ha bajado a tomar el té desde aquella noche.",
            "Il capo non scende più a prendere il tè da quella notte.",
            "O chefe não desce para o chá desde aquela noite.",
        },
        new[]
        {
            "He just stands at that window, watching the gate.",
            "Il reste planté devant cette fenêtre, à surveiller le portail.",
            "Er steht nur an diesem Fenster und beobachtet das Tor.",
            "Se queda ahí, en esa ventana, vigilando la verja.",
            "Se ne sta lì alla finestra, a guardare il cancello.",
            "Fica ali à janela, a olhar para o portão.",
        },
        new[]
        {
            "The boss came down for his tea. Two sugars, and he washed the mug himself.",
            "Le patron est descendu prendre son thé. Deux sucres, et il a lavé la tasse lui-même.",
            "Der Chef war zum Tee unten. Zwei Stück Zucker, und den Becher hat er selbst gespült.",
            "El jefe ha bajado a tomar el té. Dos terrones, y él mismo ha fregado la taza.",
            "Il capo è sceso a prendere il tè. Due zollette, e la tazza l'ha lavata lui.",
            "O chefe desceu para o chá. Dois torrões, e lavou ele próprio a caneca.",
        },
        new[]
        {
            "A bottle of every batch, each with its paper tag. Only one tag is in red ink: \"Ask the boss.\"",
            "Une bouteille de chaque cuvée, chacune avec son étiquette en papier. Une seule est à l'encre rouge : « Demander au patron. »",
            "Eine Flasche von jeder Charge, jede mit einem Papierschild. Nur eines ist mit roter Tinte geschrieben: \"Den Chef fragen.\"",
            "Una botella de cada partida, cada una con su etiqueta de papel. Solo una está en tinta roja: \"Preguntar al jefe.\"",
            "Una bottiglia di ogni partita, ognuna con il suo cartellino. Uno solo è in inchiostro rosso: \"Chiedere al capo.\"",
            "Uma garrafa de cada lote, cada uma com a sua etiqueta de papel. Só uma está a tinta vermelha: \"Perguntar ao chefe.\"",
        },
        new[]
        {
            "No more pacing up and down over our heads. I slept right through the whistle.",
            "Fini, les allées et venues au-dessus de nos têtes. J'ai dormi sans même entendre le sifflet.",
            "Endlich kein Auf und Ab mehr über unseren Köpfen. Ich habe sogar die Pfeife verschlafen.",
            "Se acabaron los paseos de un lado a otro sobre nuestras cabezas. He dormido sin oír ni la sirena.",
            "Basta con quell'andare avanti e indietro sopra le nostre teste. Ho dormito senza sentire nemmeno la sirena.",
            "Acabou-se o andar para trás e para a frente por cima das nossas cabeças. Dormi sem sequer ouvir o apito.",
        },
        // MessPotFill (Dottie's flask: RaceTrackStory.CoffeeStops)
        new[]
        {
            "That's coffee on the stove, and it's been stewing since the early shift. The flask won't mind.",
            "C'est du café, sur le poêle, et il mijote depuis l'équipe du matin. Le thermos ne s'en plaindra pas.",
            "Das auf dem Ofen ist Kaffee, und er kocht seit der Frühschicht vor sich hin. Der Flasche macht das nichts.",
            "Eso de la estufa es café, y lleva cociéndose desde el primer turno. Al termo no le importará.",
            "Quello sulla stufa è caffè, e sobbolle dal primo turno. Il thermos non si lamenterà.",
            "Aquilo no fogão é café, e está a ferver desde o primeiro turno. O termo não se vai queixar.",
        },
        // MessPotCup
        new[]
        {
            "Phew! You could stand a spoon up in that!",
            "Ouh ! La cuillère tiendrait debout là-dedans !",
            "Puh! Da bleibt ja der Löffel drin stehen!",
            "¡Uf! ¡Ahí dentro la cuchara se tiene de pie!",
            "Uff! Qui dentro il cucchiaino sta in piedi da solo!",
            "Uf! Aí dentro a colher fica em pé sozinha!",
        },
    };
}
