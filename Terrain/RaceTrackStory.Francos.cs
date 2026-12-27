using System.IO;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The race mod's story on the Island of the Francos, chapter 7 (docs/LBRA_WALKTHROUGH.md; the build notes: docs/LBRA_STORY_SCRIPT.md).
// The island is built twice its size (the game's places doubled: x' = 2x - 229,376 in island coordinates, heights twice -- see
// RaceTrackStory.FrancoTunnels.cs); the story's people stand where the walkthrough has them (the user, 2026-12-14: "We should make the game
// match the walkthrough"):
//   - Arriving (the lava lake's win), Lyra at her plinth by the start: De La Fontaine's race and refinery (Q_FUEL 1); the radio rings,
//     Baldino's call.
//   - De La Fontaine (a copy of scene 175's actor 2, his family's) at the refinery's south gate, on the island's ground where the dirt road
//     from the village comes up to it (scene 260), facing down the road: who buys his gazogem is his business.
//   - The slick by the start line (Action there): Twinsen's two lines, the Can of GazoGem (item 15, Q_FUEL 2). Lyra then: a retired
//     colonel in the village reads fuel like a book, his name on his door -- and the holomap's arrow at his door (173's record, put there).
//   - Mr. Kurtz in his laboratory, scene 173, behind his door by his sign in the village (scene 262 on the doubled island): the game's own
//     Mr. Kurtz there (actor 2, entity 323, BODY 446 -- the race's laboratory's driver; his "lost my glasses" is IslandRetell's), standing
//     for the story while it needs him: his glasses -- the nurse has them, out with the pram (Q_FUEL 3), and the arrow at the village where
//     she walks (109's record, put on her round).
//   - The nurse (a copy of the nursery's nurse, scene 174's actor 2, entity 324, BODY 447 -- the race's pram's driver; the nursery's own out
//     of sight in chapter 7) on her round along the road past the laboratory's door, scene 262: on his head, she'll come (Q_FUEL 4) -- and
//     she follows Twinsen (MOVE_FOLLOW) in that scene; in the laboratory a copy of her comes in at the door behind him and walks up to Mr.
//     Kurtz, and with her beside him he reads the sample: the refinery's best grade, sold by the tanker-load (Q_FUEL 5). She stays by him
//     while Twinsen is there; next time she is on her round again.
//   - De La Fontaine again: "So you know" -- but no race while the farm's clockwork hens are loose (Q_HENS 1); with the hens down (Q_HENS 2,
//     the farm's -- Terrain/FrancoFarm), his crew's back and the flag is down (Q_FUEL 6: the race file's gate=219 6). While Q_HENS is 1, Lyra,
//     Mr. Kurtz and the nurse each point a little further toward the farm under the village.
//   - Won (win=219 7): out of the car -- Lyra and the Fragment of the Francos (item 31), De La Fontaine's clue (the masked man's tanker
//     sent down the Elevator Platform) and his airship by the start straight, to take him and his car there (its lift-off the chapter's
//     end: RaceTrackStory.GasShip).
//   - The refinery's night watchman (a light gray Franco guard with a tool, unarmed, at the race on his day off) along the deck from the
//     start line: the black car's full tank at midnight, paid in old Sup coins -- the black car's case file's page (319,
//     RaceTrackStory.CaseFile; the user, 2026-11-28).
//   - The nurse's pram, the village's babies asleep in it (NursePram; the user, 2026-12-27, of her "They've only just dropped off": "this line
//     doesn't make sense as she's on her own, is she supposed to be pushing a pram?"): pushed on her round and after Twinsen; she stops and
//     rocks it while he is near; in the laboratory it stands by the wall while she sees to Mr. Kurtz.
// Not built: her following Twinsen out of her
// round's scene (the engine's companion= carries one actor, the companion Zoe's, off since 2026-11-13; her round is in the laboratory
// door's own scene, so the follow never needs it).
internal static partial class RaceTrackStory
{
    // Q_FUEL: 1 Lyra has told, 2 the can scooped, 3 Mr. Kurtz wants his glasses, 4 the nurse is coming, 5 Mr. Kurtz has read the sample,
    // 6 De La Fontaine has been told (the gate open), 7 the race won, 8 told
    public const int QFuel = 219, FuelCan = 2, FuelGlasses = 3, FuelNurse = 4, FuelRead = 5, FuelOpen = 6, FuelWon = 7, FuelDone = 8;
    // Q_HENS (docs/LBRA_STORY_SCRIPT.md chapter 7): the farm's clockwork hens -- 1 asked (De La Fontaine or the farm's manager), 2 all ten
    // down, 3 thanked (the farm's: Terrain/FrancoFarm)
    public const int QHens = 359, HensAsked = 1, HensDown = 2;
    private const int GazoGemCan = 15, FragmentFrancos = 31, ElevatorScene = 120, FontaineScene = 175, FontaineActor = 2, VillageScene = 109;
    // De La Fontaine asked and saying no (a wide game variable: 1): the arrow at his gate off, the one on the slick by the start line on
    private const int FuelRefused = 392;
    // (the bazaar: its shelf's pick-ax, the game's item 36)
    private const int BazaarScene = 171, BazaarPickaxe = 3, PickaxeItem = 36;
    // the burgermaster's key (item 37) and the game's variable for his closet opened with it (scene 175)
    private const int BurgermasterKey = 37, BurgermasterCloset = 147;

    // The key's description (file 2's 237, the inventory's): the game's "the key that the burgermaster lost before he was eaten by a monster
    // from the gas" -- the story's burgermaster, Roger de la Fontaine, is alive and racing, and his brother lost it (IslandRetell.Francos'
    // 261). The game's moved aside (Retired), as the licence's are. English, French, German, Spanish, Italian, Portuguese.
    private static readonly string[] BurgermasterKeyWords =
    {
        "The key to the burgermaster's closet, where Roger de la Fontaine keeps his order book. His brother lost it.",
        "La clé de l'armoire du bourgmestre, où Roger de la Fontaine range son carnet de commandes. Son frère l'avait perdue.",
        "Der Schlüssel zum Schrank des Bürgermeisters, in dem Holger Brunnenschein sein Auftragsbuch aufbewahrt. Sein Bruder hatte ihn verloren.",
        "La llave del armario del burgomaestre, donde Roger de la Fontaine guarda su libro de pedidos. Su hermano la había perdido.",
        "La chiave dell'armadio del borgomastro, dove Roger de la Fontaine tiene il suo libro degli ordini. Suo fratello l'aveva persa.",
        "A chave do armário do prefeito, onde Roger de la Fontaine guarda o livro de encomendas. O irmão dele tinha-a perdido.",
    };
    private static void BurgermasterKeyTexts(Lba2TextBank bank, int words)
    {
        var id = 200 + BurgermasterKey;
        var own = bank.Find(id);
        var attribute = own?.Attribute ?? Lba2TextBank.NormalAttribute;
        if (own is not null) own.Id = Retired + id;
        bank.Texts.Add(new Lba2TextBank.Text { Id = id, Attribute = attribute, Bytes = Dos.GetBytes(BurgermasterKeyWords[words < BurgermasterKeyWords.Length ? words : 0]) });
    }
    // (a villager of the village's, scene 109's actor 8 -- the night watchman's template: his entity, body and animation his own)
    private const int VillagerTemplate = 8;
    // Mr. Kurtz's laboratory (the game's scene 173, its door by his sign in the village) and Mr. Kurtz there, the game's (entity 323); the
    // nursery (174, the north hut) and its nurse (entity 324)
    private const int KurtzLab = 173, KurtzInLab = 2, KurtzEntity = 323, Nursery = 174, NurseInNursery = 2, NurseEntity = 324;
    // De La Fontaine at the refinery's south gate (island cells: on the dirt road just before the gate's lattice, the ground 3,100), facing
    // down the road toward where it leaves the spiral's foot on the shelf (RaceTrackPlan/knartas_spur.py)
    private static readonly (double X, double Z) FontaineGate = (601.0, 544.0), FontaineFaces = (610.0, 566.0);
    // The nurse's round (island cells): along the dirt road west of the laboratory's door (scene 262's x 648-650, z 601-604), north of the
    // lap's deck where the road runs under it (z 619-628); at its north end far enough west of the hut there (its box from x 645, z 595-603)
    // for the pram to pass (its box reaches 1.1 cells either way: at x 644 it stopped against the hut)
    private static readonly (double X, double Z)[] NurseRound = { (643.0, 598.0), (645.0, 614.0) };
    private static readonly (double X, double Z) NurseStart = (644.0, 605.0);
    // In the laboratory: where she comes in, just inside the door (its way out is x 18,944-19,968, z 19,968-20,480) behind where Twinsen
    // comes in (19,684, 18,833), and the point she walks to, level with Mr. Kurtz (who stands at 18,912, 17,024 for the story, facing the
    // door) -- goto_point stops 500 short of it, so she stops beside him, some 550 from him on the door's side; the floor's height
    private static readonly (int X, int Z) LabDoorIn = (19200, 19712), LabBesideKurtz = (19136, 17024);
    private const int LabFloor = 768;
    // ... and her pram meanwhile, along the room's west wall, clear of the door and of her way, its handle toward the door
    private static readonly (int X, int Z) LabPram = (17150, 17900);
    // (on her round: Twinsen this near, she stops for him; this far again, she goes on. Coming with him, she stops this near and comes on when
    // he is this far: from the middle of her and the pram, which reaches 714 ahead of it)
    private const int NurseStops = 1800, NurseGoesOn = 2300, NurseWaits = 1300, NurseComes = 1800;
    // (her track's label once she is beside him: Mr. Kurtz reads the sample then)
    private const int NurseBeside = 2;
    // The holomap's arrows: the laboratory's own record (its scene's) put at its door, and the village's (scene 109's: an outside scene's
    // record, its place only an arrow's) on the nurse's round
    private const int LabArrow = KurtzLab, NurseArrow = VillageScene;
    // ... and the records of the island's two other outside scenes: De La Fontaine at his gate, and the slick by the start line (the user,
    // 2026-12-26: "I don't seem to be able to find de la fontaine which is what the story is hinting at", "we need to improve navigation,
    // perhaps add an arrow on the holomap": Lyra sent him to a man with no word of where he stands, and nothing pointed at the slick)
    // (De La Fontaine a second time, once Mr. Kurtz has read the sample: FontaineAgainArrow, RaceTrackStory.Hints)
    private const int FontaineArrow = 108, SlickArrow = 107;
    // (how near Twinsen is for Action to have a word with each of them)
    private const int FrancoReach = 1500;
    // (BODY.HQR's light gray Franco guard with a tool, unarmed -- the refinery's night watchman's body: entity 57's body 94. Not entity 56's
    // plain guard, 95: the island's guard entities are retired after the story is built, RaceTrackStory.Retired SoldierEntities)
    private const int WatchmanBody = 98;

    private enum FrancosLine
    {
        Ringing, BaldinoRadio, LyraArrive, LyraWait, LyraOpen, FontaineBusiness, SlickTwinsen, SlickCan, KurtzSample, KurtzWait, NurseGlasses,
        KurtzHead, FontaineKnow, FontaineRace, LyraFragment, FontaineMasked, FontaineConvoy, SlickGone,
        // (the easter egg's: RaceTrackStory.Eggs.Francos.cs)
        KurtzHorror, KurtzCooking,
        // (the refinery's night watchman: the black car's page of the case file, then his word on it)
        WatchmanCar, WatchmanAgain,
        // (2026-12-14, the walkthrough's chapter 7 built: De La Fontaine's hens and crew; the breadcrumbs to Mr. Kurtz, to the nurse and to the
        // farm; the nurse's own words on her round, following, and in the laboratory)
        FontaineHens, FontaineCrewBack, LyraKurtz, LyraNurse, LyraFarm, KurtzFarm, NurseRound, NurseFollow, NurseShows, NurseFarm,
        // (2026-12-20: the burgermaster's closet in scene 175 opened with his key -- his order book, Twinsen reading it)
        OrderBook,
        // (2026-12-26: where De La Fontaine is, from Lyra; and Twinsen's way on once he won't talk)
        LyraWhere, SlickHint,
        // (2026-12-27: De La Fontaine's airship to the Elevator Platform -- RaceTrackStory.GasShip)
        LyraShip, MateNotYet, MateBoard, MateFoot, MateAsk, ShipGo, ShipStay, ShipLift,
    }
    private static readonly string[][] FrancosLines =
    {
        new[]
        {
            "The radio is ringing. Answer it from your inventory.",
            "La radio sonne. Réponds depuis ton inventaire.",
            "Das Funkgerät klingelt. Nimm den Anruf in deinem Inventar an.",
            "La radio está sonando. Contesta desde tu inventario.",
            "La radio sta squillando. Rispondi dal tuo inventario.",
            "O rádio está a tocar. Atende a partir do teu inventário.",
        },
        new[]
        {
            "The Francos' island is twice the size it looks, the race people made it so. Top speed up, bigger tank. And Twinsen, find out who's buying that gazogem.",
            "L'île des Francos est deux fois plus grande qu'elle n'en a l'air, les gens de la course l'ont faite ainsi. Vitesse de pointe en hausse, réservoir plus gros. Et Twinsen, découvre qui achète ce gazogem.",
            "Die Insel der Francos ist doppelt so groß, wie sie aussieht, die Rennleute haben sie so gemacht. Mehr Höchstgeschwindigkeit, größerer Tank. Und Twinsen, finde heraus, wer dieses Gazogem kauft.",
            "La isla de los Francos es el doble de grande de lo que parece, los de la carrera la hicieron así. Más velocidad punta, depósito más grande. Y Twinsen, averigua quién compra ese gazogem.",
            "L'isola dei Franco è grande il doppio di quanto sembri, l'hanno fatta così quelli della gara. Velocità massima aumentata, serbatoio più grande. E Twinsen, scopri chi compra quel gazogem.",
            "A ilha dos Francos é o dobro do tamanho que parece, o pessoal da corrida fê-la assim. Velocidade máxima maior, depósito maior. E Twinsen, descobre quem anda a comprar aquele gazogem.",
        },
        new[]
        {
            "The Francos' race is De La Fontaine's, and so is the refinery. Ask him about that fuel, if you dare.",
            "La course des Francos appartient à De La Fontaine, et la raffinerie aussi. Interroge-le sur ce carburant, si tu l'oses.",
            "Das Rennen der Francos gehört De La Fontaine, und die Raffinerie auch. Frag ihn nach diesem Treibstoff, wenn du dich traust.",
            "La carrera de los Francos es de De La Fontaine, y la refinería también. Pregúntale por ese combustible, si te atreves.",
            "La gara dei Franco è di De La Fontaine, e anche la raffineria. Chiedigli di quel carburante, se hai il coraggio.",
            "A corrida dos Francos é do De La Fontaine, e a refinaria também. Pergunta-lhe por esse combustível, se tiveres coragem.",
        },
        new[]
        {
            "De La Fontaine won't drop the flag until he's ready. And he isn't.",
            "De La Fontaine ne baissera pas le drapeau avant d'être prêt. Et il ne l'est pas.",
            "De La Fontaine senkt die Flagge erst, wenn er so weit ist. Und das ist er nicht.",
            "De La Fontaine no bajará la bandera hasta que esté listo. Y no lo está.",
            "De La Fontaine non abbasserà la bandiera finché non sarà pronto. E non lo è.",
            "O De La Fontaine não baixa a bandeira enquanto não estiver pronto. E não está.",
        },
        new[]
        {
            "He's ready for you now. Line up whenever you like.",
            "Il est prêt maintenant. Mets-toi en place quand tu veux.",
            "Jetzt ist er bereit für dich. Stell dich auf, wann du willst.",
            "Ahora está listo. Colócate cuando quieras.",
            "Adesso è pronto. Mettiti in griglia quando vuoi.",
            "Agora está pronto. Alinha quando quiseres.",
        },
        new[]
        {
            "Who buys my gazogem is my business. You don't even know what's in it. Come back when you do, and we'll race.",
            "Qui achète mon gazogem, ça ne regarde que moi. Tu ne sais même pas ce qu'il y a dedans. Reviens quand tu le sauras, et on fera la course.",
            "Wer mein Gazogem kauft, ist meine Sache. Du weißt ja nicht mal, was drin ist. Komm wieder, wenn du es weißt, dann fahren wir.",
            "Quién compra mi gazogem es asunto mío. Ni siquiera sabes lo que lleva. Vuelve cuando lo sepas, y correremos.",
            "Chi compra il mio gazogem sono affari miei. Non sai nemmeno cosa c'è dentro. Torna quando lo saprai, e gareggeremo.",
            "Quem compra o meu gazogem é assunto meu. Nem sequer sabes o que ele tem. Volta quando souberes, e corremos.",
        },
        new[]
        {
            "Fresh oil, still warm.",
            "De l'huile fraîche, encore tiède.",
            "Frisches Öl, noch warm.",
            "Aceite fresco, todavía caliente.",
            "Olio fresco, ancora caldo.",
            "Óleo fresco, ainda quente.",
        },
        new[]
        {
            "There's a can in the toolbox. I'll scoop some up.",
            "Il y a un bidon dans la caisse à outils. Je vais en ramasser un peu.",
            "Im Werkzeugkasten ist ein Kanister. Ich schöpfe etwas davon auf.",
            "Hay una lata en la caja de herramientas. Voy a recoger un poco.",
            "C'è una tanica nella cassetta degli attrezzi. Ne raccolgo un po'.",
            "Há uma lata na caixa de ferramentas. Vou apanhar um bocado.",
        },
        new[]
        {
            "A sample? Splendid! But my nurse has my glasses, and she's out with the pram. Bring her here and I'll tell you everything that's in it.",
            "Un échantillon ? Splendide ! Mais mon infirmière a mes lunettes, et elle est sortie avec le landau. Amène-la ici et je te dirai tout ce qu'il contient.",
            "Eine Probe? Großartig! Aber meine Krankenschwester hat meine Brille, und sie ist mit dem Kinderwagen unterwegs. Bring sie her, und ich sage dir alles, was darin ist.",
            "¿Una muestra? ¡Espléndido! Pero mi enfermera tiene mis gafas, y ha salido con el cochecito. Tráela aquí y te diré todo lo que contiene.",
            "Un campione? Splendido! Ma la mia infermiera ha i miei occhiali, ed è fuori con la carrozzina. Portala qui e ti dirò tutto quello che contiene.",
            "Uma amostra? Esplêndido! Mas a minha enfermeira tem os meus óculos, e saiu com o carrinho de bebé. Trá-la cá e digo-te tudo o que tem lá dentro.",
        },
        new[]
        {
            "Without my glasses I can't tell gazogem from gravy. Find my nurse!",
            "Sans mes lunettes, je ne distingue pas le gazogem de la sauce. Trouve mon infirmière !",
            "Ohne meine Brille kann ich Gazogem nicht von Bratensoße unterscheiden. Finde meine Krankenschwester!",
            "Sin mis gafas no distingo el gazogem de la salsa. ¡Encuentra a mi enfermera!",
            "Senza occhiali non distinguo il gazogem dal sugo. Trova la mia infermiera!",
            "Sem os óculos não distingo gazogem de molho. Encontra a minha enfermeira!",
        },
        new[]
        {
            "His glasses? On his head, as always. I'll come and show him.",
            "Ses lunettes ? Sur sa tête, comme toujours. Je viens les lui montrer.",
            "Seine Brille? Auf seinem Kopf, wie immer. Ich komme und zeige sie ihm.",
            "¿Sus gafas? En la cabeza, como siempre. Voy a enseñárselas.",
            "I suoi occhiali? Sulla testa, come sempre. Vengo a mostrarglieli.",
            "Os óculos dele? Na cabeça, como sempre. Eu vou lá mostrar-lhos.",
        },
        new[]
        {
            "On my head! Now then... this is the refinery's own gazogem, the best grade, sold only by the tanker-load. Keep the can: it's evidence.",
            "Sur ma tête ! Voyons voir... c'est le gazogem de la raffinerie elle-même, la meilleure qualité, vendue seulement par citerne entière. Garde le bidon : c'est une preuve.",
            "Auf meinem Kopf! Nun denn... das ist das Gazogem der Raffinerie selbst, die beste Sorte, nur tankwagenweise verkauft. Behalte den Kanister: Er ist ein Beweisstück.",
            "¡En mi cabeza! Veamos... es el gazogem de la propia refinería, la mejor calidad, que solo se vende por camiones cisterna. Guarda la lata: es una prueba.",
            "Sulla mia testa! Vediamo... è il gazogem della raffineria stessa, la qualità migliore, venduto solo a cisterne intere. Tieni la tanica: è una prova.",
            "Na minha cabeça! Ora vejamos... é o gazogem da própria refinaria, da melhor qualidade, vendido só ao camião-cisterna. Guarda a lata: é uma prova.",
        },
        new[]
        {
            "...So you know. Beat me on the track and I'll tell you who I sold it to.",
            "...Alors tu sais. Bats-moi sur le circuit et je te dirai à qui je l'ai vendu.",
            "...Du weißt es also. Schlag mich auf der Strecke, und ich sage dir, wem ich es verkauft habe.",
            "...Así que lo sabes. Gáname en el circuito y te diré a quién se lo vendí.",
            "...Quindi lo sai. Battimi in pista e ti dirò a chi l'ho venduto.",
            "...Então já sabes. Vence-me na pista e digo-te a quem o vendi.",
        },
        new[]
        {
            "The flag is down whenever you are ready. My tanker is.",
            "Le drapeau tombe dès que tu es prêt. Ma citerne l'est.",
            "Die Flagge fällt, sobald du bereit bist. Mein Tankwagen ist es.",
            "La bandera baja en cuanto estés listo. Mi cisterna lo está.",
            "La bandiera si abbassa quando sei pronto. La mia cisterna lo è.",
            "A bandeira baixa quando estiveres pronto. A minha cisterna está.",
        },
        new[]
        {
            "The Fragment of the Francos is yours!",
            "Le Fragment des Francos est à toi !",
            "Das Fragment der Francos gehört dir!",
            "¡El Fragmento de los Francos es tuyo!",
            "Il Frammento dei Franco è tuo!",
            "O Fragmento dos Francos é teu!",
        },
        new[]
        {
            "A masked man paid for a whole tanker. Cash, Dark Monk coins. I sent it down the Elevator Platform to the undergas, where he said he'd collect it.",
            "Un homme masqué a payé une citerne entière. En liquide, en pièces du Moine Noir. Je l'ai envoyée par la Plate-forme élévatrice jusqu'au sous-gaz, où il a dit qu'il viendrait la chercher.",
            "Ein maskierter Mann hat einen ganzen Tankwagen bezahlt. Bar, in Münzen des Dunklen Mönchs. Ich habe ihn über die Aufzugsplattform ins Untergas geschickt, wo er ihn abholen wollte.",
            "Un hombre enmascarado pagó una cisterna entera. En efectivo, en monedas del Monje Oscuro. La mandé por la Plataforma elevadora al subgás, donde dijo que la recogería.",
            "Un uomo mascherato ha pagato un'intera cisterna. In contanti, monete del Monaco Nero. L'ho mandata giù dalla Piattaforma elevatrice fino al sottogas, dove ha detto che l'avrebbe ritirata.",
            "Um homem mascarado pagou uma cisterna inteira. Em dinheiro, moedas do Monge Negro. Mandei-a pela Plataforma elevatória até ao subgás, onde ele disse que a ia buscar.",
        },
        new[]
        {
            "One of my tanker airships is moored by the start straight, with a deck for your car. Drive aboard, and go and see for yourself.",
            "Un de mes dirigeables-citernes est amarré au bord de la ligne droite du départ, avec un pont pour ta voiture. Monte à bord et va voir par toi-même.",
            "Eins meiner Tankluftschiffe liegt an der Startgeraden, mit einem Deck für dein Auto. Fahr an Bord und sieh selbst nach.",
            "Uno de mis dirigibles cisterna está amarrado junto a la recta de salida, con una cubierta para tu coche. Sube a bordo y ve a comprobarlo tú mismo.",
            "Uno dei miei dirigibili cisterna è ormeggiato accanto al rettilineo di partenza, con un ponte per la tua macchina. Sali a bordo e va' a vedere di persona.",
            "Um dos meus dirigíveis-cisterna está atracado junto à reta da partida, com um convés para o teu carro. Sobe a bordo e vai ver com os teus olhos.",
        },
        new[]
        {
            "Just a dark stain on the ground now.",
            "Plus qu'une tache sombre sur le sol.",
            "Jetzt nur noch ein dunkler Fleck auf dem Boden.",
            "Ahora solo es una mancha oscura en el suelo.",
            "Ormai solo una macchia scura per terra.",
            "Agora é só uma mancha escura no chão.",
        },
        new[]
        {
            "The horror... the horror...",
            "L'horreur... l'horreur...",
            "Das Grauen... das Grauen...",
            "El horror... el horror...",
            "L'orrore... l'orrore...",
            "O horror... o horror...",
        },
        new[]
        {
            "No, wait, that's the nurse's cooking. The fuel's fine.",
            "Non, attends, ça, c'est la cuisine de l'infirmière. Le carburant n'a rien.",
            "Nein, warte, das ist die Küche der Krankenschwester. Mit dem Treibstoff ist alles in Ordnung.",
            "No, espera, eso es la comida de la enfermera. El combustible está bien.",
            "No, aspetta, questa è la cucina dell'infermiera. Il carburante va bene.",
            "Não, espera, isso é a comida da enfermeira. O combustível está bom.",
        },
        new[]
        {
            "I'm the refinery's night watchman, here for the race on my day off. A black car? Funny you should ask. At midnight one pulled up at the pump, filled right up with gazogem and paid in old Sup coins! Haven't seen those since before FunFrock. Then off it went, no lights.",
            "Je suis le gardien de nuit de la raffinerie, venu pour la course pendant mon jour de congé. Une voiture noire ? Drôle de question. À minuit, il y en a une qui s'est arrêtée à la pompe, a fait le plein de gazogem et a payé en vieilles pièces sups ! Je n'en avais pas vu depuis avant FunFrock. Puis elle est repartie, tous feux éteints.",
            "Ich bin der Nachtwächter der Raffinerie und an meinem freien Tag zum Rennen gekommen. Ein schwarzer Wagen? Komisch, dass du fragst. Um Mitternacht hielt einer an der Zapfsäule, tankte voll mit Gazogem und bezahlte mit alten Sup-Münzen! Die habe ich seit der Zeit vor FunFrock nicht mehr gesehen. Dann fuhr er davon, ohne Licht.",
            "Soy el vigilante nocturno de la refinería y he venido a la carrera en mi día libre. ¿Un coche negro? Qué curioso que lo preguntes. A medianoche paró uno en el surtidor, llenó el depósito de gazogema y pagó con viejas monedas sup. ¡No las veía desde antes de FunFrock! Luego se fue, sin luces.",
            "Sono il guardiano notturno della raffineria, venuto alla corsa nel mio giorno libero. Un'auto nera? Strano che tu lo chieda. A mezzanotte se n'è fermata una alla pompa, ha fatto il pieno di gazogem e ha pagato con vecchie monete sup! Non ne vedevo da prima di FunFrock. Poi è ripartita, a fari spenti.",
            "Sou o guarda-noturno da refinaria e vim à corrida no meu dia de folga. Um carro preto? Engraçado perguntares. À meia-noite parou um na bomba, encheu o depósito de gazogema e pagou com velhas moedas sup! Não as via desde antes do FunFrock. Depois foi-se embora, de luzes apagadas.",
        },
        new[]
        {
            "Old Sup coins, I tell you, and no lights. Whoever drives that black car doesn't want to be seen.",
            "De vieilles pièces sups, je vous dis, et pas de lumière. Celui qui conduit cette voiture noire ne veut pas qu'on le voie.",
            "Alte Sup-Münzen, sage ich dir, und kein Licht. Wer diesen schwarzen Wagen fährt, will nicht gesehen werden.",
            "Viejas monedas sup, te lo digo, y sin luces. Quien conduce ese coche negro no quiere que lo vean.",
            "Vecchie monete sup, ti dico, e niente luci. Chi guida quell'auto nera non vuole farsi vedere.",
            "Velhas moedas sup, digo-te eu, e sem luzes. Quem conduz aquele carro preto não quer ser visto.",
        },
        new[]
        {
            "But there's no race while the farm's clockwork hens are loose. Half my crew are down there chasing them out of the barley.",
            "Mais pas de course tant que les poules mécaniques de la ferme sont en liberté. La moitié de mon équipe est en bas à les chasser de l'orge.",
            "Aber es gibt kein Rennen, solange die Uhrwerkhühner der Farm frei herumlaufen. Die Hälfte meiner Leute ist da unten und jagt sie aus der Gerste.",
            "Pero no hay carrera mientras las gallinas de cuerda de la granja anden sueltas. La mitad de mi equipo está ahí abajo sacándolas de la cebada.",
            "Ma niente gara finché le galline a molla della fattoria sono in libertà. Metà della mia squadra è laggiù a cacciarle dall'orzo.",
            "Mas não há corrida enquanto as galinhas de corda da quinta andarem à solta. Metade da minha equipa está lá em baixo a enxotá-las da cevada.",
        },
        new[]
        {
            "My crew's back from the farm. The flag is down whenever you are ready.",
            "Mon équipe est revenue de la ferme. Le drapeau tombe dès que tu es prêt.",
            "Meine Leute sind von der Farm zurück. Die Flagge fällt, sobald du bereit bist.",
            "Mi equipo ha vuelto de la granja. La bandera baja en cuanto estés listo.",
            "La mia squadra è tornata dalla fattoria. La bandiera si abbassa quando sei pronto.",
            "A minha equipa já voltou da quinta. A bandeira baixa quando estiveres pronto.",
        },
        new[]
        {
            "A can of gazogem won't tell you who bought it. But they say a retired colonel in the village can read a drop of fuel like a book. His name's on his door.",
            "Un bidon de gazogem ne te dira pas qui l'a acheté. Mais on dit qu'un colonel en retraite, au village, lit une goutte de carburant comme un livre. Son nom est sur sa porte.",
            "Ein Kanister Gazogem verrät dir nicht, wer es gekauft hat. Aber es heißt, ein General im Ruhestand im Dorf liest einen Tropfen Treibstoff wie ein Buch. Sein Name steht an seiner Tür.",
            "Una lata de gazogem no te dirá quién lo compró. Pero dicen que un coronel retirado del pueblo lee una gota de combustible como un libro. Su nombre está en su puerta.",
            "Una tanica di gazogem non ti dirà chi l'ha comprato. Ma dicono che un colonnello in pensione, in paese, legga una goccia di carburante come un libro. Il suo nome è sulla porta.",
            "Uma lata de gazogem não te diz quem o comprou. Mas dizem que um coronel reformado da aldeia lê uma gota de combustível como um livro. O nome dele está na porta.",
        },
        new[]
        {
            "Mr. Kurtz's nurse? She minds the village's babies, and the only thing that stops their crying is a ride in her pram. Round and round the village she goes.",
            "L'infirmière de M. Kurtz ? Elle garde les bébés du village, et la seule chose qui arrête leurs pleurs, c'est une promenade en landau. Elle fait le tour du village encore et encore.",
            "Herrn Kurtz' Krankenschwester? Sie hütet die Babys des Dorfes, und das Einzige, was ihr Weinen stoppt, ist eine Fahrt im Kinderwagen. Sie schiebt ihn immer rund ums Dorf.",
            "¿La enfermera del señor Kurtz? Cuida de los bebés del pueblo, y lo único que les quita el llanto es un paseo en su cochecito. Da vueltas y vueltas por el pueblo.",
            "L'infermiera del signor Kurtz? Bada ai bambini del paese, e l'unica cosa che li fa smettere di piangere è un giro in carrozzina. Gira e rigira per il paese.",
            "A enfermeira do senhor Kurtz? Toma conta dos bebés da aldeia, e a única coisa que os faz parar de chorar é um passeio no carrinho. Anda às voltas pela aldeia.",
        },
        new[]
        {
            "Clockwork hens? The Francos keep their farm under the village, out of the wind. Somebody in the village will know the way down.",
            "Des poules mécaniques ? Les Francos ont leur ferme sous le village, à l'abri du vent. Quelqu'un au village connaîtra le chemin pour descendre.",
            "Uhrwerkhühner? Die Francos haben ihre Farm unter dem Dorf, geschützt vor dem Wind. Irgendwer im Dorf kennt den Weg nach unten.",
            "¿Gallinas de cuerda? Los Francos tienen su granja bajo el pueblo, al abrigo del viento. Alguien del pueblo sabrá cómo bajar.",
            "Galline a molla? I Franco tengono la loro fattoria sotto il paese, al riparo dal vento. Qualcuno in paese saprà come scendere.",
            "Galinhas de corda? Os Francos têm a quinta debaixo da aldeia, abrigada do vento. Alguém na aldeia há de saber o caminho para baixo.",
        },
        new[]
        {
            "Clockwork hens! I told them those contraptions would get loose one day. Their farm is under our feet, young man, through the tunnels.",
            "Des poules mécaniques ! Je leur avais dit que ces machins finiraient par s'échapper. Leur ferme est sous nos pieds, jeune homme, par les tunnels.",
            "Uhrwerkhühner! Ich habe ihnen gesagt, dass diese Apparate eines Tages ausbüxen. Ihre Farm liegt unter unseren Füßen, junger Mann, durch die Tunnel.",
            "¡Gallinas de cuerda! Ya les dije que esos cacharros se escaparían algún día. Su granja está bajo nuestros pies, jovencito, por los túneles.",
            "Galline a molla! Gliel'avevo detto che quegli aggeggi un giorno sarebbero scappati. La loro fattoria è sotto i nostri piedi, giovanotto, attraverso i tunnel.",
            "Galinhas de corda! Eu bem lhes disse que essas geringonças um dia iam fugir. A quinta deles fica debaixo dos nossos pés, meu rapaz, pelos túneis.",
        },
        new[]
        {
            "Shh! They've only just dropped off. A turn round the village always does it.",
            "Chut ! Ils viennent tout juste de s'endormir. Un tour du village, ça marche à tous les coups.",
            "Pst! Sie sind gerade erst eingeschlafen. Eine Runde durchs Dorf hilft immer.",
            "¡Chist! Se acaban de dormir. Una vuelta por el pueblo nunca falla.",
            "Sst! Si sono appena addormentati. Un giro del paese funziona sempre.",
            "Chiu! Acabaram de adormecer. Uma volta à aldeia resulta sempre.",
        },
        new[]
        {
            "Lead the way, I'm right behind you.",
            "Passe devant, je te suis.",
            "Geh voran, ich bin direkt hinter dir.",
            "Tú primero, voy detrás de ti.",
            "Fai strada, ti sono dietro.",
            "Vai à frente, eu vou logo atrás.",
        },
        new[]
        {
            "Colonel! Your glasses. On your head, as always.",
            "Colonel ! Vos lunettes. Sur votre tête, comme toujours.",
            "Herr General! Ihre Brille. Auf Ihrem Kopf, wie immer.",
            "¡Coronel! Sus gafas. En su cabeza, como siempre.",
            "Colonnello! I suoi occhiali. Sulla testa, come sempre.",
            "Coronel! Os seus óculos. Na sua cabeça, como sempre.",
        },
        new[]
        {
            "The farm? Half its crew are fathers, and every one of their babies is with me today. The way down is by the huts, love: the hatches in the ground.",
            "La ferme ? La moitié de l'équipe, ce sont des papas, et tous leurs bébés sont avec moi aujourd'hui. Pour descendre, c'est près des cabanes, mon chou : les trappes dans le sol.",
            "Die Farm? Die Hälfte der Leute dort sind Väter, und all ihre Babys sind heute bei mir. Der Weg nach unten ist bei den Hütten, Schätzchen: die Luken im Boden.",
            "¿La granja? La mitad de su equipo son padres, y todos sus bebés están hoy conmigo. Se baja junto a las chozas, cielo: por las trampillas del suelo.",
            "La fattoria? Metà della squadra sono papà, e tutti i loro bambini oggi sono con me. Si scende vicino alle capanne, tesoro: dalle botole nel terreno.",
            "A quinta? Metade da equipa são pais, e todos os bebés deles estão hoje comigo. Desce-se ao pé das cabanas, querido: pelos alçapões no chão.",
        },
        new[]
        {
            "Roger's order book. Every tanker he's sold since the Cup came, and who to... except one. The page for the night the tanker went has been torn out.",
            "Le carnet de commandes de Roger. Chaque citerne vendue depuis l'arrivée de la Coupe, et à qui... sauf une. La page de la nuit où la citerne est partie a été arrachée.",
            "Holgers Auftragsbuch. Jeder Tankwagen, den er seit dem Pokal verkauft hat, und an wen... bis auf einen. Die Seite von der Nacht, in der der Tankwagen verschwand, ist herausgerissen.",
            "El libro de pedidos de Roger. Cada cisterna que ha vendido desde que llegó la Copa, y a quién... menos una. La página de la noche en que se fue la cisterna está arrancada.",
            "Il libro degli ordini di Roger. Ogni cisterna che ha venduto da quando è arrivata la Coppa, e a chi... tranne una. La pagina della notte in cui è sparita la cisterna è stata strappata.",
            "O livro de encomendas do Roger. Cada cisterna que vendeu desde que a Taça chegou, e a quem... menos uma. A página da noite em que a cisterna desapareceu foi arrancada.",
        },
        new[]
        {
            "He's at his refinery's south gate, at the top of the dirt road from the village. I've marked it on your holomap.",
            "Il est à la porte sud de sa raffinerie, en haut du chemin de terre qui monte du village. Je te l'ai indiquée sur ton holomap.",
            "Er steht am Südtor seiner Raffinerie, oben am Feldweg, der vom Dorf heraufführt. Ich habe es dir auf der Holokarte markiert.",
            "Está en la puerta sur de su refinería, en lo alto del camino de tierra que sube del pueblo. Te la he marcado en el holomapa.",
            "È al cancello sud della sua raffineria, in cima alla strada sterrata che sale dal villaggio. Te l'ho segnato sull'holomap.",
            "Está no portão sul da refinaria dele, no cimo do caminho de terra que sobe da aldeia. Marquei-o no teu holomapa.",
        },
        new[]
        {
            "If he won't talk, maybe the ground will. A tanker that size must have dripped somewhere by the start line.",
            "S'il ne veut pas parler, le sol le fera peut-être. Une citerne pareille a bien dû goutter quelque part près de la ligne de départ.",
            "Wenn er nicht reden will, redet vielleicht der Boden. So ein Tankwagen muss irgendwo an der Startlinie getropft haben.",
            "Si él no habla, quizá hable el suelo. Una cisterna así tiene que haber goteado en algún sitio cerca de la línea de salida.",
            "Se lui non parla, forse parlerà il terreno. Una cisterna così deve aver gocciolato da qualche parte vicino alla linea di partenza.",
            "Se ele não fala, talvez o chão fale. Uma cisterna daquelas deve ter pingado algures perto da linha de partida.",
        },
        // (the airship: Lyra's reminder, its loadmaster's words, and his question's two answers)
        new[]
        {
            "De La Fontaine's airship is waiting along the start straight, a little way up from the line. Take your car.",
            "Le dirigeable de De La Fontaine attend au bord de la ligne droite, un peu après la ligne de départ. Prends ta voiture.",
            "De La Fontaines Luftschiff wartet an der Startgeraden, ein Stück hinter der Linie. Nimm dein Auto mit.",
            "El dirigible de De La Fontaine espera junto a la recta, un poco más allá de la línea de salida. Llévate el coche.",
            "Il dirigibile di De La Fontaine aspetta lungo il rettilineo, poco oltre la linea di partenza. Prendi la macchina.",
            "O dirigível de De La Fontaine está à espera ao longo da reta, um pouco depois da linha de partida. Leva o carro.",
        },
        new[]
        {
            "Freight only, friend. Nobody flies with us till the boss says so.",
            "Fret seulement, l'ami. Personne ne vole avec nous sans l'accord du patron.",
            "Nur Fracht, mein Freund. Hier fliegt keiner mit, bis der Boss es sagt.",
            "Solo carga, amigo. Aquí no vuela nadie hasta que lo diga el jefe.",
            "Solo merci, amico. Con noi non vola nessuno finché non lo dice il capo.",
            "Só carga, amigo. Aqui ninguém voa até o chefe dizer que sim.",
        },
        new[]
        {
            "The boss says you're flying with us. Bring your car up the ramp and stop in the middle of the deck.",
            "Le patron dit que tu voles avec nous. Monte ta voiture par la rampe et arrête-toi au milieu du pont.",
            "Der Boss sagt, du fliegst mit uns. Fahr dein Auto über die Rampe und halt mitten auf dem Deck an.",
            "El jefe dice que vuelas con nosotros. Sube el coche por la rampa y para en medio de la cubierta.",
            "Il capo dice che voli con noi. Porta la macchina su per la rampa e fermati in mezzo al ponte.",
            "O chefe diz que voas connosco. Sobe a rampa com o carro e para no meio do convés.",
        },
        new[]
        {
            "We fly to the Elevator Platform. Bring your car aboard whenever you want a lift, the boss is paying.",
            "On vole jusqu'à la plate-forme de l'ascenseur. Monte avec ta voiture quand tu veux qu'on t'emmène, c'est le patron qui paie.",
            "Wir fliegen zur Aufzugsplattform. Fahr dein Auto an Bord, wann immer du mitwillst, der Boss zahlt.",
            "Volamos a la plataforma del ascensor. Sube con el coche cuando quieras que te llevemos, paga el jefe.",
            "Voliamo alla piattaforma dell'ascensore. Sali con la macchina quando vuoi un passaggio, paga il capo.",
            "Voamos para a plataforma do elevador. Sobe com o carro quando quiseres boleia, o chefe é que paga.",
        },
        new[]
        {
            "The Elevator Platform, you and the car?",
            "La plate-forme de l'ascenseur, toi et la voiture ?",
            "Zur Aufzugsplattform, du und das Auto?",
            "¿A la plataforma del ascensor, tú y el coche?",
            "Alla piattaforma dell'ascensore, tu e la macchina?",
            "Para a plataforma do elevador, tu e o carro?",
        },
        new[] { "Let's go", "Allons-y", "Los geht's", "Vamos", "Andiamo", "Vamos" },
        new[] { "Not now", "Pas maintenant", "Jetzt nicht", "Ahora no", "Non ora", "Agora não" },
        new[]
        {
            "Ramp's up! Both props, full ahead! Next stop, the Elevator Platform.",
            "Rampe relevée ! Les deux hélices, en avant toutes ! Prochain arrêt, la plate-forme de l'ascenseur.",
            "Rampe hoch! Beide Propeller, volle Kraft voraus! Nächster Halt, die Aufzugsplattform.",
            "¡Rampa arriba! ¡Las dos hélices, avante a toda! Próxima parada, la plataforma del ascensor.",
            "Rampa su! Tutte e due le eliche, avanti tutta! Prossima fermata, la piattaforma dell'ascensore.",
            "Rampa para cima! As duas hélices, a toda a força! Próxima paragem, a plataforma do elevador.",
        },
    };

    private static List<string> ApplyFrancos(string gameDirectory, RaceTrackReport report, RaceTrackScenes.Result scenes)
    {
        var log = new List<string>();
        if (report.StartLine.Count == 0 || scenes.StartScene < 0) { log.Add("the Island of the Francos: no story, its track has no start line"); return log; }
        var first = AddIslandTexts(gameDirectory, RaceTrackIsland.Knartas.IslandByte, FrancosLines, log, "the Island of the Francos");
        if (first < 0) return log;
        int Say(FrancosLine line) => first + (int)line;
        var b = new IslandBeatsA(gameDirectory, RaceTrackIsland.Knartas, log);
        const string francos = "7 == chapter()";
        var start = report.StartLine[0];

        // the radio, and after a win Lyra (the fragment) and De La Fontaine's clue -- on every outside scene
        var fontaineColour = Copy(b.Originals, FontaineScene, FontaineActor)?.CoulObj ?? 4;
        foreach (var scene in b.OutsideScenes.ToList())
            b.Edit(scene, "the radio rings in chapter 7; after a win Lyra (the Fragment of the Francos), De La Fontaine's clue and his airship to the Elevator Platform, its arrow on the holomap", model =>
            {
                var spot = AfterRaceSpot(report);
                if ((int)Math.Floor(spot.X / 64) != model.CubeX || (int)Math.Floor(spot.Z / 64) != model.CubeY) spot = (model.CubeX * 64 + 32, model.CubeY * 64 + 32, start.Y, 0);
                var fontaine = model.Actors.Count;
                var edits = new List<Action<SceneScripts>>
                {
                    IslandBeatsA.Add(model, Voice(model, spot, fontaineColour), "void comportement_0()\n{\n}\n"),
                    IslandBeatsA.Add(model, RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2, 4),
                        RadioController(7, Say(FrancosLine.Ringing), new[] { Say(FrancosLine.BaldinoRadio) })),
                    IslandBeatsA.Add(model, Voice(model, spot, 9), $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({FuelWon} == var_game({QFuel}) && {Driving} != comportement_hero())
    {{
        set_var_game({QFuel}, {FuelDone});
        message({Say(FrancosLine.LyraFragment)});
        found_object({FragmentFrancos});
        set_var_game({FragmentFrancos}, 1);
        message_obj({fontaine}, {Say(FrancosLine.FontaineMasked)});
        message_obj({fontaine}, {Say(FrancosLine.FontaineConvoy)});
        set_holo_pos({GasShipArrow});
    }}
}}
"),
                };
                return scripts => { foreach (var e in edits) e(scripts); };
            });

        // Lyra at her plinth: the race's way, and a step of the trail on each step that has no one to send him on (feedback breadcrumb hints:
        // a hint, not the place) -- the can's reader in the village, with the holomap's arrow at his door; his nurse out with the babies; the
        // farm under the village while the hens are loose
        MarshalA(b, report, francos, $@"            if (0 == var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraArrive)});
                message({Say(FrancosLine.LyraWhere)});
                set_var_game({QFuel}, 1);
                set_holo_pos({FontaineArrow});
            }}
            else if (1 == var_game({QFuel}) && 0 == var_game({FuelRefused}))
            {{
                message({Say(FrancosLine.LyraWhere)});
                set_holo_pos({FontaineArrow});
            }}
            else if (1 == var_game({QFuel}))
            {{
                message_obj(0, {Say(FrancosLine.SlickHint)});
                set_holo_pos({SlickArrow});
            }}
            else if ({FuelCan} == var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraKurtz)});
                set_holo_pos({LabArrow});
            }}
            else if ({FuelGlasses} == var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraNurse)});
            }}
            else if ({FuelRead} == var_game({QFuel}) && {HensAsked} == var_game({QHens}))
            {{
                message({Say(FrancosLine.LyraFarm)});
            }}
            else if ({FuelOpen} > var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraWait)});
            }}
            else if ({FuelWon} > var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraOpen)});
            }}
            else if ({FuelDone} <= var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraShip)});
            }}", "Lyra");

        // the people round the start line: the start is a raised deck over the dock (the ground below it is out of Twinsen's reach, where
        // he gets out of his car), so each stands on the deck at its edge -- `back` cells before the line, the edge to the `side` (1 or
        // -1) of the road's middle, half a cell in from it; the cars drive through people
        (double X, double Z, double Y)? DeckEdge(double back, int side)
        {
            double cx = start.X - start.DirX * back, cz = start.Z - start.DirZ * back;
            (double X, double Z, double Y)? last = null;
            for (var d = 0.0; d <= 16; d += 0.25)
            {
                double px = cx - start.DirZ * side * d, pz = cz + start.DirX * side * d;
                if (OffRoads(report, px, pz) > -0.5) break;
                last = (px, pz, start.Y);
            }
            return last;
        }
        void Person(string what, SceneActorModel? who, double back, int side, string talk, int reach = 1500)
        {
            if (who is null) { log.Add($"{what} left out: the game's actor isn't there"); return; }
            if (DeckEdge(back, side) is not { } at) { log.Add($"{what} left out: no deck there"); return; }
            // (not one to fall: the deck is the race-track mode's floor, not the island's, and someone who can fall drops through it)
            who.Flags &= ~0x800u;
            var scene = b.SceneAt(at.X, at.Z);
            if (scene < 0) { log.Add($"{what} left out: no scene at cell ({at.X:0.#}, {at.Z:0.#})"); return; }
            b.Edit(scene, $"{what} at cell ({at.X:0.#}, {at.Z:0.#})", model =>
            {
                Place(who, model, Facing(at, start.X, start.Z));
                return IslandBeatsA.Add(model, who, Talker(francos, talk, reach));
            });
        }
        // (the slick, a few cells past the line at the deck's edge: the race's oil's puddle, lying there for him to see -- until 2026-12-26 an
        // invisible spot, which the user, sent off by De La Fontaine to a race that didn't start, had no way to find: "I'm confused". Its middle
        // SlickIn cells further in than people stand: on the road's boards, clear of the kerb and the start's arch)
        const double SlickIn = 2.4;
        var slickAt = DeckEdge(-3, -1);
        if (slickAt is { } edge) slickAt = (edge.X - start.DirZ * SlickIn, edge.Z + start.DirX * SlickIn, edge.Y);
        var slickBody = FuelSlickBody(b.GameDirectory, log);
        if (slickAt is { } sl && b.SceneAt(sl.X, sl.Z) is var slickScene and >= 0)
            b.Edit(slickScene, $"the fresh gazogem slick at cell ({sl.X:0.#}, {sl.Z:0.#}): the Can of GazoGem (item {GazoGemCan}, Q_FUEL 2)", model =>
                IslandBeatsA.Add(model, Puddle(Voice(model, (sl.X, sl.Z, sl.Y, 0), 4), slickBody), Talker(francos, $@"            if ({FuelCan} > var_game({QFuel}))
            {{
                message_obj(0, {Say(FrancosLine.SlickTwinsen)});
                message_obj(0, {Say(FrancosLine.SlickCan)});
                found_object({GazoGemCan});
                set_var_game({GazoGemCan}, 1);
                set_var_game({QFuel}, {FuelCan});
                clr_holo_pos({SlickArrow});
                clr_holo_pos({FontaineArrow});
            }}
            else
            {{
                message_obj(0, {Say(FrancosLine.SlickGone)});
            }}", 1500)));
        else log.Add("the slick left out: no room off the road past the start line");

        // De La Fontaine at the refinery's south gate, on the island's ground (not the deck: one who can fall, as the game's own villagers are,
        // stands on the slope of the road), facing down the road the way Twinsen comes up it: his gazogem is his business; with Mr. Kurtz's
        // word, "So you know" -- and no race while the farm's hens are loose (Q_HENS 1), or, once they are down (Q_HENS 2 on), his crew's back
        // and the flag is down (Q_FUEL 6)
        var gateScene = b.SceneAt(FontaineGate.X, FontaineGate.Z);
        if (Copy(b.Originals, FontaineScene, FontaineActor) is not { } fontaine) log.Add("De La Fontaine left out: the game's actor isn't there");
        else if (gateScene < 0) log.Add($"De La Fontaine left out: no scene at the refinery's gate, cell ({FontaineGate.X}, {FontaineGate.Z})");
        else
        {
            var gateY = report.GroundAfter?.Invoke(FontaineGate.X, FontaineGate.Z) ?? 3100;
            fontaine.Flags |= 0x800u;
            b.Edit(gateScene, $"De La Fontaine at the refinery's south gate, cell ({FontaineGate.X}, {FontaineGate.Z}), the ground {gateY:0}: his gazogem is his business; " +
                              $"with Mr. Kurtz's word, \"So you know\" -- the hens (Q_HENS {HensAsked}), or with them down his crew's back (Q_FUEL {FuelOpen})", model =>
            {
                Place(fontaine, model, Facing((FontaineGate.X, FontaineGate.Z, gateY), FontaineFaces.X, FontaineFaces.Z));
                return IslandBeatsA.Add(model, fontaine, Talker(francos, $@"            if ({FuelRead} == var_game({QFuel}))
            {{
                message({Say(FrancosLine.FontaineKnow)});
                if ({HensDown} <= var_game({QHens}))
                {{
                    message({Say(FrancosLine.FontaineCrewBack)});
                    set_var_game({QFuel}, {FuelOpen});
                    clr_holo_pos({FontaineAgainArrow});
                }}
                else
                {{
                    message({Say(FrancosLine.FontaineHens)});
                    if (0 == var_game({QHens}))
                    {{
                        set_var_game({QHens}, {HensAsked});
                    }}
                }}
            }}
            else if ({FuelDone} <= var_game({QFuel}))
            {{
                message({Say(FrancosLine.FontaineConvoy)});
            }}
            else if ({FuelOpen} <= var_game({QFuel}))
            {{
                message({Say(FrancosLine.FontaineRace)});
            }}
            else
            {{
                message({Say(FrancosLine.FontaineBusiness)});
                if (1 == var_game({QFuel}))
                {{
                    message_obj(0, {Say(FrancosLine.SlickHint)});
                    set_var_game({FuelRefused}, 1);
                    clr_holo_pos({FontaineArrow});
                    set_holo_pos({SlickArrow});
                }}
            }}", FrancoReach));
            });
        }

        var doorAt = KurtzAndNurse(b, report, Say, log);

        // the refinery's night watchman, at the race on his day off: a light gray Franco guard with a tool (unarmed: feedback no hostile
        // NPCs), along the deck from the start line where Mr. Kurtz stood till 2026-12-14 (before, five cells further back, past him), the
        // black car's page of the case file once, then his word on it (every chapter after, as the others talk)
        SceneActorModel? Watchman()
        {
            // (a villager's copy, as the others here are, in the guard's entity, body and standing animation: a blank actor of its own
            // stood there invisible, dead to the game -- body -1, life 0 -- 2026-11-28)
            if (Lba2EntityTable.Load(b.GameDirectory)?.KindForBody(WatchmanBody) is not { } kind) return null;
            if (Copy(b.Originals, VillageScene, VillagerTemplate) is not { } a) return null;
            a.Entity = kind.Entity; a.Body = kind.Body; a.Anim = kind.Anim; a.HitForce = 0;
            return a;
        }
        Person("the refinery's night watchman: the black car's full tank at midnight (the case file's page, variable " + ClueWatchman + ")", Watchman(), 8, 1, $@"            if (0 == var_game({ClueWatchman}))
            {{
                message({Say(FrancosLine.WatchmanCar)});
                {Clue(ClueWatchman)}
            }}
            else
            {{
                message({Say(FrancosLine.WatchmanAgain)});
            }}");

        // De La Fontaine's kin in scene 175 (the game's: "Roger de la Fontaine, he's my brother"): Twinsen's "But I beat him, you know,
        // your brother! On his own track!!!" only once he has (the race won, Q_FUEL 7) -- the game's said it with the Francos' Fragment or
        // the four joined held, and the game's own dig in the village hands that Fragment over before the race: the sweep of 2026-11-05
        b.Edit(FontaineScene, "De La Fontaine's brother's line: \"But I beat him\" only once the race is won", _ => scripts =>
            scripts.SetText(FontaineActor, ScriptKind.Life, Loose(scripts.GetText(FontaineActor, ScriptKind.Life),
                "if (0 == var_game(55) && 0 == var_game(31))", $"if ({FuelWon} > var_game({QFuel}) || (0 == var_game(55) && 0 == var_game({FragmentFrancos})))")));

        // The burgermaster's closet in the same room (Twinsen's own script, actor 0: his key, item 37, used facing it). The game's hands over
        // the burgermaster's notes there (item 38, the found box), but slot 38 is the Cup's racing licence now (RaceTrackStory.Licence.cs):
        // the closet said "You've got the Cup's racing licence!" a second time, long after Flick gave it (the user, 2026-12-20: "Opening the
        // burgermaster's cupboard with the key on the island of the franco's Twice played the line "You've got the racing licence" which 1)
        // shouldn't play twice, and 2) makes no storyline sense"). What is in it is what his brother says: Roger's order book -- read, its
        // page for the tanker's night torn out (the race is still the way to the buyer). The key is used up and the closet stays open (147)
        // as in the game. And the brother, once it's open, no longer asks after the book and the lost key (Twinsen's "didn't he write it
        // down somewhere?", his "the closet... is locked... I lost the key"): his "somebody really ought to beat him on his own track" alone.
        b.Edit(FontaineScene, $"the burgermaster's closet: his order book read (text {Say(FrancosLine.OrderBook)}), not the game's notes (item {LicenceSlot}, the racing licence's slot); his brother's word on the book and key only while it's shut", _ => scripts =>
        {
            scripts.SetText(0, ScriptKind.Life, Loose(scripts.GetText(0, ScriptKind.Life),
                $"set_var_game({LicenceSlot}, 1);\nfound_object({LicenceSlot});", $"message({Say(FrancosLine.OrderBook)});"));
            // (his exchange while the race isn't won: Twinsen's line and his, the first pair after the test the edit above made -- their ids
            // are the game's here, renumbered later)
            var brother = scripts.GetText(FontaineActor, ScriptKind.Life);
            var notWon = brother.IndexOf($"if ({FuelWon} > var_game({QFuel})", StringComparison.Ordinal);
            if (notWon < 0) throw new NotTheGames("no race-won test in the brother's script");
            var pair = new Regex(@"message_obj\(0, \d+\);\s*message\(\d+\);").Match(brother, notWon);
            if (!pair.Success) throw new NotTheGames("no exchange after the brother's race-won test");
            scripts.SetText(FontaineActor, ScriptKind.Life, brother[..pair.Index] + $"if (0 == var_game({BurgermasterCloset}))\n{{\n{pair.Value}\n}}" + brother[(pair.Index + pair.Length)..]);
        });

        // The bazaar's pick-ax (scene 171: the game's shop, "A pick-ax costs 20 Zlitos." -- Twinsen's own script sells it at the shelf's, actor
        // 3): sold in the story again (the user, 2026-12-14: "unable to buy the pickaxe on the island of the franco's and I'm not sure why" --
        // RaceTrackStory.Retired had shut the sale with the game's dig for the Francos' Fragment, which stays shut). The shelf's pick-ax, which
        // the game takes away only as it's bought (kill_obj), gone on every visit once Twinsen has his (item 36) -- not sold twice.
        if (b.Store.SceneExists(BazaarScene))
            b.Edit(BazaarScene, $"the bazaar's pick-ax (item {PickaxeItem}) on its shelf only till Twinsen has bought it", _ => scripts =>
            {
                if (!scripts.GetText(0, ScriptKind.Life).Contains($"kill_obj({BazaarPickaxe});", StringComparison.Ordinal)) throw new NotTheGames($"scene {BazaarScene}: Twinsen's script sells no pick-ax from actor {BazaarPickaxe}");
                scripts.SetText(BazaarPickaxe, ScriptKind.Life, $@"void comportement_0()
{{
    if (0 < var_game({PickaxeItem}))
    {{
        suicide();
    }}
}}
");
            });

        var pads = FrancoTunnelEdits(b, report);
        b.Save();
        FrancosSeenFromBeside(gameDirectory, gateScene, b.SceneAt(NurseStart.X, NurseStart.Z), log);
        if (pads is not null) log.AddRange(FrancoTunnels.Install(gameDirectory, pads));
        log.AddRange(FrancosArrows(b, report, doorAt, slickAt is { } slick ? (slick.X, slick.Z, slick.Y) : null));
        log.Add($"the Island of the Francos' race file: gate={QFuel} {FuelOpen} (De La Fontaine told), win={QFuel} {FuelWon}");
        return log;
    }

    // Mr. Kurtz in his laboratory (173) and the nurse: on her round in the laboratory door's scene, following Twinsen there once she has
    // said she'll come, and in the laboratory a copy of her coming in at the door behind him (Q_FUEL 4) up to Mr. Kurtz, who reads the
    // sample with her beside him. Returns the laboratory door's middle in island units, for the holomap's arrow (null: no door found).
    private static (int X, int Y, int Z)? KurtzAndNurse(IslandBeatsA b, RaceTrackReport report, Func<FrancosLine, int> Say, List<string> log)
    {
        const string francos = "7 == chapter()";
        var fuel = $"var_game({QFuel})";
        var notDriving = $"{Driving} != comportement_hero()";
        // (her pram: her body with it and her animations pushing it -- without them, she goes as the game has her)
        var pushes = NursePram.InstallPushed(b.GameDirectory, NurseEntity, log);
        var (pramEntity, pramLine) = NursePram.InstallParked(b.GameDirectory);
        log.Add(pramLine);
        int stands = pushes ? NursePram.AnimRock : 0, walks = pushes ? NursePram.AnimPush : 1;

        // -- the laboratory
        if (Copy(b.Originals, KurtzLab, KurtzInLab) is not { Entity: KurtzEntity }) log.Add($"Mr. Kurtz in his laboratory left out: scene {KurtzLab}'s actor {KurtzInLab} isn't the game's Mr. Kurtz (entity {KurtzEntity})");
        else if (Copy(b.Originals, Nursery, NurseInNursery) is not { Entity: NurseEntity } labNurse) log.Add($"Mr. Kurtz in his laboratory left out: scene {Nursery}'s actor {NurseInNursery} isn't the game's nurse (entity {NurseEntity})");
        else
            b.Edit(KurtzLab, $"Mr. Kurtz for the story in chapter 7 from the can on (Q_FUEL {FuelCan}): the sample, his glasses (Q_FUEL {FuelGlasses}), and with his nurse come in " +
                             $"behind Twinsen and beside him (Q_FUEL {FuelNurse}), the read (Q_FUEL {FuelRead}); the farm while the hens are loose", model =>
            {
                // (she comes in where Twinsen does, just behind him: he comes in at 19,684, 18,833 facing into the room; she walks up the room's
                // west side, clear of him, to beside Mr. Kurtz, and turns to him)
                labNurse.X = LabDoorIn.X; labNurse.Y = LabFloor; labNurse.Z = LabDoorIn.Z; labNurse.Beta = 2048;
                var beside = SceneOps.AddTrackPoint(model, new SceneTrackPoint(LabBesideKurtz.X, LabFloor, LabBesideKurtz.Z));
                var kurtz = model.Actors[KurtzInLab];
                // (turned to him from where she stops: 500 short of the point, on her way from the door)
                double wayX = LabBesideKurtz.X - LabDoorIn.X, wayZ = LabBesideKurtz.Z - LabDoorIn.Z, way = Math.Sqrt(wayX * wayX + wayZ * wayZ);
                var stops = ((LabBesideKurtz.X - 500 * wayX / way) / 512.0, (LabBesideKurtz.Z - 500 * wayZ / way) / 512.0, (double)LabFloor);
                var toKurtz = Facing(stops, kurtz.X / 512.0, kurtz.Z / 512.0).Beta;
                var nurse = model.Actors.Count;
                var add = IslandBeatsA.Add(model, labNurse, $@"void comportement_0()
{{
    if ({francos} && {FuelNurse} == {fuel})
    {{
        set_track(label_1);
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({FrancoReach} > distance(0) && {notDriving})
        {{
            if ({FuelNurse} == {fuel})
            {{
                message({Say(FrancosLine.NurseFollow)});
            }}
            else if ({HensAsked} == var_game({QHens}))
            {{
                message({Say(FrancosLine.NurseFarm)});
            }}
            else
            {{
                message({Say(FrancosLine.NurseRound)});
            }}
        }}
    }}
}}
");
                // (the pram she came with, there only while she is; she speaks for it)
                Action<SceneScripts>? parked = null;
                if (pramEntity >= 0)
                {
                    var pram = Citadel.CitadelProps.Actor(NursePram.Parked, LabPram.X, LabFloor, LabPram.Z, 2048);
                    pram.Entity = pramEntity;
                    pram.Flags |= 0x1u;
                    parked = IslandBeatsA.Add(model, pram, $@"void comportement_0()
{{
    if ({francos} && {FuelNurse} == {fuel})
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
}}
");
                }
                return scripts =>
                {
                    add(scripts);
                    parked?.Invoke(scripts);
                    scripts.SetText(nurse, ScriptKind.Track, $@"label(0);
anim(0);
stop();

label(1);
anim(0);
wait_nb_dizieme(8);
anim(1);
goto_point({beside});
anim(0);
angle({toKurtz});

label({NurseBeside});
stop();
");
                    // Mr. Kurtz: the story's from the can on in chapter 7 (standing facing the door, label 20 -- the game's own), the game's
                    // wandering otherwise; his "Hello" (the hero's script, the game's) not while he's the story's
                    var life = Loose(scripts.GetText(KurtzInLab, ScriptKind.Life), "void comportement_0()\n{\n    set_track(label_30);\n    set_comportement(comportement_1);\n}", $@"void comportement_0()
{{
    if ({francos} && {FuelCan} <= {fuel})
    {{
        set_track(label_20);
        set_comportement(comportement_4);
    }}
    else
    {{
        set_track(label_30);
        set_comportement(comportement_1);
    }}
}}");
                    scripts.SetText(KurtzInLab, ScriptKind.Life, life.TrimEnd() + $@"

void comportement_4()
{{
    if ({FuelNurse} == {fuel} && 1 == var_game({HeroFreeVar}) && ({NurseBeside} == l_track_obj({nurse}) || 900 > distance({nurse})))
    {{
        message_obj({nurse}, {Say(FrancosLine.NurseShows)});
{KurtzHorror(Say)}        message({Say(FrancosLine.KurtzHead)});
        set_var_game({QFuel}, {FuelRead});
        clr_holo_pos({LabArrow});
        set_holo_pos({FontaineAgainArrow});
    }}
    swif (1 == action())
    {{
        if ({FrancoReach} > distance(0) && {notDriving})
        {{
            if ({FuelCan} == {fuel})
            {{
                message({Say(FrancosLine.KurtzSample)});
                set_var_game({QFuel}, {FuelGlasses});
                set_holo_pos({NurseArrow});
            }}
            else if ({FuelGlasses} == {fuel})
            {{
                message({Say(FrancosLine.KurtzWait)});
            }}
            else if ({FuelRead} <= {fuel} && {HensAsked} == var_game({QHens}))
            {{
                message({Say(FrancosLine.KurtzFarm)});
            }}
            else if ({FuelRead} <= {fuel})
            {{
                message({Say(FrancosLine.KurtzHead)});
            }}
        }}
    }}
}}
");
                    scripts.SetText(0, ScriptKind.Life, Loose(scripts.GetText(0, ScriptKind.Life), "if (0 == var_cube(0))",
                        $"if (0 == var_cube(0) && (7 != chapter() || {FuelCan} > {fuel}))"));
                };
            });

        // -- the nursery's own nurse out on her round in chapter 7
        b.Hide(Nursery, NurseInNursery, francos, "nursery's nurse (out on her round with the babies)");

        // -- the laboratory's door: the outside scene with the way into 173
        int doorScene = -1, cubeX = 0, cubeZ = 0;
        SceneZoneModel? door = null;
        foreach (var s in b.OutsideScenes)
        {
            var m = b.Store.Load(s);
            if (m.Zones.FirstOrDefault(z => z.Type == 0 && z.Num == KurtzLab) is not { } zn) continue;
            (doorScene, door, cubeX, cubeZ) = (s, zn, m.CubeX, m.CubeY);
            break;
        }
        if (door is null) { log.Add($"the nurse's round left out: no way into scene {KurtzLab} on the island"); return null; }
        var doorAt = (X: cubeX * IslandFile.CubeSize + (door.X0 + door.X1) / 2, Y: (door.Y0 + door.Y1) / 2, Z: cubeZ * IslandFile.CubeSize + (door.Z0 + door.Z1) / 2);
        if (b.SceneAt(NurseStart.X, NurseStart.Z) != doorScene || NurseRound.Any(p => b.SceneAt(p.X, p.Z) != doorScene))
        {
            log.Add($"the nurse's round left out: it isn't all in the laboratory door's scene, {doorScene}");
            return doorAt;
        }
        if (Copy(b.Originals, Nursery, NurseInNursery) is not { Entity: NurseEntity } roundNurse) { log.Add("the nurse's round left out: the nursery's nurse isn't the game's"); return doorAt; }
        double Ground(double x, double z) => report.GroundAfter?.Invoke(x, z) ?? doorAt.Y;
        b.Edit(doorScene, $"the nurse on her round past Mr. Kurtz's door, cells ({NurseRound[0].X}, {NurseRound[0].Z}) to ({NurseRound[1].X}, {NurseRound[1].Z}): the glasses on his head " +
                          $"(Q_FUEL {FuelNurse}), and following Twinsen (MOVE_FOLLOW) while she's coming", model =>
        {
            // (one who can fall, on the island's ground)
            roundNurse.Flags |= 0x800u;
            if (pushes) (roundNurse.Body, roundNurse.Anim) = (NursePram.PushBody, NursePram.AnimRock);
            Place(roundNurse, model, Facing((NurseStart.X, NurseStart.Z, Ground(NurseStart.X, NurseStart.Z)), NurseRound[0].X, NurseRound[0].Z));
            var points = NurseRound.Select(p => SceneOps.AddTrackPoint(model, new SceneTrackPoint(RaceTrackScenes.CubeLocal(p.X, model.CubeX),
                (int)Math.Round(Ground(p.X, p.Z)), RaceTrackScenes.CubeLocal(p.Z, model.CubeY)))).ToArray();
            var nurse = model.Actors.Count;
            var add = IslandBeatsA.Add(model, roundNurse, $@"void comportement_0()
{{
    if ({francos})
    {{
        if ({FuelNurse} == {fuel})
        {{
            set_dir(MOVE_FOLLOW, 0);
            set_track(label_6);
            set_comportement(comportement_3);
        }}
        else
        {{
            set_track(label_1);
            set_comportement(comportement_1);
        }}
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if ({NurseStops} > distance(0))
    {{
        set_track(label_6);
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    if ({NurseGoesOn} < distance(0))
    {{
        set_track(label_1);
        set_comportement(comportement_1);
    }}
    swif (1 == action())
    {{
        if ({FrancoReach} > distance(0) && {notDriving})
        {{
            if ({FuelGlasses} == {fuel})
            {{
                message({Say(FrancosLine.NurseGlasses)});
                set_var_game({QFuel}, {FuelNurse});
                clr_holo_pos({NurseArrow});
                stop_l_track();
                set_dir(MOVE_FOLLOW, 0);
                set_track(label_6);
                set_comportement(comportement_3);
            }}
            else if ({HensAsked} == var_game({QHens}))
            {{
                message({Say(FrancosLine.NurseFarm)});
            }}
            else
            {{
                message({Say(FrancosLine.NurseRound)});
            }}
        }}
    }}
}}

void comportement_2()
{{
    if ({Driving} == comportement_hero() || {NurseWaits} > distance(0))
    {{
        set_track(label_6);
        set_comportement(comportement_3);
    }}
    swif (1 == action())
    {{
        if ({FrancoReach} > distance(0) && {notDriving})
        {{
            message({Say(FrancosLine.NurseFollow)});
        }}
    }}
}}

void comportement_3()
{{
    if ({notDriving} && {NurseComes} < distance(0))
    {{
        set_track(label_5);
        set_comportement(comportement_2);
    }}
    swif (1 == action())
    {{
        if ({FrancoReach} > distance(0) && {notDriving})
        {{
            message({Say(FrancosLine.NurseFollow)});
        }}
    }}
}}
");
            return scripts =>
            {
                add(scripts);
                scripts.SetText(nurse, ScriptKind.Track, $@"label(0);
anim({stands});
stop();

label(1);
anim({walks});
goto_point({points[0]});
anim({stands});
wait_nb_dizieme(30);
anim({walks});
goto_point({points[1]});
anim({stands});
wait_nb_dizieme(30);
goto(label_1);

label(5);
anim({walks});
stop();

label(6);
anim({stands});
stop();
");
            };
        });
        return doorAt;
    }

    // The slick's body: the race's oil's (RaceTrackOil: BODY.HQR's own, entity 112), given that entity a second time with a box of nothing --
    // Twinsen walks over it. -1 without the oil's: the spot stays, unseen.
    private const int FuelSlick = 8;
    private static int FuelSlickBody(string gameDirectory, List<string> log)
    {
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        if (RaceTrackGuards.BodyOf(table, RaceTrackOil.Entity, FuelSlick) is not null) return FuelSlick;
        if (RaceTrackGuards.BodyOf(table, RaceTrackOil.Entity, RaceTrackOil.Generic) is not { } oil) { log.Add("WARNING: the fresh gazogem slick has no puddle: the race's oil isn't in the folder"); return -1; }
        HqrWriter.ReplaceInFile(ressPath, 44, Citadel.CitadelProps.WithBodyBox(table, RaceTrackOil.Entity, FuelSlick, oil, new short[] { -1, 0, -1, 1, 1, 1 }));
        log.Add($"the fresh gazogem slick's puddle: the race's oil (BODY.HQR {oil}), entity {RaceTrackOil.Entity}'s body {FuelSlick}");
        return FuelSlick;
    }
    // (an unseen spot's actor seen as the puddle: the flags the race's own slicks have, and as far over the deck)
    private static SceneActorModel Puddle(SceneActorModel spot, int body)
    {
        if (body < 0) return spot;
        spot.Entity = RaceTrackOil.Entity; spot.Body = body; spot.Flags = 0x1a1000; spot.Y += 14;
        return spot;
    }

    // The holomap's arrows for the trail: the laboratory's own record (173: where Twinsen is drawn while he's in it, and its arrow) put at its
    // door, the village's (109, an outside scene's: only an arrow's place) in the middle of the nurse's round, De La Fontaine's gate and the
    // slick by the start line (the other outside scenes' records, 108 and 107) -- the island's records as the build made them twice its
    // size, their heights the ground's, the slick's its deck's
    private static IEnumerable<string> FrancosArrows(IslandBeatsA b, RaceTrackReport report, (int X, int Y, int Z)? door, (double X, double Z, double Y)? slick)
    {
        var holoPath = Path.Combine(b.GameDirectory, RaceTrackHolomap.File);
        var table = HqrArchive.Open(holoPath).Read(12);
        var round = ((NurseRound[0].X + NurseRound[1].X) / 2, (NurseRound[0].Z + NurseRound[1].Z) / 2);
        var places = new List<(int Position, int X, int Z, int? Y, string What)>();
        if (door is { } d)
        {
            places.Add((LabArrow, d.X, d.Z, null, "Mr. Kurtz's door"));
            places.Add((NurseArrow, (int)Math.Round(round.Item1 * 512), (int)Math.Round(round.Item2 * 512), null, "the nurse's round"));
        }
        places.Add((FontaineArrow, (int)Math.Round(FontaineGate.X * 512), (int)Math.Round(FontaineGate.Z * 512), null, "De La Fontaine at the refinery's south gate"));
        if (slick is { } s) places.Add((SlickArrow, (int)Math.Round(s.X * 512), (int)Math.Round(s.Z * 512), (int)Math.Round(s.Y), "the slick by the start line"));
        foreach (var p in places)
        {
            var record = (50 + p.Position) * ArrowRecordSize;
            if (table.Length < record + ArrowRecordSize) { yield return "the Francos' holomap arrows left out: the table is shorter than the game's"; yield break; }
            if (table[record + 31] != RaceTrackIsland.Knartas.IslandByte) { yield return $"the holomap's record {p.Position} left as it is: it isn't the Francos' island's"; continue; }
            var y = p.Y ?? (int)Math.Round(report.GroundAfter?.Invoke(p.X / 512.0, p.Z / 512.0) ?? System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(record + 4)));
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(table.AsSpan(record), p.X);
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(table.AsSpan(record + 4), y);
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(table.AsSpan(record + 8), p.Z);
            yield return $"the holomap's record {p.Position} ({p.What}) at {p.X}, {y}, {p.Z} (cell {p.X / 512.0:0.#}, {p.Z / 512.0:0.#})";
        }
        File.WriteAllBytes(holoPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(holoPath), 12, HqrWriter.StoredEntry(table)));
    }
}
