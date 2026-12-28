namespace LBAAssembler.Terrain;

// What the Emerald Moon's crew outside say (RaceTrackStory.MoonApron.cs; the plan of 2026-12-28, section "Outside"): each of them a line in
// each of the chapter's three states -- HAL down and all of it done by hand, HAL awake, the race won -- and the station's horns. In the
// order the text files take: English, French, German, Spanish, Italian, Portuguese.
internal static partial class RaceTrackStory
{
    internal enum ApronLine
    {
        MarshalHand, MarshalAwake, MarshalWon, LoaderHand, LoaderLater, TyresHand, TyresLater, FuelHand, FuelAwake, FuelWon, BaggageHand, BaggageAwake, BaggageWon,
        LampHand, LampAwake, LampWon, SurveyBefore, SurveyWon, RoverHand, RoverAwake, RoverWon, RunnerHand, RunnerLater, KeeperHand, KeeperLater, SweeperBefore, SweeperWon,
        PolishAwake, PolishWon, LightsHand, LightsAwake, LightsWon,
        CryHal, CryZx, TanOpen, TanWon,
        // (the Moon post: the marshal and the surveyor as each takes a parcel -- RaceTrackStory.MoonPost.cs)
        MarshalPost, SurveyPost,
    }
    private static readonly string[][] ApronLines =
    {
        // the apron's marshal, two light wands
        new[]
        {
            "No HAL, no beacons. I wave these at anything that moves. You moved.",
            "Pas de HAL, pas de balises. J'agite ça devant tout ce qui bouge. Tu as bougé.",
            "Kein HAL, keine Leuchtfeuer. Ich winke damit allem zu, was sich bewegt. Du hast dich bewegt.",
            "Sin HAL no hay balizas. Le hago señas con esto a todo lo que se mueve. Tú te has movido.",
            "Niente HAL, niente segnali. Agito queste davanti a tutto ciò che si muove. Tu ti sei mosso.",
            "Sem HAL não há balizas. Aceno com isto a tudo o que se mexe. Tu mexeste-te.",
        },
        new[]
        {
            "The beacons are back. I still wave. It's a calling.",
            "Les balises sont revenues. Je fais toujours signe. C'est une vocation.",
            "Die Leuchtfeuer sind wieder an. Ich winke trotzdem. Es ist eine Berufung.",
            "Las balizas han vuelto. Yo sigo haciendo señas. Es una vocación.",
            "I segnali sono tornati. Io agito ancora. È una vocazione.",
            "As balizas voltaram. Eu continuo a acenar. É uma vocação.",
        },
        new[]
        {
            "Something left here in the night without my wands. I only wave for those who ask.",
            "Quelque chose est parti d'ici cette nuit sans mes bâtons. Je ne fais signe qu'à ceux qui le demandent.",
            "Irgendetwas ist hier in der Nacht ohne meine Leuchtstäbe abgeflogen. Ich winke nur denen, die darum bitten.",
            "Algo salió de aquí anoche sin mis bastones. Yo solo hago señas a quien me lo pide.",
            "Qualcosa è partito da qui stanotte senza le mie bacchette. Io le agito solo per chi lo chiede.",
            "Alguma coisa saiu daqui de noite sem os meus bastões. Eu só aceno a quem pede.",
        },
        // the two loaders and the tyres
        new[]
        {
            "Forty crates. HAL's lifter does it in a minute. Today we are the lifter.",
            "Quarante caisses. L'élévateur de HAL fait ça en une minute. Aujourd'hui, l'élévateur, c'est nous.",
            "Vierzig Kisten. HALs Stapler schafft das in einer Minute. Heute sind wir der Stapler.",
            "Cuarenta cajas. La carretilla de HAL lo hace en un minuto. Hoy la carretilla somos nosotros.",
            "Quaranta casse. Il muletto di HAL lo fa in un minuto. Oggi il muletto siamo noi.",
            "Quarenta caixas. O empilhador do HAL faz isto num minuto. Hoje o empilhador somos nós.",
        },
        new[]
        {
            "The lifter's back on. I'm holding this one out of spite.",
            "L'élévateur remarche. Celle-ci, je la garde par dépit.",
            "Der Stapler läuft wieder. Die hier halte ich aus Trotz.",
            "La carretilla vuelve a funcionar. Esta la sujeto por despecho.",
            "Il muletto è ripartito. Questa la tengo per dispetto.",
            "O empilhador já trabalha. Esta seguro-a eu por despeito.",
        },
        new[]
        {
            "Don't ask what's in them. I carry, I don't read.",
            "Ne me demande pas ce qu'il y a dedans. Je porte, je ne lis pas.",
            "Frag nicht, was drin ist. Ich trage, ich lese nicht.",
            "No preguntes qué hay dentro. Yo cargo, no leo.",
            "Non chiedermi cosa c'è dentro. Io porto, non leggo.",
            "Não perguntes o que têm dentro. Eu carrego, não leio.",
        },
        new[]
        {
            "Tyres. Forty crates of tyres. Somebody told the Esmers there was a race.",
            "Des pneus. Quarante caisses de pneus. Quelqu'un a dit aux Esmers qu'il y avait une course.",
            "Reifen. Vierzig Kisten Reifen. Jemand hat den Esmern erzählt, es gäbe ein Rennen.",
            "Neumáticos. Cuarenta cajas de neumáticos. Alguien les dijo a los Esmers que había una carrera.",
            "Gomme. Quaranta casse di gomme. Qualcuno ha detto agli Esmer che c'era una corsa.",
            "Pneus. Quarenta caixas de pneus. Alguém disse aos Esmers que havia uma corrida.",
        },
        // the fuel hand at the bowser
        new[]
        {
            "The pump's locked. HAL counts every drop, and he isn't counting.",
            "La pompe est bloquée. HAL compte chaque goutte, et là, il ne compte plus.",
            "Die Pumpe ist gesperrt. HAL zählt jeden Tropfen, und er zählt gerade nicht.",
            "La bomba está bloqueada. HAL cuenta cada gota, y ahora no está contando.",
            "La pompa è bloccata. HAL conta ogni goccia, e adesso non sta contando.",
            "A bomba está bloqueada. O HAL conta cada gota, e agora não está a contar.",
        },
        new[]
        {
            "Full tanks for the Otringal run. Gazogem. It says De La Fontaine on every drum.",
            "Le plein pour le vol d'Otringal. Du gazogem. Il y a écrit De La Fontaine sur chaque fût.",
            "Volle Tanks für den Flug nach Otringal. Gazogem. Auf jedem Fass steht De La Fontaine.",
            "Depósitos llenos para el vuelo a Otringal. Gazogem. En cada bidón pone De La Fontaine.",
            "Serbatoi pieni per il volo di Otringal. Gazogem. Su ogni fusto c'è scritto De La Fontaine.",
            "Depósitos cheios para o voo de Otringal. Gazogem. Em cada bidão está escrito De La Fontaine.",
        },
        new[]
        {
            "I'm a drum short since last night. HAL will have it in his log. He logs it when I sneeze.",
            "Il me manque un fût depuis hier soir. HAL doit l'avoir dans son journal. Il y note même quand j'éternue.",
            "Seit gestern Nacht fehlt mir ein Fass. HAL hat es bestimmt im Protokoll. Er protokolliert sogar, wenn ich niese.",
            "Me falta un bidón desde anoche. HAL lo tendrá en su registro. Anota hasta cuando estornudo.",
            "Da ieri notte mi manca un fusto. HAL l'avrà nel suo registro. Annota perfino quando starnutisco.",
            "Falta-me um bidão desde ontem à noite. O HAL deve tê-lo no registo. Ele até aponta quando espirro.",
        },
        // the baggage driver, his barrow and the cart
        new[]
        {
            "The cart won't start without HAL's say-so. This barrow never asked anyone.",
            "Le chariot ne démarre pas sans l'accord de HAL. Cette brouette n'a jamais rien demandé à personne.",
            "Der Wagen fährt nicht ohne HALs Erlaubnis. Diese Schubkarre hat noch nie jemanden gefragt.",
            "El carro no arranca sin el permiso de HAL. Esta carretilla nunca le ha preguntado a nadie.",
            "Il carrello non parte senza il permesso di HAL. Questa carriola non ha mai chiesto niente a nessuno.",
            "O carrinho não anda sem o HAL deixar. Este carro de mão nunca perguntou nada a ninguém.",
        },
        new[]
        {
            "Mind the cart. It drives itself and it has opinions.",
            "Attention au chariot. Il se conduit tout seul et il a des opinions.",
            "Vorsicht, der Wagen. Er fährt von allein und er hat eine eigene Meinung.",
            "Cuidado con el carro. Se conduce solo y tiene opiniones.",
            "Attento al carrello. Si guida da solo e ha le sue opinioni.",
            "Cuidado com o carrinho. Conduz-se sozinho e tem opiniões.",
        },
        new[]
        {
            "That's the marshal's flags going aboard. She travels with the Cup.",
            "Ce sont les drapeaux de la commissaire qu'on embarque. Elle voyage avec la Coupe.",
            "Das sind die Flaggen der Rennleiterin, die an Bord gehen. Sie reist mit dem Pokal.",
            "Son las banderas de la comisaria, que suben a bordo. Viaja con la Copa.",
            "Sono le bandiere della commissaria che salgono a bordo. Lei viaggia con la Coppa.",
            "São as bandeiras da comissária a embarcar. Ela viaja com a Taça.",
        },
        // the lamp man
        new[]
        {
            "Every lamp on the apron, by hand. With a match. Out here. Think about it.",
            "Toutes les lampes de l'aire, à la main. Avec une allumette. Dehors, ici. Réfléchis-y.",
            "Jede Lampe auf dem Vorfeld, von Hand. Mit einem Streichholz. Hier draußen. Denk mal darüber nach.",
            "Todas las lámparas de la pista, a mano. Con una cerilla. Aquí fuera. Piénsalo.",
            "Tutte le lampade del piazzale, a mano. Con un fiammifero. Qui fuori. Pensaci.",
            "Todas as lâmpadas da placa, à mão. Com um fósforo. Cá fora. Pensa nisso.",
        },
        new[]
        {
            "On at dusk, off at dawn. There's no dusk up here. HAL decides.",
            "Allumées au crépuscule, éteintes à l'aube. Il n'y a pas de crépuscule ici. C'est HAL qui décide.",
            "An in der Dämmerung, aus im Morgengrauen. Hier oben gibt es keine Dämmerung. HAL entscheidet.",
            "Se encienden al anochecer y se apagan al alba. Aquí arriba no anochece. HAL decide.",
            "Accese al tramonto, spente all'alba. Quassù non c'è tramonto. Decide HAL.",
            "Acesas ao anoitecer, apagadas ao amanhecer. Cá em cima não anoitece. O HAL é que decide.",
        },
        new[]
        {
            "Dark as a boot last night, with HAL shouting. I heard an engine all the same. It purred. Nothing of ours purrs.",
            "Noir comme dans un four la nuit dernière, et HAL qui criait. J'ai quand même entendu un moteur. Il ronronnait. Rien de ce qu'on a ne ronronne.",
            "Stockfinster letzte Nacht, und HAL hat geschrien. Ich habe trotzdem einen Motor gehört. Er schnurrte. Von unseren schnurrt keiner.",
            "Anoche estaba oscuro como boca de lobo, y HAL gritando. Aun así oí un motor. Ronroneaba. Nada nuestro ronronea.",
            "Buio pesto la notte scorsa, con HAL che urlava. Ho sentito lo stesso un motore. Faceva le fusa. Niente di nostro fa le fusa.",
            "Escuro como breu na noite passada, e o HAL aos gritos. Mesmo assim ouvi um motor. Ronronava. Nada do que é nosso ronrona.",
        },
        // the surveyor
        new[]
        {
            "The Moon moved three millimetres last year. Nobody will tell me who pushed.",
            "La Lune a bougé de trois millimètres l'an dernier. Personne ne veut me dire qui a poussé.",
            "Der Mond hat sich letztes Jahr drei Millimeter bewegt. Niemand will mir sagen, wer geschoben hat.",
            "La Luna se movió tres milímetros el año pasado. Nadie quiere decirme quién empujó.",
            "L'anno scorso la Luna si è spostata di tre millimetri. Nessuno vuole dirmi chi ha spinto.",
            "A Lua mexeu-se três milímetros no ano passado. Ninguém me quer dizer quem empurrou.",
        },
        new[]
        {
            "Three loops and a jump over the reactor, and you ask me if the ground is safe. It's emerald. It will outlive us.",
            "Trois loopings et un saut par-dessus le réacteur, et tu me demandes si le sol est sûr. C'est de l'émeraude. Il nous survivra.",
            "Drei Loopings und ein Sprung über den Reaktor, und du fragst mich, ob der Boden sicher ist. Das ist Smaragd. Der überlebt uns alle.",
            "Tres rizos y un salto sobre el reactor, y me preguntas si el suelo es seguro. Es esmeralda. Nos sobrevivirá.",
            "Tre giri della morte e un salto sopra il reattore, e mi chiedi se il terreno è sicuro. È smeraldo. Ci sopravviverà.",
            "Três loopings e um salto por cima do reator, e perguntas-me se o chão é seguro. É esmeralda. Vai durar mais do que nós.",
        },
        // the rover's mechanic
        new[]
        {
            "The guard's spare rover. He wants it faster than HAL. I want a spanner that fits.",
            "Le rover de secours du garde. Il le veut plus rapide que HAL. Moi, je veux une clé qui aille.",
            "Der Ersatzrover des Wächters. Er will ihn schneller als HAL. Ich will einen Schraubenschlüssel, der passt.",
            "El vehículo lunar de repuesto del guardia. Lo quiere más rápido que HAL. Yo quiero una llave que encaje.",
            "Il rover di riserva della guardia. Lo vuole più veloce di HAL. Io voglio una chiave che vada bene.",
            "O rover de reserva do guarda. Ele quere-o mais rápido do que o HAL. Eu quero uma chave que sirva.",
        },
        new[]
        {
            "He's out there in the other one. If he beats HAL I'll eat this wheel.",
            "Il est là-bas dans l'autre. S'il bat HAL, je mange cette roue.",
            "Er ist da draußen in dem anderen. Wenn er HAL schlägt, esse ich dieses Rad.",
            "Está ahí fuera en el otro. Si le gana a HAL, me como esta rueda.",
            "È là fuori con l'altro. Se batte HAL, mi mangio questa ruota.",
            "Ele anda por aí no outro. Se ganhar ao HAL, como esta roda.",
        },
        new[]
        {
            "Third, in a rover. Be kind to him.",
            "Troisième, en rover. Sois gentil avec lui.",
            "Dritter, in einem Rover. Sei nett zu ihm.",
            "Tercero, en un vehículo lunar. Sé amable con él.",
            "Terzo, con un rover. Sii gentile con lui.",
            "Terceiro, num rover. Sê simpático com ele.",
        },
        // the runner between Dispatch and the square door
        new[]
        {
            "Chits! Dispatch writes, I run, the square door signs. HAL did this in his sleep.",
            "Des bordereaux ! Le bureau des départs écrit, je cours, la porte carrée signe. HAL faisait ça en dormant.",
            "Zettel! Die Abfertigung schreibt, ich renne, die quadratische Tür unterschreibt. HAL hat das im Schlaf gemacht.",
            "¡Vales! Despachos escribe, yo corro, la puerta cuadrada firma. HAL lo hacía dormido.",
            "Bolle! L'ufficio partenze scrive, io corro, la porta quadrata firma. HAL lo faceva dormendo.",
            "Guias! O despacho escreve, eu corro, a porta quadrada assina. O HAL fazia isto a dormir.",
        },
        new[]
        {
            "Nobody needs a runner now. I've kept the shoes.",
            "Plus personne n'a besoin d'un coureur. J'ai gardé les chaussures.",
            "Jetzt braucht niemand mehr einen Läufer. Die Schuhe habe ich behalten.",
            "Ya nadie necesita un corredor. Me he quedado las zapatillas.",
            "Ormai nessuno ha bisogno di un corridore. Le scarpe le ho tenute.",
            "Agora ninguém precisa de um estafeta. Fiquei com os sapatos.",
        },
        // the X door's keeper at the crank
        new[]
        {
            "Forty turns to open, forty to shut. In you go. Don't change your mind.",
            "Quarante tours pour ouvrir, quarante pour fermer. Entre. Ne change pas d'avis.",
            "Vierzig Umdrehungen zum Öffnen, vierzig zum Schließen. Rein mit dir. Überleg es dir nicht anders.",
            "Cuarenta vueltas para abrir, cuarenta para cerrar. Adentro. No cambies de idea.",
            "Quaranta giri per aprire, quaranta per chiudere. Entra pure. Non cambiare idea.",
            "Quarenta voltas para abrir, quarenta para fechar. Entra lá. Não mudes de ideias.",
        },
        new[]
        {
            "It opens itself again. I miss the handle. No, I don't.",
            "Elle s'ouvre de nouveau toute seule. La manivelle me manque. Non, en fait, non.",
            "Sie geht wieder von allein auf. Mir fehlt die Kurbel. Nein, doch nicht.",
            "Vuelve a abrirse sola. Echo de menos la manivela. No, qué va.",
            "Si apre di nuovo da sola. Mi manca la manovella. No, non è vero.",
            "Já se abre outra vez sozinha. Tenho saudades da manivela. Não, não tenho.",
        },
        // the sweeper
        new[]
        {
            "Emerald dust. A fortune on Twinsun. Up here it gets in the airlocks.",
            "De la poussière d'émeraude. Une fortune sur Twinsun. Ici, ça se met dans les sas.",
            "Smaragdstaub. Auf Twinsun ein Vermögen. Hier oben setzt er sich in die Schleusen.",
            "Polvo de esmeralda. Una fortuna en Twinsun. Aquí arriba se mete en las esclusas.",
            "Polvere di smeraldo. Una fortuna su Twinsun. Quassù si infila nelle camere stagne.",
            "Pó de esmeralda. Uma fortuna em Twinsun. Cá em cima mete-se nas câmaras de ar.",
        },
        new[]
        {
            "They tell me you won. I had my back to it. Somebody has to.",
            "On me dit que tu as gagné. J'avais le dos tourné. Il faut bien que quelqu'un s'y colle.",
            "Man sagt mir, du hast gewonnen. Ich stand mit dem Rücken dazu. Einer muss ja.",
            "Me dicen que has ganado. Yo estaba de espaldas. Alguien tiene que hacerlo.",
            "Mi dicono che hai vinto. Io davo le spalle alla corsa. Qualcuno deve pur farlo.",
            "Dizem-me que ganhaste. Eu estava de costas. Alguém tem de ser.",
        },
        // HAL's pit mechanic
        new[]
        {
            "He's never lost. I only polish.",
            "Il n'a jamais perdu. Moi, je ne fais qu'astiquer.",
            "Er hat noch nie verloren. Ich poliere nur.",
            "No ha perdido nunca. Yo solo abrillanto.",
            "Non ha mai perso. Io lucido e basta.",
            "Ele nunca perdeu. Eu só dou lustro.",
        },
        new[]
        {
            "He's taking it well. He's recalculating you.",
            "Il le prend bien. Il est en train de te recalculer.",
            "Er nimmt es gut auf. Er berechnet dich gerade neu.",
            "Se lo toma bien. Te está recalculando.",
            "La sta prendendo bene. Ti sta ricalcolando.",
            "Ele está a encarar bem a coisa. Está a recalcular-te.",
        },
        // the start lights' electrician
        new[]
        {
            "It isn't the bulbs. I've changed them twice. It's him indoors.",
            "Ce ne sont pas les ampoules. Je les ai changées deux fois. C'est l'autre, à l'intérieur.",
            "An den Birnen liegt es nicht. Ich habe sie zweimal gewechselt. Es liegt an dem da drinnen.",
            "No son las bombillas. Las he cambiado dos veces. Es ese de ahí dentro.",
            "Non sono le lampadine. Le ho cambiate due volte. È quello là dentro.",
            "Não são as lâmpadas. Já as mudei duas vezes. É aquele lá dentro.",
        },
        new[]
        {
            "All five lit. Don't tell him I doubted him.",
            "Les cinq sont allumés. Ne lui dis pas que j'ai douté de lui.",
            "Alle fünf leuchten. Sag ihm nicht, dass ich an ihm gezweifelt habe.",
            "Las cinco encendidas. No le digas que dudé de él.",
            "Tutte e cinque accese. Non dirgli che ho dubitato di lui.",
            "As cinco acesas. Não lhe digas que duvidei dele.",
        },
        new[]
        {
            "Lights off for a week now. Bliss.",
            "Feux éteints pour une semaine. Le bonheur.",
            "Eine Woche lang Licht aus. Herrlich.",
            "Luces apagadas durante una semana. Qué gloria.",
            "Luci spente per una settimana. Che pace.",
            "Luzes apagadas durante uma semana. Que maravilha.",
        },
        // the station's horns: HAL's cry while he is down (the game's own two, TEXT.HQR 546 and 545, said over the horns instead), the station's call
        new[] { "HAL!!", "HAL !!", "HAL!!", "¡¡HAL!!", "HAL!!", "HAL!!" },
        new[] { "ZX81!!", "ZX81 !!", "ZX81!!", "¡¡ZX81!!", "ZX81!!", "ZX81!!" },
        new[]
        {
            "Emerald Station is open. Cup racers to the grid.",
            "La station Émeraude est ouverte. Les pilotes de la Coupe sur la grille.",
            "Die Smaragdstation ist geöffnet. Pokalfahrer an den Start.",
            "La Estación Esmeralda está abierta. Pilotos de la Copa, a la parrilla.",
            "La Stazione Smeraldo è aperta. Piloti della Coppa in griglia.",
            "A Estação Esmeralda está aberta. Pilotos da Taça para a grelha.",
        },
        new[]
        {
            "Emerald Station congratulates the winner. Station staff will stop cheering and return to work.",
            "La station Émeraude félicite le vainqueur. Le personnel de la station est prié de cesser d'applaudir et de reprendre le travail.",
            "Die Smaragdstation gratuliert dem Sieger. Das Stationspersonal hört auf zu jubeln und geht wieder an die Arbeit.",
            "La Estación Esmeralda felicita al ganador. El personal de la estación dejará de vitorear y volverá al trabajo.",
            "La Stazione Smeraldo si congratula con il vincitore. Il personale della stazione smetta di esultare e torni al lavoro.",
            "A Estação Esmeralda dá os parabéns ao vencedor. O pessoal da estação vai parar de festejar e voltar ao trabalho.",
        },
        // MarshalPost
        new[]
        {
            "Batteries! My wands have been running on good will since Tuesday. Stand back, I'm going to be bright.",
            "Des piles ! Depuis mardi, mes bâtons marchaient à la bonne volonté. Recule, je vais briller.",
            "Batterien! Seit Dienstag laufen meine Leuchtstäbe auf gutem Willen. Zurücktreten, jetzt wird es hell.",
            "¡Pilas! Mis bastones llevan desde el martes funcionando con buena voluntad. Apártate, que voy a brillar.",
            "Le pile! Da martedì le mie bacchette vanno avanti a buona volontà. Fatti indietro, sto per splendere.",
            "Pilhas! Desde terça os meus bastões funcionam na base da boa vontade. Para trás, que eu vou brilhar.",
        },
        // SurveyPost
        new[]
        {
            "A new tape measure! The old one had us all four centimetres too far to the left.",
            "Un mètre ruban neuf ! Avec l'ancien, nous étions tous quatre centimètres trop à gauche.",
            "Ein neues Maßband! Nach dem alten standen wir allesamt vier Zentimeter zu weit links.",
            "¡Una cinta métrica nueva! Según la vieja, estábamos todos cuatro centímetros demasiado a la izquierda.",
            "Un metro nuovo! Secondo quello vecchio eravamo tutti quattro centimetri troppo a sinistra.",
            "Uma fita métrica nova! Pela antiga, estávamos todos quatro centímetros mais para a esquerda do que devíamos.",
        },
    };
}
