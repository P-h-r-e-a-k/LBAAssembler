namespace LBAAssembler.Terrain;

// The lines of the people inside the Emerald Moon's base (RaceTrackStory.MoonBase.cs): texts of the moon's own file, in all six languages
// (GroupB.AddLines) -- English, French, German, Spanish, Italian, Portuguese (Brazil's). By state: `Hand` while HAL is ill and the base
// works by hand, `Awake` once he is mended, `Won` after the race; `Before` the first two of them, `Later` the last two. What is said of the
// night of the black ship points at people to ask, never at the answer: HAL tells his log himself, when he is asked.
internal static partial class RaceTrackStory
{
    internal enum MoonBaseLine
    {
        KeeperHand, KeeperLater, FitterHand, FitterLater, CourierHand, CourierLater, CookHand, CookAwake, CookWon, PlayerHand, PlayerAwake, PlayerWon,
        OtherHand, OtherAwake, OtherWon, Sleeper, MessengerHand, MessengerAwake, MessengerWon, TailorBefore, TailorWon, LaundryBefore, LaundryWon,
        AcolyteHand, AcolyteAwake, AcolyteWon, ToolHand, ToolAwake, ToolWon, CableHand, CableLater, StoreHand, StoreLater, PorterBefore, PorterWon,
        NightBefore, NightWon, CleanerBefore, CleanerWon, DispatchHand, DispatchAwake, DispatchWon, LeaveHand, LeaveAwake, LeaveWon, CaseBefore, CaseWon,
        TeaBefore, TeaWon,
        // the Moon post (RaceTrackStory.MoonPost.cs): `Post` the quartermaster, `Twinsen` his two answers to him, the other two as they take theirs
        DispatchPost, StorePost, PostHand, PostLater, TwinsenCarry, TwinsenLater, PostWho, PostLeftDispatch, PostLeftMarshal, PostLeftSurvey, PostLeftStore, PostPaid, PostWon,
        // the tea trolley's man, Dottie's flask held out (RaceTrackStory.CoffeeStops)
        TeaFlask,
    }

    private static readonly string[][] MoonBaseLines =
    {
        // KeeperHand
        new[]
        {
            "Helmet on the stand. HAL used to say that. Now it's me, and I don't get his pay.",
            "Casque sur le support. Avant, c'était HAL qui le disait. Maintenant c'est moi, et je n'ai pas sa paie.",
            "Helm auf den Ständer. Das hat sonst HAL gesagt. Jetzt sage ich es, und sein Gehalt kriege ich nicht.",
            "El casco, en el soporte. Antes lo decía HAL. Ahora lo digo yo, y no me pagan lo que a él.",
            "Casco sul supporto. Prima lo diceva HAL. Adesso lo dico io, ma la sua paga non me la danno.",
            "Capacete no suporte. Quem dizia isso era o HAL. Agora sou eu, e sem o salário dele.",
        },
        // KeeperLater
        new[]
        {
            "He says it himself again. Well. He will.",
            "Il le redit lui-même. Enfin. Il le redira.",
            "Er sagt es wieder selbst. Na ja. Er wird es wieder sagen.",
            "Ya lo vuelve a decir él. Bueno. Lo dirá.",
            "Adesso lo dice di nuovo lui. Beh. Lo dirà.",
            "Ele mesmo voltou a dizer isso. Bem. Vai voltar.",
        },
        // FitterHand
        new[]
        {
            "Seals, checked by eye. If you hear hissing, it's you.",
            "Les joints, vérifiés à l'oeil. Si tu entends siffler, c'est toi.",
            "Dichtungen, nach Augenmaß geprüft. Wenn es zischt, bist du das.",
            "Las juntas, revisadas a ojo. Si oyes un silbido, eres tú.",
            "Le guarnizioni, controllate a occhio. Se senti sibilare, sei tu.",
            "As vedações, conferidas no olho. Se ouvir um chiado, é você.",
        },
        // FitterLater
        new[]
        {
            "HAL tests the seals now. I just look worried for him.",
            "C'est HAL qui teste les joints maintenant. Moi, je m'inquiète à sa place.",
            "HAL prüft die Dichtungen jetzt. Ich schaue nur noch für ihn besorgt drein.",
            "Ahora las juntas las prueba HAL. Yo solo pongo cara de preocupación por él.",
            "Adesso le guarnizioni le prova HAL. Io faccio solo la faccia preoccupata al posto suo.",
            "Agora quem testa as vedações é o HAL. Eu só faço cara de preocupado por ele.",
        },
        // CourierHand
        new[]
        {
            "A parcel for the pad. The door won't cycle for me. Third helmet today.",
            "Un colis pour la piste. Le sas refuse de s'ouvrir pour moi. Troisième casque de la journée.",
            "Ein Paket fürs Landefeld. Die Schleuse geht für mich nicht auf. Der dritte Helm heute.",
            "Un paquete para la pista. La esclusa no se me abre. Es el tercer casco de hoy.",
            "Un pacco per la piazzola. La camera stagna con me non si apre. Terzo casco di oggi.",
            "Um pacote para a pista. A eclusa não abre para mim. É o terceiro capacete de hoje.",
        },
        // CourierLater
        new[]
        {
            "Delivered. Now there's one going back. There always is.",
            "Livré. Maintenant il y en a un à rapporter. Il y en a toujours un.",
            "Zugestellt. Und jetzt geht eins zurück. Eins geht immer zurück.",
            "Entregado. Ahora hay uno de vuelta. Siempre lo hay.",
            "Consegnato. Adesso ce n'è uno da riportare. C'è sempre.",
            "Entregue. Agora tem um para levar de volta. Sempre tem.",
        },
        // CookHand
        new[]
        {
            "Stew. The cooker is HAL's as well, so it's cold stew.",
            "Du ragoût. La cuisinière dépend aussi de HAL, alors c'est du ragoût froid.",
            "Eintopf. Der Herd gehört auch zu HAL, also ist es kalter Eintopf.",
            "Estofado. La cocina también es cosa de HAL, así que es estofado frío.",
            "Stufato. Anche il fornello è di HAL, quindi è stufato freddo.",
            "Ensopado. O fogão também é do HAL, então é ensopado frio.",
        },
        // CookAwake
        new[]
        {
            "Hot again. Eat before the race, not after the loops.",
            "C'est de nouveau chaud. Mange avant la course, pas après les loopings.",
            "Wieder heiß. Iss vor dem Rennen, nicht nach den Loopings.",
            "Otra vez caliente. Come antes de la carrera, no después de los rizos.",
            "Di nuovo caldo. Mangia prima della gara, non dopo i giri della morte.",
            "Quente de novo. Coma antes da corrida, não depois dos loopings.",
        },
        // CookWon
        new[]
        {
            "The whole mess listened on the radio. They banged the tables. Mind the dents.",
            "Tout le réfectoire a écouté à la radio. Ils ont tapé sur les tables. Attention aux bosses.",
            "Die ganze Messe hat am Radio mitgehört. Sie haben auf die Tische gehauen. Vorsicht, Dellen.",
            "Todo el comedor lo oyó por la radio. Aporrearon las mesas. Cuidado con las abolladuras.",
            "Tutta la mensa ha ascoltato alla radio. Battevano i pugni sui tavoli. Attento alle ammaccature.",
            "O refeitório inteiro ouviu pelo rádio. Bateram nas mesas. Cuidado com os amassados.",
        },
        // PlayerHand
        new[]
        {
            "Off shift till HAL says we're on. He hasn't said.",
            "Au repos jusqu'à ce que HAL nous appelle. Il n'a rien dit.",
            "Dienstfrei, bis HAL uns ruft. Er hat nichts gesagt.",
            "Fuera de turno hasta que HAL diga que nos toca. No ha dicho nada.",
            "Fuori turno finché HAL non ci chiama. Non ha detto niente.",
            "De folga até o HAL chamar o turno. Ele não chamou.",
        },
        // PlayerAwake
        new[]
        {
            "There's a sweep on the race. I drew you. Nobody wanted you. No offence.",
            "On a fait une loterie sur la course. Je suis tombé sur toi. Personne ne voulait de toi. Sans vouloir te vexer.",
            "Wir haben eine Rennlotterie. Ich habe dich gezogen. Dich wollte keiner. Nichts für ungut.",
            "Hay una porra por la carrera. Me has tocado tú. No te quería nadie. Sin ánimo de ofender.",
            "C'è una riffa sulla gara. Mi sei toccato tu. Non ti voleva nessuno. Senza offesa.",
            "Tem um bolão da corrida. Você caiu para mim. Ninguém queria você. Sem ofensa.",
        },
        // PlayerWon
        new[]
        {
            "I drew you! I'm buying a rover.",
            "Je t'avais tiré ! Je m'achète un rover.",
            "Ich hatte dich gezogen! Ich kaufe mir einen Rover.",
            "¡Me tocaste tú! Me compro un rover.",
            "Mi eri toccato tu! Mi compro un rover.",
            "Você caiu para mim! Vou comprar um rover.",
        },
        // OtherHand
        new[]
        {
            "Snap.",
            "Bataille.",
            "Schnapp.",
            "¡Mía!",
            "Rubamazzo.",
            "Bati.",
        },
        // OtherAwake
        new[]
        {
            "The guard is thirty to one. In a rover.",
            "Le garde est à trente contre un. En rover.",
            "Der Wachmann steht dreißig zu eins. In einem Rover.",
            "El guardia está treinta a uno. Con un rover.",
            "La guardia è data trenta a uno. Su un rover.",
            "O guarda está trinta para um. Num rover.",
        },
        // OtherWon
        new[]
        {
            "Pay up, all of you. Not you, racer.",
            "Payez, tous. Pas toi, pilote.",
            "Zahlt, alle miteinander. Du nicht, Rennfahrer.",
            "A pagar todos. Tú no, piloto.",
            "Pagate, tutti quanti. Tu no, pilota.",
            "Podem pagar, todos vocês. Você não, piloto.",
        },
        // Sleeper
        new[]
        {
            "Zzz... not the loops... zzz.",
            "Zzz... pas les loopings... zzz.",
            "Zzz... nicht die Loopings... zzz.",
            "Zzz... los rizos no... zzz.",
            "Zzz... i giri della morte no... zzz.",
            "Zzz... os loopings não... zzz.",
        },
        // MessengerHand
        new[]
        {
            "A message for the pad. On legs! HAL had tubes for this.",
            "Un message pour la piste. À pied ! HAL avait des tubes pour ça.",
            "Eine Nachricht fürs Landefeld. Zu Fuß! HAL hatte dafür die Rohrpost.",
            "Un mensaje para la pista. ¡A pie! HAL tenía tubos para esto.",
            "Un messaggio per la piazzola. A piedi! HAL aveva i tubi per questo.",
            "Um recado para a pista. A pé! O HAL tinha tubos para isso.",
        },
        // MessengerAwake
        new[]
        {
            "The tubes are back. I'm walking for my health.",
            "Les tubes remarchent. Je marche pour ma santé.",
            "Die Rohrpost läuft wieder. Ich gehe jetzt für die Gesundheit.",
            "Los tubos han vuelto. Ahora camino por salud.",
            "I tubi funzionano di nuovo. Cammino per la salute.",
            "Os tubos voltaram. Agora ando pela saúde.",
        },
        // MessengerWon
        new[]
        {
            "A message for you: well driven. From everyone.",
            "Un message pour toi : bien roulé. De la part de tout le monde.",
            "Eine Nachricht für dich: gut gefahren. Von allen.",
            "Un mensaje para ti: bien conducido. De parte de todos.",
            "Un messaggio per te: ben guidato. Da parte di tutti.",
            "Um recado para você: bela corrida. De todo mundo.",
        },
        // TailorBefore
        new[]
        {
            "A patch on the knee. Kneeling to HAL does that.",
            "Une pièce au genou. Voilà ce que c'est de s'agenouiller devant HAL.",
            "Ein Flicken aufs Knie. Das kommt vom Knien vor HAL.",
            "Un parche en la rodilla. Es lo que pasa por arrodillarse ante HAL.",
            "Una toppa sul ginocchio. Ecco cosa succede a inginocchiarsi davanti a HAL.",
            "Um remendo no joelho. É o que dá se ajoelhar para o HAL.",
        },
        // TailorWon
        new[]
        {
            "There's Twinsun sand in your helmet's seal. I'd know it anywhere.",
            "Il y a du sable de Twinsun dans le joint de ton casque. Je le reconnaîtrais n'importe où.",
            "In der Dichtung deines Helms ist Sand von Twinsun. Den erkenne ich überall.",
            "Hay arena de Twinsun en la junta de tu casco. La reconocería en cualquier parte.",
            "C'è sabbia di Twinsun nella guarnizione del tuo casco. La riconoscerei ovunque.",
            "Tem areia de Twinsun na vedação do seu capacete. Eu reconheceria em qualquer lugar.",
        },
        // LaundryBefore
        new[]
        {
            "Suit liners. Forty Francos, one tub.",
            "Des doublures de scaphandre. Quarante Francos, une bassine.",
            "Anzugfutter. Vierzig Francos, ein Zuber.",
            "Forros de traje. Cuarenta Francos, una tina.",
            "Sottotute. Quaranta Francos, una tinozza.",
            "Forros de traje. Quarenta Francos, uma tina.",
        },
        // LaundryWon
        new[]
        {
            "They threw their gloves in the air. Guess who picks them up.",
            "Ils ont jeté leurs gants en l'air. Devine qui les ramasse.",
            "Sie haben ihre Handschuhe in die Luft geworfen. Rate mal, wer sie aufhebt.",
            "Lanzaron los guantes al aire. Adivina quién los recoge.",
            "Hanno lanciato i guanti in aria. Indovina chi li raccoglie.",
            "Jogaram as luvas para o alto. Adivinhe quem recolhe.",
        },
        // AcolyteHand
        new[]
        {
            "He's angry. We've left a candle and a fresh fuse.",
            "Il est en colère. On lui a laissé une bougie et un fusible neuf.",
            "Er ist zornig. Wir haben eine Kerze und eine frische Sicherung hingestellt.",
            "Está enfadado. Le hemos dejado una vela y un fusible nuevo.",
            "È arrabbiato. Gli abbiamo lasciato una candela e un fusibile nuovo.",
            "Ele está zangado. Deixamos uma vela e um fusível novo.",
        },
        // AcolyteAwake
        new[]
        {
            "He speaks! Softly, mind. He's had a night.",
            "Il parle ! Doucement, hein. Il a eu une rude nuit.",
            "Er spricht! Aber leise. Er hatte eine schwere Nacht.",
            "¡Habla! Pero bajito. Ha pasado mala noche.",
            "Parla! Ma piano, eh. Ha avuto una nottataccia.",
            "Ele fala! Mas baixinho. A noite dele foi difícil.",
        },
        // AcolyteWon
        new[]
        {
            "He lost. We don't say so near the cabinet.",
            "Il a perdu. On ne le dit pas près de l'armoire.",
            "Er hat verloren. In der Nähe des Schranks sagen wir das nicht.",
            "Ha perdido. No lo decimos cerca del armario.",
            "Ha perso. Vicino all'armadio non lo diciamo.",
            "Ele perdeu. Não falamos isso perto do armário.",
        },
        // ToolHand
        new[]
        {
            "He started shouting the night that ship left. Nobody asked what he was shouting at.",
            "Il s'est mis à crier la nuit où ce vaisseau est parti. Personne n'a demandé contre quoi il criait.",
            "Er fing in der Nacht an zu schreien, als dieses Schiff abflog. Niemand hat gefragt, was er da anschrie.",
            "Empezó a gritar la noche en que salió esa nave. Nadie preguntó a qué le gritaba.",
            "Ha cominciato a urlare la notte in cui è partita quella nave. Nessuno ha chiesto a cosa urlasse.",
            "Ele começou a gritar na noite em que aquela nave partiu. Ninguém perguntou com o que ele gritava.",
        },
        // ToolAwake
        new[]
        {
            "First thing he did was check his log. Then the lights.",
            "La première chose qu'il a faite, c'est vérifier son journal. Ensuite, les feux.",
            "Als Erstes hat er sein Protokoll geprüft. Dann die Ampel.",
            "Lo primero que hizo fue comprobar su registro. Luego, el semáforo.",
            "La prima cosa che ha fatto è stata controllare il suo registro. Poi il semaforo.",
            "A primeira coisa que ele fez foi conferir o registro. Depois, as luzes.",
        },
        // ToolWon
        new[]
        {
            "Ask him about that night. He keeps everything.",
            "Demande-lui de te raconter cette nuit-là. Il garde tout.",
            "Frag ihn nach jener Nacht. Er hebt alles auf.",
            "Pregúntale por aquella noche. Lo guarda todo.",
            "Chiedigli di quella notte. Conserva tutto.",
            "Pergunte a ele sobre aquela noite. Ele guarda tudo.",
        },
        // CableHand
        new[]
        {
            "A speaking tube, from his room to the door. So he can shout at us from further off.",
            "Un tube acoustique, de sa pièce jusqu'à la porte. Pour qu'il puisse nous crier dessus de plus loin.",
            "Ein Sprachrohr, von seinem Raum bis zur Tür. Damit er uns von weiter weg anschreien kann.",
            "Un tubo acústico, de su sala a la puerta. Para que pueda gritarnos desde más lejos.",
            "Un tubo acustico, dalla sua stanza alla porta. Così può urlarci contro da più lontano.",
            "Um tubo acústico, da sala dele até a porta. Para ele poder gritar com a gente de mais longe.",
        },
        // CableLater
        new[]
        {
            "All that cable, and what he wanted was a radio. Mind the drum.",
            "Tout ce câble, et ce qu'il voulait, c'était une radio. Attention au touret.",
            "All das Kabel, und was er wollte, war ein Funkgerät. Vorsicht, die Trommel.",
            "Tanto cable, y lo que quería era una radio. Cuidado con la bobina.",
            "Tutto quel cavo, e quello che voleva era una radio. Attento alla bobina.",
            "Tanto cabo, e o que ele queria era um rádio. Cuidado com a bobina.",
        },
        // StoreHand
        new[]
        {
            "The spare voice box? Used. Don't look at me, look at the form. It's signed HAL.",
            "Le boîtier vocal de rechange ? Utilisé. Ne me regarde pas, regarde le formulaire. C'est signé HAL.",
            "Das Ersatz-Sprachmodul? Verbraucht. Schau nicht mich an, schau das Formular an. Unterschrieben von HAL.",
            "¿La caja de voz de repuesto? Usada. No me mires a mí, mira el formulario. Lo firma HAL.",
            "Il modulo vocale di ricambio? Usato. Non guardare me, guarda il modulo. È firmato HAL.",
            "A caixa de voz reserva? Usada. Não olhe para mim, olhe o formulário. Está assinado: HAL.",
        },
        // StoreLater
        new[]
        {
            "I've ordered two voice boxes. They'll come by harvest.",
            "J'ai commandé deux boîtiers vocaux. Ils arriveront pour la moisson.",
            "Ich habe zwei Sprachmodule bestellt. Bis zur Ernte sind sie da.",
            "He pedido dos cajas de voz. Llegarán para la cosecha.",
            "Ho ordinato due moduli vocali. Arriveranno per il raccolto.",
            "Encomendei duas caixas de voz. Chegam até a colheita.",
        },
        // PorterBefore
        new[]
        {
            "Stores to the hall, hall to the stores. The trolley knows the way.",
            "De la réserve au hall, du hall à la réserve. Le chariot connaît le chemin.",
            "Vom Lager zur Halle, von der Halle zum Lager. Der Wagen kennt den Weg.",
            "Del almacén a la sala, de la sala al almacén. El carrito se sabe el camino.",
            "Dal magazzino alla sala, dalla sala al magazzino. Il carrello conosce la strada.",
            "Do depósito ao salão, do salão ao depósito. O carrinho já sabe o caminho.",
        },
        // PorterWon
        new[]
        {
            "A crate of something fizzy for the mess. Officially it's coolant.",
            "Une caisse de quelque chose de pétillant pour le réfectoire. Officiellement, c'est du liquide de refroidissement.",
            "Eine Kiste mit etwas Sprudelndem für die Messe. Offiziell ist es Kühlmittel.",
            "Una caja de algo con burbujas para el comedor. Oficialmente es refrigerante.",
            "Una cassa di qualcosa di frizzante per la mensa. Ufficialmente è liquido di raffreddamento.",
            "Um caixote de algo espumante para o refeitório. Oficialmente, é líquido de arrefecimento.",
        },
        // NightBefore
        new[]
        {
            "Nobody's slept in that cell since the rocket man left. Funny, the music that comes up through the floor.",
            "Personne n'a dormi dans cette cellule depuis que l'homme à la fusée est parti. C'est drôle, cette musique qui monte à travers le plancher.",
            "In der Zelle hat keiner mehr geschlafen, seit der Raketenmann weg ist. Komisch, die Musik, die da durch den Boden kommt.",
            "Nadie ha dormido en esa celda desde que se fue el hombre del cohete. Es curiosa, la música que sube por el suelo.",
            "Nessuno ha più dormito in quella cella da quando se n'è andato l'uomo del razzo. Curiosa, la musica che sale dal pavimento.",
            "Ninguém dorme naquela cela desde que o homem do foguete foi embora. Curiosa, a música que sobe pelo chão.",
        },
        // NightWon
        new[]
        {
            "Go on, look in. A winner may.",
            "Vas-y, entre voir. Un vainqueur a le droit.",
            "Na los, schau rein. Ein Sieger darf das.",
            "Anda, asómate. Un ganador puede.",
            "Su, da' un'occhiata dentro. Un vincitore può.",
            "Pode dar uma olhada lá dentro. Um vencedor pode.",
        },
        // CleanerBefore
        new[]
        {
            "Mind the wet. It's a dry moon. I do what I can.",
            "Attention, c'est mouillé. C'est une lune sèche. Je fais ce que je peux.",
            "Vorsicht, nass. Es ist ein trockener Mond. Ich tue, was ich kann.",
            "Cuidado, está mojado. Es una luna seca. Hago lo que puedo.",
            "Attento, è bagnato. È una luna secca. Faccio quello che posso.",
            "Cuidado, está molhado. É uma lua seca. Faço o que posso.",
        },
        // CleanerWon
        new[]
        {
            "Scuff marks from the mess to here. Dancing, I'd say.",
            "Des traces de semelles du réfectoire jusqu'ici. On a dansé, je dirais.",
            "Schuhstreifen von der Messe bis hierher. Getanzt, würde ich sagen.",
            "Marcas de suela desde el comedor hasta aquí. Yo diría que bailaron.",
            "Strisciate di suole dalla mensa fin qui. Hanno ballato, direi.",
            "Marcas de sola do refeitório até aqui. Eu diria que dançaram.",
        },
        // DispatchHand
        new[]
        {
            "Circle, triangle, square. HAL pressed them for me. Now I press them and hope.",
            "Cercle, triangle, carré. HAL appuyait pour moi. Maintenant j'appuie et j'espère.",
            "Kreis, Dreieck, Quadrat. HAL hat sie für mich gedrückt. Jetzt drücke ich sie und hoffe.",
            "Círculo, triángulo, cuadrado. HAL los pulsaba por mí. Ahora los pulso yo y cruzo los dedos.",
            "Cerchio, triangolo, quadrato. Li premeva HAL per me. Adesso li premo io, e spero.",
            "Círculo, triângulo, quadrado. O HAL apertava para mim. Agora eu aperto e torço.",
        },
        // DispatchAwake
        new[]
        {
            "Dispatch is open. The Otringal flight boards when the Cup is settled.",
            "Le bureau des vols est ouvert. Le vol pour Otringal embarque une fois la Coupe jouée.",
            "Die Flugleitung ist offen. Der Flug nach Otringal geht, sobald der Pokal entschieden ist.",
            "El despacho de vuelos está abierto. El vuelo a Otringal embarca cuando se decida la Copa.",
            "L'ufficio voli è aperto. Il volo per Otringal imbarca quando la Coppa è decisa.",
            "O despacho está aberto. O voo para Otringal embarca quando a Taça estiver decidida.",
        },
        // DispatchWon
        new[]
        {
            "Pad B, racer. Your car first, then you.",
            "Piste B, pilote. Ta voiture d'abord, toi ensuite.",
            "Platz B, Rennfahrer. Erst dein Wagen, dann du.",
            "Pista B, piloto. Primero tu coche, luego tú.",
            "Pista B, pilota. Prima la tua macchina, poi tu.",
            "Pista B, piloto. Primeiro o seu carro, depois você.",
        },
        // LeaveHand
        new[]
        {
            "No flights till HAL's back. A week's leave, and I'm spending it on this bench.",
            "Aucun vol avant le retour de HAL. Une semaine de permission, et je la passe sur ce banc.",
            "Keine Flüge, bis HAL wieder da ist. Eine Woche Urlaub, und ich verbringe sie auf dieser Bank.",
            "No hay vuelos hasta que vuelva HAL. Una semana de permiso, y la paso en este banco.",
            "Niente voli finché non torna HAL. Una settimana di licenza, e la passo su questa panca.",
            "Nada de voos até o HAL voltar. Uma semana de folga, e eu passando ela neste banco.",
        },
        // LeaveAwake
        new[]
        {
            "Home to the island. The refinery, the village, those big gates. I've never seen them open, and I don't know anybody who has.",
            "Je rentre sur l'île. La raffinerie, le village, ce grand portail. Je ne l'ai jamais vu ouvert, et je ne connais personne qui l'ait vu.",
            "Nach Hause auf die Insel. Die Raffinerie, das Dorf, das große Tor. Ich habe es nie offen gesehen, und ich kenne auch niemanden, der das hat.",
            "A casa, a la isla. La refinería, el pueblo, esa puerta enorme. Nunca la he visto abierta, ni conozco a nadie que la haya visto.",
            "A casa, sull'isola. La raffineria, il villaggio, quel grande cancello. Non l'ho mai visto aperto, e non conosco nessuno che l'abbia visto.",
            "De volta para a ilha. A refinaria, a vila, aquele portão enorme. Eu nunca o vi aberto, nem conheço ninguém que tenha visto.",
        },
        // LeaveWon
        new[]
        {
            "If the Cup ever comes to the Francos, mind the refinery's fumes.",
            "Si la Coupe passe un jour chez les Francos, attention aux fumées de la raffinerie.",
            "Falls der Pokal je zu den Francos kommt, Vorsicht vor den Dämpfen der Raffinerie.",
            "Si la Copa llega algún día a los Francos, cuidado con los humos de la refinería.",
            "Se mai la Coppa arriverà dai Francos, attento ai fumi della raffineria.",
            "Se um dia a Taça chegar aos Francos, cuidado com a fumaça da refinaria.",
        },
        // CaseBefore
        new[]
        {
            "The Cup's case. Empty till the last race. I'm not allowed to say who I think will fill it.",
            "L'étui de la Coupe. Vide jusqu'à la dernière course. Je n'ai pas le droit de dire qui, à mon avis, la remplira.",
            "Der Koffer des Pokals. Leer bis zum letzten Rennen. Ich darf nicht sagen, wer ihn meiner Meinung nach füllt.",
            "El estuche de la Copa. Vacío hasta la última carrera. No me dejan decir quién creo que lo llenará.",
            "La custodia della Coppa. Vuota fino all'ultima gara. Non posso dire chi la riempirà, secondo me.",
            "O estojo da Taça. Vazio até a última corrida. Não posso dizer quem eu acho que vai enchê-lo.",
        },
        // CaseWon
        new[]
        {
            "It's a little less empty of you now.",
            "Il est un peu moins vide de toi, maintenant.",
            "Jetzt ist er schon ein bisschen weniger leer. Deinetwegen.",
            "Ahora está un poco menos vacío de ti.",
            "Adesso è un po' meno vuota di te.",
            "Agora ele está um pouco menos vazio de você.",
        },
        // TeaBefore
        new[]
        {
            "Tea? It's what we have instead of weather.",
            "Du thé ? C'est ce qu'on a à la place de la météo.",
            "Tee? Das haben wir hier anstelle von Wetter.",
            "¿Té? Es lo que tenemos en vez de clima.",
            "Un tè? È quello che abbiamo al posto del tempo.",
            "Chá? É o que temos no lugar do clima.",
        },
        // TeaWon
        new[]
        {
            "On the house. Winners and losers. HAL takes his with oil.",
            "Offert par la maison. Aux gagnants comme aux perdants. HAL prend le sien avec de l'huile.",
            "Geht aufs Haus. Für Sieger und Verlierer. HAL trinkt seinen mit Öl.",
            "Invita la casa. A ganadores y perdedores. HAL se lo toma con aceite.",
            "Offre la casa. Vincitori e vinti. HAL lo prende con l'olio.",
            "Por conta da casa. Para vencedores e perdedores. O HAL toma o dele com óleo.",
        },
        // DispatchPost
        new[]
        {
            "For me? Three new buttons. Circle, triangle... and another circle. I'll be writing to somebody.",
            "Pour moi ? Trois boutons neufs. Cercle, triangle... et encore un cercle. Je vais écrire à quelqu'un.",
            "Für mich? Drei neue Knöpfe. Kreis, Dreieck... und noch ein Kreis. Da werde ich mal jemandem schreiben.",
            "¿Para mí? Tres botones nuevos. Círculo, triángulo... y otro círculo. Alguien va a recibir una carta mía.",
            "Per me? Tre pulsanti nuovi. Cerchio, triangolo... e un altro cerchio. Qualcuno riceverà una mia lettera.",
            "Para mim? Três botões novos. Círculo, triângulo... e outro círculo. Alguém vai receber uma carta minha.",
        },
        // StorePost
        new[]
        {
            "Forms. For ordering more forms. Sign here, and you never saw me smile.",
            "Des formulaires. Pour commander d'autres formulaires. Signe ici, et tu ne m'as jamais vu sourire.",
            "Formulare. Zum Bestellen von weiteren Formularen. Unterschreib hier, und du hast mich nie lächeln sehen.",
            "Formularios. Para pedir más formularios. Firma aquí, y nunca me has visto sonreír.",
            "Moduli. Per ordinare altri moduli. Firma qui, e non mi hai mai visto sorridere.",
            "Formulários. Para pedir mais formulários. Assine aqui, e você nunca me viu sorrir.",
        },
        // PostHand
        new[]
        {
            "Four parcels off the lighter, and nobody to carry them while HAL's down. You're walking about in a helmet anyway.",
            "Quatre colis arrivés par la barge, et personne pour les porter tant que HAL est en panne. De toute façon, tu te promènes déjà avec un casque.",
            "Vier Pakete vom Leichter, und keiner da, der sie austrägt, solange HAL ausfällt. Du läufst ja sowieso mit einem Helm herum.",
            "Cuatro paquetes de la barcaza, y nadie que los lleve mientras HAL siga averiado. Total, tú ya andas por ahí con un casco.",
            "Quattro pacchi arrivati con la chiatta, e nessuno che li porti finché HAL è fuori uso. Tanto tu vai già in giro con un casco.",
            "Quatro pacotes da barcaça, e ninguém para levá-los enquanto o HAL estiver fora do ar. Você já anda por aí de capacete mesmo.",
        },
        // PostLater
        new[]
        {
            "Four parcels off the lighter, and no time to carry them now HAL's up. You're walking about in a helmet anyway.",
            "Quatre colis arrivés par la barge, et plus le temps de les porter maintenant que HAL est rétabli. De toute façon, tu te promènes déjà avec un casque.",
            "Vier Pakete vom Leichter, und keine Zeit, sie auszutragen, jetzt, wo HAL wieder da ist. Du läufst ja sowieso mit einem Helm herum.",
            "Cuatro paquetes de la barcaza, y ni un rato para llevarlos ahora que HAL ha vuelto. Total, tú ya andas por ahí con un casco.",
            "Quattro pacchi arrivati con la chiatta, e neanche un momento per portarli ora che HAL è tornato. Tanto tu vai già in giro con un casco.",
            "Quatro pacotes da barcaça, e nenhum tempo para levá-los agora que o HAL voltou. Você já anda por aí de capacete mesmo.",
        },
        // TwinsenCarry
        new[]
        {
            "Give them here.",
            "Donne-les-moi.",
            "Gib her.",
            "Dámelos.",
            "Da' qua.",
            "Pode deixar comigo.",
        },
        // TwinsenLater
        new[]
        {
            "Not now.",
            "Pas maintenant.",
            "Jetzt nicht.",
            "Ahora no.",
            "Non adesso.",
            "Agora não.",
        },
        // PostWho
        new[]
        {
            "One for the dispatcher, one for the apron marshal, one for the surveyor and one for the storeman. Don't ask me where they are. They never ask me how I am.",
            "Un pour l'agent du bureau des vols, un pour la signaleuse de la piste, un pour le géomètre et un pour le magasinier. Ne me demande pas où ils sont. Eux ne me demandent jamais comment je vais.",
            "Eins für den Flugleiter, eins für die Einweiserin vom Vorfeld, eins für den Landvermesser und eins für den Lageristen. Frag mich nicht, wo die stecken. Die fragen mich auch nie, wie es mir geht.",
            "Uno para el despachador, uno para la señalera de la pista, uno para el topógrafo y uno para el almacenero. No me preguntes dónde están. Ellos nunca me preguntan cómo estoy.",
            "Uno per l'addetto ai voli, uno per la segnalatrice della piazzola, uno per il geometra e uno per il magazziniere. Non chiedermi dove sono. Loro non mi chiedono mai come sto.",
            "Um para o despachante, um para a sinalizadora da pista, um para o topógrafo e um para o almoxarife. Não me pergunte onde eles estão. Eles nunca me perguntam como eu estou.",
        },
        // PostLeftDispatch
        new[]
        {
            "The dispatcher hasn't had his. He'll say he isn't waiting. He is.",
            "L'agent du bureau des vols n'a pas eu le sien. Il dira qu'il n'attend rien. Il attend.",
            "Der Flugleiter hat seins noch nicht. Er wird sagen, er wartet auf nichts. Er wartet.",
            "El despachador no tiene el suyo. Te dirá que no espera nada. Lo espera.",
            "L'addetto ai voli non ha avuto il suo. Dirà che non aspetta niente. Lo aspetta.",
            "O despachante ainda não recebeu o dele. Vai dizer que não está esperando nada. Está.",
        },
        // PostLeftMarshal
        new[]
        {
            "The apron marshal's still without hers. You can't miss her. She waves at everything.",
            "La signaleuse de la piste attend toujours le sien. Tu ne peux pas la rater : elle fait signe à tout ce qui passe.",
            "Die Einweiserin vom Vorfeld wartet noch auf ihrs. Die ist nicht zu übersehen: Sie winkt allem zu.",
            "A la señalera de la pista le falta el suyo. No tiene pérdida: le hace señas a todo.",
            "Alla segnalatrice della piazzola manca ancora il suo. Non puoi sbagliarti: fa segnali a qualsiasi cosa.",
            "A sinalizadora da pista ainda está sem o dela. Não tem como errar: ela acena para tudo.",
        },
        // PostLeftSurvey
        new[]
        {
            "The surveyor's is still on my list. He'll measure it before he signs for it.",
            "Celui du géomètre est encore sur ma liste. Il le mesurera avant de signer.",
            "Das vom Landvermesser steht noch auf meiner Liste. Er wird es ausmessen, bevor er unterschreibt.",
            "El del topógrafo sigue en mi lista. Lo medirá antes de firmar.",
            "Quello del geometra è ancora sulla mia lista. Lo misurerà prima di firmare.",
            "O do topógrafo ainda está na minha lista. Ele vai medir antes de assinar.",
        },
        // PostLeftStore
        new[]
        {
            "The storeman hasn't signed for his. Signing is the best part of his day.",
            "Le magasinier n'a pas signé pour le sien. Signer, c'est le meilleur moment de sa journée.",
            "Der Lagerist hat für seins noch nicht unterschrieben. Unterschreiben ist der schönste Teil seines Tages.",
            "El almacenero no ha firmado el suyo. Firmar es lo mejor de su día.",
            "Il magazziniere non ha firmato per il suo. Firmare è il momento più bello della sua giornata.",
            "O almoxarife não assinou pelo dele. Assinar é a melhor parte do dia dele.",
        },
        // PostPaid
        new[]
        {
            "All four signed for. The crew have fitted a little something to your car for the race. Save it for when somebody throws something at you.",
            "Les quatre sont signés. L'équipe a monté un petit quelque chose sur ta voiture pour la course. Garde-le pour le moment où on te lancera quelque chose.",
            "Alle vier quittiert. Die Mannschaft hat dir für das Rennen eine Kleinigkeit ins Auto gebaut. Heb sie dir auf, bis jemand etwas nach dir wirft.",
            "Los cuatro, firmados. El equipo le ha puesto una cosita a tu coche para la carrera. Guárdala para cuando alguien te tire algo.",
            "Firmati tutti e quattro. La squadra ha montato una cosetta sulla tua macchina per la gara. Tienila per quando qualcuno ti tirerà qualcosa.",
            "Os quatro assinados. A equipe colocou uma coisinha no seu carro para a corrida. Guarde para quando alguém jogar alguma coisa em você.",
        },
        // PostWon
        new[]
        {
            "All four signed for, and the race won in between. The crew had something for your car, but you plainly didn't need it. Thank you, racer.",
            "Les quatre signés, et la course gagnée entre-temps. L'équipe avait quelque chose pour ta voiture, mais visiblement tu n'en avais pas besoin. Merci, pilote.",
            "Alle vier quittiert, und nebenbei noch das Rennen gewonnen. Die Mannschaft hatte etwas für dein Auto, aber das hast du offenbar nicht gebraucht. Danke, Rennfahrer.",
            "Los cuatro firmados, y la carrera ganada por el camino. El equipo tenía algo para tu coche, pero está claro que no te hacía falta. Gracias, piloto.",
            "Firmati tutti e quattro, e nel mezzo hai pure vinto la gara. La squadra aveva qualcosa per la tua macchina, ma si vede che non ti serviva. Grazie, pilota.",
            "Os quatro assinados, e a corrida ganha no meio do caminho. A equipe tinha uma coisa para o seu carro, mas pelo visto você não precisou. Obrigado, piloto.",
        },
        // TeaFlask (Dottie's flask: RaceTrackStory.CoffeeStops)
        new[]
        {
            "A flask? There's coffee too, for the racers. Hold it steady: it pours slowly up here.",
            "Un thermos ? Il y a aussi du café, pour les pilotes. Tiens-le bien droit : ici, ça coule lentement.",
            "Eine Thermosflasche? Kaffee gibt es auch, für die Rennfahrer. Halt sie schön gerade: Hier oben fließt er langsam.",
            "¿Un termo? También hay café, para los pilotos. Sujétalo bien: aquí arriba cae despacio.",
            "Un thermos? C'è anche il caffè, per i piloti. Tienilo ben dritto: quassù scende piano.",
            "Um termo? Também tem café, para os pilotos. Segure firme: aqui em cima ele cai devagar.",
        },
    };
}
