using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's people: four Francos who work it, each with a word for Twinsen whatever the story's state (feedback_characters_always_talk).
// Their lines are the Francos' island's (its text file, 3 + 8: the farm's scene is island 8's), added by the room's install.
internal static partial class FarmRoom
{
    // the Francos' island's text file
    private const int FrancoTexts = 3 + 8;
    // (how near Twinsen is for Action to have a word)
    private const int TalkReach = 1300;

    public enum FarmLine { Manager, Milker, Gardener, EggCollector }

    // English, French, German, Spanish, Italian, Portuguese
    internal static readonly string[][] Lines =
    {
        new[]
        {
            "Welcome to the farm, lad! Up top they've got the refinery, down here we've got everything that keeps the village fed. Ants in the middle, greens to the east, hens to the west. And mind the eggs: they tick.",
            "Bienvenue à la ferme, mon garçon ! Là-haut, ils ont la raffinerie ; ici, on a tout ce qui nourrit le village. Les fourmis au milieu, les légumes à l'est, les poules à l'ouest. Et attention aux œufs : ils font tic-tac.",
            "Willkommen auf dem Hof, mein Junge! Oben haben sie die Raffinerie, hier unten haben wir alles, was das Dorf satt macht. Die Ameisen in der Mitte, das Gemüse im Osten, die Hühner im Westen. Und Vorsicht mit den Eiern: Die ticken.",
            "¡Bienvenido a la granja, muchacho! Arriba tienen la refinería; aquí abajo tenemos todo lo que da de comer al pueblo. Las hormigas en el medio, las verduras al este, las gallinas al oeste. Y cuidado con los huevos: hacen tictac.",
            "Benvenuto alla fattoria, ragazzo! Lassù hanno la raffineria, quaggiù abbiamo tutto quello che sfama il villaggio. Le formiche nel mezzo, le verdure a est, le galline a ovest. E attento alle uova: fanno tic-tac.",
            "Bem-vindo à quinta, rapaz! Lá em cima têm a refinaria; cá em baixo temos tudo o que dá de comer à aldeia. As formigas ao meio, os legumes a leste, as galinhas a oeste. E cuidado com os ovos: fazem tique-taque.",
        },
        new[]
        {
            "Our ants give the sweetest milk on Zeelich. They come in on their own at milking time, you only have to ring the bell. Just never stand at the front end: those jaws mean well, but they don't know their own strength.",
            "Nos fourmis donnent le lait le plus doux de Zeelich. Elles viennent toutes seules à l'heure de la traite, il suffit de sonner la cloche. Mais ne te mets jamais devant : leurs mâchoires sont gentilles, mais elles ne connaissent pas leur force.",
            "Unsere Ameisen geben die süßeste Milch auf Zeelich. Zur Melkzeit kommen sie von selbst, man muss nur die Glocke läuten. Stell dich bloß nie vorne hin: Ihre Kiefer meinen es gut, aber sie kennen ihre eigene Kraft nicht.",
            "Nuestras hormigas dan la leche más dulce de Zeelich. Vienen solas a la hora del ordeño, solo hay que tocar la campana. Pero nunca te pongas delante: sus mandíbulas tienen buena intención, pero no conocen su propia fuerza.",
            "Le nostre formiche danno il latte più dolce di Zeelich. Vengono da sole all'ora della mungitura, basta suonare la campana. Ma non metterti mai davanti: le loro mandibole hanno buone intenzioni, ma non conoscono la loro forza.",
            "As nossas formigas dão o leite mais doce de Zeelich. Vêm sozinhas à hora da ordenha, basta tocar o sino. Mas nunca te ponhas à frente delas: as mandíbulas têm boas intenções, mas não conhecem a própria força.",
        },
        new[]
        {
            "No sun reaches us down here, so we make our own. The purple lamps make the leaves think it's summer all year round. These lettuces have never seen a winter, lucky things.",
            "Le soleil ne descend jamais jusqu'ici, alors on fabrique le nôtre. Les lampes violettes font croire aux feuilles que c'est l'été toute l'année. Ces laitues n'ont jamais vu un hiver, les veinardes.",
            "Hier unten kommt keine Sonne hin, also machen wir uns unsere eigene. Die violetten Lampen lassen die Blätter glauben, es sei das ganze Jahr Sommer. Dieser Salat hat noch nie einen Winter gesehen, der Glückliche.",
            "Aquí abajo no llega el sol, así que fabricamos el nuestro. Las lámparas moradas hacen creer a las hojas que es verano todo el año. Estas lechugas nunca han visto un invierno, qué suerte tienen.",
            "Quaggiù il sole non arriva, così ce lo facciamo da soli. Le lampade viola fanno credere alle foglie che sia estate tutto l'anno. Queste lattughe non hanno mai visto un inverno, beate loro.",
            "O sol nunca chega cá abaixo, por isso fazemos o nosso. As lâmpadas roxas fazem as folhas acreditar que é verão o ano inteiro. Estas alfaces nunca viram um inverno, as sortudas.",
        },
        new[]
        {
            "Wind them up twice a day and they'll lay till their springs run down. The eggs are full of little cogs: the refinery buys them by the crate for spare parts. Whatever you do, don't try to fry one.",
            "On les remonte deux fois par jour et elles pondent jusqu'à ce que leur ressort soit détendu. Les œufs sont pleins de petits rouages : la raffinerie les achète à la caisse comme pièces détachées. Surtout, n'essaie pas d'en faire cuire un.",
            "Zweimal am Tag aufziehen, und sie legen, bis die Feder abgelaufen ist. Die Eier sind voller kleiner Zahnräder: Die Raffinerie kauft sie kistenweise als Ersatzteile. Und was du auch tust, versuch bloß nicht, eins zu braten.",
            "Se les da cuerda dos veces al día y ponen hasta que se les acaba el muelle. Los huevos están llenos de engranajes: la refinería los compra por cajas como piezas de repuesto. Hagas lo que hagas, no intentes freír uno.",
            "Si caricano due volte al giorno e depongono finché la molla non si scarica. Le uova sono piene di ingranaggi: la raffineria le compra a casse come pezzi di ricambio. Qualunque cosa tu faccia, non provare a friggerne uno.",
            "Dá-se-lhes corda duas vezes por dia e põem até a mola se esgotar. Os ovos estão cheios de rodinhas dentadas: a refinaria compra-os às caixas como peças sobresselentes. Faças o que fizeres, não tentes estrelar um.",
        },
    };

    // Who, which of the game's Francos (entity and body), where (the floor; units) and facing (0 south, 1024 east, 2048 north, 3072 west),
    // and the animation (0 standing)
    public sealed record Person(FarmLine Who, int Entity, int Body, int X, int Z, int Beta, int Anim = 0, int Y = FloorY);

    // (the game's: the old Franco, Leontine's skipper (entity 194), the farm's manager in the aisle, facing the door; the bearded Franco
    // bowler (163) the milker, in the parlour's pit; the Franco with the glass (127) the grow room's gardener; the Franco with the plates
    // (126) -- his stack the egg trays -- by the egg-laying house's packing table -- ScriptRoundTrip entityof). The sections say where
    // theirs stand (a property, not a field: the sections' spots are fields of other files, a partial class's static fields across files
    // start in no set order)
    public static Person[] Cast => new Person[]
    {
        // (the manager west of the door's line, facing the door where Twinsen comes in: east of it the signpost and the parlour's yield
        // board, which hid him)
        new(FarmLine.Manager, 194, 0, DoorX - 700, NorthFace + 1900, 1536),
        new(FarmLine.Milker, 163, 0, MilkerSpot.X, MilkerSpot.Z, MilkerSpot.Beta),
        new(FarmLine.Gardener, 127, 0, GardenerSpot.X, GardenerSpot.Z, GardenerSpot.Beta),
        new(FarmLine.EggCollector, 126, 0, EggCollectorSpot.X, EggCollectorSpot.Z, EggCollectorSpot.Beta),
    };

    // The people into the scene: their actors (each its life a word for Twinsen on Action, `say` its line's text)
    private static void AddPeople(SceneModel model, Dictionary<int, (string Life, string Track)> texts, Func<FarmLine, int> say)
    {
        foreach (var p in Cast)
        {
            var a = SceneOps.BlankActor(SceneGame.Lba2, p.X, p.Y, p.Z, p.Entity);
            a.Body = p.Body > 127 ? (sbyte)p.Body : p.Body; a.Anim = p.Anim; a.Beta = p.Beta; a.Flags = 0x1000;
            a.Armor = RaceTrackStory.WalkOverArmour; a.LifePoints = -1; a.Move = 0; a.CoulObj = RaceTrackStory.DefaultVoice;
            a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            texts[SceneOps.AddActor(model, a)] = ($@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({TalkReach} > distance(0))
        {{
            message({say(p.Who)});
        }}
    }}
}}
", Stop);
        }
    }
}
