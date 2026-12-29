using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LbaBodyStudio;
using CycleShopRoom = LBAAssembler.Terrain.Citadel.CitadelCycleShop;

namespace LBAAssembler.Terrain;

// Dottie's pace notes: the coffee flask hunt (the user, 2026-12-20: "Plan out a scavenger hunt of clues that Twinsen has to follow across
// Citadel and Desert island, when he solves the last clue he's going to find a special item, which will be a coffee flask that he'll be able
// to fill up and drink from for a temporary speed boost. The speed boost will last as long as our current coffee does. Let's have the coffee
// flask store 4 drinks"; the plan, v3, 2026-12-20; 2026-12-21: "Let's start please").
// Dottie, the Citadel Cycles owner's great-aunt, a rally co-driver who ran a coffee pit-stop at every rally, hid her flask and left a trail of
// pace notes across Citadel and the White Leaf Desert: seventeen notes, then the flask in her old camp in the islet's caves.
//   - HuntNotes: the last of her notes Twinsen has, 0 (not started) to 17. A stop gives note k+1 when he has note k: in order, each once.
//     Stop 0, Citadel Cycles' owner and Dottie's photo: note 1 and her pace-note book (the Horn's square, PaceBookSlot; used, it shows the
//     note he has). Citadel, notes 1-6 from chapter 1, the lighthouse's 7 after the storm spell, the ferry office's 8 from chapter 2; the
//     Desert's from chapter 3.
//   - A note is shown as it is given: the stop's script sets HuntNotes, then PaceNoteShow 1, last -- the engine says the note (file 2's
//     NoteText + the note) with the book's picture as if read from it (RACEMOD.CPP pace_notes=, RaceMod_NoteDue). The book used says the
//     note held, and a line more while the next stop is shut (pace_note_wait=: the lighthouse till the storm spell, the Desert till its
//     chapter).
//   - LockerKey: the Hacienda's owner has given him the key to locker 7 in the men's bath (1), used on it (2).
//   - DottieCave: the islet across from the Hacienda (scene 73) and its caves (183, 184): 0 the rock fall shut; 1 the red wedge pulled, the
//     rocks rolled aside, the way into the caves open; 2 the three valves turned in Dottie's order (Mild, Medium, Strong), the door to her
//     camp open; 3 her tin chest opened -- note 17 and the flask (FlaskSlot, the Dissidents' ring's square), full.
//   - FlaskDrinks: the drinks in the flask, 0-4. Used from the inventory, one drunk: quicker on foot as a Citadel Cycles coffee is, the
//     drinks stacking (RACEMOD.CPP flask=, coffee_levels=). Filled at Citadel Cycles' bar (free, as the coffee there is since 2026-12-29) and from the house's
//     coffee pot, free once a chapter (HousePotMorning: the chapter it was last used in, + 1 -- the game keeps no day).
internal static partial class RaceTrackStory
{
    internal const int HuntNotes = 382, FlaskDrinks = 383, HousePotMorning = 384, DottieCave = 387, LockerKey = 388, PaceNoteShow = 389;
    internal const int PaceBookSlot = 22, FlaskSlot = 16, FlaskFull = 4, LastNote = 17;
    // DottieCave's values
    internal const int CaveShut = 0, CaveOpen = 1, CampOpen = 2, ChestOpened = 3;
    // file 2's texts: the notes (NoteText + 0-17), the book's waits, the flask's words (FlaskText + the cups left 0-3, + 4 empty)
    private const int NoteText = 1000, WaitStorm = 1020, WaitFerry = 1021, FlaskText = 1030;
    // the hunt's places: Miss Bloop's museum, the pharmacy, Mr. Bazoo's shop, the harbour, Rosa's pasture, the ferry office (Citadel); the
    // Desert bar, the Hacienda, the men's bath (the Desert)
    private const int HuntMuseum = 15, HuntPharmacy = 22, HuntBazoo = 14, HuntHarbour = 43, HuntPasture = 47, HuntFerryOffice = 8;
    private const int HuntBar = 39, HuntHacienda = 24, HuntBath = 30;
    // their people: Miss Bloop, the pharmacist, Mr. Bazoo and his meca-penguin for sale, Felix, Mrs. Brune; the bar's cook, the Hacienda's
    // owner
    private const int Bloop = 9, HuntPharmacist = 3, HuntBazooActor = 2, ShopPenguin = 5, HuntFelix = 2, HuntBrune = 3, BarCook = 2, HaciendaOwner = 3;
    // the hero's KeeperPlot from which the lighthouse opens (the storm spell), the chapter the Desert is reached in
    private const int LighthouseOpens = 5, HuntDesertChapter = 3;
    // where the new things stand: Dottie's photo on Citadel Cycles' north wall (between the jerseys and the shop's name, seen from all over the
    // shop -- it stood on the coffee bar, too small to be found: the user, 2026-12-27), the churn by Rosa's fence, the bath's lockers against the west platform's wall (facing +x)
    private static readonly (int X, int Z) PhotoAt = (4500, 512);
    private static readonly (int X, int Y, int Z) ChurnAt = (18450, 8300, 20950);
    private static readonly (int X, int Y, int Z, int Beta) LockersAt = (520, 1792, 3200, 1024);
    // how near: the photo, the churn, the lockers
    private const int NearPhoto = 1300, NearChurn = 900, NearLockers = 1000;
    // the kitchen's coffee pot (Citadel/HouseKitchen: on the table, its middle (5888, 3072), the pot 170 west and 70 south of it): Action from
    // the table's south side, between the chairs' zones (CitadelHouseRooms ChairZone0, 80 and 81), its own zone
    private const int PotZone = 84;
    private static readonly (int X0, int X1, int Z0, int Z1) PotSpot = (5600, 6176, 3560, 4300);

    // the first text of the hunt's Citadel lines (file 3) and Desert lines (file 5) as added, -1 left out
    private static int huntCitadel = -1, huntDesert = -1;
    private static int HC(HuntC l) => huntCitadel + (int)l;
    private static int HD(HuntD l) => huntDesert + (int)l;
    // (all of the hunt's Citadel lines, said as they are the evening after the lighthouse too -- tired=, RaceTrackStory.Evening.cs TiredKeep:
    // the shop's owner said the go-home line for each of his three about Dottie and gave her book without a word of it, and so would each
    // stop's of its clue. The user, 2026-12-28)
    private static IEnumerable<int> HuntKeep() => huntCitadel < 0 ? Enumerable.Empty<int>() : Enumerable.Range(huntCitadel, HuntCitadelLines.Length);

    // A note given: the stop's last words
    internal static string NoteGiven(int note) => $"set_var_game({HuntNotes}, {note});\n            set_var_game({PaceNoteShow}, 1);";

    // The race file's lines (RACEMOD.CPP): the book, its waits, the flask, the stacking cups, the slots the story's own
    internal static string CoffeeHuntLines() =>
        $"pace_notes={PaceBookSlot} {HuntNotes} {PaceNoteShow} {NoteText}\n" +
        $"pace_note_wait=6 {KeeperPlot} {LighthouseOpens} {WaitStorm}\n" +
        $"pace_note_wait=8 253 {HuntDesertChapter} {WaitFerry}\n" +
        $"flask={FlaskSlot} {FlaskDrinks} {FlaskText}\n" +
        "coffee_levels=135 153 163 170\n" +
        // (the flask in the book's square, which is empty by then: the book stays in the chest the flask was in -- the user, 2026-12-28: "To save
        // an inventory square let's have Dottie's flask replace her pace-note book")
        $"inv_box={FlaskSlot} {PaceBookSlot}\n" +
        $"inv_own={PaceBookSlot}\ninv_own={FlaskSlot}\n";

    // ---- file 2: the notes, the book's waits, the flask's words, the two things' found/name/description ----

    private static readonly string[][] HuntNotesText =
    {
        new[] { "Dottie's pace-note book. Its first page is still blank.", "Le carnet de notes de Dottie. Sa première page est encore blanche.", "Dotties Aufschrieb-Heft. Die erste Seite ist noch leer.", "El cuaderno de notas de Dottie. Su primera página aún está en blanco.", "Il quaderno delle note di Dottie. La prima pagina è ancora bianca.", "O caderno de notas da Dottie. A primeira página ainda está em branco." },
        new[]
        {
            "STAGE 1. Flat out uphill from the bikes to where old things sleep behind glass. Ask the lady who minds them: she keeps my spare. CAUTION: no cups near the exhibits!",
            "SPÉCIALE 1. À fond en montée, des vélos jusqu'où les vieilles choses dorment derrière la vitre. Demande à la dame qui les garde : elle a mon double. ATTENTION : pas de tasses près des objets exposés !",
            "ETAPPE 1. Vollgas bergauf, von den Fahrrädern bis dahin, wo alte Dinge hinter Glas schlafen. Frag die Dame, die über sie wacht: Sie hat meine Ersatznotiz. ACHTUNG: keine Tassen neben den Ausstellungsstücken!",
            "TRAMO 1. A fondo cuesta arriba, de las bicis hasta donde las cosas viejas duermen tras el cristal. Pregunta a la señora que las cuida: guarda mi copia. ¡CUIDADO: nada de tazas cerca de las piezas!",
            "PROVA 1. A tutto gas in salita, dalle bici fin dove le cose vecchie dormono dietro il vetro. Chiedi alla signora che le custodisce: ha la mia copia. ATTENZIONE: niente tazze vicino ai reperti!",
            "TROÇO 1. A fundo a subir, das bicicletas até onde as coisas velhas dormem atrás do vidro. Pergunta à senhora que as guarda: tem a minha cópia. CUIDADO: nada de chávenas perto das peças!",
        },
        new[]
        {
            "STAGE 2. Short straight, then the shop of cures. A co-driver's medicine: two sugars, stirred, nothing stronger. The lady at the counter keeps my prescription.",
            "SPÉCIALE 2. Courte ligne droite, puis la boutique des remèdes. Le remède d'un copilote : deux sucres, remué, rien de plus fort. La dame au comptoir garde mon ordonnance.",
            "ETAPPE 2. Kurze Gerade, dann der Laden der Heilmittel. Die Medizin eines Beifahrers: zwei Stück Zucker, umgerührt, nichts Stärkeres. Die Dame am Tresen hat mein Rezept.",
            "TRAMO 2. Recta corta, luego la tienda de los remedios. La medicina de un copiloto: dos de azúcar, removido, nada más fuerte. La señora del mostrador guarda mi receta.",
            "PROVA 2. Breve rettilineo, poi la bottega dei rimedi. La medicina di un navigatore: due zollette, mescolato, niente di più forte. La signora al banco ha la mia ricetta.",
            "TROÇO 2. Reta curta, depois a loja dos remédios. O remédio de um copiloto: dois açúcares, mexido, nada mais forte. A senhora ao balcão guarda a minha receita.",
        },
        new[]
        {
            "STAGE 3. Easy right to the shop that sells maps of the whole world. Where the clockwork penguin stands, look underneath. Don't wind him up.",
            "SPÉCIALE 3. Droite facile jusqu'à la boutique qui vend des cartes du monde entier. Là où se tient le pingouin mécanique, regarde dessous. Ne le remonte pas.",
            "ETAPPE 3. Leichte Rechts zum Laden, der Karten der ganzen Welt verkauft. Wo der Aufzieh-Pinguin steht, schau darunter. Zieh ihn nicht auf.",
            "TRAMO 3. Derecha suave hasta la tienda que vende mapas del mundo entero. Donde está el pingüino de cuerda, mira debajo. No le des cuerda.",
            "PROVA 3. Destra facile fino al negozio che vende mappe del mondo intero. Dove sta il pinguino a molla, guarda sotto. Non caricarlo.",
            "TROÇO 3. Direita fácil até à loja que vende mapas do mundo inteiro. Onde está o pinguim de corda, espreita por baixo. Não lhe dês corda.",
        },
        new[]
        {
            "STAGE 4. Downhill to the water. The fellow with the rod catches boots and bottles, never fish. Ask what he hooked last spring.",
            "SPÉCIALE 4. Descente jusqu'à l'eau. Le gars à la canne pêche des bottes et des bouteilles, jamais de poisson. Demande-lui ce qu'il a ferré au printemps dernier.",
            "ETAPPE 4. Bergab zum Wasser. Der Kerl mit der Angel fängt Stiefel und Flaschen, nie Fische. Frag ihn, was er letzten Frühling am Haken hatte.",
            "TRAMO 4. Cuesta abajo hasta el agua. El tipo de la caña pesca botas y botellas, nunca peces. Pregúntale qué enganchó la primavera pasada.",
            "PROVA 4. In discesa fino all'acqua. Il tizio con la canna pesca stivali e bottiglie, mai pesci. Chiedigli cosa ha preso la primavera scorsa.",
            "TROÇO 4. A descer até à água. O tipo da cana pesca botas e garrafas, nunca peixe. Pergunta-lhe o que apanhou na primavera passada.",
        },
        new[]
        {
            "STAGE 5. Inland to the meadow. Find the only one on Citadel Island who never needs a coffee to get going. My note's in the milk churn by her fence.",
            "SPÉCIALE 5. Vers l'intérieur, jusqu'au pré. Trouve la seule de l'île de la Citadelle qui n'a jamais besoin d'un café pour démarrer. Ma note est dans le bidon de lait près de sa clôture.",
            "ETAPPE 5. Landeinwärts zur Wiese. Finde die Einzige auf der Zitadelleninsel, die nie einen Kaffee braucht, um in Gang zu kommen. Meine Notiz steckt in der Milchkanne an ihrem Zaun.",
            "TRAMO 5. Tierra adentro, hasta el prado. Busca a la única de la isla de la Ciudadela que nunca necesita un café para arrancar. Mi nota está en la lechera junto a su valla.",
            "PROVA 5. Verso l'interno, fino al prato. Trova l'unica dell'isola della Cittadella che non ha mai bisogno di un caffè per partire. Il mio biglietto è nel bidone del latte vicino al suo recinto.",
            "TROÇO 5. Para o interior, até ao prado. Encontra a única da ilha da Cidadela que nunca precisa de um café para arrancar. A minha nota está na bilha do leite junto à vedação dela.",
        },
        new[]
        {
            "STAGE 6. Up! Every co-driver needs a spotter. Climb to where the lamp turns and check the big glass: my note's under its cap. No kashes needed.",
            "SPÉCIALE 6. Ça monte ! Tout copilote a besoin d'une vigie. Grimpe là où tourne la lampe et regarde la grande lunette : ma note est sous son capuchon. Pas besoin de kashes.",
            "ETAPPE 6. Hoch! Jeder Beifahrer braucht einen Ausguck. Steig hinauf, wo sich die Lampe dreht, und sieh dir das große Fernrohr an: Meine Notiz liegt unter seiner Kappe. Keine Kashes nötig.",
            "TRAMO 6. ¡Arriba! Todo copiloto necesita un vigía. Sube a donde gira la lámpara y mira el gran catalejo: mi nota está bajo su tapa. No hacen falta kashes.",
            "PROVA 6. Su! Ogni navigatore ha bisogno di una vedetta. Sali dove gira la lampada e guarda il grande cannocchiale: il mio biglietto è sotto il suo tappo. Niente kashes.",
            "TROÇO 6. Para cima! Todo o copiloto precisa de um vigia. Sobe até onde a lâmpada gira e vê o grande óculo: a minha nota está debaixo da tampa. Não são precisos kashes.",
        },
        new[]
        {
            "STAGE 7. End of the island stage. Every rally has a long transfer, over the water. Mrs. Brune at the ferry office has kept my envelope longer than she'll admit.",
            "SPÉCIALE 7. Fin de l'étape de l'île. Tout rallye a une longue liaison, par-dessus l'eau. Mme Brune, au bureau du ferry, garde mon enveloppe depuis plus longtemps qu'elle ne l'avouera.",
            "ETAPPE 7. Ende der Inseletappe. Jede Rallye hat eine lange Überführung, übers Wasser. Frau Brune im Fährbüro hat meinen Umschlag länger, als sie zugeben wird.",
            "TRAMO 7. Fin de la etapa de la isla. Todo rally tiene un largo enlace, sobre el agua. La señora Brune, en la oficina del ferry, guarda mi sobre desde hace más de lo que admitirá.",
            "PROVA 7. Fine della tappa dell'isola. Ogni rally ha un lungo trasferimento, sull'acqua. La signora Brune, all'ufficio del traghetto, custodisce la mia busta da più tempo di quanto ammetterà.",
            "TROÇO 7. Fim da etapa da ilha. Todo o rali tem uma longa ligação, por cima da água. A senhora Brune, no posto do ferry, guarda o meu envelope há mais tempo do que vai admitir.",
        },
        new[]
        {
            "LIAISON. Ferry to the White Leaf Desert. First control: the bar where racers wash down the sand. They know how I take it there: black, no sand.",
            "LIAISON. Ferry pour le Désert de la Feuille Blanche. Premier contrôle : le bar où les pilotes font passer le sable. Là-bas, on sait comment je le prends : noir, sans sable.",
            "VERBINDUNG. Fähre zur Weißblattwüste. Erste Kontrolle: die Bar, in der die Fahrer den Sand hinunterspülen. Dort weiß man, wie ich ihn trinke: schwarz, ohne Sand.",
            "ENLACE. Ferry al Desierto de la Hoja Blanca. Primer control: el bar donde los pilotos se quitan la arena de la garganta. Allí saben cómo lo tomo: solo, sin arena.",
            "TRASFERIMENTO. Traghetto per il Deserto della Foglia Bianca. Primo controllo: il bar dove i piloti mandano giù la sabbia. Lì sanno come lo prendo: nero, senza sabbia.",
            "LIGAÇÃO. Ferry para o Deserto da Folha Branca. Primeiro controlo: o bar onde os pilotos empurram a areia. Lá sabem como o tomo: preto, sem areia.",
        },
        new[]
        {
            "STAGE 9. After a long dusty stage, a long steam. The Hacienda's owner keeps the key to my locker, number 7, in his Turkish bath. Gents' side, mind!",
            "SPÉCIALE 9. Après une longue étape poussiéreuse, un long bain de vapeur. Le patron de l'Hacienda garde la clé de mon casier, le numéro 7, dans son bain turc. Côté messieurs, attention !",
            "ETAPPE 9. Nach einer langen, staubigen Etappe ein langes Dampfbad. Der Wirt der Hacienda hat den Schlüssel zu meinem Spind, Nummer 7, in seinem türkischen Bad. Herrenseite, wohlgemerkt!",
            "TRAMO 9. Tras un largo tramo polvoriento, un largo baño de vapor. El dueño de la Hacienda guarda la llave de mi taquilla, la número 7, en su baño turco. ¡Lado de caballeros, ojo!",
            "PROVA 9. Dopo una lunga prova polverosa, un lungo bagno di vapore. Il padrone dell'Hacienda tiene la chiave del mio armadietto, il numero 7, nel suo bagno turco. Lato uomini, mi raccomando!",
            "TROÇO 9. Depois de um longo troço poeirento, um longo banho de vapor. O dono da Hacienda guarda a chave do meu cacifo, o número 7, no banho turco dele. Lado dos homens, atenção!",
        },
        new[]
        {
            "STAGE 10. Recce before you race: study the route. At the School of Magic, through the door at the back of the hall, find the book with a coffee ring on its cover.",
            "SPÉCIALE 10. Reconnaissance avant la course : étudie le parcours. À l'École de Magie, par la porte au fond du hall, trouve le livre avec une trace de tasse sur la couverture.",
            "ETAPPE 10. Erst die Besichtigung, dann das Rennen: Studier die Strecke. In der Zauberschule, durch die Tür hinten in der Halle, finde das Buch mit einem Kaffeerand auf dem Umschlag.",
            "TRAMO 10. Reconocimiento antes de correr: estudia la ruta. En la Escuela de Magia, por la puerta del fondo del vestíbulo, busca el libro con un cerco de café en la tapa.",
            "PROVA 10. Ricognizione prima della gara: studia il percorso. Alla Scuola di Magia, dalla porta in fondo all'atrio, trova il libro con un alone di caffè sulla copertina.",
            "TROÇO 10. Reconhecimento antes da corrida: estuda o percurso. Na Escola de Magia, pela porta ao fundo do átrio, encontra o livro com uma marca de café na capa.",
        },
        new[]
        {
            "STAGE 11. Bù's house sells pictures to tourists. Buy the postcard nobody wants: it's the only one in my handwriting.",
            "SPÉCIALE 11. La maison de Bù vend des images aux touristes. Achète la carte postale dont personne ne veut : c'est la seule de ma main.",
            "ETAPPE 11. Im Haus von Bü gibt es Bilder für Touristen. Kauf die Postkarte, die keiner will: Sie ist die einzige in meiner Handschrift.",
            "TRAMO 11. La casa de Bú vende estampas a los turistas. Compra la postal que nadie quiere: es la única con mi letra.",
            "PROVA 11. La casa di Bù vende figure ai turisti. Compra la cartolina che nessuno vuole: è l'unica scritta di mio pugno.",
            "TROÇO 11. A casa de Bu vende imagens aos turistas. Compra o postal que ninguém quer: é o único com a minha letra.",
        },
        new[]
        {
            "STAGE 12. Over the water to the rock in this picture. The old hovercraft man on the beach knows the way: I hired his oldest one every summer.",
            "SPÉCIALE 12. Par-dessus l'eau jusqu'au rocher de cette image. Le vieux loueur d'hovercrafts sur la plage connaît le chemin : je louais son plus vieux chaque été.",
            "ETAPPE 12. Übers Wasser zu dem Felsen auf diesem Bild. Der alte Hovercraft-Verleiher am Strand kennt den Weg: Ich habe jeden Sommer sein ältestes gemietet.",
            "TRAMO 12. Sobre el agua hasta la roca de esta imagen. El viejo que alquila aerodeslizadores en la playa conoce el camino: le alquilaba el más viejo cada verano.",
            "PROVA 12. Sull'acqua fino allo scoglio di questa figura. Il vecchio che noleggia gli hovercraft sulla spiaggia conosce la strada: ogni estate noleggiavo il suo più vecchio.",
            "TROÇO 12. Por cima da água até ao rochedo desta imagem. O velho que aluga hovercrafts na praia conhece o caminho: eu alugava o mais velho dele todos os verões.",
        },
        new[]
        {
            "STAGE 13. Land on the rock across from the Hacienda. The cave's mouth will be shut tight: look in the rubble for my next note.",
            "SPÉCIALE 13. Pose-toi sur le rocher en face de l'Hacienda. L'entrée de la grotte sera bien bouchée : cherche ma note suivante dans les éboulis.",
            "ETAPPE 13. Lande auf dem Felsen gegenüber der Hacienda. Der Höhleneingang ist fest verschlossen: Such im Geröll nach meiner nächsten Notiz.",
            "TRAMO 13. Desembarca en la roca frente a la Hacienda. La boca de la cueva estará bien cerrada: busca mi siguiente nota entre los escombros.",
            "PROVA 13. Approda sullo scoglio di fronte all'Hacienda. L'ingresso della grotta sarà ben chiuso: cerca il mio prossimo biglietto tra i detriti.",
            "TROÇO 13. Desembarca no rochedo em frente à Hacienda. A entrada da gruta estará bem fechada: procura a minha próxima nota no entulho.",
        },
        new[]
        {
            "STAGE 14. Blocked! I had a miner rig this fall so nobody would stumble in. He's been sitting in his cart at Bù's house a long while now. Ask him how it opens.",
            "SPÉCIALE 14. Bloqué ! J'ai fait installer cet éboulement par un mineur pour que personne n'entre par hasard. Il est assis dans son wagonnet à la maison de Bù depuis bien longtemps. Demande-lui comment l'ouvrir.",
            "ETAPPE 14. Gesperrt! Ich habe einen Bergmann diesen Steinschlag anlegen lassen, damit niemand zufällig hineinstolpert. Er sitzt schon lange in seiner Lore im Haus von Bü. Frag ihn, wie er aufgeht.",
            "TRAMO 14. ¡Bloqueado! Hice que un minero preparara este derrumbe para que nadie entrara por casualidad. Lleva mucho tiempo sentado en su vagoneta en la casa de Bú. Pregúntale cómo se abre.",
            "PROVA 14. Bloccato! Ho fatto preparare questa frana a un minatore, perché nessuno ci entrasse per caso. È seduto nel suo carrello alla casa di Bù da parecchio tempo. Chiedigli come si apre.",
            "TROÇO 14. Bloqueado! Mandei um mineiro armar este desabamento para ninguém entrar por acaso. Está sentado no vagão dele na casa de Bu há muito tempo. Pergunta-lhe como se abre.",
        },
        new[]
        {
            "STAGE 15. The red-painted wedge, low on the left. Pull it and stand well back! Inside, brew it the way I like it.",
            "SPÉCIALE 15. La cale peinte en rouge, en bas à gauche. Tire-la et recule bien ! À l'intérieur, prépare-le comme je l'aime.",
            "ETAPPE 15. Der rot bemalte Keil, unten links. Zieh ihn heraus und geh weit zurück! Drinnen brüh ihn so auf, wie ich ihn mag.",
            "TRAMO 15. La cuña pintada de rojo, abajo a la izquierda. ¡Tira de ella y apártate bien! Dentro, prepáralo como a mí me gusta.",
            "PROVA 15. Il cuneo dipinto di rosso, in basso a sinistra. Tiralo e stai ben indietro! Dentro, preparalo come piace a me.",
            "TROÇO 15. A cunha pintada de vermelho, em baixo à esquerda. Puxa-a e afasta-te bem! Lá dentro, prepara-o como eu gosto.",
        },
        new[]
        {
            "STAGE 16. Brew it like a long night stage: start gentle, warm it up, finish with a kick.",
            "SPÉCIALE 16. Prépare-le comme une longue spéciale de nuit : commence en douceur, monte en température, finis en force.",
            "ETAPPE 16. Brüh ihn wie eine lange Nachtetappe: sanft anfangen, langsam aufwärmen, mit Wumms ins Ziel.",
            "TRAMO 16. Prepáralo como un largo tramo nocturno: empieza suave, caliéntalo poco a poco y termina con fuerza.",
            "PROVA 16. Preparalo come una lunga prova notturna: parti piano, scaldalo per bene, finisci con una botta.",
            "TROÇO 16. Prepara-o como um longo troço noturno: começa suave, aquece-o aos poucos e acaba com força.",
        },
        new[]
        {
            "FINISH. You made it, co-driver! My pit-stop flask holds four cups and keeps them hot forever. Fill it at the family's coffee bar, or from any pot that's still warm. Drink one when the stage gets long. Dottie.",
            "ARRIVÉE. Tu as réussi, copilote ! Mon thermos de ravitaillement contient quatre tasses et les garde chaudes pour toujours. Remplis-le au bar de la famille, ou à n'importe quelle cafetière encore chaude. Bois-en une quand l'étape est longue. Dottie.",
            "ZIEL. Geschafft, Beifahrer! Meine Boxenstopp-Thermosflasche fasst vier Tassen und hält sie für immer heiß. Füll sie an der Kaffeebar der Familie auf oder an jeder Kanne, die noch warm ist. Trink eine, wenn die Etappe lang wird. Dottie.",
            "META. ¡Lo lograste, copiloto! Mi termo de asistencia lleva cuatro tazas y las mantiene calientes para siempre. Llénalo en el bar de la familia o en cualquier cafetera que siga caliente. Tómate una cuando el tramo se haga largo. Dottie.",
            "ARRIVO. Ce l'hai fatta, navigatore! Il mio thermos da pit-stop tiene quattro tazze e le mantiene calde per sempre. Riempilo al bar di famiglia, o da qualunque caffettiera ancora calda. Bevine una quando la prova si fa lunga. Dottie.",
            "META. Conseguiste, copiloto! O meu termo de assistência leva quatro chávenas e mantém-nas quentes para sempre. Enche-o no bar da família, ou em qualquer cafeteira ainda quente. Bebe uma quando o troço for longo. Dottie.",
        },
    };

    // (the book's waits: the lighthouse shut till the storm spell, the Desert till its chapter)
    private static readonly string[][] HuntWaits =
    {
        new[]
        {
            "In the margin, in Dottie's hand: \"Wait out the storm, co-driver.\" The lighthouse won't open while it rages.",
            "Dans la marge, de la main de Dottie : \"Attends que l'orage passe, copilote.\" Le phare n'ouvrira pas tant qu'il gronde.",
            "Am Rand, in Dotties Schrift: \"Warte das Unwetter ab, Beifahrer.\" Der Leuchtturm öffnet nicht, solange es tobt.",
            "En el margen, con la letra de Dottie: \"Espera a que pase la tormenta, copiloto.\" El faro no abrirá mientras siga.",
            "A margine, nella grafia di Dottie: \"Aspetta che passi la tempesta, navigatore.\" Il faro non aprirà finché infuria.",
            "Na margem, com a letra da Dottie: \"Espera que a tempestade passe, copiloto.\" O farol não abre enquanto ela durar.",
        },
        new[]
        {
            "The ferry's not sailing for you yet.",
            "Le ferry ne part pas encore pour toi.",
            "Die Fähre fährt noch nicht für dich.",
            "El ferry todavía no zarpa para ti.",
            "Il traghetto non salpa ancora per te.",
            "O ferry ainda não zarpa para ti.",
        },
    };

    // (the flask used: the cups left after this one, 0-3; then empty)
    private static readonly string[][] FlaskWords =
    {
        new[] { "Ahh, hot as ever! That was the last cup: the flask's empty.", "Ahh, toujours aussi chaud ! C'était la dernière tasse : le thermos est vide.", "Ahh, heiß wie eh und je! Das war die letzte Tasse: Die Flasche ist leer.", "¡Ahh, caliente como siempre! Era la última taza: el termo está vacío.", "Ahh, caldo come sempre! Era l'ultima tazza: il thermos è vuoto.", "Ahh, quente como sempre! Era a última chávena: o termo está vazio." },
        new[] { "Ahh, hot as ever! One cup left.", "Ahh, toujours aussi chaud ! Il reste une tasse.", "Ahh, heiß wie eh und je! Noch eine Tasse.", "¡Ahh, caliente como siempre! Queda una taza.", "Ahh, caldo come sempre! Resta una tazza.", "Ahh, quente como sempre! Resta uma chávena." },
        new[] { "Ahh, hot as ever! Two cups left.", "Ahh, toujours aussi chaud ! Il reste deux tasses.", "Ahh, heiß wie eh und je! Noch zwei Tassen.", "¡Ahh, caliente como siempre! Quedan dos tazas.", "Ahh, caldo come sempre! Restano due tazze.", "Ahh, quente como sempre! Restam duas chávenas." },
        new[] { "Ahh, hot as ever! Three cups left.", "Ahh, toujours aussi chaud ! Il reste trois tasses.", "Ahh, heiß wie eh und je! Noch drei Tassen.", "¡Ahh, caliente como siempre! Quedan tres tazas.", "Ahh, caldo come sempre! Restano tre tazze.", "Ahh, quente como sempre! Restam três chávenas." },
        new[]
        {
            "The flask's empty. The bar at Citadel Cycles will fill it, or the pot at home, or any warm pot along the way.",
            "Le thermos est vide. On le remplit au bar de Citadel Cycles, à la cafetière de la maison, ou à toute cafetière encore chaude en chemin.",
            "Die Flasche ist leer. Auffüllen geht an der Bar von Citadel Cycles, an der Kanne zu Hause oder an jeder warmen Kanne unterwegs.",
            "El termo está vacío. Se rellena en el bar de Citadel Cycles, con la cafetera de casa o con cualquier cafetera caliente del camino.",
            "Il thermos è vuoto. Si riempie al bar di Citadel Cycles, con la caffettiera di casa o con qualunque caffettiera calda lungo la strada.",
            "O termo está vazio. Enche-se no bar da Citadel Cycles, na cafeteira de casa ou em qualquer cafeteira quente pelo caminho.",
        },
    };

    // (the two things' texts, as the game's items have them: found, name, description -- the slot's, +100, +200)
    private static readonly string[][] BookTexts =
    {
        new[] { "You've got Dottie's pace-note book! Use it from the inventory to read the note you're following.", "Dottie's pace-note book", "Dottie's rally pace notes, red leather, a coffee ring on the cover. The last note you found says where to go next." },
        new[] { "Tu as le carnet de notes de Dottie ! Utilise-le depuis l'inventaire pour relire la note que tu suis.", "Le carnet de notes de Dottie", "Les notes de rallye de Dottie, cuir rouge, une trace de tasse sur la couverture. La dernière note trouvée dit où aller ensuite." },
        new[] { "Du hast Dotties Aufschrieb-Heft! Benutze es im Inventar, um die Notiz zu lesen, der du folgst.", "Dotties Aufschrieb-Heft", "Dotties Rallye-Aufschriebe, rotes Leder, ein Kaffeerand auf dem Umschlag. Die letzte gefundene Notiz sagt, wohin es als Nächstes geht." },
        new[] { "¡Tienes el cuaderno de notas de Dottie! Úsalo desde el inventario para leer la nota que sigues.", "El cuaderno de notas de Dottie", "Las notas de rally de Dottie, de cuero rojo, con un cerco de café en la tapa. La última nota encontrada dice adónde ir." },
        new[] { "Hai il quaderno delle note di Dottie! Usalo dall'inventario per rileggere la nota che stai seguendo.", "Il quaderno delle note di Dottie", "Le note da rally di Dottie, in pelle rossa, con un alone di caffè sulla copertina. L'ultima nota trovata dice dove andare." },
        new[] { "Tens o caderno de notas da Dottie! Usa-o no inventário para leres a nota que estás a seguir.", "O caderno de notas da Dottie", "As notas de rali da Dottie, em couro vermelho, com uma marca de café na capa. A última nota encontrada diz para onde ir." },
    };
    private static readonly string[][] FlaskTexts =
    {
        new[] { "You've found Dottie's pit-stop flask, full! Use it from the inventory for a cup: quicker on foot for five minutes.", "Dottie's pit-stop flask", "Four cups, hot forever. A cup makes you quicker on foot for five minutes, quicker still if the last is still working. Fill it at Citadel Cycles, from the pot at home, or from any warm pot on the way." },
        new[] { "Tu as trouvé le thermos de ravitaillement de Dottie, plein ! Utilise-le depuis l'inventaire pour une tasse : plus rapide à pied pendant cinq minutes.", "Le thermos de ravitaillement de Dottie", "Quatre tasses, chaudes pour toujours. Une tasse te rend plus rapide à pied pendant cinq minutes, plus encore si la précédente agit toujours. Remplis-le chez Citadel Cycles, à la cafetière de la maison ou à toute cafetière chaude en chemin." },
        new[] { "Du hast Dotties Boxenstopp-Thermosflasche gefunden, voll! Benutze sie im Inventar für eine Tasse: fünf Minuten lang schneller zu Fuß.", "Dotties Boxenstopp-Thermosflasche", "Vier Tassen, für immer heiß. Eine Tasse macht dich fünf Minuten lang schneller zu Fuß, noch schneller, wenn die letzte noch wirkt. Füll sie bei Citadel Cycles auf, an der Kanne zu Hause oder an jeder warmen Kanne unterwegs." },
        new[] { "¡Has encontrado el termo de asistencia de Dottie, lleno! Úsalo desde el inventario para tomar una taza: más rápido a pie durante cinco minutos.", "El termo de asistencia de Dottie", "Cuatro tazas, calientes para siempre. Una taza te hace más rápido a pie durante cinco minutos, y más aún si la anterior sigue haciendo efecto. Llénalo en Citadel Cycles, con la cafetera de casa o con cualquier cafetera caliente del camino." },
        new[] { "Hai trovato il thermos da pit-stop di Dottie, pieno! Usalo dall'inventario per una tazza: più veloce a piedi per cinque minuti.", "Il thermos da pit-stop di Dottie", "Quattro tazze, calde per sempre. Una tazza ti rende più veloce a piedi per cinque minuti, ancora di più se la precedente fa ancora effetto. Riempilo da Citadel Cycles, con la caffettiera di casa o con qualunque caffettiera calda lungo la strada." },
        new[] { "Encontraste o termo de assistência da Dottie, cheio! Usa-o no inventário para uma chávena: mais rápido a pé durante cinco minutos.", "O termo de assistência da Dottie", "Quatro chávenas, quentes para sempre. Uma chávena torna-te mais rápido a pé durante cinco minutos, e ainda mais se a anterior ainda fizer efeito. Enche-o na Citadel Cycles, na cafeteira de casa ou em qualquer cafeteira quente pelo caminho." },
    };

    // ---- the Citadel's lines (file 3) ----

    private enum HuntC
    {
        // (the owner as Twinsen first comes in: the coffee, his great-aunt, her picture -- HuntShopHello)
        ShopHello, HelloDottie, HelloPicture,
        PhotoRead, OwnerDottie, OwnerTrail, OwnerBook, TwinsenOnIt, OwnerNudge, OwnerFound, FillAsk, FillYes, FillCup, FillNo, FillDone,
        BloopDottie, PharmaDottie, PenguinNote, BazooPenguin, FelixBottle, FelixCatch, ChurnNote, ChurnLook, ScopeNote, BruneEnvelope,
        PotFill, PotUsed, PotFull,
    }
    private static readonly string[][] HuntCitadelLines =
    {
        new[]
        {
            "Twinsen! Welcome to Citadel Cycles! Help yourself to a coffee at the bar, it's on the house.",
            "Twinsen ! Bienvenue chez Citadel Cycles ! Sers-toi un café au bar, c'est la maison qui offre.",
            "Twinsen! Willkommen bei Citadel Cycles! Nimm dir einen Kaffee an der Bar, der geht aufs Haus.",
            "¡Twinsen! ¡Bienvenido a Citadel Cycles! Sírvete un café en la barra, invita la casa.",
            "Twinsen! Benvenuto da Citadel Cycles! Serviti pure un caffè al banco, offre la casa.",
            "Twinsen! Bem-vindo à Citadel Cycles! Serve-te de um café no balcão, é oferta da casa.",
        },
        new[]
        {
            "My great-aunt Dottie loved her coffee. She used to say a shop without it is just a shed! That's her picture, up on the wall.",
            "Ma grand-tante Dottie adorait le café. Elle disait qu'un magasin sans café, ce n'est qu'un hangar ! C'est elle, en photo, là, sur le mur.",
            "Meine Großtante Dottie liebte ihren Kaffee. Sie sagte immer, ein Laden ohne Kaffee ist bloß ein Schuppen! Das da an der Wand ist ihr Bild.",
            "A mi tía abuela Dottie le encantaba el café. ¡Decía que una tienda sin café no es más que un cobertizo! Es ella, la de la foto de la pared.",
            "La mia prozia Dottie adorava il caffè. Diceva che un negozio senza caffè è solo un capanno! È lei, nella foto lì sulla parete.",
            "A minha tia-avó Dottie adorava café. Dizia que uma loja sem café não passa de um barracão! É ela, na fotografia, ali na parede.",
        },
        new[]
        {
            "It's a strange thing, that picture. Every time I look at it, I could swear she's trying to tell me something.",
            "Elle est étrange, cette photo. Chaque fois que je la regarde, je jurerais que Dottie essaie de me dire quelque chose.",
            "Ein merkwürdiges Bild. Jedes Mal, wenn ich es ansehe, könnte ich schwören, dass sie mir etwas sagen will.",
            "Esa foto tiene algo raro. Cada vez que la miro, juraría que intenta decirme algo.",
            "C'è qualcosa di strano in quella foto. Ogni volta che la guardo, giurerei che stia cercando di dirmi qualcosa.",
            "Há qualquer coisa de estranho naquela fotografia. Sempre que olho para ela, era capaz de jurar que ela me quer dizer alguma coisa.",
        },
        new[]
        {
            "A framed photo: a woman in rally overalls holding up a flask, a red car behind her. On the brass plate: \"Dottie. Co-driver. Coffee at every stage.\"",
            "Une photo encadrée : une femme en combinaison de rallye brandit un thermos, une voiture rouge derrière elle. Sur la plaque de laiton : \"Dottie. Copilote. Un café à chaque spéciale.\"",
            "Ein gerahmtes Foto: eine Frau im Rallye-Overall, die eine Thermosflasche hochhält, hinter ihr ein rotes Auto. Auf dem Messingschild: \"Dottie. Beifahrerin. Kaffee auf jeder Etappe.\"",
            "Una foto enmarcada: una mujer con mono de rally levanta un termo, con un coche rojo detrás. En la placa de latón: \"Dottie. Copiloto. Café en cada tramo.\"",
            "Una foto incorniciata: una donna in tuta da rally alza un thermos, dietro di lei un'auto rossa. Sulla targhetta d'ottone: \"Dottie. Navigatrice. Caffè a ogni prova.\"",
            "Uma fotografia emoldurada: uma mulher de fato de rali ergue um termo, com um carro vermelho atrás. Na placa de latão: \"Dottie. Copiloto. Café em cada troço.\"",
        },
        new[]
        {
            "So you feel it too? Best co-driver who ever read a pace note, Aunt Dottie. She ran a coffee pit-stop at every rally on the planet.",
            "Alors, toi aussi, tu le sens ? La meilleure copilote qui ait jamais lu une note, tante Dottie. Elle tenait un stand de café à chaque rallye de la planète.",
            "Du spürst es also auch? Die beste Beifahrerin, die je einen Aufschrieb vorgelesen hat, Tante Dottie. Sie hatte bei jeder Rallye auf dem Planeten einen Kaffeestand.",
            "¿Así que tú también lo notas? La mejor copiloto que jamás leyó una nota, la tía Dottie. Montaba un puesto de café en cada rally del planeta.",
            "Allora lo senti anche tu? La migliore navigatrice che abbia mai letto una nota, zia Dottie. Aveva un punto caffè a ogni rally del pianeta.",
            "Então também sentes? A melhor copiloto que alguma vez leu uma nota, a tia Dottie. Tinha uma banca de café em todos os ralis do planeta.",
        },
        new[]
        {
            "Before she retired, she hid her famous flask and left a trail of pace notes to it. Nobody in the family ever followed it to the end.",
            "Avant de prendre sa retraite, elle a caché son fameux thermos et laissé une piste de notes jusqu'à lui. Personne dans la famille ne l'a jamais suivie jusqu'au bout.",
            "Bevor sie sich zur Ruhe setzte, versteckte sie ihre berühmte Thermosflasche und legte eine Spur aus Aufschrieben dorthin. Niemand in der Familie ist ihr je bis zum Ende gefolgt.",
            "Antes de retirarse, escondió su famoso termo y dejó un rastro de notas hasta él. Nadie en la familia lo ha seguido nunca hasta el final.",
            "Prima di ritirarsi, ha nascosto il suo famoso thermos e ha lasciato una pista di note fino a lui. Nessuno in famiglia l'ha mai seguita fino in fondo.",
            "Antes de se reformar, escondeu o seu famoso termo e deixou um rasto de notas até ele. Ninguém da família o seguiu até ao fim.",
        },
        new[]
        {
            "Here, take her pace-note book. The first note's inside. Find her flask and keep it: she'd want it used!",
            "Tiens, prends son carnet de notes. La première note est dedans. Trouve son thermos et garde-le : elle voudrait qu'il serve !",
            "Hier, nimm ihr Aufschrieb-Heft. Die erste Notiz steckt drin. Finde ihre Thermosflasche und behalte sie: Sie würde wollen, dass sie benutzt wird!",
            "Toma, llévate su cuaderno de notas. La primera nota está dentro. Encuentra su termo y quédatelo: ¡ella querría que se usara!",
            "Tieni, prendi il suo quaderno delle note. La prima nota è dentro. Trova il suo thermos e tienilo: lei vorrebbe che venisse usato!",
            "Toma, leva o caderno de notas dela. A primeira nota está lá dentro. Encontra o termo dela e fica com ele: ela ia querer que fosse usado!",
        },
        new[]
        {
            "A treasure hunt in pace notes? I'm on it!",
            "Une chasse au trésor en notes de rallye ? J'y vais !",
            "Eine Schatzsuche in Aufschrieben? Bin dabei!",
            "¿Una búsqueda del tesoro en notas de rally? ¡Voy para allá!",
            "Una caccia al tesoro a colpi di note da rally? Ci sto!",
            "Uma caça ao tesouro em notas de rali? Vou já!",
        },
        new[]
        {
            "Still on Aunt Dottie's trail? Read her book: the last note you found says where the next stage is.",
            "Toujours sur la piste de tante Dottie ? Relis son carnet : la dernière note trouvée dit où est la prochaine spéciale.",
            "Noch auf Tante Dotties Spur? Lies in ihrem Heft: Die letzte Notiz, die du gefunden hast, sagt dir, wo die nächste Etappe ist.",
            "¿Sigues tras la pista de la tía Dottie? Lee su cuaderno: la última nota que encontraste dice dónde está el siguiente tramo.",
            "Ancora sulle tracce di zia Dottie? Leggi il suo quaderno: l'ultima nota che hai trovato dice dov'è la prossima prova.",
            "Ainda no rasto da tia Dottie? Lê o caderno dela: a última nota que encontraste diz onde é o próximo troço.",
        },
        new[]
        {
            "You found her flask! Aunt Dottie would be proud. Bring it by any time and I'll fill it up, on the house.",
            "Tu as trouvé son thermos ! Tante Dottie serait fière. Passe quand tu veux : je te le remplis, c'est la maison qui offre.",
            "Du hast ihre Thermosflasche gefunden! Tante Dottie wäre stolz. Komm jederzeit vorbei: Ich fülle sie dir auf, das geht aufs Haus.",
            "¡Encontraste su termo! La tía Dottie estaría orgullosa. Ven cuando quieras: te lo lleno, invita la casa.",
            "Hai trovato il suo thermos! Zia Dottie sarebbe fiera. Passa quando vuoi: te lo riempio, offre la casa.",
            "Encontraste o termo dela! A tia Dottie ia ficar orgulhosa. Passa cá quando quiseres: encho-to, é oferta da casa.",
        },
        new[]
        {
            "Shall I fill Aunt Dottie's flask? Or a coffee here?",
            "Je remplis le thermos de tante Dottie ? Ou un café ici ?",
            "Soll ich Tante Dotties Thermosflasche füllen? Oder einen Kaffee hier?",
            "¿Te lleno el termo de la tía Dottie? ¿O un café aquí?",
            "Ti riempio il thermos di zia Dottie? O un caffè qui?",
            "Encho-te o termo da tia Dottie? Ou um café aqui?",
        },
        new[] { "Fill the flask.", "Remplis le thermos.", "Füll die Flasche.", "Llena el termo.", "Riempi il thermos.", "Enche o termo." },
        new[] { "A coffee here.", "Un café ici.", "Einen Kaffee hier.", "Un café aquí.", "Un caffè qui.", "Um café aqui." },
        new[] { "No, thanks.", "Non merci.", "Nein, danke.", "No, gracias.", "No, grazie.", "Não, obrigado." },
        new[]
        {
            "There you go: full to the brim and piping hot.",
            "Et voilà : plein à ras bord et bien chaud.",
            "Bitte schön: randvoll und kochend heiß.",
            "Aquí tienes: lleno hasta arriba y bien caliente.",
            "Ecco qua: pieno fino all'orlo e bollente.",
            "Aqui tens: cheio até cima e a escaldar.",
        },
        new[]
        {
            "Dottie? The rally lady! She gave the museum her old rally helmet, and left a sealed note \"for whoever comes asking\". Here it is.",
            "Dottie ? La dame du rallye ! Elle a donné son vieux casque de rallye au musée, et laissé une note cachetée \"pour celui qui viendra la demander\". La voici.",
            "Dottie? Die Rallye-Dame! Sie hat dem Museum ihren alten Rallyehelm geschenkt und eine versiegelte Notiz hinterlassen, \"für den, der danach fragt\". Hier ist sie.",
            "¿Dottie? ¡La señora del rally! Regaló al museo su viejo casco de rally y dejó una nota sellada \"para quien venga a preguntar\". Aquí la tienes.",
            "Dottie? La signora del rally! Ha regalato al museo il suo vecchio casco da rally e ha lasciato un biglietto sigillato \"per chi verrà a chiederlo\". Eccolo.",
            "A Dottie? A senhora do rali! Ofereceu ao museu o seu velho capacete de rali e deixou uma nota selada \"para quem vier perguntar\". Aqui está.",
        },
        new[]
        {
            "Dottie's prescription? It's been in this drawer for twenty years, waiting for someone to ask. Here you are.",
            "L'ordonnance de Dottie ? Elle attend dans ce tiroir depuis vingt ans que quelqu'un la demande. Voilà.",
            "Dotties Rezept? Das liegt seit zwanzig Jahren in dieser Schublade und wartet darauf, dass jemand danach fragt. Bitte schön.",
            "¿La receta de Dottie? Lleva veinte años en este cajón esperando a que alguien la pidiera. Aquí tienes.",
            "La ricetta di Dottie? È in questo cassetto da vent'anni, in attesa che qualcuno la chiedesse. Ecco qua.",
            "A receita da Dottie? Está nesta gaveta há vinte anos, à espera de que alguém a pedisse. Aqui tens.",
        },
        new[]
        {
            "There's a folded note tucked under the penguin's stand!",
            "Il y a une note pliée glissée sous le socle du pingouin !",
            "Unter dem Sockel des Pinguins steckt eine gefaltete Notiz!",
            "¡Hay una nota doblada bajo la peana del pingüino!",
            "C'è un biglietto piegato infilato sotto il piedistallo del pinguino!",
            "Há uma nota dobrada enfiada debaixo do suporte do pinguim!",
        },
        new[]
        {
            "Under my penguin? Well I never. Take it, take it. Just don't wind him up.",
            "Sous mon pingouin ? Ça alors. Prends-la, prends-la. Mais ne le remonte pas.",
            "Unter meinem Pinguin? Na so was. Nimm sie, nimm sie. Aber zieh ihn bloß nicht auf.",
            "¿Debajo de mi pingüino? Vaya, vaya. Llévatela, llévatela. Pero no le des cuerda.",
            "Sotto il mio pinguino? Ma guarda un po'. Prendilo, prendilo. Basta che non lo carichi.",
            "Debaixo do meu pinguim? Ora essa. Leva-a, leva-a. Só não lhe dês corda.",
        },
        new[]
        {
            "Last spring? A bottle! Not a fish in sight, but there was a note in it, signed \"Dottie\". Here, it's yours.",
            "Au printemps dernier ? Une bouteille ! Pas l'ombre d'un poisson, mais il y avait une note dedans, signée \"Dottie\". Tiens, elle est à toi.",
            "Letzten Frühling? Eine Flasche! Kein Fisch weit und breit, aber es war eine Notiz drin, unterschrieben mit \"Dottie\". Hier, sie gehört dir.",
            "¿La primavera pasada? ¡Una botella! Ni un pez a la vista, pero dentro había una nota firmada \"Dottie\". Toma, es tuya.",
            "La primavera scorsa? Una bottiglia! Nemmeno l'ombra di un pesce, ma dentro c'era un biglietto firmato \"Dottie\". Tieni, è tuo.",
            "Na primavera passada? Uma garrafa! Nem sombra de peixe, mas tinha uma nota lá dentro, assinada \"Dottie\". Toma, é tua.",
        },
        new[]
        {
            "If you see a fish on your travels, tell it I'm waiting.",
            "Si tu croises un poisson pendant ton voyage, dis-lui que je l'attends.",
            "Wenn dir unterwegs ein Fisch begegnet, sag ihm, dass ich warte.",
            "Si ves un pez por el camino, dile que lo estoy esperando.",
            "Se durante il viaggio vedi un pesce, digli che lo sto aspettando.",
            "Se vires um peixe pelo caminho, diz-lhe que estou à espera dele.",
        },
        new[]
        {
            "A milk churn... and a tin with a note in it, tucked under the lid!",
            "Un bidon de lait... et une boîte en fer avec une note dedans, coincée sous le couvercle !",
            "Eine Milchkanne... und unter dem Deckel eine Blechdose mit einer Notiz darin!",
            "Una lechera... ¡y una lata con una nota dentro, metida bajo la tapa!",
            "Un bidone del latte... e sotto il coperchio una scatoletta con dentro un biglietto!",
            "Uma bilha do leite... e uma lata com uma nota lá dentro, entalada debaixo da tampa!",
        },
        new[]
        {
            "An old milk churn. Rosa doesn't seem to need it.",
            "Un vieux bidon de lait. Rosa n'a pas l'air d'en avoir besoin.",
            "Eine alte Milchkanne. Rosa scheint sie nicht zu brauchen.",
            "Una vieja lechera. Rosa no parece necesitarla.",
            "Un vecchio bidone del latte. Rosa non sembra averne bisogno.",
            "Uma velha bilha do leite. A Rosa não parece precisar dela.",
        },
        new[]
        {
            "There's a note folded under the telescope's lens cap!",
            "Il y a une note pliée sous le capuchon de la lunette !",
            "Unter der Schutzkappe des Fernrohrs liegt eine gefaltete Notiz!",
            "¡Hay una nota doblada bajo la tapa del catalejo!",
            "C'è un biglietto piegato sotto il tappo del cannocchiale!",
            "Há uma nota dobrada debaixo da tampa do óculo!",
        },
        new[]
        {
            "Dottie's envelope? Goodness, I've kept that since before your parents met. \"To be handed to whoever asks.\" Well, you asked.",
            "L'enveloppe de Dottie ? Ma parole, je la garde depuis avant que tes parents se rencontrent. \"À remettre à qui la demandera.\" Eh bien, tu l'as demandée.",
            "Dotties Umschlag? Du meine Güte, den habe ich, seit bevor sich deine Eltern kennenlernten. \"Auszuhändigen an den, der danach fragt.\" Na, du hast gefragt.",
            "¿El sobre de Dottie? Madre mía, lo guardo desde antes de que tus padres se conocieran. \"Entréguese a quien lo pida.\" Bueno, tú lo has pedido.",
            "La busta di Dottie? Santo cielo, la conservo da prima che i tuoi genitori si conoscessero. \"Da consegnare a chi la chiederà.\" Be', tu l'hai chiesta.",
            "O envelope da Dottie? Valha-me Deus, guardo-o desde antes de os teus pais se conhecerem. \"Para entregar a quem o pedir.\" Pois bem, tu pediste.",
        },
        new[]
        {
            "The pot's still warm. Into Dottie's flask it goes: full again!",
            "La cafetière est encore chaude. Hop, dans le thermos de Dottie : il est de nouveau plein !",
            "Die Kanne ist noch warm. Ab in Dotties Thermosflasche: wieder voll!",
            "La cafetera sigue caliente. ¡Al termo de Dottie: otra vez lleno!",
            "La caffettiera è ancora calda. Dritto nel thermos di Dottie: di nuovo pieno!",
            "A cafeteira ainda está quente. Para o termo da Dottie: outra vez cheio!",
        },
        new[]
        {
            "The pot's empty. I'll brew some more another day.",
            "La cafetière est vide. J'en referai un autre jour.",
            "Die Kanne ist leer. Ich koche an einem anderen Tag neuen.",
            "La cafetera está vacía. Haré más otro día.",
            "La caffettiera è vuota. Ne farò dell'altro un altro giorno.",
            "A cafeteira está vazia. Faço mais noutro dia.",
        },
        new[] { "Dottie's flask is full already.", "Le thermos de Dottie est déjà plein.", "Dotties Thermosflasche ist schon voll.", "El termo de Dottie ya está lleno.", "Il thermos di Dottie è già pieno.", "O termo da Dottie já está cheio." },
    };

    // ---- the Desert's lines (file 5) ----

    private enum HuntD
    {
        CookDottie, CookNudge, OwnerLocker, OwnerKeyAgain, LockerOpen, LockerShut, LockerOther, LockerEmpty,
        VendorPostcard, BuyPostcard, NoPostcard, PostcardBack, VendorShort, MinerRig, HydroDottie,
    }
    private static readonly string[][] HuntDesertLines =
    {
        new[]
        {
            "Dottie! Black, no sand, every morning of every rally. She left this with me for whoever came asking after her coffee.",
            "Dottie ! Noir, sans sable, chaque matin de chaque rallye. Elle m'a laissé ceci pour celui qui viendrait demander son café.",
            "Dottie! Schwarz, ohne Sand, jeden Morgen jeder Rallye. Das hat sie mir dagelassen, für den, der nach ihrem Kaffee fragt.",
            "¡Dottie! Solo, sin arena, cada mañana de cada rally. Me dejó esto para quien viniera preguntando por su café.",
            "Dottie! Nero, senza sabbia, ogni mattina di ogni rally. Mi ha lasciato questo per chi fosse venuto a chiedere del suo caffè.",
            "A Dottie! Preto, sem areia, todas as manhãs de todos os ralis. Deixou-me isto para quem viesse perguntar pelo café dela.",
        },
        new[]
        {
            "Still after Dottie's flask? Read her notes, love. She never wrote a wrong turn.",
            "Toujours après le thermos de Dottie ? Relis ses notes, mon chou. Elle ne s'est jamais trompée de virage.",
            "Immer noch hinter Dotties Flasche her? Lies ihre Notizen, Schätzchen. Sie hat nie eine falsche Abzweigung aufgeschrieben.",
            "¿Sigues detrás del termo de Dottie? Lee sus notas, cielo. Nunca apuntó una curva equivocada.",
            "Ancora dietro al thermos di Dottie? Leggi le sue note, tesoro. Non ha mai sbagliato una curva.",
            "Ainda atrás do termo da Dottie? Lê as notas dela, querido. Ela nunca escreveu uma curva errada.",
        },
        new[]
        {
            "Dottie's locker? Number 7, in my Turkish bath, gents' side. She paid for it till the end of time! Here's the key.",
            "Le casier de Dottie ? Le numéro 7, dans mon bain turc, côté messieurs. Elle l'a payé jusqu'à la fin des temps ! Voici la clé.",
            "Dotties Spind? Nummer 7, in meinem türkischen Bad, Herrenseite. Sie hat ihn bis ans Ende aller Zeiten bezahlt! Hier ist der Schlüssel.",
            "¿La taquilla de Dottie? La número 7, en mi baño turco, lado de caballeros. ¡La pagó hasta el fin de los tiempos! Aquí tienes la llave.",
            "L'armadietto di Dottie? Il numero 7, nel mio bagno turco, lato uomini. L'ha pagato fino alla fine dei tempi! Ecco la chiave.",
            "O cacifo da Dottie? O número 7, no meu banho turco, lado dos homens. Pagou-o até ao fim dos tempos! Aqui está a chave.",
        },
        new[]
        {
            "Locker 7, gents' side of the bath. You've got the key!",
            "Casier 7, côté messieurs du bain. Tu as la clé !",
            "Spind 7, Herrenseite des Bades. Du hast den Schlüssel!",
            "Taquilla 7, lado de caballeros del baño. ¡Ya tienes la llave!",
            "Armadietto 7, lato uomini del bagno. Hai la chiave!",
            "Cacifo 7, lado dos homens do banho. Tens a chave!",
        },
        new[]
        {
            "Locker 7... the key fits! An old towel, and a note under it.",
            "Casier 7... la clé entre ! Une vieille serviette, et une note dessous.",
            "Spind 7... der Schlüssel passt! Ein altes Handtuch und darunter eine Notiz.",
            "Taquilla 7... ¡la llave encaja! Una toalla vieja, y una nota debajo.",
            "Armadietto 7... la chiave entra! Un vecchio asciugamano, e sotto un biglietto.",
            "Cacifo 7... a chave serve! Uma toalha velha, e uma nota por baixo.",
        },
        new[]
        {
            "Locker 7 is locked. The Hacienda's owner must have the key.",
            "Le casier 7 est fermé à clé. Le patron de l'Hacienda doit avoir la clé.",
            "Spind 7 ist abgeschlossen. Der Wirt der Hacienda muss den Schlüssel haben.",
            "La taquilla 7 está cerrada con llave. El dueño de la Hacienda debe de tener la llave.",
            "L'armadietto 7 è chiuso a chiave. Il padrone dell'Hacienda deve avere la chiave.",
            "O cacifo 7 está fechado à chave. O dono da Hacienda deve ter a chave.",
        },
        new[]
        {
            "The bath's lockers. Number 7 has a coffee cup painted on its door.",
            "Les casiers du bain. Le numéro 7 a une tasse de café peinte sur la porte.",
            "Die Spinde des Bades. Auf die Tür von Nummer 7 ist eine Kaffeetasse gemalt.",
            "Las taquillas del baño. La número 7 tiene una taza de café pintada en la puerta.",
            "Gli armadietti del bagno. Sulla porta del numero 7 è dipinta una tazza di caffè.",
            "Os cacifos do banho. O número 7 tem uma chávena de café pintada na porta.",
        },
        new[]
        {
            "Locker 7: just Dottie's old towel now.",
            "Casier 7 : il ne reste que la vieille serviette de Dottie.",
            "Spind 7: nur noch Dotties altes Handtuch.",
            "Taquilla 7: ya solo queda la vieja toalla de Dottie.",
            "Armadietto 7: ora c'è solo il vecchio asciugamano di Dottie.",
            "Cacifo 7: agora só a velha toalha da Dottie.",
        },
        new[]
        {
            "A postcard? There's one nobody ever wants: a rock in the sea. One kash and it's yours.",
            "Une carte postale ? Il y en a une dont personne ne veut : un rocher dans la mer. Un kash et elle est à toi.",
            "Eine Postkarte? Da ist eine, die nie jemand will: ein Felsen im Meer. Ein Kash, und sie gehört dir.",
            "¿Una postal? Hay una que nadie quiere nunca: una roca en el mar. Un kash y es tuya.",
            "Una cartolina? Ce n'è una che non vuole mai nessuno: uno scoglio in mezzo al mare. Un kash ed è tua.",
            "Um postal? Há um que ninguém quer: um rochedo no mar. Um kash e é teu.",
        },
        new[] { "I'll take it!", "Je la prends !", "Ich nehme sie!", "¡Me la llevo!", "La prendo!", "Fico com ele!" },
        new[] { "Not today.", "Pas aujourd'hui.", "Heute nicht.", "Hoy no.", "Oggi no.", "Hoje não." },
        new[]
        {
            "The islet across from the Hacienda! And on the back, Dottie's handwriting.",
            "L'îlot en face de l'Hacienda ! Et au dos, l'écriture de Dottie.",
            "Die kleine Insel gegenüber der Hacienda! Und auf der Rückseite Dotties Handschrift.",
            "¡El islote frente a la Hacienda! Y en el reverso, la letra de Dottie.",
            "L'isolotto di fronte all'Hacienda! E sul retro, la calligrafia di Dottie.",
            "O ilhéu em frente à Hacienda! E no verso, a letra da Dottie.",
        },
        new[] { "One kash, friend. I'm old, not daft.", "Un kash, l'ami. Je suis vieux, pas idiot.", "Ein Kash, mein Freund. Ich bin alt, nicht blöd.", "Un kash, amigo. Soy viejo, no tonto.", "Un kash, amico. Sono vecchio, non scemo.", "Um kash, amigo. Sou velho, não sou tolo." },
        new[]
        {
            "Dottie's rock fall? I rigged that! Best job I ever did. There's a red-painted wedge, low on the left: pull it and stand well back.",
            "L'éboulement de Dottie ? C'est moi qui l'ai installé ! Mon plus beau travail. Il y a une cale peinte en rouge, en bas à gauche : tire-la et recule bien.",
            "Dotties Steinschlag? Den habe ich angelegt! Meine beste Arbeit. Unten links steckt ein rot bemalter Keil: Zieh ihn heraus und geh weit zurück.",
            "¿El derrumbe de Dottie? ¡Lo preparé yo! El mejor trabajo de mi vida. Hay una cuña pintada de rojo, abajo a la izquierda: tira de ella y apártate bien.",
            "La frana di Dottie? L'ho preparata io! Il lavoro migliore della mia vita. C'è un cuneo dipinto di rosso, in basso a sinistra: tiralo e stai ben indietro.",
            "O desabamento da Dottie? Fui eu que o armei! O melhor trabalho que já fiz. Há uma cunha pintada de vermelho, em baixo à esquerda: puxa-a e afasta-te bem.",
        },
        new[]
        {
            "Dottie? She hired my oldest hovercraft every summer! Left her route card with me, she did. Here, take it.",
            "Dottie ? Elle louait mon plus vieil hovercraft chaque été ! Elle m'a laissé sa carte d'itinéraire. Tiens, prends-la.",
            "Dottie? Die hat jeden Sommer mein ältestes Hovercraft gemietet! Ihre Streckenkarte hat sie bei mir gelassen. Hier, nimm sie.",
            "¿Dottie? ¡Me alquilaba el aerodeslizador más viejo cada verano! Me dejó su hoja de ruta. Toma, quédatela.",
            "Dottie? Ogni estate noleggiava il mio hovercraft più vecchio! Mi ha lasciato la sua carta di percorso. Tieni, prendila.",
            "A Dottie? Alugava o meu hovercraft mais velho todos os verões! Deixou-me o roteiro dela. Toma, fica com ele.",
        },
    };

    // ---- the install: the props, the book's and the flask's models and texts ----

    // Into the game folder: the hunt's props (their own entity), the book's and the flask's models (OBJFIX.HQR 22 and 16) and file 2's
    // texts -- the notes, the waits, the flask's words, the two things' found/name/description. Lines for the log.
    internal static List<string> CoffeeHuntInstall(string gameDirectory)
    {
        var log = new List<string>(CoffeeHuntProps.Install(gameDirectory));
        var objfixPath = Path.Combine(gameDirectory, "OBJFIX.HQR");
        var header = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        HqrWriter.ReplaceInFile(objfixPath, PaceBookSlot, InventorySized(CoffeeHuntProps.BuildBook(header)).Write());
        HqrWriter.ReplaceInFile(objfixPath, FlaskSlot, InventorySized(CoffeeHuntProps.BuildFlask(header)).Write());

        var wanted = new List<(int Id, string[] Words)>();
        for (var n = 0; n < HuntNotesText.Length; n++) wanted.Add((NoteText + n, HuntNotesText[n]));
        wanted.Add((WaitStorm, HuntWaits[0]));
        wanted.Add((WaitFerry, HuntWaits[1]));
        for (var k = 0; k < FlaskWords.Length; k++) wanted.Add((FlaskText + k, FlaskWords[k]));
        for (var k = 0; k < 3; k++)
        {
            var kk = k;
            wanted.Add((PaceBookSlot + 100 * k, BookTexts.Select(l => l[kk]).ToArray()));
            wanted.Add((FlaskSlot + 100 * k, FlaskTexts.Select(l => l[kk]).ToArray()));
        }
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var hqr = File.ReadAllBytes(textPath);
        var written = 0;
        for (var lang = 0; lang < languages; lang++)
        {
            var bank = Lba2TextBank.Load(text, lang, HolomapTexts);
            foreach (var (id, words) in wanted)
            {
                var bytes = Dos.GetBytes(words[lang < words.Length ? lang : 0]);
                var have = bank.Find(id);
                if (have is null) bank.Texts.Add(new Lba2TextBank.Text { Id = id, Attribute = Lba2TextBank.NormalAttribute, Bytes = bytes });
                else if (!have.Bytes.AsSpan().SequenceEqual(bytes)) have.Bytes = bytes;
                else continue;
                written++;
            }
            hqr = bank.WriteInto(hqr);
        }
        if (written > 0) File.WriteAllBytes(textPath, hqr);
        log.Add($"Dottie's coffee flask hunt: the pace-note book in slot {PaceBookSlot}, the flask in slot {FlaskSlot} (OBJFIX.HQR {PaceBookSlot}, {FlaskSlot}); file {HolomapTexts}'s notes {NoteText}-{NoteText + HuntNotesText.Length - 1}, waits {WaitStorm}-{WaitFerry}, the flask's words {FlaskText}-{FlaskText + FlaskWords.Length - 1}, the two things' texts ({written} written)");
        return log;
    }

    // ---- Citadel ----

    // The Citadel's lines added (Chapters, before the scenes that use them)
    private static void CoffeeHuntCitadelLines(StoryParts p)
    {
        huntCitadel = -1;
        p.Log.AddRange(CoffeeHuntInstall(p.Store.Directory));
        huntCitadel = GroupB.AddLines(p.Store.Directory, CitadelTexts, HuntCitadelLines, p.Log, "Dottie's coffee flask hunt's (Citadel)");
    }

    // Citadel Cycles: Dottie's photo on the wall (an actor of the shop's edit -- its index for the hero's Action), -1 without the hunt
    private static int HuntShopPhoto(StoryParts p, SceneModel model, List<Action<SceneScripts>> edits)
    {
        if (huntCitadel < 0) return -1;
        var entity = CoffeeHuntProps.Entity(p.Store.Directory);
        if (entity < 0) { p.Log.Add("Dottie's photo at Citadel Cycles left out: no entity for the hunt's props"); return -1; }
        var a = Citadel.CitadelProps.Actor(CoffeeHuntProps.Photo, PhotoAt.X, CycleShopRoom.FloorY, PhotoAt.Z, 0);
        a.Entity = entity;
        a.Armor = WalkOverArmour;
        edits.Add(p.Add(model, a, "void comportement_0()\n{\n}\n"));
        return model.Actors.Count - 1;
    }

    // ... and the hero's Action before it: the hunt begun -- the owner's story, the book and note 1 (chapters 0-3: the Desert closes in 4)
    private static string HuntShopTalk(int photo)
    {
        if (huntCitadel < 0 || photo < 0) return "";
        return $@"
            else if (0 == var_game({HuntNotes}) && {HuntDesertChapter} >= chapter() && {NearPhoto} > distance_message({photo}))
            {{
                bulle(0);
                message({HC(HuntC.PhotoRead)});
                bulle(1);
                message_obj({ShopOwner}, {HC(HuntC.OwnerDottie)});
                message_obj({ShopOwner}, {HC(HuntC.OwnerTrail)});
                message_obj({ShopOwner}, {HC(HuntC.OwnerBook)});
                found_object({PaceBookSlot});
                set_var_game({PaceBookSlot}, 1);
                message({HC(HuntC.TwinsenOnIt)});
                {NoteGiven(1)}
            }}
            else if ({NearPhoto} > distance_message({photo}))
            {{
                bulle(0);
                message({HC(HuntC.PhotoRead)});
                bulle(1);
            }}";
    }

    // ... the coffee bar's Action with the flask held and not full: fill it, a coffee here (the bar's own, `coffee`), or neither -- all free
    private static string HuntShopCafe(string coffee)
    {
        if (huntCitadel < 0) return coffee;
        int fill = HC(HuntC.FillYes), cup = HC(HuntC.FillCup), no = HC(HuntC.FillNo);
        return $@"if ({FlaskWants})
                {{
                    add_choice({fill});
                    add_choice({cup});
                    add_choice({no});
                    ask_choice_obj({ShopOwner}, {HC(HuntC.FillAsk)});
                    if ({fill} == choice())
                    {{
                        {FlaskFilled}
                        message_obj({ShopOwner}, {HC(HuntC.FillDone)});
                    }}
                    else if ({cup} == choice())
                    {{
                        {coffee}
                    }}
                }}
                else
                {{
                    {coffee}
                }}";
    }

    // ... the owner as Twinsen first comes in (the user, 2026-12-29: "There's currently no hint to start the optional dottie side quest. When
    // Twinsen first enters Citadel Cycles let's have the owner welcome him and tell him to help himself to complimentary coffee ... Let's also
    // have the owner tell Twinsen that his sister loved coffee (I think Dottie was his sister? If not correct this to who Dottie is) and to
    // mention to Twinsen that Dottie's picture's on the wall, and when he looks at it he always feels like there's something strange about
    // it"): she is his great-aunt. Once ever (ShopHelloVar), Twinsen in and on his feet, the view on the owner, then on her picture; the
    // coffee's word alone with the hunt begun, or shut (HuntDesertChapter). Not in the tired evening, when all he would hear is to go home:
    // the next time in. The states are the scene's (HelloState), a beat between them for the bars to slide in, the hero's track's.
    internal const int ShopHelloVar = 405;
    private const int HelloState = 14, HelloWait = 220, HelloReady = 221;
    private static string HuntShopHello(int photo)
    {
        if (huntCitadel < 0) return "";
        var picture = photo < 0 ? "" : $@"
            if (0 == var_game({HuntNotes}) && {HuntDesertChapter} >= chapter())
            {{
                message_obj({ShopOwner}, {HC(HuntC.HelloDottie)});
                cam_follow({photo});
                message_obj({ShopOwner}, {HC(HuntC.HelloPicture)});
            }}";
        return $@"
    if (0 == var_game({ShopHelloVar}) && 1 == var_game({HeroFreeVar}) && {Tired} != var_game({DayVar}))
    {{
        set_var_game({ShopHelloVar}, 1);
        set_var_cube({HelloState}, 1);
        set_dir(NO_MOVE);
        anim(0);
        cinema_mode(1);
        cam_follow({ShopOwner});
        set_track(label_{HelloWait});
    }}
    if (1 == var_cube({HelloState}) && {HelloReady} == l_track())
    {{
        set_var_cube({HelloState}, 2);
        message_obj({ShopOwner}, {HC(HuntC.ShopHello)});{picture}
        cam_follow(0);
        cinema_mode(0);
        set_dir(MOVE_MANUAL);
    }}";
    }
    private static string HuntShopHelloTrack() => huntCitadel < 0 ? "" : $@"

label({HelloWait});
wait_nb_dizieme(8);

label({HelloReady});
stop();
";

    // ... the owner, after his welcome: the hunt's word -- where it's at, or the flask found
    private static string HuntShopOwner()
    {
        if (huntCitadel < 0) return "";
        return $@"
                if (0 < var_game({HuntNotes}) && {LastNote} > var_game({HuntNotes}))
                {{
                    message_obj({ShopOwner}, {HC(HuntC.OwnerNudge)});
                }}
                else if (0 < var_game({FlaskSlot}) && {LastNote} == var_game({HuntNotes}))
                {{
                    message_obj({ShopOwner}, {HC(HuntC.OwnerFound)});
                }}";
    }

    // The lighthouse's balcony (LighthouseClimb): Action at the telescope with note 6 -- note 7 from under its cap, free (the start of an
    // else-if)
    private static string HuntScope(int doorFront, int scopeSide, int top)
    {
        if (huntCitadel < 0) return "";
        return $@"else if (6 == var_game({HuntNotes}) && ({doorFront} == zone_obj(0) || {scopeSide} == zone_obj(0) || ({top} == zone_obj(0) && 2150 < beta_obj(0) && 3072 > beta_obj(0))))
            {{
                message_obj(0, {HC(HuntC.ScopeNote)});
                {NoteGiven(7)}
            }}
            ";
    }

    // The Citadel's stops in the game's own scenes (the end of Chapters: their scripts as the story has them by then)
    private static void CoffeeHuntCitadel(StoryParts p)
    {
        if (huntCitadel < 0) return;
        var entity = CoffeeHuntProps.Entity(p.Store.Directory);
        void Stop(int scene, string why, int actor, string what, string with)
        {
            if (!p.Store.SceneExists(scene)) { p.Log.Add($"the coffee flask hunt's stop in scene {scene} left out: no scene"); return; }
            p.Edit(scene, why, _ => scripts => scripts.SetText(actor, ScriptKind.Life, Loose(scripts.GetText(actor, ScriptKind.Life), what, with)));
        }
        // 1. the museum: Miss Bloop (her talk when the hero's Action sets the scene's variable 1), before anything else she says
        Stop(HuntMuseum, $"the coffee flask hunt, stop 1: Miss Bloop has Dottie's note (text {HC(HuntC.BloopDottie)})", Bloop,
            "else if (1 == var_cube(1)", $@"else if (1 == var_cube(1) && 1 == var_game({HuntNotes}))
        {{
            message({HC(HuntC.BloopDottie)});
            {NoteGiven(2)}
            set_var_cube(1, 0);
        }}
        else if (1 == var_cube(1)");
        // 2. the pharmacy: the pharmacist at her counter -- not while the umbrella's scene is due (chapter 1, her first word to him)
        Stop(HuntPharmacy, $"the coffee flask hunt, stop 2: the pharmacist has Dottie's prescription (text {HC(HuntC.PharmaDottie)})", HuntPharmacist,
            "else if (110 == l_track())", $@"else if (110 == l_track() && 2 == var_game({HuntNotes}) && (0 != var_game(57) || 2 != var_game(334) || 1 < chapter()))
        {{
            message({HC(HuntC.PharmaDottie)});
            {NoteGiven(3)}
            set_var_cube(0, 0);
        }}
        else if (110 == l_track())");
        // 3. Mr. Bazoo's shop: Action before the meca-penguin for sale, the note under its stand (the hero's own script)
        Stop(HuntBazoo, $"the coffee flask hunt, stop 3: Dottie's note under the meca-penguin's stand (texts {HC(HuntC.PenguinNote)}, {HC(HuntC.BazooPenguin)})", 0,
            "else if (750 > distance_message(5))", $@"else if (3 == var_game({HuntNotes}) && 750 > distance_message({ShopPenguin}))
            {{
                message({HC(HuntC.PenguinNote)});
                message_obj({HuntBazooActor}, {HC(HuntC.BazooPenguin)});
                {NoteGiven(4)}
            }}
            else if (750 > distance_message(5))");
        // 4. the harbour: Felix, his bottle -- once the tyre's trade is done in chapter 2, and wherever he is the rest of the time
        Stop(HuntHarbour, $"the coffee flask hunt, stop 4: Felix's bottle (texts {HC(HuntC.FelixBottle)}, {HC(HuntC.FelixCatch)})", 0,
            "if (2 == chapter() && 1250 > distance_message(2))", $@"if (4 == var_game({HuntNotes}) && 1250 > distance_message({HuntFelix}) && ((2 == chapter() && 2 == var_game(118)) || (2 != chapter() && 0 != l_track_obj({HuntFelix}))))
            {{
                message_obj({HuntFelix}, {HC(HuntC.FelixBottle)});
                message_obj({HuntFelix}, {HC(HuntC.FelixCatch)});
                {NoteGiven(5)}
            }}
            else if (2 == chapter() && 1250 > distance_message(2))");
        // 5. Rosa's pasture: a milk churn by her fence, the note in a tin under its lid
        if (p.Store.SceneExists(HuntPasture) && entity >= 0)
            p.Edit(HuntPasture, $"the coffee flask hunt, stop 5: a milk churn by Rosa's fence (texts {HC(HuntC.ChurnNote)}, {HC(HuntC.ChurnLook)})", model =>
            {
                var churn = Citadel.CitadelProps.Actor(CoffeeHuntProps.Churn, ChurnAt.X, ChurnAt.Y, ChurnAt.Z, 0, settles: true);
                churn.Entity = entity;
                return p.Add(model, churn, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({NearChurn} > distance(0) && {Driving} != comportement_hero())
        {{
            if (5 == var_game({HuntNotes}))
            {{
                message_obj(0, {HC(HuntC.ChurnNote)});
                {NoteGiven(6)}
            }}
            else
            {{
                message_obj(0, {HC(HuntC.ChurnLook)});
            }}
        }}
    }}
}}
");
            });
        // 7. the ferry office: Mrs. Brune, after all she says to him
        Stop(HuntFerryOffice, $"the coffee flask hunt, stop 7: Mrs. Brune's envelope (text {HC(HuntC.BruneEnvelope)})", HuntBrune,
            "restore_l_track();\nset_comportement(comportement_1);\nset_var_cube(0, 0);", $@"if (7 == var_game({HuntNotes}))
    {{
        message({HC(HuntC.BruneEnvelope)});
        {NoteGiven(8)}
    }}
    restore_l_track();
    set_comportement(comportement_1);
    set_var_cube(0, 0);");
        // the house's kitchen: the coffee pot on the table fills the flask, once a chapter -- Action from the table's south side
        if (p.Store.SceneExists(Citadel.CitadelHouseRooms.Kitchen))
            p.Edit(Citadel.CitadelHouseRooms.Kitchen, $"the coffee flask hunt: the kitchen's coffee pot fills Dottie's flask once a chapter (zone {PotZone}, variable {HousePotMorning}; texts {HC(HuntC.PotFill)}-{HC(HuntC.PotFull)})", model =>
            {
                const int floorY = Citadel.CitadelHouseRooms.FloorY;
                model.Zones.Add(new SceneZoneModel { Type = 2, Num = PotZone, X0 = PotSpot.X0, X1 = PotSpot.X1, Z0 = PotSpot.Z0, Z1 = PotSpot.Z1, Y0 = floorY - 100, Y1 = floorY + 1200, Info = new int[8] });
                var used = string.Join(" || ", Enumerable.Range(0, 8).Select(c => $"({c} == chapter() && {c + 1} == var_game({HousePotMorning}))"));
                var mark = string.Join("\n                ", Enumerable.Range(0, 8).Select(c => $"{(c == 0 ? "" : "else ")}if ({c} == chapter())\n                {{\n                    set_var_game({HousePotMorning}, {c + 1});\n                }}"));
                return p.Add(model, RaceTrackScenes.InvisibleHelper(5718, floorY + 705, 3142), $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({PotZone} == zone_obj(0) && 0 == var_cube({SeatCube}) && 0 < var_game({FlaskSlot}) && {Driving} != comportement_hero())
        {{
            if ({FlaskFull} <= var_game({FlaskDrinks}))
            {{
                message_obj(0, {HC(HuntC.PotFull)});
            }}
            else if ({used})
            {{
                message_obj(0, {HC(HuntC.PotUsed)});
            }}
            else
            {{
                message_obj(0, {HC(HuntC.PotFill)});
                set_var_game({FlaskDrinks}, {FlaskFull});
                {mark}
            }}
        }}
    }}
}}
");
            });
    }

    // ---- the Desert ----

    // The Desert's lines added (ApplyDesert, before the scenes that use them)
    private static void CoffeeHuntDesertLines(IslandBeatsA b)
    {
        huntDesert = GroupB.AddLines(b.GameDirectory, DesertTexts, HuntDesertLines, b.Log, "Dottie's coffee flask hunt's (the Desert)");
    }

    // The Temple of Bù's keeper at his lodge (RaceTrackStory.BuTemple; the stallholder's before the temple was built anew): with note 11, the postcard nobody wants for a kash -- note 12; `talk` his own words
    private static string HuntVendor(string talk)
    {
        if (huntDesert < 0) return talk;
        int buy = HD(HuntD.BuyPostcard), no = HD(HuntD.NoPostcard);
        return $@"            if (11 == var_game({HuntNotes}))
            {{
                add_choice({buy});
                add_choice({no});
                ask_choice({HD(HuntD.VendorPostcard)});
                if ({buy} == choice())
                {{
                    if (1 <= nb_gold_pieces())
                    {{
                        give_gold_pieces(1);
                        message_obj(0, {HD(HuntD.PostcardBack)});
                        {NoteGiven(12)}
                    }}
                    else
                    {{
                        message({HD(HuntD.VendorShort)});
                    }}
                }}
            }}
            else
            {{
{talk}
            }}";
    }

    // ... the miner in his cart: with note 14, how Dottie's rock fall opens -- note 15
    private static string HuntMiner(string talk)
    {
        if (huntDesert < 0) return talk;
        return $@"            if (14 == var_game({HuntNotes}))
            {{
                message({HD(HuntD.MinerRig)});
                {NoteGiven(15)}
            }}
            else
            {{
{talk}
            }}";
    }

    // The hovercraft man (HovercraftHire): with note 12, once he has asked for his course tested, Dottie's route card -- note 13 (the start of
    // an else-if chain). A hovercraft of his out already or not: with one out he said only that it was, and the hunt stood still till it was
    // brought back (the user, 2026-12-28: "I don't seem to be able to reach step 13 ... I already had a hydroglider from earlier when I spoke
    // to the hydroglider owner"). The rock itself takes note 12 as well as 13: RaceTrackStory.DottieIslet.
    private static string HuntHydro()
    {
        if (huntDesert < 0) return "";
        return $@"if (12 == var_game({HuntNotes}) && 0 != var_game({HydroCourse.TestAskedVar}))
            {{
                message({HD(HuntD.HydroDottie)});
                {NoteGiven(13)}
            }}
            else ";
    }

    // The Desert's stops in the game's own scenes (the end of ApplyDesert)
    private static void CoffeeHuntDesert(IslandBeatsA b)
    {
        if (huntDesert < 0) return;
        void Stop(int scene, string why, int actor, string what, string with)
        {
            if (!b.Store.SceneExists(scene)) { b.Log.Add($"the coffee flask hunt's stop in scene {scene} left out: no scene"); return; }
            b.Edit(scene, why, _ => scripts => scripts.SetText(actor, ScriptKind.Life, Loose(scripts.GetText(actor, ScriptKind.Life), what, with)));
        }
        // 8. the Desert bar: the cook, after her own word -- note 9, or where the hunt's at
        Stop(HuntBar, $"the coffee flask hunt, stop 8: the bar's cook (texts {HD(HuntD.CookDottie)}, {HD(HuntD.CookNudge)})", BarCook,
            "end_message();\nset_dir(NO_MOVE);\nrestore_l_track();", $@"end_message();
        if (8 == var_game({HuntNotes}))
        {{
            message({HD(HuntD.CookDottie)});
            {NoteGiven(9)}
        }}
        else if (8 < var_game({HuntNotes}) && {LastNote} > var_game({HuntNotes}))
        {{
            message({HD(HuntD.CookNudge)});
        }}
        set_dir(NO_MOVE);
        restore_l_track();");
        // 9a. the Hacienda: its owner, after his own word -- locker 7's key
        Stop(HuntHacienda, $"the coffee flask hunt, stop 9: the Hacienda's owner has locker 7's key (texts {HD(HuntD.OwnerLocker)}, {HD(HuntD.OwnerKeyAgain)}; variable {LockerKey})", HaciendaOwner,
            "end_message();\nset_var_cube(0, 0);\nrestore_l_track();", $@"end_message();
        if (9 == var_game({HuntNotes}) && 0 == var_game({LockerKey}))
        {{
            message({HD(HuntD.OwnerLocker)});
            set_var_game({LockerKey}, 1);
        }}
        else if (9 == var_game({HuntNotes}) && 1 == var_game({LockerKey}))
        {{
            message({HD(HuntD.OwnerKeyAgain)});
        }}
        set_var_cube(0, 0);
        restore_l_track();");
        // 9b. the men's bath: the lockers against the west platform's wall -- locker 7 opened with the key, note 10
        var entity = CoffeeHuntProps.Entity(b.GameDirectory);
        if (b.Store.SceneExists(HuntBath) && entity >= 0)
            b.Edit(HuntBath, $"the coffee flask hunt, stop 9: the bath's lockers, number 7 Dottie's (texts {HD(HuntD.LockerOpen)}-{HD(HuntD.LockerEmpty)})", model =>
            {
                var lockers = Citadel.CitadelProps.Actor(CoffeeHuntProps.Lockers, LockersAt.X, LockersAt.Y, LockersAt.Z, LockersAt.Beta);
                lockers.Entity = entity;
                return IslandBeatsA.Add(model, lockers, $@"void comportement_0()
{{
    if (2 == var_game({LockerKey}))
    {{
        body({CoffeeHuntProps.LockersOpen});
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({NearLockers} > distance(0) && {Driving} != comportement_hero())
        {{
            if (9 == var_game({HuntNotes}) && 1 == var_game({LockerKey}))
            {{
                body({CoffeeHuntProps.LockersOpen});
                message_obj(0, {HD(HuntD.LockerOpen)});
                set_var_game({LockerKey}, 2);
                {NoteGiven(10)}
            }}
            else if (9 == var_game({HuntNotes}) && 0 == var_game({LockerKey}))
            {{
                message_obj(0, {HD(HuntD.LockerShut)});
            }}
            else if (2 == var_game({LockerKey}))
            {{
                message_obj(0, {HD(HuntD.LockerEmpty)});
            }}
            else
            {{
                message_obj(0, {HD(HuntD.LockerOther)});
            }}
        }}
    }}
}}
");
            });
    }
}
