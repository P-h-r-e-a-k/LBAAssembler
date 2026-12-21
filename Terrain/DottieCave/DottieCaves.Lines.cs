namespace LBAAssembler.Terrain.DottieCave;

// Dottie's caves' lines, Twinsen's own (the hero's script says them), in English, French, German, Spanish, Italian and European Portuguese.
// Dottie's notes themselves (16 on the valve wall, 17 in the chest) are not here: the engine shows a note found as read from her book
// (RaceTrackStory.CoffeeHunt), from the hunt's shared texts -- here only Twinsen's lead-in to each.
internal static partial class DottieCaves
{
    public enum Line
    {
        WallLead, WallAgain, ValveWhichOrder, ValvesDone, Wrong, Opened, GrateShut, Boiler,
        ChestLead, ChestEmpty, ChestStuck, MapTable, Gramophone, Stove, Cot, Poster,
    }

    internal static readonly string[][] Lines =
    {
        new[]
        {
            "Paint on the rock, in Dottie's hand! Another of her notes.",
            "De la peinture sur la roche, de la main de Dottie ! Encore une de ses notes.",
            "Farbe auf dem Felsen, in Dotties Handschrift! Noch eine ihrer Notizen.",
            "¡Pintura en la roca, con la letra de Dottie! Otra de sus notas.",
            "Vernice sulla roccia, scritta da Dottie! Un'altra delle sue note.",
            "Tinta na rocha, com a letra da Dottie! Mais uma das notas dela.",
        },
        new[]
        {
            "Dottie's painted note. I've copied it into her book.",
            "La note peinte de Dottie. Je l'ai recopiée dans son carnet.",
            "Dotties aufgemalte Notiz. Ich habe sie in ihr Buch abgeschrieben.",
            "La nota pintada de Dottie. Ya la he copiado en su cuaderno.",
            "La nota dipinta di Dottie. L'ho già ricopiata nel suo quaderno.",
            "A nota pintada da Dottie. Já a copiei para o caderno dela.",
        },
        new[]
        {
            "Three valves, with one, two and three coffee beans on their tags: Mild, Medium and Strong. But in what order? Dottie must have left word somewhere in here.",
            "Trois vannes, avec un, deux et trois grains de café sur leurs étiquettes : Doux, Moyen et Corsé. Mais dans quel ordre ? Dottie a dû laisser un mot quelque part par ici.",
            "Drei Ventile, mit einer, zwei und drei Kaffeebohnen auf ihren Schildern: Mild, Mittel und Stark. Aber in welcher Reihenfolge? Dottie hat hier drinnen sicher irgendwo einen Hinweis hinterlassen.",
            "Tres válvulas, con uno, dos y tres granos de café en sus etiquetas: Suave, Medio y Fuerte. Pero ¿en qué orden? Dottie tiene que haber dejado una pista por aquí dentro.",
            "Tre valvole, con uno, due e tre chicchi di caffè sulle targhette: Leggero, Medio e Forte. Ma in che ordine? Dottie deve aver lasciato un indizio da qualche parte qui dentro.",
            "Três válvulas, com um, dois e três grãos de café nas etiquetas: Suave, Médio e Forte. Mas por que ordem? A Dottie deve ter deixado uma pista algures aqui dentro.",
        },
        new[]
        {
            "All three valves are open. The coffee's flowing!",
            "Les trois vannes sont ouvertes. Le café coule !",
            "Alle drei Ventile sind offen. Der Kaffee läuft!",
            "Las tres válvulas están abiertas. ¡El café ya corre!",
            "Tutte e tre le valvole sono aperte. Il caffè scorre!",
            "As três válvulas estão abertas. O café está a correr!",
        },
        new[]
        {
            "Pssshhh! Steam everywhere, and the valves have spun back shut. That's not how Dottie brews it.",
            "Pssshhh ! De la vapeur partout, et les vannes se sont refermées d'un coup. Ce n'est pas comme ça que Dottie fait son café.",
            "Pssshhh! Überall Dampf, und die Ventile haben sich wieder zugedreht. So kocht Dottie ihren Kaffee nicht.",
            "¡Pssshhh! Vapor por todas partes, y las válvulas se han vuelto a cerrar de golpe. Así no prepara Dottie su café.",
            "Pssshhh! Vapore dappertutto, e le valvole si sono richiuse di colpo. Non è così che Dottie fa il caffè.",
            "Pssshhh! Vapor por todo o lado, e as válvulas voltaram a fechar-se de repente. Não é assim que a Dottie faz o café.",
        },
        new[]
        {
            "Click... clunk! The boiler's worked the grate, and it's swung open!",
            "Clic... clonk ! La chaudière a actionné la grille, et elle s'est ouverte !",
            "Klick ... klonk! Der Kessel hat das Gitter bewegt – es ist aufgeschwungen!",
            "Clic... ¡clonc! La caldera ha movido la reja, ¡y se ha abierto!",
            "Clic... clonk! La caldaia ha azionato la grata, e si è aperta!",
            "Clique... clonc! A caldeira acionou a grade, e ela abriu-se!",
        },
        new[]
        {
            "An iron grate with no lock and no handle. The pipe from the boiler runs right up to it...",
            "Une grille en fer, sans serrure ni poignée. Le tuyau de la chaudière monte jusqu'à elle...",
            "Ein Eisengitter ohne Schloss und ohne Griff. Das Rohr vom Kessel führt genau bis dorthin ...",
            "Una reja de hierro, sin cerradura ni tirador. El tubo de la caldera llega justo hasta ella...",
            "Una grata di ferro, senza serratura né maniglia. Il tubo della caldaia arriva proprio fin lì...",
            "Uma grade de ferro, sem fechadura nem puxador. O cano da caldeira vai mesmo até ela...",
        },
        new[]
        {
            "A copper boiler, still warm. The three valves feed it.",
            "Une chaudière en cuivre, encore tiède. Les trois vannes l'alimentent.",
            "Ein Kupferkessel, noch warm. Die drei Ventile speisen ihn.",
            "Una caldera de cobre, todavía tibia. Las tres válvulas la alimentan.",
            "Una caldaia di rame, ancora tiepida. Le tre valvole la alimentano.",
            "Uma caldeira de cobre, ainda morna. As três válvulas alimentam-na.",
        },
        new[]
        {
            "Dottie's old tin chest... and inside, wrapped in a rally map...!",
            "La vieille malle en fer-blanc de Dottie... et dedans, enveloppé dans une carte de rallye... !",
            "Dotties alte Blechkiste ... und darin, in eine Rallyekarte gewickelt ...!",
            "El viejo baúl de hojalata de Dottie... ¡y dentro, envuelto en un mapa de rally...!",
            "Il vecchio baule di latta di Dottie... e dentro, avvolto in una mappa da rally...!",
            "O velho baú de lata da Dottie... e lá dentro, embrulhado num mapa de rali...!",
        },
        new[]
        {
            "The chest is empty now. It still smells of coffee.",
            "La malle est vide, maintenant. Elle sent encore le café.",
            "Die Kiste ist jetzt leer. Sie riecht noch nach Kaffee.",
            "El baúl está vacío. Todavía huele a café.",
            "Il baule ora è vuoto. Sa ancora di caffè.",
            "O baú agora está vazio. Ainda cheira a café.",
        },
        new[]
        {
            "The lid won't budge.",
            "Le couvercle ne bouge pas.",
            "Der Deckel rührt sich nicht.",
            "La tapa no se mueve.",
            "Il coperchio non si muove.",
            "A tampa não se mexe.",
        },
        new[]
        {
            "Her stage maps, with pace notes pencilled along every route. Dottie never missed a bend.",
            "Ses cartes d'étapes, avec des notes de copilote crayonnées le long de chaque parcours. Dottie ne ratait jamais un virage.",
            "Ihre Etappenkarten, entlang jeder Strecke Aufschriebe mit Bleistift. Dottie hat nie eine Kurve verpasst.",
            "Sus mapas de etapas, con notas de copiloto a lápiz a lo largo de cada recorrido. Dottie nunca se saltaba una curva.",
            "Le sue mappe delle prove speciali, con le note del navigatore a matita lungo ogni percorso. Dottie non ha mai mancato una curva.",
            "Os mapas das etapas dela, com notas de navegador a lápis ao longo de cada percurso. A Dottie nunca falhava uma curva.",
        },
        new[]
        {
            "A wind-up gramophone. The record is called \"Full Throttle Waltz\".",
            "Un gramophone à manivelle. Le disque s'appelle « La Valse Plein Gaz ».",
            "Ein Grammophon zum Aufziehen. Die Platte heißt „Vollgas-Walzer“.",
            "Un gramófono de manivela. El disco se llama «El vals a todo gas».",
            "Un grammofono a manovella. Il disco si intitola «Valzer a tutto gas».",
            "Um gramofone de manivela. O disco chama-se «A Valsa a Fundo».",
        },
        new[]
        {
            "Her camp stove and coffee pot, long cold.",
            "Son réchaud de camp et sa cafetière, froids depuis longtemps.",
            "Ihr Campingkocher und ihre Kaffeekanne, längst kalt.",
            "Su hornillo de campaña y su cafetera, fríos desde hace mucho.",
            "Il suo fornelletto da campo e la caffettiera, freddi da tempo.",
            "O fogareiro de campismo e a cafeteira dela, frios há muito tempo.",
        },
        new[]
        {
            "Her camp bed. A book lies open on the blanket: \"Co-driving by Ear\".",
            "Son lit de camp. Un livre est ouvert sur la couverture : « Copiloter à l'oreille ».",
            "Ihr Feldbett. Auf der Decke liegt ein aufgeschlagenes Buch: „Beifahren nach Gehör“.",
            "Su catre. Hay un libro abierto sobre la manta: «Copilotar de oído».",
            "La sua branda. Sulla coperta c'è un libro aperto: «Navigare a orecchio».",
            "A cama de campanha dela. Está um livro aberto em cima do cobertor: «Navegar de Ouvido».",
        },
        new[]
        {
            "\"Desert Rally\": a car flying off a dune in a cloud of dust. That must be Dottie in the co-driver's seat!",
            "« Rallye du Désert » : une voiture qui s'envole d'une dune dans un nuage de poussière. Ce doit être Dottie, à la place du copilote !",
            "„Wüstenrallye“: Ein Auto fliegt in einer Staubwolke über eine Düne. Das muss Dottie auf dem Beifahrersitz sein!",
            "«Rally del Desierto»: un coche saltando una duna en una nube de polvo. ¡Esa debe de ser Dottie en el asiento del copiloto!",
            "«Rally del Deserto»: un'auto che vola giù da una duna in una nuvola di polvere. Quella al posto del navigatore dev'essere Dottie!",
            "«Rali do Deserto»: um carro a voar de uma duna numa nuvem de pó. Aquela no lugar do navegador deve ser a Dottie!",
        },
    };
}
