using System.IO;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The race mod's story on the Island of the Francos, chapter 7 (docs/LBRA_WALKTHROUGH.md; the build notes: docs/LBRA_STORY_SCRIPT.md).
// The island is built twice its size (the game's places doubled: x' = 2x - 229,376 in island coordinates, heights twice -- see
// RaceTrackStory.FrancoTunnels.cs); the story's people stand where the walkthrough has them (the user, 2026-12-14: "We should make the game
// match the walkthrough"):
//   - Arriving (the lava lake's win), Lyra at her plinth by the start: the race is De La Fontaine's and nobody has seen him since the Cup
//     came (Q_FUEL 1); the black car runs on his gazogem, and somebody on the deck works nights at his refinery. The radio rings, Baldino's
//     call. The holomap's arrow at the puddle from then on (the user, 2026-12-30: a flat mark on the road, and nothing moves without it).
//   - The refinery's night watchman (a light gray Franco guard with a tool, unarmed, at the race on his day off) along the deck from the
//     start line: the black car's full tank at midnight, paid in old Sup coins -- the black car's case file's page (319,
//     RaceTrackStory.CaseFile; the user, 2026-11-28) -- the puddle it left past the line (the arrow there, for who hasn't asked Lyra), and the boss shut
//     in his office at the refinery since, the gate locked.
//   - The slick past the start line (Action there): Twinsen's two lines, the Can of GazoGem (item 15, Q_FUEL 2). Lyra then: a retired
//     colonel in the village reads fuel like a book, his name on his door. The holomap's arrow is at it (173's record, put there) as soon as the can is filled.
//   - Mr. Kurtz in his laboratory, scene 173, behind his door by his sign in the village (scene 262 on the doubled island): the game's own
//     Mr. Kurtz there (actor 2, entity 323, BODY 446 -- the race's laboratory's driver; his "lost my glasses" is IslandRetell's), standing
//     for the story while it needs him: his glasses -- the nurse has them, out with the pram (Q_FUEL 3), and the arrow at the village where
//     she walks (109's record, put on her round).
//   - The nurse (a copy of the nursery's nurse, scene 174's actor 2, entity 324, BODY 447 -- the race's pram's driver; the nursery's own out
//     of sight in chapter 7) on her round along the road past the laboratory's door, scene 262: on his head, she'll come (Q_FUEL 4) -- and
//     she follows Twinsen (MOVE_FOLLOW) in that scene; in the laboratory a copy of her comes in at the door behind him and walks up to Mr.
//     Kurtz, and with her beside him he reads the sample: De La Fontaine's own racing blend, to be put under his nose -- behind a gate only his
//     suppliers have the key to (Q_FUEL 5); the farm is one, she says, and the arrow is at the hatch by the huts. She stays by him while
//     Twinsen is there; next time she is on her round again.
//   - The farm under the village (Terrain/FrancoFarm; its clockwork hens, Q_HENS 1 asked, 2 all ten down): its manager hands over his yard key
//     once the hens are down and Mr. Kurtz has read the can, in whichever order (game variable 400: 1).
//   - The refinery's south gate, its yard and De La Fontaine's office at the top of it, where he is met at last and the flag goes down (Q_FUEL
//     6: the race file's gate=219 6): RaceTrackStory.FrancoTrail and RaceTrackStory.FrancoOffice (the user, 2026-12-27: "Maybe with Franco's
//     instead of Twinsen talking to De La Fontaine right at the start he has to follow bread crumbs in order to locate him"). Until then he
//     stood at that gate and refused, and again with the can read.
//   - Won (win=219 7): out of the car -- Lyra and the Fragment of the Francos (item 31), De La Fontaine's clue (the masked man's tanker
//     sent down the Elevator Platform) and his airship by the start straight, to take him and his car there (its lift-off the chapter's
//     end: RaceTrackStory.GasShip).
//   - The nurse's pram, the village's babies asleep in it (NursePram; the user, 2026-12-27, of her "They've only just dropped off": "this line
//     doesn't make sense as she's on her own, is she supposed to be pushing a pram?"): pushed on her round and after Twinsen; she stops and
//     rocks it while he is near; in the laboratory it stands by the wall while she sees to Mr. Kurtz.
// Not built: her following Twinsen out of her
// round's scene (the engine's companion= carries one actor, the companion Zoe's, off since 2026-11-13; her round is in the laboratory
// door's own scene, so the follow never needs it).
internal static partial class RaceTrackStory
{
    // Q_FUEL: 1 Lyra has told, 2 the can scooped, 3 Mr. Kurtz wants his glasses, 4 the nurse is coming, 5 Mr. Kurtz has read the sample,
    // 6 De La Fontaine met in his office, the flag down, 7 the race won, 8 told
    public const int QFuel = 219, FuelCan = 2, FuelGlasses = 3, FuelNurse = 4, FuelRead = 5, FuelOpen = 6, FuelWon = 7, FuelDone = 8;
    // Q_HENS (docs/LBRA_STORY_SCRIPT.md chapter 7): the farm's clockwork hens -- 1 asked (the farm's manager), 2 all ten
    // down, 3 thanked (the farm's: Terrain/FrancoFarm)
    public const int QHens = 359, HensAsked = 1, HensDown = 2;
    private const int GazoGemCan = 15, FragmentFrancos = 31, ElevatorScene = 120, FontaineScene = 175, FontaineActor = 2, VillageScene = 109;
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
    // The refinery's south gate (island cells: on the dirt road just before the gate's lattice, the ground 3,100): the holomap's arrow's place
    private static readonly (double X, double Z) RefineryGate = (601.0, 544.0);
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
    // (the laboratory's own variables: Twinsen is close to Mr. Kurtz; he is within the nurse's reach there -- one Action, one answer: his own
    // close to him, hers away from him)
    private const int CloseToKurtz = 40, NearTheNurse = 41, KurtzClose = 1000;
    // The holomap's arrows: the laboratory's own record (its scene's) put at its door, and the village's (scene 109's: an outside scene's
    // record, its place only an arrow's) on the nurse's round
    private const int LabArrow = KurtzLab, NurseArrow = VillageScene;
    // ... and the records of the island's two other outside scenes: the refinery's gate, which the lava lake's seller points at (RaceTrackStory.cs)
    // till Lyra has said that nobody has seen De La Fontaine, and the slick by the start line (the user, 2026-12-26: "I don't seem to be able to
    // find de la fontaine which is what the story is hinting at", "we need to improve navigation, perhaps add an arrow on the holomap")
    // (the gate a second time, with the yard key in hand: FontaineAgainArrow, RaceTrackStory.Hints; the hatch by the huts, the way down to the
    // farm: HatchArrow, RaceTrackStory.FrancoTrail)
    private const int FontaineArrow = 108, SlickArrow = 107;
    // (how near Twinsen is for Action to have a word with each of them)
    private const int FrancoReach = 1500;
    // (BODY.HQR's light gray Franco guard with a tool, unarmed -- the refinery's night watchman's body: entity 57's body 94. Not entity 56's
    // plain guard, 95: the island's guard entities are retired after the story is built, RaceTrackStory.Retired SoldierEntities)
    private const int WatchmanBody = 98;

    private enum FrancosLine
    {
        Ringing, BaldinoRadio, LyraArrive, LyraNurseComing, LyraOpen, SlickTwinsen, SlickCan, KurtzSample, KurtzWait, NurseGlasses,
        KurtzHead, FontaineTrack, FontaineRace, LyraFragment, FontaineMasked, FontaineConvoy, SlickGone,
        // (the easter egg's: RaceTrackStory.Eggs.Francos.cs)
        KurtzHorror, KurtzCooking,
        // (the refinery's night watchman: the black car's page of the case file, then his word on it)
        WatchmanCar, WatchmanAgain,
        // (2026-12-14, the walkthrough's chapter 7 built: the breadcrumbs to Mr. Kurtz, to the nurse and to the farm; the nurse's own words on
        // her round, following, and in the laboratory)
        LyraKurtz, LyraNurse, LyraFarm, KurtzFarm, NurseRound, NurseFollow, NurseShows, NurseFarm,
        // (2026-12-20: the burgermaster's closet in scene 175 opened with his key -- his order book, Twinsen reading it)
        OrderBook,
        // (2026-12-28: why they came, from Lyra; and Twinsen's way on with the can)
        LyraWhy, SlickBurns,
        // (2026-12-27: De La Fontaine's airship to the Elevator Platform -- RaceTrackStory.GasShip)
        LyraShip, MateNotYet, MateBoard, MateFoot, MateAsk, ShipGo, ShipStay, ShipLift,
        // (2026-12-28, the trail to De La Fontaine's office -- RaceTrackStory.FrancoTrail: Lyra's word on the puddle and on the key, the
        // watchman's two, Mr. Kurtz's and the nurse's with the can read; the porter at the refinery's south gate; the grille's sign and the staff
        // door's; the yard's loader; De La Fontaine and Twinsen in the office)
        LyraPuddle, LyraKey, WatchmanLeak, WatchmanBoss, KurtzNose, NurseEggs, PorterShut, PorterAgain, PorterKey, PorterAfter, PorterStaff,
        GrilleSign, StaffDoor, LoaderShort, LoaderAfter, FontaineCan, TwinsenAsks, FontaineRoom,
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
            "The Francos' island is twice the size it looks, the race people made it so. Top speed up, bigger tank. And Twinsen, that black car burns Franco gazogem. Find out who's buying it.",
            "L'île des Francos est deux fois plus grande qu'elle n'en a l'air, les gens de la course l'ont faite ainsi. Vitesse de pointe en hausse, réservoir plus gros. Et Twinsen, cette voiture noire brûle du gazogem des Francos. Découvre qui l'achète.",
            "Die Insel der Francos ist doppelt so groß, wie sie aussieht, die Rennleute haben sie so gemacht. Mehr Höchstgeschwindigkeit, größerer Tank. Und Twinsen, dieser schwarze Wagen fährt mit Gazogem von den Francos. Finde heraus, wer es kauft.",
            "La isla de los Francos es el doble de grande de lo que parece, los de la carrera la hicieron así. Más velocidad punta, depósito más grande. Y Twinsen, ese coche negro quema gazogem de los Francos. Averigua quién lo compra.",
            "L'isola dei Franco è grande il doppio di quanto sembri, l'hanno fatta così quelli della gara. Velocità massima aumentata, serbatoio più grande. E Twinsen, quell'auto nera brucia gazogem dei Franco. Scopri chi lo compra.",
            "A ilha dos Francos é o dobro do tamanho que parece, o pessoal da corrida fê-la assim. Velocidade máxima maior, depósito maior. E Twinsen, aquele carro preto queima gazogem dos Francos. Descobre quem o anda a comprar.",
        },
        new[]
        {
            "The Francos' race is De La Fontaine's, and nobody has seen him since the Cup came. No De La Fontaine, no flag.",
            "La course des Francos, c'est celle de De La Fontaine, et personne ne l'a vu depuis l'arrivée de la Coupe. Pas de De La Fontaine, pas de drapeau.",
            "Das Rennen der Francos gehört De La Fontaine, und seit der Pokal da ist, hat ihn niemand mehr gesehen. Kein De La Fontaine, keine Flagge.",
            "La carrera de los Francos es de De La Fontaine, y nadie lo ha visto desde que llegó la Copa. Sin De La Fontaine no hay bandera.",
            "La gara dei Franco è di De La Fontaine, e nessuno lo ha più visto da quando è arrivata la Coppa. Niente De La Fontaine, niente bandiera.",
            "A corrida dos Francos é do De La Fontaine, e ninguém o vê desde que a Taça chegou. Sem De La Fontaine, não há bandeira.",
        },
        new[]
        {
            "The nurse is coming with you? Then take her in to Mr. Kurtz, and hear what he makes of that can.",
            "L'infirmière vient avec toi ? Alors emmène-la chez M. Kurtz, et écoute ce qu'il dit de ce bidon.",
            "Die Krankenschwester kommt mit? Dann bring sie zu Herrn Kurtz und hör dir an, was er zu dem Kanister sagt.",
            "¿La enfermera va contigo? Entonces llévala con el señor Kurtz y escucha qué dice de esa lata.",
            "L'infermiera viene con te? Allora portala dal signor Kurtz e senti cosa dice di quella tanica.",
            "A enfermeira vem contigo? Então leva-a ao senhor Kurtz e ouve o que ele diz dessa lata.",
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
            "On my head! Now then... this is no pump gazogem. It's De La Fontaine's racing blend. He mixes every batch himself and signs every drum. Nobody gets this over a counter. Keep the can: it's evidence.",
            "Sur ma tête ! Voyons voir... ce n'est pas du gazogem de pompe. C'est le mélange de course de De La Fontaine. Il prépare chaque cuvée lui-même et signe chaque fût. Personne n'obtient ça au comptoir. Garde le bidon : c'est une preuve.",
            "Auf meinem Kopf! Nun denn... das ist kein Gazogem von der Zapfsäule. Das ist De La Fontaines Rennmischung. Er mischt jede Charge selbst und signiert jedes Fass. So etwas bekommt niemand über die Theke. Behalte den Kanister: Er ist ein Beweisstück.",
            "¡En mi cabeza! Veamos... esto no es gazogem de surtidor. Es la mezcla de carreras de De La Fontaine. Prepara cada lote él mismo y firma cada bidón. Nadie consigue esto en un mostrador. Guarda la lata: es una prueba.",
            "Sulla mia testa! Vediamo... questo non è gazogem da pompa. È la miscela da corsa di De La Fontaine. Prepara ogni partita di persona e firma ogni fusto. Nessuno la compra al banco. Tieni la tanica: è una prova.",
            "Na minha cabeça! Ora vejamos... isto não é gazogem de bomba. É a mistura de corrida do De La Fontaine. Ele próprio prepara cada lote e assina cada bidão. Ninguém compra isto ao balcão. Guarda a lata: é uma prova.",
        },
        new[]
        {
            "A burgermaster doesn't gossip about his customers. But a racing man pays his debts on the track. Beat me on my own island and I'll tell you who I sold it to.",
            "Un bourgmestre ne bavarde pas sur ses clients. Mais un homme de course paie ses dettes sur la piste. Bats-moi sur ma propre île et je te dirai à qui je l'ai vendue.",
            "Ein Bürgermeister tratscht nicht über seine Kunden. Aber ein Rennfahrer begleicht seine Schulden auf der Strecke. Schlag mich auf meiner eigenen Insel, und ich sage dir, wem ich ihn verkauft habe.",
            "Un burgomaestre no chismorrea sobre sus clientes. Pero un hombre de carreras paga sus deudas en la pista. Gáname en mi propia isla y te diré a quién se la vendí.",
            "Un borgomastro non spettegola sui suoi clienti. Ma un uomo di corse paga i suoi debiti in pista. Battimi sulla mia isola e ti dirò a chi l'ho venduta.",
            "Um prefeito não anda com mexericos sobre os clientes. Mas um homem das corridas paga as dívidas na pista. Vence-me na minha própria ilha e digo-te a quem a vendi.",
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
            "A masked man paid for a whole tanker. Cash, old Sup coins. I sent it down the Elevator Platform to the undergas, where he said he'd collect it.",
            "Un homme masqué a payé une citerne entière. En liquide, en vieilles pièces sups. Je l'ai envoyée par la Plate-forme élévatrice jusqu'au sous-gaz, où il a dit qu'il viendrait la chercher.",
            "Ein maskierter Mann hat einen ganzen Tankwagen bezahlt. Bar, in alten Sup-Münzen. Ich habe ihn über die Aufzugsplattform ins Untergas geschickt, wo er ihn abholen wollte.",
            "Un hombre enmascarado pagó una cisterna entera. En efectivo, en viejas monedas sup. La mandé por la Plataforma elevadora al subgás, donde dijo que la recogería.",
            "Un uomo mascherato ha pagato un'intera cisterna. In contanti, vecchie monete sup. L'ho mandata giù dalla Piattaforma elevatrice fino al sottogas, dove ha detto che l'avrebbe ritirata.",
            "Um homem mascarado pagou uma cisterna inteira. Em dinheiro, velhas moedas sup. Mandei-a pela Plataforma elevatória até ao subgás, onde ele disse que a ia buscar.",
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
            "Old Sup coins, no lights, and a puddle by the line. And the boss hasn't shown his face since.",
            "De vieilles pièces sups, pas de phares, et une flaque près de la ligne. Et le patron ne s'est plus montré depuis.",
            "Alte Sup-Münzen, kein Licht und eine Pfütze an der Linie. Und der Boss hat sich seitdem nicht mehr blicken lassen.",
            "Viejas monedas sup, sin luces, y un charco junto a la línea. Y el jefe no ha vuelto a dejarse ver.",
            "Vecchie monete sup, fari spenti e una pozza vicino alla linea. E da allora il capo non si è più fatto vedere.",
            "Velhas moedas sup, luzes apagadas e uma poça ao pé da linha. E o chefe nunca mais apareceu.",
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
            "A yard key? The Francos keep their farm under the village, out of the wind. Somebody in the village will know the way down.",
            "Une clé de la cour ? Les Francos ont leur ferme sous le village, à l'abri du vent. Quelqu'un au village connaîtra le chemin pour descendre.",
            "Ein Hofschlüssel? Die Francos haben ihre Farm unter dem Dorf, geschützt vor dem Wind. Irgendwer im Dorf kennt den Weg nach unten.",
            "¿Una llave del patio? Los Francos tienen su granja bajo el pueblo, al abrigo del viento. Alguien del pueblo sabrá cómo bajar.",
            "Una chiave del piazzale? I Franco tengono la loro fattoria sotto il paese, al riparo dal vento. Qualcuno in paese saprà come scendere.",
            "Uma chave do pátio? Os Francos têm a quinta debaixo da aldeia, abrigada do vento. Alguém na aldeia há de saber o caminho para baixo.",
        },
        new[]
        {
            "A yard key, young man. Ask who delivers to the refinery. The farm is under our feet, through the tunnels.",
            "Une clé de la cour, jeune homme. Demande-toi qui livre à la raffinerie. La ferme est sous nos pieds, par les tunnels.",
            "Ein Hofschlüssel, junger Mann. Frag, wer die Raffinerie beliefert. Die Farm liegt unter unseren Füßen, durch die Tunnel.",
            "Una llave del patio, jovencito. Pregunta quién reparte en la refinería. La granja está bajo nuestros pies, por los túneles.",
            "Una chiave del piazzale, giovanotto. Chiedi chi rifornisce la raffineria. La fattoria è sotto i nostri piedi, attraverso i tunnel.",
            "Uma chave do pátio, meu rapaz. Pergunta quem faz entregas na refinaria. A quinta fica debaixo dos nossos pés, pelos túneis.",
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
            "Roger's order book. Every tanker he's sold since the Cup came, and who to... except one. The page for the night the tanker went has been torn out. Roger never throws paper away: he'll have it by him.",
            "Le carnet de commandes de Roger. Chaque citerne vendue depuis l'arrivée de la Coupe, et à qui... sauf une. La page de la nuit où la citerne est partie a été arrachée. Roger ne jette jamais un papier : il doit l'avoir avec lui.",
            "Holgers Auftragsbuch. Jeder Tankwagen, den er seit dem Pokal verkauft hat, und an wen... bis auf einen. Die Seite von der Nacht, in der der Tankwagen verschwand, ist herausgerissen. Holger wirft nie ein Blatt Papier weg: Er hat sie bestimmt bei sich.",
            "El libro de pedidos de Roger. Cada cisterna que ha vendido desde que llegó la Copa, y a quién... menos una. La página de la noche en que se fue la cisterna está arrancada. Roger nunca tira un papel: la tendrá consigo.",
            "Il libro degli ordini di Roger. Ogni cisterna che ha venduto da quando è arrivata la Coppa, e a chi... tranne una. La pagina della notte in cui è sparita la cisterna è stata strappata. Roger non butta mai via un foglio: l'avrà con sé.",
            "O livro de encomendas do Roger. Cada cisterna que vendeu desde que a Taça chegou, e a quem... menos uma. A página da noite em que a cisterna desapareceu foi arrancada. O Roger nunca deita papel fora: há de a ter com ele.",
        },
        new[]
        {
            "Remember why we're here: the black car runs on his gazogem. Find who sold it and we find who drives it. Ask along the deck. Somebody here works nights at the refinery.",
            "N'oublie pas pourquoi on est là : la voiture noire roule avec son gazogem. Trouve qui l'a vendu, et on saura qui la conduit. Renseigne-toi au bord de la piste. Quelqu'un ici travaille de nuit à la raffinerie.",
            "Vergiss nicht, warum wir hier sind: Der schwarze Wagen fährt mit seinem Gazogem. Finde heraus, wer es verkauft hat, dann finden wir den Fahrer. Hör dich am Rand der Strecke um. Hier arbeitet jemand nachts in der Raffinerie.",
            "Recuerda por qué estamos aquí: el coche negro funciona con su gazogem. Descubre quién lo vendió y sabremos quién lo conduce. Pregunta por aquí, junto a la pista. Alguien trabaja de noche en la refinería.",
            "Ricorda perché siamo qui: l'auto nera va con il suo gazogem. Scopri chi l'ha venduto e sapremo chi la guida. Chiedi in giro a bordo pista. Qualcuno qui lavora di notte alla raffineria.",
            "Lembra-te por que estamos aqui: o carro preto anda com o gazogem dele. Descobre quem o vendeu e saberemos quem o conduz. Pergunta por aí, à beira da pista. Alguém aqui trabalha de noite na refinaria.",
        },
        new[]
        {
            "If this is what the black car burns, somebody must be able to say whose it is.",
            "Si c'est ce que brûle la voiture noire, quelqu'un doit bien pouvoir dire à qui il est.",
            "Wenn der schwarze Wagen damit fährt, muss doch jemand sagen können, von wem es stammt.",
            "Si esto es lo que quema el coche negro, alguien tiene que poder decir de quién es.",
            "Se è questo che brucia l'auto nera, qualcuno saprà pur dire di chi è.",
            "Se é isto que o carro preto queima, alguém há de saber dizer de quem é.",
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
        // (the trail to his office, 2026-12-28, in the enum's order from LyraPuddle on)
        new[]
        {
            "A puddle by the line? Then it's still there. Look just past the arch.",
            "Une flaque près de la ligne ? Alors elle y est encore. Regarde juste après l'arche.",
            "Eine Pfütze an der Linie? Dann ist sie noch da. Sieh gleich hinter dem Bogen nach.",
            "¿Un charco junto a la línea? Entonces sigue ahí. Mira justo después del arco.",
            "Una pozza vicino alla linea? Allora c'è ancora. Guarda appena oltre l'arco.",
            "Uma poça ao pé da linha? Então ainda lá está. Procura logo a seguir ao arco.",
        },
        new[]
        {
            "A key to his gate! Then go and put that can under his nose.",
            "Une clé de son portail ! Alors va lui mettre ce bidon sous le nez.",
            "Ein Schlüssel zu seinem Tor! Dann geh und halt ihm den Kanister unter die Nase.",
            "¡Una llave de su puerta! Pues ve y ponle esa lata delante de las narices.",
            "Una chiave del suo cancello! Allora va' a mettergli quella tanica sotto il naso.",
            "Uma chave do portão dele! Então vai pôr-lhe essa lata debaixo do nariz.",
        },
        new[]
        {
            "And it leaked. Left a puddle just past the start line, and nobody's mopped it up.",
            "Et elle fuyait. Elle a laissé une flaque juste après la ligne de départ, et personne ne l'a épongée.",
            "Und er hat geleckt. Gleich hinter der Startlinie hat er eine Pfütze hinterlassen, und keiner hat sie aufgewischt.",
            "Y perdía combustible. Dejó un charco justo después de la línea de salida, y nadie lo ha fregado.",
            "E perdeva. Ha lasciato una pozza appena oltre la linea di partenza, e nessuno l'ha asciugata.",
            "E pingava. Deixou uma poça logo a seguir à linha de partida, e ninguém a limpou.",
        },
        new[]
        {
            "The boss? Shut in his office up at the refinery ever since. Gate locked, sees nobody. That's not like him.",
            "Le patron ? Enfermé dans son bureau, là-haut à la raffinerie, depuis cette nuit-là. Portail fermé, il ne reçoit personne. Ça ne lui ressemble pas.",
            "Der Boss? Sitzt seitdem eingeschlossen in seinem Büro oben in der Raffinerie. Tor zu, empfängt niemanden. Das passt nicht zu ihm.",
            "¿El jefe? Encerrado desde entonces en su despacho, arriba en la refinería. La puerta con llave, y no recibe a nadie. No es propio de él.",
            "Il capo? Da allora è chiuso nel suo ufficio, su alla raffineria. Cancello sbarrato, non riceve nessuno. Non è da lui.",
            "O chefe? Fechado no escritório, lá em cima na refinaria, desde essa noite. Portão trancado, não recebe ninguém. Não é nada dele.",
        },
        new[]
        {
            "Put it under Roger's nose and he can't say he never saw it. If you can reach him: he's locked his gate, and only his suppliers hold a yard key.",
            "Mets-le sous le nez de Roger, et il ne pourra pas dire qu'il ne l'a jamais vu. Si tu arrives jusqu'à lui : il a fermé son portail, et seuls ses fournisseurs ont une clé de la cour.",
            "Halt ihn Holger unter die Nase, dann kann er nicht behaupten, er hätte das Zeug nie gesehen. Falls du zu ihm kommst: Er hat sein Tor abgeschlossen, und nur seine Lieferanten haben einen Hofschlüssel.",
            "Pónsela a Roger delante de las narices y no podrá decir que no la ha visto nunca. Si consigues llegar hasta él: ha cerrado la puerta con llave, y solo sus proveedores tienen una llave del patio.",
            "Mettila sotto il naso a Roger e non potrà dire di non averla mai vista. Se riesci a raggiungerlo: ha chiuso il cancello, e solo i suoi fornitori hanno una chiave del piazzale.",
            "Põe-na debaixo do nariz do Roger e ele não poderá dizer que nunca a viu. Se conseguires chegar até ele: trancou o portão, e só os fornecedores têm uma chave do pátio.",
        },
        new[]
        {
            "Suppliers? The farm sends its eggs up every morning. The manager's youngest is asleep in my pram.",
            "Des fournisseurs ? La ferme lui envoie ses œufs tous les matins. Le petit dernier du gérant dort dans mon landau.",
            "Lieferanten? Die Farm schickt jeden Morgen ihre Eier hinauf. Der Jüngste vom Verwalter schläft in meinem Kinderwagen.",
            "¿Proveedores? La granja sube sus huevos todas las mañanas. El pequeño del encargado está dormido en mi cochecito.",
            "Fornitori? La fattoria manda su le uova ogni mattina. Il più piccolo del fattore dorme nella mia carrozzina.",
            "Fornecedores? A quinta manda os ovos lá para cima todas as manhãs. O mais novo do capataz está a dormir no meu carrinho.",
        },
        new[]
        {
            "Refinery's closed to visitors. Boss's orders, since the night of the black car. Suppliers with a yard key only.",
            "La raffinerie est fermée aux visiteurs. Ordre du patron, depuis la nuit de la voiture noire. Seulement les fournisseurs, avec une clé de la cour.",
            "Die Raffinerie ist für Besucher geschlossen. Anweisung vom Boss, seit der Nacht mit dem schwarzen Wagen. Nur Lieferanten mit Hofschlüssel.",
            "La refinería está cerrada a las visitas. Órdenes del jefe, desde la noche del coche negro. Solo proveedores con llave del patio.",
            "La raffineria è chiusa ai visitatori. Ordine del capo, dalla notte dell'auto nera. Solo fornitori con la chiave del piazzale.",
            "A refinaria está fechada a visitas. Ordens do chefe, desde a noite do carro preto. Só fornecedores com chave do pátio.",
        },
        new[]
        {
            "No key, no gate. I don't make the rules. He does, from up in his office.",
            "Pas de clé, pas de portail. Ce n'est pas moi qui fais les règles. C'est lui, de là-haut, dans son bureau.",
            "Kein Schlüssel, kein Tor. Ich mache die Regeln nicht. Das macht er, oben in seinem Büro.",
            "Sin llave no hay puerta. Las normas no las pongo yo. Las pone él, desde su despacho de arriba.",
            "Niente chiave, niente cancello. Le regole non le faccio io. Le fa lui, lassù nel suo ufficio.",
            "Sem chave, não há portão. Não sou eu que faço as regras. É ele, lá em cima no escritório.",
        },
        new[]
        {
            "A yard key! The farm's, by the tag. In you come. Mind the steam: half the crew were off chasing hens and the valves are any old how.",
            "Une clé de la cour ! Celle de la ferme, d'après l'étiquette. Entre donc. Attention à la vapeur : la moitié de l'équipe courait après les poules et les vannes sont réglées n'importe comment.",
            "Ein Hofschlüssel! Dem Anhänger nach der von der Farm. Dann mal herein. Vorsicht mit dem Dampf: Die halbe Mannschaft war auf Hühnerjagd, und die Ventile stehen, wie sie wollen.",
            "¡Una llave del patio! La de la granja, por la etiqueta. Adelante. Cuidado con el vapor: media plantilla andaba persiguiendo gallinas y las válvulas están de cualquier manera.",
            "Una chiave del piazzale! Quella della fattoria, dice l'etichetta. Entra pure. Attento al vapore: mezza squadra era dietro alle galline e le valvole sono messe a casaccio.",
            "Uma chave do pátio! A da quinta, pela etiqueta. Entra lá. Cuidado com o vapor: metade do pessoal andava atrás de galinhas e as válvulas estão de qualquer maneira.",
        },
        new[]
        {
            "The plant's the big building on the east side, in by the low doors at its north end. The boss is at the very top, past all four halls.",
            "L'usine, c'est le grand bâtiment du côté est, on entre par les portes basses à son bout nord. Le patron est tout en haut, après les quatre halls.",
            "Das Werk ist das große Gebäude auf der Ostseite, hinein geht's durch die niedrigen Türen am Nordende. Der Boss ist ganz oben, hinter allen vier Hallen.",
            "La planta es el edificio grande del lado este, se entra por las puertas bajas de su extremo norte. El jefe está arriba del todo, después de las cuatro naves.",
            "Lo stabilimento è l'edificio grande sul lato est, si entra dalle porte basse all'estremità nord. Il capo è proprio in cima, dopo tutti e quattro i capannoni.",
            "A fábrica é o edifício grande do lado leste, entra-se pelas portas baixas na ponta norte. O chefe está mesmo lá em cima, depois das quatro naves.",
        },
        new[]
        {
            "The boss says you're to use the staff door from now on, up on the porch. It's the short way.",
            "Le patron dit que tu peux passer par la porte du personnel, maintenant, en haut du perron. C'est le chemin le plus court.",
            "Der Boss sagt, du darfst ab jetzt den Personaleingang nehmen, oben auf der Treppe. Das ist der kurze Weg.",
            "El jefe dice que a partir de ahora uses la puerta del personal, arriba en el porche. Es el camino corto.",
            "Il capo dice che d'ora in poi puoi usare la porta di servizio, su nel portico. È la strada più corta.",
            "O chefe diz que a partir de agora podes usar a porta do pessoal, lá em cima no alpendre. É o caminho mais curto.",
        },
        new[]
        {
            "Refinery. Yard key holders only.",
            "Raffinerie. Réservé aux porteurs d'une clé de la cour.",
            "Raffinerie. Zutritt nur mit Hofschlüssel.",
            "Refinería. Solo con llave del patio.",
            "Raffineria. Solo con la chiave del piazzale.",
            "Refinaria. Só com chave do pátio.",
        },
        new[]
        {
            "Staff door. It opens from the inside.",
            "Porte du personnel. Elle s'ouvre de l'intérieur.",
            "Personaleingang. Er geht nur von innen auf.",
            "Puerta del personal. Se abre desde dentro.",
            "Porta di servizio. Si apre dall'interno.",
            "Porta do pessoal. Abre-se por dentro.",
        },
        new[]
        {
            "One tanker short since that night, and the boss won't sign for another.",
            "Il nous manque une citerne depuis cette nuit-là, et le patron refuse de signer pour une autre.",
            "Seit der Nacht fehlt uns ein Tankwagen, und der Boss unterschreibt für keinen neuen.",
            "Nos falta una cisterna desde aquella noche, y el jefe no quiere firmar por otra.",
            "Da quella notte ci manca una cisterna, e il capo non vuole firmare per un'altra.",
            "Falta-nos uma cisterna desde essa noite, e o chefe não assina por outra.",
        },
        new[]
        {
            "The boss has signed for a new tanker at last. Whatever you said to him up there, it worked.",
            "Le patron a enfin signé pour une nouvelle citerne. Quoi que tu lui aies dit là-haut, ça a marché.",
            "Der Boss hat endlich für einen neuen Tankwagen unterschrieben. Was immer du ihm da oben gesagt hast, es hat geholfen.",
            "El jefe por fin ha firmado por una cisterna nueva. No sé qué le dijiste ahí arriba, pero funcionó.",
            "Il capo ha finalmente firmato per una cisterna nuova. Qualunque cosa tu gli abbia detto lassù, ha funzionato.",
            "O chefe assinou finalmente por uma cisterna nova. O que quer que lhe tenhas dito lá em cima, resultou.",
        },
        new[]
        {
            "So it's you. Put the can on my desk. ...My racing blend. I mix every batch myself and I sign every drum. No use telling you it isn't mine.",
            "C'est donc toi. Pose le bidon sur mon bureau. ...Mon mélange de course. Je prépare chaque cuvée moi-même et je signe chaque fût. Inutile de te dire que ce n'est pas le mien.",
            "Du bist es also. Stell den Kanister auf meinen Schreibtisch. ...Meine Rennmischung. Ich mische jede Charge selbst, und ich signiere jedes Fass. Zwecklos, dir zu erzählen, sie sei nicht von mir.",
            "Así que eres tú. Pon la lata en mi mesa. ...Mi mezcla de carreras. Preparo cada lote yo mismo y firmo cada bidón. De nada sirve decirte que no es mía.",
            "Dunque sei tu. Metti la tanica sulla mia scrivania. ...La mia miscela da corsa. Preparo ogni partita di persona e firmo ogni fusto. Inutile dirti che non è mia.",
            "Então és tu. Põe a lata na minha secretária. ...A minha mistura de corrida. Eu próprio preparo cada lote e assino cada bidão. Não vale a pena dizer-te que não é minha.",
        },
        new[]
        {
            "A black car filled up with it at midnight. Then a whole tanker left. Who bought it?",
            "Une voiture noire en a fait le plein à minuit. Puis une citerne entière est partie. Qui l'a achetée ?",
            "Ein schwarzer Wagen hat um Mitternacht damit vollgetankt. Dann fuhr ein ganzer Tankwagen ab. Wer hat ihn gekauft?",
            "Un coche negro llenó el depósito con ella a medianoche. Luego salió una cisterna entera. ¿Quién la compró?",
            "Un'auto nera ne ha fatto il pieno a mezzanotte. Poi è partita un'intera cisterna. Chi l'ha comprata?",
            "Um carro preto encheu o depósito com ela à meia-noite. Depois saiu uma cisterna inteira. Quem a comprou?",
        },
        new[]
        {
            "I haven't left this room since that night. Hens loose in the village, my watchman paid in museum coins, a customer who kept his mask on. Nobody makes a fool of me in my own refinery.",
            "Je n'ai pas quitté cette pièce depuis cette nuit-là. Des poules lâchées dans le village, mon gardien payé en pièces de musée, un client qui a gardé son masque. Personne ne se moque de moi dans ma propre raffinerie.",
            "Seit jener Nacht habe ich diesen Raum nicht verlassen. Hühner im ganzen Dorf, mein Wächter mit Museumsmünzen bezahlt, ein Kunde, der seine Maske aufbehielt. In meiner eigenen Raffinerie macht sich niemand über mich lustig.",
            "No he salido de esta habitación desde aquella noche. Gallinas sueltas por el pueblo, mi vigilante pagado con monedas de museo, un cliente que no se quitó la máscara. Nadie me toma el pelo en mi propia refinería.",
            "Non esco da questa stanza da quella notte. Galline in libertà nel villaggio, il mio guardiano pagato con monete da museo, un cliente che si è tenuto la maschera. Nessuno mi prende in giro nella mia raffineria.",
            "Não saio desta sala desde essa noite. Galinhas à solta na aldeia, o meu guarda pago com moedas de museu, um cliente que não tirou a máscara. Ninguém faz pouco de mim na minha própria refinaria.",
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
                        RadioController(7, Say(FrancosLine.Ringing), new[] { Say(FrancosLine.BaldinoRadio) }, TrailCaughtUp)),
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

        // Lyra at her plinth: why they came, and a step of the trail on each step that has no one to send him on (feedback breadcrumb hints:
        // a hint, not the place) -- somebody on the deck works nights at the refinery; the puddle; the can's reader in the village, with the
        // holomap's arrow at his door; his nurse out with the babies; the farm under the village, and the gate its key opens
        MarshalA(b, report, francos, $@"            if (0 == var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraArrive)});
                message({Say(FrancosLine.LyraWhy)});
                set_var_game({QFuel}, 1);
                clr_holo_pos({FontaineArrow});
                set_holo_pos({SlickArrow});
            }}
            else if (1 == var_game({QFuel}) && 0 == var_game({ClueWatchman}))
            {{
                message({Say(FrancosLine.LyraWhy)});
                set_holo_pos({SlickArrow});
            }}
            else if (1 == var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraPuddle)});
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
            else if ({FuelNurse} == var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraNurseComing)});
            }}
            else if ({FuelRead} == var_game({QFuel}) && 0 == var_game({YardKeyVar}))
            {{
                message({Say(FrancosLine.LyraFarm)});
                set_holo_pos({HatchArrow});
            }}
            else if ({FuelRead} == var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraKey)});
            }}
            else if ({FuelDone} > var_game({QFuel}))
            {{
                message({Say(FrancosLine.LyraOpen)});
            }}
            else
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
        // invisible spot, which the user, sent off to a race that didn't start, had no way to find: "I'm confused". Its middle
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
                message_obj(0, {Say(FrancosLine.SlickBurns)});
                set_holo_pos({LabArrow});
            }}
            else
            {{
                message_obj(0, {Say(FrancosLine.SlickGone)});
            }}", 1500)));
        else log.Add("the slick left out: no room off the road past the start line");

        // the refinery's south gate, its porter, and what the yard key opens (RaceTrackStory.FrancoTrail)
        FrancoGateEdits(b, report, Say, log);

        var doorAt = KurtzAndNurse(b, report, Say, log);

        // the refinery's night watchman, at the race on his day off: a light gray Franco guard with a tool (unarmed: feedback no hostile
        // NPCs), along the deck from the start line where Mr. Kurtz stood till 2026-12-14 (before, five cells further back, past him), the
        // black car's page of the case file once, with the puddle it left and the boss shut in his office since, then his word on it (every
        // chapter after, as the others talk)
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
                message({Say(FrancosLine.WatchmanLeak)});
                message({Say(FrancosLine.WatchmanBoss)});
                {Clue(ClueWatchman)}
                if ({FuelCan} > var_game({QFuel}))
                {{
                    set_holo_pos({SlickArrow});
                }}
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

        var pads = FrancoTunnelEdits(b, report, Say(FrancosLine.StaffDoor));
        b.Save();
        FrancosSeenFromBeside(gameDirectory, b.SceneAt(NurseStart.X, NurseStart.Z), log);
        if (pads is not null) log.AddRange(FrancoTunnels.Install(gameDirectory, pads, new FrancoTunnels.Notices(Say(FrancosLine.GrilleSign), Say(FrancosLine.StaffDoor))));
        log.AddRange(FrancoTrail.FrancoOffice.Install(gameDirectory,
            new FrancoTrail.FrancoOffice.Lines(Say(FrancosLine.FontaineCan), Say(FrancosLine.TwinsenAsks), Say(FrancosLine.FontaineTrack), Say(FrancosLine.FontaineRoom), Say(FrancosLine.FontaineRace), Say(FrancosLine.FontaineConvoy)),
            new FrancoTrail.FrancoOffice.Marks(PlantVar, PlantBossMet, QFuel, FuelOpen, FuelDone)));
        log.AddRange(FrancosArrows(b, report, doorAt, slickAt is { } slick ? (slick.X, slick.Z, slick.Y) : null));
        log.AddRange(FrancoTrailInstall(gameDirectory, doorAt));
        log.Add($"the Island of the Francos' race file: gate={QFuel} {FuelOpen} (De La Fontaine met in his office), win={QFuel} {FuelWon}");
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
                             $"behind Twinsen and beside him (Q_FUEL {FuelNurse}), the read (Q_FUEL {FuelRead}); the farm till he has the yard key", model =>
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
    if ({FrancoReach} > distance(0))
    {{
        set_var_cube({NearTheNurse}, 1);
    }}
    else
    {{
        set_var_cube({NearTheNurse}, 0);
    }}
    swif (1 == action())
    {{
        if ({FrancoReach} > distance(0) && 0 == var_cube({CloseToKurtz}) && {notDriving})
        {{
            if ({FuelNurse} == {fuel})
            {{
                message({Say(FrancosLine.NurseFollow)});
            }}
            else if ({HensAsked} == var_game({QHens}) || ({FuelRead} == {fuel} && 0 == var_game({YardKeyVar})))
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
        message({Say(FrancosLine.KurtzNose)});
        message_obj({nurse}, {Say(FrancosLine.NurseEggs)});
        set_var_game({QFuel}, {FuelRead});
        clr_holo_pos({LabArrow});
        if (0 == var_game({YardKeyVar}))
        {{
            set_holo_pos({HatchArrow});
        }}
    }}
    if ({KurtzClose} > distance(0))
    {{
        set_var_cube({CloseToKurtz}, 1);
    }}
    else
    {{
        set_var_cube({CloseToKurtz}, 0);
    }}
    swif (1 == action())
    {{
        if ({FrancoReach} > distance(0) && (1 == var_cube({CloseToKurtz}) || 0 == var_cube({NearTheNurse})) && {notDriving})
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
            else if ({FuelRead} == {fuel} && 0 == var_game({YardKeyVar}))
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
            else if ({HensAsked} == var_game({QHens}) || ({FuelRead} == {fuel} && 0 == var_game({YardKeyVar})))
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
    // door, the village's (109, an outside scene's: only an arrow's place) in the middle of the nurse's round, the refinery's gate and the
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
        places.Add((FontaineArrow, (int)Math.Round(RefineryGate.X * 512), (int)Math.Round(RefineryGate.Z * 512), null, "the refinery's south gate"));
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
