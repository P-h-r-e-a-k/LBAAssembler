namespace LBAAssembler.Terrain;

// The Temple of Bù's lines (RaceTrackStory.BuTemple.cs): texts of the Desert's file, in all six languages (GroupB.AddLines) -- English,
// French, German, Spanish, Italian, Portuguese. Nobody here is HAL, Zoe or Baldino; nobody names HAL.
internal static partial class RaceTrackStory
{
    internal enum BuLine
    {
        // the yard: the loadmaster and the lift-off
        LoadOffer, LoadYes, LoadNo, LoadGo, LoadLater, LoadClosed, LoadBack, LoadFoot, LoadGoFoot, Lift,
        // the tannoy
        TanWelcome, TanCoupling, TanMoon, TanCount,
        // the yard's people
        ChiefAsk, ChiefWait, ChiefThanks, ChiefDone, Welder, WelderMore, MechA, MechB, TestMech, Painter, Fitter, Apprentice, Tug, FuelHand,
        HandClue, HandMore, Dispatcher, PilotA, PilotB, Customer, Cook, OffShiftA, OffShiftB, PorterA, PorterB,
        // the Undercroft
        Sweeper, CustomsAsk, DeclLicence, DeclHelmet, DeclNothing, CustomsOk, CustomsFoot, StoreFind, StoreSince, StoreHave, StoreDone, LiftPorter, NookPorter,
        // the Temple Road
        KeeperCar, KeeperFoot, KeeperHint, KeeperSanctum, StudentScaffold, StudentSigns, StudentCamp, StudentDig, Miner, Sanctum, Foreman,
        // the yard's cook again, Dottie's flask held out (RaceTrackStory.CoffeeStops)
        CookFlask,
    }

    private static readonly string[][] BuLines =
    {
        // LoadOffer
        new[]
        {
            "The Emerald Moon run. You're the last car on my list, racer. Ready to load?",
            "Le vol pour la Lune d'Émeraude. Tu es la dernière voiture sur ma liste, pilote. Prêt à embarquer ?",
            "Der Flug zum Smaragdmond. Du bist der letzte Wagen auf meiner Liste, Rennfahrer. Bereit zum Verladen?",
            "El vuelo a la Luna Esmeralda. Eres el último coche de mi lista, piloto. ¿Listo para cargar?",
            "Il volo per la Luna di Smeraldo. Sei l'ultima macchina della mia lista, pilota. Pronto a caricare?",
            "O voo para a Lua Esmeralda. Você é o último carro da minha lista, piloto. Pronto para embarcar?",
        },
        // LoadYes
        new[] { "Yes, load her up.", "Oui, embarquez-la.", "Ja, lad sie auf.", "Sí, cárgalo.", "Sì, caricatela.", "Sim, pode embarcar." },
        // LoadNo
        new[] { "Not yet.", "Pas encore.", "Noch nicht.", "Todavía no.", "Non ancora.", "Ainda não." },
        // LoadGo
        new[]
        {
            "Barrier's up. Follow the rover up the ramp and stop in the hold. The Moonhauler is too big for the moon base's pad: from orbit her cargo tender takes you down, you and your car together.",
            "Barrière levée. Suis le rover sur la rampe et arrête-toi dans la soute. Le Moonhauler est trop gros pour l'aire de la base lunaire : depuis l'orbite, sa navette cargo te descend, toi et ta voiture ensemble.",
            "Schranke ist oben. Folge dem Rover die Rampe hinauf und halte im Laderaum. Die Moonhauler ist zu groß für das Landefeld der Mondbasis: Aus der Umlaufbahn bringt dich ihr Frachttender hinunter, dich und deinen Wagen zusammen.",
            "Barrera arriba. Sigue al rover por la rampa y para en la bodega. El Moonhauler es demasiado grande para la pista de la base lunar: desde la órbita, su lanzadera de carga te baja a ti y a tu coche juntos.",
            "Sbarra alzata. Segui il rover su per la rampa e fermati nella stiva. Il Moonhauler è troppo grosso per la piazzola della base lunare: dall'orbita la sua navetta da carico ti porta giù, tu e la tua macchina insieme.",
            "Cancela aberta. Siga o rover rampa acima e pare no porão. O Moonhauler é grande demais para a pista da base lunar: da órbita, a nave de carga dele leva você para baixo, você e o seu carro juntos.",
        },
        // LoadLater
        new[]
        {
            "Take your time. She doesn't lift without her last car.",
            "Prends ton temps. Il ne décolle pas sans sa dernière voiture.",
            "Lass dir Zeit. Ohne ihren letzten Wagen hebt sie nicht ab.",
            "Tómate tu tiempo. No despega sin su último coche.",
            "Fai con calma. Non decolla senza la sua ultima macchina.",
            "Sem pressa. Ele não decola sem o último carro.",
        },
        // LoadClosed
        new[]
        {
            "No lift for you today, friend. Cup racers only, and only with a car.",
            "Pas de vol pour toi aujourd'hui, l'ami. Les pilotes de la Coupe seulement, et seulement avec une voiture.",
            "Heute kein Flug für dich, Freund. Nur Rennfahrer des Cups, und nur mit Wagen.",
            "Hoy no hay vuelo para ti, amigo. Solo pilotos de la Copa, y solo con coche.",
            "Niente volo per te oggi, amico. Solo piloti della Coppa, e solo con la macchina.",
            "Hoje não tem voo para você, amigo. Só pilotos da Copa, e só com carro.",
        },
        // LoadBack
        new[]
        {
            "She's back from the moon run and her tender with her. No lift today, racer.",
            "Il est rentré du vol lunaire, et sa navette avec lui. Pas de vol aujourd'hui, pilote.",
            "Sie ist vom Mondflug zurück, und ihr Tender mit ihr. Heute kein Flug, Rennfahrer.",
            "Ha vuelto del vuelo a la luna, y su lanzadera con él. Hoy no hay vuelo, piloto.",
            "È tornato dal volo lunare, e la sua navetta con lui. Oggi niente volo, pilota.",
            "Ele voltou do voo à lua, e a nave de carga com ele. Hoje não tem voo, piloto.",
        },
        // LoadFoot
        new[]
        {
            "A racer without his car? I can have a porter fetch it aboard. Shall I?",
            "Un pilote sans sa voiture ? Je peux la faire monter à bord par un porteur. Je le fais ?",
            "Ein Rennfahrer ohne Wagen? Ich kann ihn von einem Träger an Bord bringen lassen. Soll ich?",
            "¿Un piloto sin su coche? Puedo hacer que un mozo lo suba a bordo. ¿Lo hago?",
            "Un pilota senza macchina? Posso farla portare a bordo da un facchino. Lo faccio?",
            "Um piloto sem o carro? Posso mandar um carregador levá-lo a bordo. Mando?",
        },
        // LoadGoFoot
        new[]
        {
            "There she goes. Walk up the ramp after her and into the hold. From orbit the cargo tender takes you down, you and your car together.",
            "La voilà partie. Monte la rampe derrière elle, jusque dans la soute. Depuis l'orbite, la navette cargo te descend, toi et ta voiture ensemble.",
            "Da fährt er hin. Geh ihm die Rampe hinauf nach, in den Laderaum. Aus der Umlaufbahn bringt dich der Frachttender hinunter, dich und deinen Wagen zusammen.",
            "Ahí va. Sube la rampa tras él y entra en la bodega. Desde la órbita, la lanzadera de carga te baja a ti y a tu coche juntos.",
            "Eccola che va. Sali la rampa dietro di lei, fin dentro la stiva. Dall'orbita la navetta da carico ti porta giù, tu e la tua macchina insieme.",
            "Lá vai ele. Suba a rampa atrás dele e entre no porão. Da órbita, a nave de carga leva você para baixo, você e o seu carro juntos.",
        },
        // Lift
        new[]
        {
            "The hold's door shuts. Every lamp in the yard dips, the deck shakes, and the Moonhauler climbs out of the desert. In orbit over the Emerald Moon, her cargo tender carries Twinsen and his car down to the base.",
            "La porte de la soute se ferme. Toutes les lampes du chantier faiblissent, le pont tremble, et le Moonhauler s'arrache au désert. En orbite au-dessus de la Lune d'Émeraude, sa navette cargo descend Twinsen et sa voiture jusqu'à la base.",
            "Das Tor des Laderaums schließt sich. Jede Lampe der Werft flackert, das Deck bebt, und die Moonhauler steigt aus der Wüste empor. In der Umlaufbahn über dem Smaragdmond bringt ihr Frachttender Twinsen und seinen Wagen hinunter zur Basis.",
            "La puerta de la bodega se cierra. Todas las lámparas del astillero flaquean, la cubierta tiembla, y el Moonhauler se eleva del desierto. En órbita sobre la Luna Esmeralda, su lanzadera de carga baja a Twinsen y su coche hasta la base.",
            "Il portellone della stiva si chiude. Tutte le lampade del cantiere si abbassano, il ponte trema, e il Moonhauler si alza dal deserto. In orbita sopra la Luna di Smeraldo, la sua navetta da carico porta Twinsen e la sua macchina giù alla base.",
            "A porta do porão se fecha. Todas as lâmpadas do estaleiro enfraquecem, o convés treme, e o Moonhauler sobe do deserto. Em órbita sobre a Lua Esmeralda, a nave de carga dele leva Twinsen e o seu carro até a base.",
        },
        // TanWelcome
        new[]
        {
            "Bù Yard welcomes Cup racers. Follow the yellow lane to the Launch Bay. Mind the sparks in bay one.",
            "Le chantier de Bù souhaite la bienvenue aux pilotes de la Coupe. Suivez la voie jaune jusqu'à l'aire de lancement. Attention aux étincelles au poste un.",
            "Die Bü-Werft begrüßt die Rennfahrer des Cups. Folgen Sie der gelben Spur zur Startbucht. Achtung, Funken in Bucht eins.",
            "El astillero de Bú da la bienvenida a los pilotos de la Copa. Sigan el carril amarillo hasta la zona de lanzamiento. Cuidado con las chispas en el muelle uno.",
            "Il cantiere di Bù dà il benvenuto ai piloti della Coppa. Seguite la corsia gialla fino alla piazzola di lancio. Attenti alle scintille nella baia uno.",
            "O estaleiro de Bu dá as boas-vindas aos pilotos da Copa. Sigam a faixa amarela até a área de lançamento. Cuidado com as faíscas na baia um.",
        },
        // TanCoupling
        new[]
        {
            "Would whoever has bay two's flux coupling bring it to the yard chief. Any time this week.",
            "Que celui qui a le coupleur de flux du poste deux l'apporte au chef de chantier. Cette semaine, si possible.",
            "Wer die Flusskupplung von Bucht zwei hat, bringt sie bitte zum Werftmeister. Irgendwann diese Woche.",
            "Quien tenga el acoplador de flujo del muelle dos, que lo lleve al jefe del astillero. Cuando sea, esta semana.",
            "Chi ha il giunto di flusso della baia due lo porti al capocantiere. Entro questa settimana, con comodo.",
            "Quem estiver com o acoplador de fluxo da baia dois, leve ao chefe do estaleiro. Qualquer hora desta semana.",
        },
        // TanMoon
        new[]
        {
            "The Emerald Moon run is loading. Last car to the barrier, please.",
            "Embarquement du vol pour la Lune d'Émeraude. Dernière voiture à la barrière, s'il vous plaît.",
            "Der Flug zum Smaragdmond wird beladen. Letzter Wagen bitte zur Schranke.",
            "El vuelo a la Luna Esmeralda está cargando. Último coche a la barrera, por favor.",
            "Il volo per la Luna di Smeraldo è in carico. Ultima macchina alla sbarra, per favore.",
            "O voo para a Lua Esmeralda está embarcando. Último carro à cancela, por favor.",
        },
        // TanCount
        new[]
        {
            "Hold sealed. Stand clear of the bells. Three. Two. One.",
            "Soute verrouillée. Écartez-vous des tuyères. Trois. Deux. Un.",
            "Laderaum versiegelt. Abstand von den Düsen. Drei. Zwei. Eins.",
            "Bodega sellada. Aléjense de las toberas. Tres. Dos. Uno.",
            "Stiva sigillata. Lontani dagli ugelli. Tre. Due. Uno.",
            "Porão selado. Afastem-se dos bocais. Três. Dois. Um.",
        },
        // ChiefAsk
        new[]
        {
            "Bay one's in for a new spine. Bay two would be flying by now if stores could find one small part: a flux coupling. It went down to stores a week ago, and stores is a tomb.",
            "Le poste un attend une nouvelle épine dorsale. Le poste deux volerait déjà si le magasin retrouvait une petite pièce : un coupleur de flux. Il est descendu au magasin il y a une semaine, et le magasin, c'est un tombeau.",
            "Bucht eins bekommt ein neues Rückgrat. Bucht zwei würde längst fliegen, wenn das Lager ein kleines Teil fände: eine Flusskupplung. Die ging vor einer Woche ins Lager, und das Lager ist eine Gruft.",
            "El muelle uno espera un espinazo nuevo. El muelle dos ya estaría volando si el almacén encontrara una piececita: un acoplador de flujo. Bajó al almacén hace una semana, y el almacén es una tumba.",
            "La baia uno aspetta una spina dorsale nuova. La baia due volerebbe già se il magazzino trovasse un pezzetto: un giunto di flusso. È sceso in magazzino una settimana fa, e il magazzino è una tomba.",
            "A baia um espera uma espinha nova. A baia dois já estaria voando se o almoxarifado achasse uma pecinha: um acoplador de fluxo. Desceu para o almoxarifado há uma semana, e o almoxarifado é um túmulo.",
        },
        // ChiefWait
        new[]
        {
            "Still no coupling. The stores are up the road you came down, in the old crypt. Ask the storekeeper to look under the wrong letter.",
            "Toujours pas de coupleur. Le magasin est en haut de la route par où tu es venu, dans la vieille crypte. Demande au magasinier de chercher à la mauvaise lettre.",
            "Immer noch keine Kupplung. Das Lager liegt oben an der Straße, die du gekommen bist, in der alten Krypta. Sag dem Lagerwart, er soll unter dem falschen Buchstaben suchen.",
            "Sigo sin acoplador. El almacén está subiendo por donde has venido, en la vieja cripta. Dile al almacenero que busque en la letra equivocada.",
            "Ancora niente giunto. Il magazzino è su per la strada da cui sei sceso, nella vecchia cripta. Di' al magazziniere di cercare sotto la lettera sbagliata.",
            "Ainda sem acoplador. O almoxarifado fica subindo a estrada por onde você veio, na velha cripta. Peça ao almoxarife para procurar na letra errada.",
        },
        // ChiefThanks
        new[]
        {
            "The coupling! Hear that? She's breathing again. Leave your car with my crew a minute, racer. You'll feel it at the start line on the moon.",
            "Le coupleur ! Tu entends ? Elle respire à nouveau. Laisse ta voiture une minute à mon équipe, pilote. Tu le sentiras sur la ligne de départ, sur la lune.",
            "Die Kupplung! Hörst du das? Sie atmet wieder. Lass deinen Wagen eine Minute bei meinen Leuten, Rennfahrer. Du wirst es an der Startlinie auf dem Mond spüren.",
            "¡El acoplador! ¿Lo oyes? Vuelve a respirar. Deja tu coche un minuto con mi equipo, piloto. Lo notarás en la línea de salida de la luna.",
            "Il giunto! Senti? Respira di nuovo. Lascia la macchina un minuto alla mia squadra, pilota. Lo sentirai sulla linea di partenza, sulla luna.",
            "O acoplador! Está ouvindo? Ela voltou a respirar. Deixe o seu carro um minuto com a minha equipe, piloto. Você vai sentir na linha de largada, na lua.",
        },
        // ChiefDone
        new[]
        {
            "Look at her hover. First time in a month. My crew owe you more than a tune-up.",
            "Regarde-la planer. La première fois depuis un mois. Mon équipe te doit plus qu'un réglage.",
            "Sieh nur, wie sie schwebt. Zum ersten Mal seit einem Monat. Meine Leute schulden dir mehr als eine Feinabstimmung.",
            "Mírala flotar. La primera vez en un mes. Mi equipo te debe más que una puesta a punto.",
            "Guardala librarsi. La prima volta in un mese. La mia squadra ti deve più di una messa a punto.",
            "Olhe ela pairando. A primeira vez em um mês. A minha equipe lhe deve mais que uma regulagem.",
        },
        // Welder
        new[]
        {
            "Eyes! ... Sorry. Mind the sparks.",
            "Les yeux ! ... Pardon. Attention aux étincelles.",
            "Augen zu! ... Entschuldigung. Vorsicht, Funken.",
            "¡Los ojos! ... Perdón. Cuidado con las chispas.",
            "Gli occhi! ... Scusa. Attento alle scintille.",
            "Os olhos! ... Desculpe. Cuidado com as faíscas.",
        },
        // WelderMore
        new[]
        {
            "This one? He flew her into the lighthouse. Twice.",
            "Celle-ci ? Il l'a plantée dans le phare. Deux fois.",
            "Die hier? Er ist mit ihr in den Leuchtturm geflogen. Zweimal.",
            "¿Este? Lo estrelló contra el faro. Dos veces.",
            "Questo? L'ha mandato contro il faro. Due volte.",
            "Este aqui? Ele bateu com ele no farol. Duas vezes.",
        },
        // MechA
        new[]
        {
            "Spanner. ... The one I'm pointing at!",
            "La clé. ... Celle que je montre du doigt !",
            "Schraubenschlüssel. ... Den, auf den ich zeige!",
            "La llave. ... ¡La que estoy señalando!",
            "La chiave. ... Quella che sto indicando!",
            "A chave. ... A que eu estou apontando!",
        },
        // MechB
        new[]
        {
            "He's under a spaceship. I can't see him pointing. And it won't come down till the chief gets his flux coupling anyway.",
            "Il est sous un vaisseau. Je ne le vois pas montrer du doigt. Et de toute façon, elle ne descendra pas tant que le chef n'aura pas son coupleur de flux.",
            "Er liegt unter einem Raumschiff. Ich sehe nicht, worauf er zeigt. Und herunter kommt sie sowieso erst, wenn der Meister seine Flusskupplung hat.",
            "Está debajo de una nave. No veo qué señala. Y de todos modos no bajará hasta que el jefe tenga su acoplador de flujo.",
            "È sotto un'astronave. Non vedo cosa indica. E comunque non scende finché il capo non ha il suo giunto di flusso.",
            "Ele está debaixo de uma nave. Não vejo para onde ele aponta. E ela só desce quando o chefe tiver o acoplador de fluxo.",
        },
        // TestMech
        new[]
        {
            "WHAT? ... NO, IT'S MEANT TO DO THAT.",
            "QUOI ? ... NON, C'EST FAIT POUR ÇA.",
            "WAS? ... NEIN, DAS SOLL SO SEIN.",
            "¿QUÉ? ... NO, TIENE QUE HACER ESO.",
            "COSA? ... NO, DEVE FARE COSÌ.",
            "O QUÊ? ... NÃO, É PARA FAZER ISSO MESMO.",
        },
        // Painter
        new[]
        {
            "Wet paint. Wet. Paint. The last racer through here left with a stripe he hadn't paid for.",
            "Peinture fraîche. Fraîche. La peinture. Le dernier pilote passé par ici est reparti avec une bande qu'il n'avait pas payée.",
            "Frisch gestrichen. Frisch. Gestrichen. Der letzte Rennfahrer hier ging mit einem Streifen, den er nicht bezahlt hatte.",
            "Pintura fresca. Fresca. Pintura. El último piloto que pasó por aquí se fue con una raya que no había pagado.",
            "Vernice fresca. Fresca. Vernice. L'ultimo pilota passato di qui se n'è andato con una striscia che non aveva pagato.",
            "Tinta fresca. Fresca. Tinta. O último piloto que passou por aqui saiu com uma faixa que não tinha pago.",
        },
        // Fitter
        new[]
        {
            "It all went back together and there's one piece left over. It flies, so I'm not asking.",
            "Tout est remonté et il reste une pièce. Ça vole, alors je ne pose pas de questions.",
            "Alles ist wieder zusammen, und ein Teil ist übrig. Es fliegt, also frage ich nicht.",
            "Todo volvió a su sitio y sobra una pieza. Vuela, así que no pregunto.",
            "È tornato tutto insieme e avanza un pezzo. Vola, quindi non chiedo.",
            "Montei tudo de volta e sobrou uma peça. Voa, então não pergunto.",
        },
        // Apprentice
        new[]
        {
            "A desert, on top of a temple, on top of a spaceport. Guess who sweeps.",
            "Un désert, sur un temple, sur un astroport. Devine qui balaie.",
            "Eine Wüste, auf einem Tempel, auf einem Raumhafen. Rate, wer fegt.",
            "Un desierto, encima de un templo, encima de un puerto espacial. Adivina quién barre.",
            "Un deserto, sopra un tempio, sopra uno spazioporto. Indovina chi spazza.",
            "Um deserto, em cima de um templo, em cima de um espaçoporto. Adivinhe quem varre.",
        },
        // Tug
        new[]
        {
            "Moon base's order this week: water, lamp oil, forty crates of tinned clover, and one very large fuse.",
            "La commande de la base lunaire cette semaine : de l'eau, de l'huile de lampe, quarante caisses de trèfle en conserve, et un très gros fusible.",
            "Die Bestellung der Mondbasis diese Woche: Wasser, Lampenöl, vierzig Kisten Dosenklee und eine sehr große Sicherung.",
            "El pedido de la base lunar esta semana: agua, aceite de lámpara, cuarenta cajas de trébol en lata y un fusible muy grande.",
            "L'ordine della base lunare questa settimana: acqua, olio per lampade, quaranta casse di trifoglio in scatola e un fusibile molto grosso.",
            "O pedido da base lunar desta semana: água, óleo de lamparina, quarenta caixas de trevo enlatado e um fusível muito grande.",
        },
        // FuelHand
        new[]
        {
            "No naked flames, no magic balls, no exceptions.",
            "Pas de flamme nue, pas de balle magique, pas d'exception.",
            "Kein offenes Feuer, keine magischen Bälle, keine Ausnahmen.",
            "Ni llamas, ni bolas mágicas, ni excepciones.",
            "Niente fiamme libere, niente palle magiche, niente eccezioni.",
            "Sem chamas, sem bolas mágicas, sem exceções.",
        },
        // HandClue
        new[]
        {
            "See that box? A black car sat there all night. No plates, no name on the booking, driver never took the mask off. Wouldn't let me lift the bonnet either. Just look at the oil it left me.",
            "Tu vois cette case ? Une voiture noire y est restée toute la nuit. Pas de plaques, pas de nom sur la réservation, le pilote n'a jamais ôté son masque. Pas question de soulever le capot non plus. Regarde l'huile qu'elle m'a laissée.",
            "Siehst du das Feld da? Die ganze Nacht stand ein schwarzer Wagen drin. Keine Kennzeichen, kein Name auf der Buchung, der Fahrer nahm die Maske nie ab. Die Haube durfte ich auch nicht öffnen. Sieh dir nur das Öl an, das er mir dagelassen hat.",
            "¿Ves ese recuadro? Un coche negro estuvo ahí toda la noche. Sin matrícula, sin nombre en la reserva, el piloto nunca se quitó la máscara. Tampoco me dejó levantar el capó. Mira el aceite que me dejó.",
            "Vedi quel riquadro? Una macchina nera è rimasta lì tutta la notte. Niente targhe, nessun nome sulla prenotazione, il pilota non si è mai tolto la maschera. Nemmeno il cofano mi ha lasciato alzare. Guarda l'olio che mi ha lasciato.",
            "Está vendo aquela vaga? Um carro preto ficou ali a noite toda. Sem placas, sem nome na reserva, o piloto nunca tirou a máscara. Também não me deixou abrir o capô. Olhe só o óleo que ele me deixou.",
        },
        // HandMore
        new[]
        {
            "Booked on the moon run, same as you. It went up the ramp first.",
            "Réservée sur le vol lunaire, comme toi. Elle a pris la rampe en premier.",
            "Für den Mondflug gebucht, genau wie du. Er ist als Erster die Rampe hinauf.",
            "Con reserva para el vuelo a la luna, igual que tú. Subió la rampa primero.",
            "Prenotata sul volo lunare, come te. È salita per prima sulla rampa.",
            "Reservado no voo à lua, igual a você. Subiu a rampa primeiro.",
        },
        // Dispatcher
        new[]
        {
            "Tower. The Moonhauler lifts when her last car is in the hold, not before. The board says so, and so do I.",
            "Ici la tour. Le Moonhauler décolle quand sa dernière voiture est en soute, pas avant. C'est écrit sur le tableau, et je le dis aussi.",
            "Hier der Turm. Die Moonhauler hebt ab, wenn ihr letzter Wagen im Laderaum steht, nicht vorher. So steht es auf der Tafel, und so sage ich es.",
            "Torre. El Moonhauler despega cuando su último coche esté en la bodega, no antes. Lo dice el panel, y lo digo yo.",
            "Torre. Il Moonhauler decolla quando la sua ultima macchina è in stiva, non prima. Lo dice il tabellone, e lo dico io.",
            "Torre. O Moonhauler decola quando o último carro estiver no porão, não antes. O painel diz isso, e eu também.",
        },
        // PilotA
        new[]
        {
            "She's slow, she's ugly and she's never late.",
            "Il est lent, il est laid, et il n'est jamais en retard.",
            "Sie ist langsam, sie ist hässlich, und sie kommt nie zu spät.",
            "Es lento, es feo y nunca llega tarde.",
            "È lento, è brutto e non è mai in ritardo.",
            "É lento, é feio e nunca se atrasa.",
        },
        // PilotB
        new[]
        {
            "Moon base tower's been answering oddly all week. Polite, but odd.",
            "La tour de la base lunaire répond bizarrement depuis une semaine. Polie, mais bizarre.",
            "Der Turm der Mondbasis antwortet schon die ganze Woche seltsam. Höflich, aber seltsam.",
            "La torre de la base lunar lleva toda la semana contestando raro. Educada, pero rara.",
            "La torre della base lunare risponde in modo strano da una settimana. Gentile, ma strana.",
            "A torre da base lunar passou a semana respondendo esquisito. Educada, mas esquisita.",
        },
        // Customer
        new[]
        {
            "Two days, they said. That was at harvest.",
            "Deux jours, qu'ils disaient. C'était à la moisson.",
            "Zwei Tage, haben sie gesagt. Das war zur Ernte.",
            "Dos días, dijeron. Eso fue en la cosecha.",
            "Due giorni, dicevano. Era il tempo del raccolto.",
            "Dois dias, disseram. Isso foi na colheita.",
        },
        // Cook
        new[]
        {
            "Staff door's past the lockers. Comes out by the baths. Don't tell the Hacienda.",
            "La porte du personnel est après les casiers. Elle donne sur les bains. Ne dis rien à l'Hacienda.",
            "Die Personaltür ist hinter den Spinden. Sie führt zu den Bädern. Sag der Hacienda nichts.",
            "La puerta del personal está pasadas las taquillas. Sale junto a los baños. No se lo digas a la Hacienda.",
            "La porta del personale è dopo gli armadietti. Sbuca ai bagni. Non dirlo all'Hacienda.",
            "A porta do pessoal fica depois dos armários. Sai perto dos banhos. Não conte para a Hacienda.",
        },
        // OffShiftA
        new[]
        {
            "Twelve hours under a hull, and then clover stew. Again.",
            "Douze heures sous une coque, et puis du ragoût de trèfle. Encore.",
            "Zwölf Stunden unter einem Rumpf, und dann Klee-Eintopf. Schon wieder.",
            "Doce horas bajo un casco, y luego guiso de trébol. Otra vez.",
            "Dodici ore sotto uno scafo, e poi stufato di trifoglio. Di nuovo.",
            "Doze horas debaixo de um casco, e depois ensopado de trevo. De novo.",
        },
        // OffShiftB
        new[]
        {
            "They say the old temple upstairs has a room nobody's opened. Something about the sun. I fix saucers, I don't do riddles.",
            "On dit que le vieux temple, là-haut, a une salle que personne n'a ouverte. Une histoire de soleil. Moi, je répare des soucoupes, pas des énigmes.",
            "Man sagt, der alte Tempel oben hat einen Raum, den noch niemand geöffnet hat. Irgendwas mit der Sonne. Ich repariere Untertassen, keine Rätsel.",
            "Dicen que el viejo templo de arriba tiene una sala que nadie ha abierto. Algo del sol. Yo arreglo platillos, no acertijos.",
            "Dicono che il vecchio tempio di sopra abbia una stanza che nessuno ha mai aperto. Qualcosa col sole. Io riparo dischi volanti, non indovinelli.",
            "Dizem que o velho templo lá em cima tem uma sala que ninguém abriu. Alguma coisa com o sol. Eu conserto discos voadores, não charadas.",
        },
        // PorterA
        new[]
        {
            "Mind your toes. This lot's for the hold.",
            "Gare aux orteils. Tout ça va en soute.",
            "Pass auf deine Zehen auf. Das alles kommt in den Laderaum.",
            "Cuidado con los pies. Todo esto va a la bodega.",
            "Occhio ai piedi. Questa roba va in stiva.",
            "Cuidado com os pés. Isso tudo vai para o porão.",
        },
        // PorterB
        new[]
        {
            "Bay one to bay two, bay two to bay one. I've stopped asking what's in the boxes.",
            "Du poste un au poste deux, du poste deux au poste un. J'ai arrêté de demander ce qu'il y a dans les caisses.",
            "Bucht eins nach Bucht zwei, Bucht zwei nach Bucht eins. Ich frage nicht mehr, was in den Kisten ist.",
            "Del muelle uno al dos, del dos al uno. Ya no pregunto qué hay en las cajas.",
            "Dalla baia uno alla due, dalla due alla uno. Ho smesso di chiedere cosa c'è nelle casse.",
            "Da baia um para a dois, da dois para a um. Parei de perguntar o que tem nas caixas.",
        },
        // Sweeper
        new[]
        {
            "No sand beyond this point. It says so on the sign. The sand can't read.",
            "Pas de sable au-delà de ce point. C'est écrit sur le panneau. Le sable ne sait pas lire.",
            "Kein Sand hinter diesem Punkt. So steht es auf dem Schild. Der Sand kann nicht lesen.",
            "Nada de arena a partir de aquí. Lo dice el cartel. La arena no sabe leer.",
            "Niente sabbia oltre questo punto. Lo dice il cartello. La sabbia non sa leggere.",
            "Nada de areia depois deste ponto. Está escrito na placa. A areia não sabe ler.",
        },
        // CustomsAsk
        new[]
        {
            "On the plate, please. ... One car, one racer, some sand. Anything to declare?",
            "Sur la bascule, s'il vous plaît. ... Une voiture, un pilote, un peu de sable. Quelque chose à déclarer ?",
            "Auf die Waage, bitte. ... Ein Wagen, ein Rennfahrer, etwas Sand. Etwas zu verzollen?",
            "Sobre la báscula, por favor. ... Un coche, un piloto, algo de arena. ¿Algo que declarar?",
            "Sulla pesa, prego. ... Una macchina, un pilota, un po' di sabbia. Qualcosa da dichiarare?",
            "Na balança, por favor. ... Um carro, um piloto, um pouco de areia. Algo a declarar?",
        },
        // DeclLicence
        new[] { "A racing licence.", "Une licence de course.", "Eine Rennlizenz.", "Una licencia de carreras.", "Una licenza di gara.", "Uma licença de corrida." },
        // DeclHelmet
        new[] { "A racing helmet.", "Un casque de course.", "Einen Rennhelm.", "Un casco de carreras.", "Un casco da corsa.", "Um capacete de corrida." },
        // DeclNothing
        new[] { "Nothing at all.", "Rien du tout.", "Gar nichts.", "Nada de nada.", "Niente di niente.", "Nada mesmo." },
        // CustomsOk
        new[]
        {
            "All in order. Barrier's up. Mind the lift at the bottom of the hill.",
            "Tout est en ordre. Barrière levée. Attention au monte-charge en bas de la pente.",
            "Alles in Ordnung. Schranke ist oben. Achtung auf den Aufzug unten am Hang.",
            "Todo en orden. Barrera arriba. Cuidado con el montacargas al pie de la cuesta.",
            "Tutto in ordine. Sbarra alzata. Attento al montacarichi in fondo alla discesa.",
            "Tudo em ordem. Cancela aberta. Cuidado com o elevador de carga no pé da ladeira.",
        },
        // CustomsFoot
        new[]
        {
            "Customs. Walkers go round the barrier, cars go on the plate. I only weigh what has wheels.",
            "Douane. Les piétons contournent la barrière, les voitures passent sur la bascule. Je ne pèse que ce qui a des roues.",
            "Zoll. Fußgänger gehen um die Schranke, Wagen kommen auf die Waage. Ich wiege nur, was Räder hat.",
            "Aduana. Los peatones rodean la barrera, los coches van a la báscula. Solo peso lo que tiene ruedas.",
            "Dogana. I pedoni girano intorno alla sbarra, le macchine vanno sulla pesa. Io peso solo ciò che ha le ruote.",
            "Alfândega. Pedestres contornam a cancela, carros vão para a balança. Eu só peso o que tem rodas.",
        },
        // StoreFind
        new[]
        {
            "Flux coupling? That'll be under F. No. Under C. No... it's in the third tomb on the left, behind the gaskets. Here. Take it down to the yard chief before he rings again.",
            "Un coupleur de flux ? Ce sera à F. Non. À C. Non... il est dans la troisième tombe à gauche, derrière les joints. Tiens. Descends-le au chef de chantier avant qu'il ne rappelle.",
            "Flusskupplung? Die liegt unter F. Nein. Unter K. Nein ... sie ist im dritten Grab links, hinter den Dichtungen. Hier. Bring sie hinunter zum Werftmeister, bevor er wieder anruft.",
            "¿Acoplador de flujo? Estará en la F. No. En la A. No... está en la tercera tumba a la izquierda, detrás de las juntas. Toma. Bájaselo al jefe del astillero antes de que vuelva a llamar.",
            "Giunto di flusso? Sarà sotto la F. No. Sotto la G. No... è nella terza tomba a sinistra, dietro le guarnizioni. Tieni. Portalo giù al capocantiere prima che richiami.",
            "Acoplador de fluxo? Deve estar no F. Não. No A. Não... está no terceiro túmulo à esquerda, atrás das juntas. Tome. Leve lá embaixo para o chefe do estaleiro antes que ele ligue de novo.",
        },
        // StoreSince
        new[]
        {
            "The yard's been ringing down every hour for a flux coupling. I found it this morning, filed under the wrong tomb. Since you're going that way... give it to the yard chief, would you?",
            "Le chantier appelle toutes les heures pour un coupleur de flux. Je l'ai retrouvé ce matin, classé dans la mauvaise tombe. Puisque tu vas par là... donne-le au chef de chantier, tu veux ?",
            "Die Werft ruft jede Stunde wegen einer Flusskupplung an. Ich habe sie heute Morgen gefunden, im falschen Grab abgelegt. Wo du schon in die Richtung fährst ... gib sie dem Werftmeister, ja?",
            "El astillero llama cada hora por un acoplador de flujo. Lo encontré esta mañana, archivado en la tumba equivocada. Ya que vas para allá... dáselo al jefe del astillero, ¿quieres?",
            "Il cantiere chiama ogni ora per un giunto di flusso. L'ho trovato stamattina, archiviato nella tomba sbagliata. Visto che vai da quella parte... dallo al capocantiere, ti va?",
            "O estaleiro liga de hora em hora por causa de um acoplador de fluxo. Achei hoje de manhã, arquivado no túmulo errado. Já que você vai para lá... entregue ao chefe do estaleiro, pode ser?",
        },
        // StoreHave
        new[]
        {
            "You've still got that coupling in your pocket. The yard chief, bay two, down the hill.",
            "Tu as toujours ce coupleur dans ta poche. Le chef de chantier, poste deux, en bas de la pente.",
            "Du hast die Kupplung immer noch in der Tasche. Der Werftmeister, Bucht zwei, den Hang hinunter.",
            "Sigues con ese acoplador en el bolsillo. El jefe del astillero, muelle dos, cuesta abajo.",
            "Hai ancora quel giunto in tasca. Il capocantiere, baia due, giù per la discesa.",
            "Você ainda está com o acoplador no bolso. O chefe do estaleiro, baia dois, ladeira abaixo.",
        },
        // StoreDone
        new[]
        {
            "Quiet, isn't it? The yard hasn't rung down all day. I've filed you under H, for helpful.",
            "C'est calme, hein ? Le chantier n'a pas appelé de la journée. Je t'ai classé à S, comme serviable.",
            "Ruhig, nicht wahr? Die Werft hat den ganzen Tag nicht angerufen. Ich habe dich unter H abgelegt, wie hilfsbereit.",
            "Qué silencio, ¿eh? El astillero no ha llamado en todo el día. Te he archivado en la S, de servicial.",
            "Che pace, eh? Il cantiere non ha chiamato per tutto il giorno. Ti ho archiviato sotto la G, come gentile.",
            "Que sossego, não é? O estaleiro não ligou o dia todo. Arquivei você no P, de prestativo.",
        },
        // LiftPorter
        new[]
        {
            "Up, down, up, down. People say it's a career with prospects.",
            "Monter, descendre, monter, descendre. On dit que c'est un métier d'avenir.",
            "Rauf, runter, rauf, runter. Die Leute sagen, das sei ein Beruf mit Aussichten.",
            "Arriba, abajo, arriba, abajo. Dicen que es una carrera con futuro.",
            "Su, giù, su, giù. Dicono che sia un mestiere con delle prospettive.",
            "Sobe, desce, sobe, desce. Dizem que é uma carreira com futuro.",
        },
        // NookPorter
        new[]
        {
            "The big door opens for anything that comes up to it. Mostly that's me, with a crate.",
            "La grande porte s'ouvre pour tout ce qui s'en approche. La plupart du temps, c'est moi, avec une caisse.",
            "Das große Tor öffnet sich für alles, was davor steht. Meistens bin ich das, mit einer Kiste.",
            "La puerta grande se abre para todo lo que se le acerca. Casi siempre soy yo, con una caja.",
            "Il portone si apre per qualunque cosa gli si avvicini. Di solito sono io, con una cassa.",
            "O portão grande abre para qualquer coisa que chegue perto. Quase sempre sou eu, com uma caixa.",
        },
        // KeeperCar
        new[]
        {
            "Four hundred years my family has kept this hall. Students with brushes, yes. But you are the first racer to come in by the front door with a licence to show for it. A black car came through in the night, mind. It did not knock.",
            "Quatre cents ans que ma famille garde cette salle. Des étudiants avec des pinceaux, oui. Mais tu es le premier pilote à entrer par la grande porte, licence à l'appui. Une voiture noire est bien passée dans la nuit. Elle n'a pas frappé.",
            "Vierhundert Jahre hütet meine Familie diese Halle. Studenten mit Pinseln, ja. Aber du bist der erste Rennfahrer, der durch das Haupttor kommt und eine Lizenz vorzeigen kann. Ein schwarzer Wagen kam allerdings in der Nacht durch. Er hat nicht angeklopft.",
            "Cuatrocientos años lleva mi familia guardando esta sala. Estudiantes con pinceles, sí. Pero eres el primer piloto que entra por la puerta principal con una licencia que enseñar. Eso sí, un coche negro pasó de noche. No llamó.",
            "Da quattrocento anni la mia famiglia custodisce questa sala. Studenti con i pennelli, sì. Ma tu sei il primo pilota a entrare dalla porta principale con una licenza da mostrare. Una macchina nera è passata nella notte, bada. Non ha bussato.",
            "Há quatrocentos anos a minha família guarda este salão. Estudantes com pincéis, sim. Mas você é o primeiro piloto a entrar pela porta da frente com uma licença para mostrar. Um carro preto passou de noite, veja bem. Não bateu.",
        },
        // KeeperFoot
        new[]
        {
            "Welcome to Bù's house. Mind the students, mind the paint, and mind the road the Esmers have laid through the middle of it.",
            "Bienvenue dans la maison de Bù. Attention aux étudiants, à la peinture, et à la route que les Esmers ont tracée en plein milieu.",
            "Willkommen in Büs Haus. Achte auf die Studenten, auf die Farbe und auf die Straße, die die Esmer mitten hindurch gelegt haben.",
            "Bienvenido a la casa de Bú. Cuidado con los estudiantes, con la pintura y con la carretera que los Esmers han tendido por en medio.",
            "Benvenuto nella casa di Bù. Attento agli studenti, alla pittura, e alla strada che gli Esmer ci hanno fatto passare in mezzo.",
            "Bem-vindo à casa de Bu. Cuidado com os estudantes, com a tinta e com a estrada que os Esmers abriram bem no meio.",
        },
        // KeeperHint
        new[]
        {
            "Bù's day has three hours worth painting. The rest is just weather.",
            "La journée de Bù compte trois heures qui valent d'être peintes. Le reste, c'est de la météo.",
            "Büs Tag hat drei Stunden, die es wert sind, gemalt zu werden. Der Rest ist bloß Wetter.",
            "El día de Bú tiene tres horas que merecen pintarse. El resto es solo el tiempo que hace.",
            "La giornata di Bù ha tre ore che meritano d'essere dipinte. Il resto è solo meteo.",
            "O dia de Bu tem três horas que valem uma pintura. O resto é só o tempo que faz.",
        },
        // KeeperSanctum
        new[]
        {
            "The Sanctum! Open! My grandfather's grandfather never saw inside it. And you did it with a motor car.",
            "Le Sanctuaire ! Ouvert ! Le grand-père de mon grand-père n'en a jamais vu l'intérieur. Et tu l'as fait avec une automobile.",
            "Das Sanktum! Offen! Der Großvater meines Großvaters hat es nie von innen gesehen. Und du hast es mit einem Automobil geschafft.",
            "¡El Santuario! ¡Abierto! El abuelo de mi abuelo nunca lo vio por dentro. Y tú lo has hecho con un automóvil.",
            "Il Sacrario! Aperto! Il nonno di mio nonno non l'ha mai visto dentro. E tu ci sei riuscito con un'automobile.",
            "O Santuário! Aberto! O avô do meu avô nunca viu lá dentro. E você conseguiu com um automóvel.",
        },
        // StudentScaffold
        new[]
        {
            "We'd nearly finished cleaning her when they opened a road through the middle. Mind the paint.",
            "On avait presque fini de la nettoyer quand ils ont ouvert une route en plein milieu. Attention à la peinture.",
            "Wir waren fast fertig mit dem Reinigen, da haben sie mitten hindurch eine Straße eröffnet. Vorsicht mit der Farbe.",
            "Casi habíamos terminado de limpiarla cuando abrieron una carretera por en medio. Cuidado con la pintura.",
            "Avevamo quasi finito di pulirla quando hanno aperto una strada nel mezzo. Attento alla pittura.",
            "Estávamos quase acabando de limpá-la quando abriram uma estrada bem no meio. Cuidado com a tinta.",
        },
        // StudentSigns
        new[]
        {
            "Funny thing: the same three signs are cut into the floor downstairs.",
            "C'est drôle : les trois mêmes signes sont gravés dans le sol, en bas.",
            "Komisch: Dieselben drei Zeichen sind unten in den Boden gehauen.",
            "Qué curioso: los mismos tres signos están tallados en el suelo de abajo.",
            "Curioso: gli stessi tre segni sono incisi nel pavimento di sotto.",
            "Engraçado: os mesmos três sinais estão talhados no chão lá embaixo.",
        },
        // StudentCamp
        new[]
        {
            "The Dean says it's fieldwork. I say it's sand.",
            "Le Doyen dit que c'est du travail de terrain. Moi, je dis que c'est du sable.",
            "Der Dekan sagt, es sei Feldarbeit. Ich sage, es ist Sand.",
            "El Decano dice que es trabajo de campo. Yo digo que es arena.",
            "Il Decano dice che è lavoro sul campo. Io dico che è sabbia.",
            "O Reitor diz que é trabalho de campo. Eu digo que é areia.",
        },
        // StudentDig
        new[]
        {
            "The great doors only open for something heavy. We tried the Dean. Now we go round by the broken wall.",
            "Les grandes portes ne s'ouvrent que pour quelque chose de lourd. On a essayé avec le Doyen. Maintenant, on passe par le mur écroulé.",
            "Die großen Tore öffnen sich nur für etwas Schweres. Wir haben es mit dem Dekan versucht. Jetzt gehen wir an der eingestürzten Mauer vorbei.",
            "Las grandes puertas solo se abren para algo pesado. Probamos con el Decano. Ahora rodeamos por el muro roto.",
            "Le grandi porte si aprono solo per qualcosa di pesante. Abbiamo provato col Decano. Ora giriamo dal muro rotto.",
            "As grandes portas só se abrem para algo pesado. Tentamos com o Reitor. Agora damos a volta pelo muro quebrado.",
        },
        // Miner
        new[]
        {
            "Forty years I rode this cart round the temple. Then they laid a road through it, and the rails stop here. I'm waiting for someone to move the road.",
            "Quarante ans que je fais le tour du temple dans ce wagonnet. Puis ils ont tracé une route à travers, et les rails s'arrêtent ici. J'attends que quelqu'un déplace la route.",
            "Vierzig Jahre bin ich mit dieser Lore um den Tempel gefahren. Dann haben sie eine Straße hindurchgelegt, und die Schienen enden hier. Ich warte, bis jemand die Straße verlegt.",
            "Cuarenta años di vueltas al templo en esta vagoneta. Luego tendieron una carretera por en medio, y los raíles acaban aquí. Espero a que alguien mueva la carretera.",
            "Per quarant'anni ho girato il tempio su questo carrello. Poi ci hanno fatto passare una strada, e le rotaie finiscono qui. Aspetto che qualcuno sposti la strada.",
            "Quarenta anos andei neste vagonete em volta do templo. Aí abriram uma estrada no meio, e os trilhos acabam aqui. Estou esperando alguém mudar a estrada de lugar.",
        },
        // Sanctum
        new[]
        {
            "\"BÙ LOVED THOSE WHO WENT FAST AND CAME BACK.\"",
            "\"BÙ AIMAIT CEUX QUI ALLAIENT VITE ET QUI REVENAIENT.\"",
            "\"BÜ LIEBTE JENE, DIE SCHNELL FUHREN UND ZURÜCKKAMEN.\"",
            "\"BÚ AMABA A QUIENES IBAN RÁPIDO Y VOLVÍAN.\"",
            "\"BÙ AMAVA COLORO CHE ANDAVANO VELOCI E TORNAVANO.\"",
            "\"BU AMAVA AQUELES QUE IAM RÁPIDO E VOLTAVAM.\"",
        },
        // Foreman
        new[]
        {
            "Cabin, lamps, crates: the yard starts here. Through the gate and keep going down. You can't miss her. She's the size of the temple.",
            "Baraque, projecteurs, caisses : le chantier commence ici. Passe le portail et continue à descendre. Tu ne peux pas le rater. Il a la taille du temple.",
            "Baracke, Lampen, Kisten: Hier beginnt die Werft. Durch das Tor und immer weiter hinunter. Du kannst sie nicht verfehlen. Sie ist so groß wie der Tempel.",
            "Caseta, focos, cajas: el astillero empieza aquí. Cruza la puerta y sigue bajando. No tiene pérdida. Es del tamaño del templo.",
            "Baracca, fari, casse: il cantiere comincia qui. Passa il cancello e continua a scendere. Non puoi sbagliare. È grande quanto il tempio.",
            "Cabine, holofotes, caixas: o estaleiro começa aqui. Passe o portão e continue descendo. Não tem como errar. Ele é do tamanho do templo.",
        },
        // CookFlask (Dottie's flask: RaceTrackStory.CoffeeStops)
        new[]
        {
            "Is that a flask? Hand it over. Yard coffee: black as engine oil, and about as thick.",
            "C'est un thermos, ça ? Donne. Le café du chantier : noir comme de l'huile de moteur, et presque aussi épais.",
            "Ist das eine Thermosflasche? Her damit. Werftkaffee: schwarz wie Motoröl und fast genauso dick.",
            "¿Eso es un termo? Pásamelo. Café del astillero: negro como el aceite de motor, y casi igual de espeso.",
            "Quello è un thermos? Dammelo. Caffè del cantiere: nero come l'olio motore, e quasi altrettanto denso.",
            "Isso é um termo? Passa para cá. Café do estaleiro: preto como óleo de motor, e quase tão grosso.",
        },
    };
}
