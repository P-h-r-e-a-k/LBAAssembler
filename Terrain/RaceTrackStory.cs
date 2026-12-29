using System.Buffers.Binary;
using System.IO;
using System.Text;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The race track mod's story, on Citadel Island (the user's StoryNotes.txt, 2026-10-03), told through the game's own storm plot:
//   1. The game opens with Zoe walking up to Twinsen in their house (scene 0, actor 4). She is sick of the rain: find the Weather Wizard
//      and get him to fix it -- her line, and the game's own arrow to his tent (holomap position 21, which his script clears).
//   2. The wizard (scene 21, actor 2) would clear it from the top of the lighthouse, but Raph, its keeper, is too busy at the race track
//      and won't let him in -- in place of the game's "I can't find the keeper", and an arrow to the storm track's start line (222). The
//      game's plot variable 51 goes to 1 as it always did.
//   3. At the start line (the storm track's start scene) stand Raph and Mr. Paul, copies of the game's own (Raph from the Tralu's cave,
//      scene 2; Mr. Paul from his house, scene 7). Raph: beat my time and I'll come to the lighthouse (51 goes to 2, as talking to him
//      in the cave did). Mr. Paul runs the track: no racing gloves, no race -- the race-track mode's gate keeps the start line shut until
//      Twinsen has them (game variable 7: the gloves are found in the attic as before). Raph is in the cave no more (nor is Zoe, who came
//      to fetch Twinsen there after the Tralu was beaten): the race is how he is won over.
//   4. Raph's time is his lap (RaceDriver.CitadelStorm: a driver with no car). A lap under it sets BeatVar (the race-track mode's beat=);
//      Raph says so and goes back to the lighthouse -- the plot's 51 and 56 go to 3, as when he was freed from the Tralu, and the game's
//      own lighthouse scene follows: the wizard waits there, Twinsen joins him, the spell, the storm is over (chapter 2).
//   5. The game then has the aliens land by the tavern (scene 42): Twinsen arrives there in a cutscene that waits for one of them to
//      speak (game variable 70), but the island's actors who played it were taken off the road by the track's build. In their place one
//      alien (a copy of the game's own) stands near where the cutscene puts Twinsen, off the road, and thanks him -- as a thank you
//      they'll build an even better race track, ready tomorrow -- which ends the cutscene. DayVar goes to Tired.
//   6. Tired, everyone Twinsen talks to on the island tells him to go home and have a nap (the race-track mode's tired=). Action at his
//      bed (a zone of its own by it, scene 0) and he sleeps: DayVar Rested, and an arrow to the town circuit's start line (223), which the
//      gate kept shut until now.
//   7. The town circuit races Raph, Zoe, Mr. Paul, the Tralu and the thief (RaceDriver.CitadelTown), three laps. A win (WonVar) is Mr.
//      Paul's prize, a ferry ticket (inventory slot 13), handed over once Twinsen is out of his car.
// The texts are new ones at the end of Citadel's text file, in every language the game has (TEXT.HQR, code page 850 like the game's own).
// At the end, so they have no recorded voice (MESSAGE.CPP Speak: a text past the last sample is shown, not spoken) and every text before
// them keeps its own.
//   - The arrows are holomap positions 222 and 223 (HOLOMAP.HQR entry 12, record 50 + n): positions are scene numbers -- a scene's record
//     is where it lies on the island, used for its arrow and for "Twinsen is here" -- and the game has 222 scenes, so 222-254 are no
//     scene's and no script uses them. Their labels are new texts in the holomap's text file (file 2).
//   - Racing gloves, in the darts' place in Twinsen's attic (scene 1: the darts lie on a shelf, actor 8, and pressing Action there -- zone 5
//     -- gives them). The inventory is 40 fixed slots, all the game's (a save stores exactly 40, and item n's count is game variable n, 40
//     being the Dino-Fly quest), so the gloves take a slot the mod has no use for: 7, the part Baldino gives for Zoe to mend the car -- the
//     mod has the buggy ready from the start. Not the darts' own slot: the darts are sold in the shop and found elsewhere too, and stay.
//     The slot's model (OBJFIX.HQR 7) and its texts (file 2: 7 the found message, 107 the name, 207 the description) become the gloves'; the
//     attic's shelf shows the gloves (a body of its own on the darts' entity) and gives them. Those three texts are spoken by the narrator
//     (EN_GAM.VOX), so each keeps its place in the file under an id nothing asks for -- every text after it keeps its voice -- and the gloves'
//     text goes at the end, where it has none.
// The new story (2026-11-03, docs/LBRA_WALKTHROUGH.md chapters 1 and 2: RaceTrackStory.Chapters.cs) changes this: the gloves are stolen
// (the thief has them, the attic's shelf shows the darts again), the spell at the lighthouse no longer moves the game on, Twinsen sleeps
// the night in his bed and Zoe wakes him to the morning of chapter 2 (the fine weather, CITABAU), when the Esmers land and the Cup opens.
internal static partial class RaceTrackStory
{
    // the holomap: the storm track's start line, the town circuit's, and the game's own arrow to the Weather Wizard's tent. The start lines'
    // are the records of the outside scenes they lie in (42, 49), as the game's own arrows are a scene's record: a position past the game's
    // scenes was another scene's as soon as a build made one there -- the lava lake's copy at 223 took the town circuit's, and Zoe's arrow
    // the second morning lit the holomap's icon and drew nothing (the user, 2026-11-23). No script of the game's names either.
    public const int StartArrow = 42, TownArrow = 49, WizardArrow = 21;
    // the game variables: the gloves (an inventory slot), the ferry ticket's, the story's day (Tired after the aliens' thanks, Rested once
    // Twinsen has slept: the town circuit is open), the town circuit won (1; 2 once the ticket is handed over) and Raph's time beaten
    // (1; 2 once Raph has said so). 200-202 are game variables nothing in the game uses.
    public const int GlovesSlot = 7, FerryTicket = 13;
    // the harbour (scene 43): the ferry, and Twinsen's own script that takes him aboard with the ticket; Citadel Island's weather (1 fine:
    // RACEMOD.CPP RaceMod_CitadelWeather)
    private const int FerryScene = 43, WeatherVar = 206, TraluLedgeScene = 45;
    // the Spider Cave, its way out by the blue egg (into scene 47), the switch its gate turns that door by; the Tralu caves' padlocked gate
    private const int SpiderCaveScene = 51, SpiderCaveOut = 47, SpiderGateSwitch = 3, TraluGateScene = 2, TraluGateActor = 8, TraluBarsSprite = 124;
    private static readonly (int X, int Y, int Z) SpiderGateAt = (8448, 1280, 17408);
    // (the ladder's zone number up from the Tralu's cave's ledge: RaceTrackIsland.TwinLadders)
    internal const int TraluLadderZone = 5;
    public const int DayVar = 200, Tired = 1, Rested = 2, WonVar = 201, BeatVar = 202;
    private const int ZoeKissAnim = 84;   // (Zoe's kiss, the game's own: Polar/PolarDream.cs ZoeKiss)
    // (the cut scene after the lap of honour: Twinsen's walk up to Zoe and Raph -- his track's labels in the start line's scene, past the
    // game's 0-14 and 90-91 there -- and how far before the two of them he stops, cells: the car now stops with its nose short of that
    // place (RACEMOD.CPP VictoryNear), so a little nearer them than before, the car near them as it was)
    private const int VictoryWalk = 240;
    private const double TalkBack = 1.3;
    // the after-Raph cut scene's camera zone (scene 42's type-1 zone number, unused there) and its shot: pitch, distance
    private const int VictoryCamera = 72;
    // ... and the walk up to them: its frame counter, tens of frames waited (scene 42's cube variables, unused there), how many before he's put there
    private const int VictoryTick = 72, VictoryWait = 73, VictoryTimeout = 30;
    private static readonly int[] VictoryShot = { 420, 5200 };
    // Celebration Island's lava lake: the souvenir seller beaten (1; 2 once he has told what he saw) and his race run (won or not), 203-204
    public const int SellerBeaten = 203, SellerRaced = 204;
    // (205 is Polar Island's dream, 206 Citadel Island's weather: RACEMOD.CPP RaceMod_CitadelWeather.) Twinsen has driven a car on Citadel
    // Island -- he has his car (207, set by every outside scene's controller) -- and Raph has stopped lapping to talk to him (208: his car
    // stands parked by the start line, RACEMOD.CPP parade=)
    public const int HasCar = 207, RaphHere = 208;
    // the race-track mode's: 1 while a gate of the track is shut (RACEMOD.CPP RACE_GATE_VAR) -- the story's race, not one started on its line
    public const int GateShut = 209;
    // the game's own people at the lighthouse (scene 46), kept by the build (RaceTrackIsland.StoryEntities): Raph by its door and Twinsen
    // and Zoe on its top in the spell's last shot (BODY 175) -- his fiancee (Fiancee) no longer, since 2026-10-14: she stood and ran on the
    // town circuit; and the behaviour of Twinsen and Zoe walking together (entity 5)
    public const int LighthouseRaph = 19, Fiancee = 113, CoupleOnTop = 116;
    private const int LighthouseScene = 46, TwinsenAndZoe = 5;
    public const int RaceLaps = 3;
    // the game's storm plot (51: 1 the wizard spoken to, 2 Raph spoken to, 3 Raph freed, 4 the storm over), the lighthouse keeper's
    // (56: 3 back at the lighthouse), the aliens' landing (70) and the behaviour Twinsen drives in (12)
    private const int StormPlot = 51, KeeperPlot = 56, AliensLanded = 70, Driving = 12;
    // (KeeperPlot at the spell, the Wizard's on the lighthouse's top; the storm track's lap session after it, Flick's to start and stop --
    // RACEMOD.CPP lap_session=, its variable the story's next free one: reference 2026-11-20 -- and Raph lapping the track again from the
    // spell on, parade_again=)
    internal const int KeeperSpell = 5, LapSession = 273;
    internal static string StormAfterSpell => $"parade_again={KeeperPlot} {KeeperSpell}\nlap_session={LapSession}\n";
    private const int OpeningScene = 0, Zoe = 4, BedZone = 5;
    // (Twinsen's house by day, for the race file's lines: RaceCarEngineFile)
    internal const int HouseScene = OpeningScene;
    private const int WizardTent = 21, Wizard = 2, TraluCave = 2, CaveRaph = 2, CaveZoe = 9, PaulHouse = 7, PaulActor = 2;
    // (the game's landing speech, 384, and greeting, 388: their words are IslandRetell's, the Cup's)
    private const int AliensScene = 42, Alien = 6, AlienGreeting = 388, EsmerGreeting = 384;
    // the gloves: the attic, its shelf actor, and the darts' display entity and its body
    internal const int Attic = 1, Shelf = 8, DartsEntity = 18, DartsBody = 31, CarScene = 49;
    // the race file's car_home= (RACEMOD.CPP CarHome): 1 while the story car stands abandoned in another of the island's scenes, and 1 to fetch
    // it home (the game's own leave 212 unused and 252, FLAG_VEHICULE_PRIS, named but never read or written)
    internal const int CarAwayVar = 212, CarFetchVar = 252;
    private const int CitadelTexts = 3, HolomapTexts = 2;
    private const byte LabelAttribute = 17;          // the holomap labels' own (text 501 "Downtown Pharmacy.")
    private const int ArrowRecordSize = 32;

    // The story's lines (Citadel Island's texts), in English, French, German, Spanish, Italian, Portuguese: TEXT.HQR's own order. The game's
    // own names: the Weather Wizard is the Mage Météo, the Wettermagier, the Mago Meteo, the Mago Metereologo, the Mago do Tempo.
    // (EsmerTrack was the aliens' thanks with the new track ready tomorrow: since 2026-11-03 the middle of their landing speech, the morning
    // after -- RaceTrackStory.Chapters.cs)
    private enum Line { Zoe, Wizard, WizardAfter, Raph, RaphBeaten, PaulGloves, PaulReady, EsmerTrack, Tired, Sleep, PaulTicket, RaphTime, PaulStop, ZoeJoins, RaphYell, ZoeCongrats,
        // (the storm track's timed laps begun only once Twinsen has said he's ready -- TrialReady, the user, 2026-12-01)
        TwinsenTrialReady, PaulStillGloves, TrialGoodLuck, PaulTellMeFirst }
    private static readonly string[][] Lines =
    {
        new[]
        {
            "Twinsen, I am sick of all this rain! Go and find the Weather Wizard and get him to fix it!",
            "Twinsen, j'en ai assez de toute cette pluie ! Va trouver le Mage Météo et demande-lui d'y remédier !",
            "Twinsen, ich habe diesen ganzen Regen satt! Geh zum Wettermagier und sorg dafür, dass er etwas dagegen tut!",
            "¡Twinsen, estoy harta de tanta lluvia! ¡Ve a buscar al Mago Meteo y haz que lo arregle!",
            "Twinsen, sono stufa di tutta questa pioggia! Va' a cercare il Mago Metereologo e fa' che la faccia smettere!",
            "Twinsen, estou farta de toda esta chuva! Vai procurar o Mago do Tempo e faz com que ele resolva isto!",
        },
        new[]
        {
            "I was going to clear the rain, but I need to do it from the top of the lighthouse, and that rascal Raph is too busy at the race track and refuses to let me.",
            "J'allais chasser la pluie, mais je dois le faire du haut du phare, et ce coquin de Raph est trop occupé sur le circuit et refuse de me laisser monter.",
            "Ich wollte den Regen vertreiben, aber das muss ich von der Spitze des Leuchtturms aus tun, und dieser Schlingel Raph ist auf der Rennstrecke zu beschäftigt und lässt mich nicht hinauf.",
            "Iba a despejar la lluvia, pero tengo que hacerlo desde lo alto del faro, y ese granuja de Raph está muy ocupado en el circuito y no me deja subir.",
            "Stavo per far smettere la pioggia, ma devo farlo dalla cima del faro, e quel furfante di Raph è troppo occupato alla pista e non mi lascia salire.",
            "Eu ia acabar com a chuva, mas tenho de o fazer do alto do farol, e aquele maroto do Raph está muito ocupado na pista e não me deixa subir.",
        },
        new[]
        {
            "Raph is back at the lighthouse? Then let's go, Twinsen! I'll meet you there.",
            "Raph est retourné au phare ? Alors allons-y, Twinsen ! Je te retrouve là-bas.",
            "Raph ist wieder am Leuchtturm? Dann los, Twinsen! Wir treffen uns dort.",
            "¿Raph ha vuelto al faro? ¡Entonces vamos, Twinsen! Nos vemos allí.",
            "Raph è tornato al faro? Allora andiamo, Twinsen! Ci vediamo là.",
            "O Raph voltou ao farol? Então vamos, Twinsen! Encontramo-nos lá.",
        },
        new[]
        {
            "I'm having too much fun, it can wait. I'll tell you what: if you can beat my time on the track, then I'll come with you to the lighthouse. Mind you, you'll need a car and some driving gloves to take part.",
            "Je m'amuse trop, ça peut attendre. Je te propose un marché : si tu bats mon temps sur le circuit, je viens avec toi au phare. Mais attention, il te faudra une voiture et des gants de pilote pour participer.",
            "Ich habe gerade viel zu viel Spaß, das kann warten. Ich mache dir einen Vorschlag: Wenn du meine Zeit auf der Strecke schlägst, komme ich mit dir zum Leuchtturm. Aber um mitzumachen, brauchst du ein Auto und Fahrhandschuhe.",
            "Me lo estoy pasando demasiado bien, eso puede esperar. Te propongo una cosa: si consigues batir mi tiempo en el circuito, iré contigo al faro. Eso sí, para participar necesitas un coche y unos guantes de conducir.",
            "Mi sto divertendo troppo, può aspettare. Facciamo così: se riesci a battere il mio tempo sulla pista, verrò con te al faro. Però per partecipare ti servono una macchina e dei guanti da guida.",
            "Estou a divertir-me demasiado, isso pode esperar. Faço-te uma proposta: se conseguires bater o meu tempo na pista, vou contigo ao farol. Mas para participares precisas de um carro e de luvas de condução.",
        },
        new[]
        {
            "You beat my time, Twinsen! A deal is a deal: I'm off to the lighthouse. See you there!",
            "Tu as battu mon temps, Twinsen ! Marché conclu : je file au phare. On se retrouve là-bas !",
            "Du hast meine Zeit geschlagen, Twinsen! Abgemacht ist abgemacht: Ich gehe zum Leuchtturm. Wir sehen uns dort!",
            "¡Has batido mi tiempo, Twinsen! Lo prometido es deuda: me voy al faro. ¡Nos vemos allí!",
            "Hai battuto il mio tempo, Twinsen! Un patto è un patto: vado al faro. Ci vediamo là!",
            "Bateste o meu tempo, Twinsen! O prometido é devido: vou para o farol. Vemo-nos lá!",
        },
        new[]
        {
            "Sorry Twinsen, you'll need some driving gloves before you can set a time on the track.",
            "Désolé Twinsen, il te faut des gants de pilote avant de pouvoir faire un temps sur le circuit.",
            "Tut mir leid, Twinsen, du brauchst Fahrhandschuhe, bevor du auf der Strecke eine Zeit fahren kannst.",
            "Lo siento, Twinsen, necesitas unos guantes de conducir antes de poder marcar un tiempo en el circuito.",
            "Mi dispiace, Twinsen, ti servono dei guanti da guida prima di poter segnare un tempo sulla pista.",
            "Desculpa, Twinsen, precisas de luvas de condução antes de poderes fazer um tempo na pista.",
        },
        new[]
        {
            "Driving gloves, very good. The track is yours, Twinsen: see if you can beat Raph's time!",
            "Des gants de pilote, très bien. Le circuit est à toi, Twinsen : essaie de battre le temps de Raph !",
            "Fahrhandschuhe, sehr gut. Die Strecke gehört dir, Twinsen: Versuch, Raphs Zeit zu schlagen!",
            "Guantes de conducir, muy bien. El circuito es tuyo, Twinsen: ¡a ver si bates el tiempo de Raph!",
            "Guanti da guida, benissimo. La pista è tua, Twinsen: vedi se riesci a battere il tempo di Raph!",
            "Luvas de condução, muito bem. A pista é tua, Twinsen: vê se consegues bater o tempo do Raph!",
        },
        new[]
        {
            "We saw your little race track in the rain. Brave, but small, and it cost you your Tavern. So last night we built you a bigger one, round your whole town, and we put your Tavern back where it stood, every stone of it.",
            "Nous avons vu votre petit circuit sous la pluie. Courageux, mais petit, et il vous a coûté votre Taverne. Alors cette nuit, nous vous en avons construit un plus grand, tout autour de votre ville, et nous avons remis votre Taverne à sa place, pierre par pierre.",
            "Wir haben Eure kleine Rennstrecke im Regen gesehen. Mutig, aber klein, und sie hat Euch Eure Taverne gekostet. Also haben wir Euch heute Nacht eine größere gebaut, rund um Eure ganze Stadt, und Eure Taverne wieder dorthin gestellt, wo sie stand, Stein für Stein.",
            "Vimos vuestro pequeño circuito bajo la lluvia. Valiente, pero pequeño, y os costó vuestra Taberna. Así que anoche os construimos uno más grande, alrededor de toda vuestra ciudad, y volvimos a poner vuestra Taberna donde estaba, piedra a piedra.",
            "Abbiamo visto la vostra piccola pista sotto la pioggia. Coraggiosa, ma piccola, e vi è costata la vostra Taverna. Così stanotte ve ne abbiamo costruita una più grande, intorno a tutta la vostra città, e abbiamo rimesso la vostra Taverna dov'era, pietra su pietra.",
            "Vimos a vossa pequena pista à chuva. Corajosa, mas pequena, e custou-vos a vossa Taberna. Por isso, esta noite construímos-vos uma maior, à volta de toda a vossa cidade, e pusemos a vossa Taberna onde estava, pedra a pedra.",
        },
        new[]
        {
            "You look tired, Twinsen. You should go home and have a nap.",
            "Tu as l'air fatigué, Twinsen. Tu devrais rentrer chez toi faire une sieste.",
            "Du siehst müde aus, Twinsen. Du solltest nach Hause gehen und ein Nickerchen machen.",
            "Pareces cansado, Twinsen. Deberías irte a casa y echarte una siesta.",
            "Sembri stanco, Twinsen. Dovresti andare a casa e farti un pisolino.",
            "Pareces cansado, Twinsen. Devias ir para casa e dormir uma sesta.",
        },
        new[]
        {
            "What a day! A good night's sleep...",
            "Quelle journée ! Une bonne nuit de sommeil...",
            "Was für ein Tag! Eine Mütze voll Schlaf...",
            "¡Qué día! Una buena noche de sueño...",
            "Che giornata! Una bella dormita...",
            "Que dia! Uma boa noite de sono...",
        },
        new[]
        {
            "Well raced, Twinsen! The Cup's purse is yours: fifty kashes, from the Esmers.",
            "Belle course, Twinsen ! La bourse de la Coupe est à toi : cinquante kashes, de la part des Esmers.",
            "Gut gefahren, Twinsen! Das Preisgeld des Pokals gehört dir: fünfzig Kashes, von den Esmern.",
            "¡Buena carrera, Twinsen! La bolsa de la Copa es tuya: cincuenta kashes, de parte de los Esmers.",
            "Bella corsa, Twinsen! Il montepremi della Coppa è tuo: cinquanta kashes, da parte degli Esmer.",
            "Boa corrida, Twinsen! A bolsa da Taça é tua: cinquenta kashes, da parte dos Esmers.",
        },
        // (the time is the race-track mode's: its "##" becomes Raph's lap at the car setup's skill, RACEMOD.CPP beat_text=)
        new[]
        {
            "A car and driving gloves: you're all set, Twinsen! My best lap is ## seconds. Beat that, and I'll come with you to the lighthouse.",
            "Une voiture et des gants de pilote : tu es prêt, Twinsen ! Mon meilleur tour est de ## secondes. Bats-le, et je viens avec toi au phare.",
            "Ein Auto und Fahrhandschuhe: Du bist bereit, Twinsen! Meine beste Runde dauert ## Sekunden. Schlag sie, und ich komme mit dir zum Leuchtturm.",
            "Un coche y guantes de conducir: ¡estás listo, Twinsen! Mi mejor vuelta es de ## segundos. Supérala y te acompañaré al faro.",
            "Una macchina e i guanti da guida: sei pronto, Twinsen! Il mio giro migliore è di ## secondi. Battilo, e verrò con te al faro.",
            "Um carro e luvas de condução: estás pronto, Twinsen! A minha melhor volta é de ## segundos. Bate-a, e vou contigo ao farol.",
        },
        new[]
        {
            "Stop right there, Twinsen! Nobody drives on this track without driving gloves. It's for your own safety.",
            "Halte-là, Twinsen ! Personne ne roule sur ce circuit sans gants de pilote. C'est pour ta sécurité.",
            "Halt, Twinsen! Ohne Fahrhandschuhe fährt hier niemand auf der Strecke. Das ist zu deiner eigenen Sicherheit.",
            "¡Alto ahí, Twinsen! Nadie conduce por este circuito sin guantes de conducir. Es por tu propia seguridad.",
            "Fermo lì, Twinsen! Nessuno guida su questa pista senza guanti da guida. È per la tua sicurezza.",
            "Alto aí, Twinsen! Ninguém conduz nesta pista sem luvas de condução. É para tua segurança.",
        },
        new[]
        {
            "Twinsen, you did it! Raph's on his way to the lighthouse, and the Weather Wizard is meeting us there. Come on, let's go together!",
            "Twinsen, tu as réussi ! Raph part au phare, et le Mage Météo nous y attend. Allez, allons-y ensemble !",
            "Twinsen, du hast es geschafft! Raph ist auf dem Weg zum Leuchtturm, und der Wettermagier wartet dort auf uns. Komm, gehen wir zusammen!",
            "¡Twinsen, lo has conseguido! Raph va hacia el faro, y el Mago Meteo nos espera allí. ¡Vamos, vayamos juntos!",
            "Twinsen, ce l'hai fatta! Raph sta andando al faro, e il Mago Metereologo ci aspetta là. Dai, andiamo insieme!",
            "Twinsen, conseguiste! O Raph vai a caminho do farol, e o Mago do Tempo espera-nos lá. Anda, vamos juntos!",
        },
        new[]
        {
            "Hey! Get off the track, Twinsen! Are you trying to get yourself run over?!",
            "Hé ! Sors de la piste, Twinsen ! Tu veux te faire écraser ?!",
            "He! Runter von der Strecke, Twinsen! Willst du dich überfahren lassen?!",
            "¡Eh! ¡Sal de la pista, Twinsen! ¿Quieres que te atropellen?!",
            "Ehi! Esci dalla pista, Twinsen! Vuoi farti investire?!",
            "Ei! Sai da pista, Twinsen! Queres ser atropelado?!",
        },
        // (Zoe, Raph's time beaten and Raph not told yet: her kiss, then this -- the user, 2026-11-20, "let's have her kiss him and say
        // congratulations before prompting Twinsen to speak to Raph to get him to unlock the lighthouse")
        new[]
        {
            "Congratulations, Twinsen! You beat Raph's time! Now go and tell Raph, he promised he'd unlock the lighthouse for us.",
            "Félicitations, Twinsen ! Tu as battu le temps de Raph ! Maintenant va le dire à Raph, il a promis de nous ouvrir le phare.",
            "Glückwunsch, Twinsen! Du hast Raphs Zeit geschlagen! Jetzt geh und sag es Raph, er hat versprochen, uns den Leuchtturm aufzuschließen.",
            "¡Enhorabuena, Twinsen! ¡Has batido el tiempo de Raph! Ahora ve a decírselo a Raph, prometió abrirnos el faro.",
            "Congratulazioni, Twinsen! Hai battuto il tempo di Raph! Ora vai a dirlo a Raph, ha promesso di aprirci il faro.",
            "Parabéns, Twinsen! Bateste o tempo do Raph! Agora vai dizer-lho, ele prometeu abrir-nos o farol.",
        },
        // (Twinsen to Mr. Paul at the storm track's start line)
        new[]
        {
            "I'm ready to beat Raph's time.",
            "Je suis prêt à battre le temps de Raph.",
            "Ich bin bereit, Raphs Zeit zu schlagen.",
            "Estoy listo para batir el tiempo de Raph.",
            "Sono pronto a battere il tempo di Raph.",
            "Estou pronto para bater o tempo do Raph.",
        },
        // (Mr. Paul: no gloves yet)
        new[]
        {
            "Sorry Twinsen, you still need some driving gloves.",
            "Désolé Twinsen, il te faut encore des gants de pilote.",
            "Tut mir leid, Twinsen, du brauchst noch Fahrhandschuhe.",
            "Lo siento, Twinsen, todavía necesitas unos guantes de conducir.",
            "Mi dispiace, Twinsen, ti servono ancora dei guanti da pilota.",
            "Desculpa, Twinsen, ainda precisas de umas luvas de condução.",
        },
        // (Mr. Paul or Raph: the gloves on, the laps timed from the next crossing of the line -- TrialReady 1)
        new[]
        {
            "Good luck Twinsen, the lap timer starts when you cross the start line.",
            "Bonne chance, Twinsen : le chrono démarre quand tu passes la ligne de départ.",
            "Viel Glück, Twinsen! Die Rundenzeit läuft, sobald du die Startlinie überquerst.",
            "Buena suerte, Twinsen: el cronómetro empieza cuando cruces la línea de salida.",
            "Buona fortuna, Twinsen: il cronometro parte quando attraversi la linea di partenza.",
            "Boa sorte, Twinsen: o cronómetro começa quando passares a linha de partida.",
        },
        // (Mr. Paul, Twinsen driving over the line with his gloves but not yet ready: come and tell me)
        new[]
        {
            "Twinsen! Come and tell me when you're ready, and I'll start the clock.",
            "Twinsen ! Viens me dire quand tu es prêt, et je lancerai le chrono.",
            "Twinsen! Sag mir Bescheid, wenn du bereit bist, dann starte ich die Uhr.",
            "¡Twinsen! Ven a decirme cuándo estás listo y pondré en marcha el cronómetro.",
            "Twinsen! Vieni a dirmi quando sei pronto e farò partire il cronometro.",
            "Twinsen! Vem dizer-me quando estiveres pronto e eu ponho o cronómetro a andar.",
        },
    };
    // Raph's yell at the townsman who walks across the storm track while he laps (the race file's parade_walker=, RaphWalkerLine)
    private static readonly string[] WalkerYellLine =
    {
        "Hey, you! Get off the track! Are you trying to get yourself run over?!",
        "Hé, toi ! Sors de la piste ! Tu veux te faire écraser ?!",
        "He, du da! Runter von der Strecke! Willst du dich überfahren lassen?!",
        "¡Eh, tú! ¡Sal de la pista! ¿Quieres que te atropellen?!",
        "Ehi, tu! Esci dalla pista! Vuoi farti investire?!",
        "Ei, tu! Sai da pista! Queres ser atropelado?!",
    };
    // (the townsman who walks across the storm track by its start line: the game's own, scene 42's actor 4, a Citadel islander)
    public const int TownsmanEntity = 101;

    // the holomap labels: the storm track's start line, the town circuit's
    private static readonly string[][] Labels =
    {
        new[] { "Race track start line.", "Ligne de départ du circuit.", "Startlinie der Rennstrecke.", "Línea de salida del circuito.", "Linea di partenza della pista.", "Linha de largada da pista." },
        new[] { "The aliens' new race track.", "Le nouveau circuit des extraterrestres.", "Die neue Rennstrecke der Außerirdischen.", "El nuevo circuito de los extraterrestres.", "La nuova pista degli alieni.", "A nova pista dos extraterrestres." },
    };
    // the gloves' texts: found, name, description
    private static readonly string[][] GlovesTexts =
    {
        new[] { "You have found a pair of driving gloves.", "Driving gloves", "Your driving gloves: a firm grip on the buggy's steering wheel, lap after lap." },
        new[] { "Tu as trouvé une paire de gants de pilote.", "Gants de pilote", "Tes gants de pilote : une bonne prise sur le volant du buggy, tour après tour." },
        new[] { "Du hast ein Paar Fahrhandschuhe gefunden.", "Fahrhandschuhe", "Deine Fahrhandschuhe: fester Griff am Lenkrad des Buggys, Runde für Runde." },
        new[] { "Has encontrado un par de guantes de conducir.", "Guantes de conducir", "Tus guantes de conducir: buen agarre en el volante del buggy, vuelta tras vuelta." },
        new[] { "Hai trovato un paio di guanti da guida.", "Guanti da guida", "I tuoi guanti da guida: una presa salda sul volante del buggy, giro dopo giro." },
        new[] { "Você encontrou um par de luvas de condução.", "Luvas de condução", "Suas luvas de condução: firmeza no volante do buggy, volta após volta." },
    };
    // (where each of those texts' old words stay: ids no script or engine asks for)
    private const int Retired = 60000;

    // A script edit that doesn't find the game's own script as it expects: the edit is left out, and the log says so.
    private sealed class NotTheGames(string message) : Exception(message);

    private static string Once(string text, string what, string with)
    {
        var at = text.IndexOf(what, StringComparison.Ordinal);
        if (at < 0) throw new NotTheGames($"no \"{what}\"");
        return text[..at] + with + text[(at + what.Length)..];
    }

    // The gloves' models, and the car part's one use (letting Zoe mend the car, scene 49) no longer taking them away. Since 2026-11-03 the
    // attic is the game's own again -- its shelf shows the darts and gives them -- for the gloves are stolen: the thief gives them back
    // (RaceTrackStory.Chapters.cs, Thief).
    private static List<string> Gloves(string gameDirectory, SceneStore store)
    {
        var log = new List<string> { RaceTrackGloves.InstallInventory(gameDirectory, GlovesSlot) };
        var changes = new List<SceneChange>();

        var car = store.Load(CarScene);
        var carScripts = SceneScripts.Load(SceneSerializer.Write(car), CarScene);
        var carHero = carScripts.GetText(0, ScriptKind.Life);
        var use = $"1 == use_inventory({GlovesSlot})";
        if (carHero.Contains(use))
        {
            // (use_inventory answers 0 or 1: asking for 2 never comes true, and the script keeps its shape)
            carScripts.SetText(0, ScriptKind.Life, carHero.Replace(use, $"2 == use_inventory({GlovesSlot})"));
            var carBuilt = carScripts.Build();
            if (carBuilt.Ok) changes.Add(new(CarScene, SceneSerializer.Parse(SceneGame.Lba2, carBuilt.Record!), null));
            else log.Add("scene 49: the car part's use could not be switched off: " + string.Join("; ", carBuilt.Errors));
        }
        store.SaveMany(changes, allowErrors: true);
        log.Add($"the driving gloves are item {GlovesSlot}; scene {Attic}'s shelf keeps the game's darts (the thief has the gloves)");
        return log;
    }

    private static Encoding Dos
    {
        get
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(850);
        }
    }

    // A holomap arrow (`position`, an outside scene's record) on a start line, on Citadel Island, labelled with text `label` of the holomap's
    // file, off until a script switches it on -- the record's own flag that its scene is outside kept (HOLO.H CubeArrowFlags: the cube
    // changes and the holomap's Twinsen ask it).
    private static byte[] Arrow(byte[] arrows, int position, (double X, double Z, double Y, double DirX, double DirZ) line, int label)
    {
        var at = (50 + position) * ArrowRecordSize;
        if (arrows.Length < at + ArrowRecordSize) throw new InvalidDataException("The holomap's arrow table is shorter than the game's own.");
        var citadel = 50 + 49;          // (scene 49's record: Citadel Island's own place on the globe)
        void Put(int field, int value) => BinaryPrimitives.WriteInt32LittleEndian(arrows.AsSpan(at + field * 4), value);
        Put(0, (int)Math.Round(line.X * 512)); Put(1, (int)Math.Round(line.Y)); Put(2, (int)Math.Round(line.Z * 512));
        for (var f = 3; f < 6; f++) Put(f, BinaryPrimitives.ReadInt32LittleEndian(arrows.AsSpan(citadel * ArrowRecordSize + f * 4)));
        Put(6, label);
        arrows[at + 28] = 0xFF;         // no inventory object
        arrows[at + 29] &= 4;           // off, never asked; outside as its scene is
        arrows[at + 30] = 0;            // planet Twinsun
        arrows[at + 31] = 0;            // Citadel Island
        return arrows;
    }

    // How far a place is outside every road of a track -- the lap and its pit lane -- past its verge (cells; less than 0 on one).
    internal static double OffRoads(RaceTrackReport report, double x, double z)
    {
        if (report.Roads.Count == 0) return report.DistanceToRoad(x, z) - 5;
        var off = double.MaxValue;
        foreach (var r in report.Roads)
        {
            var nearest = double.MaxValue;
            for (var i = 0; i < r.X.Length; i++) nearest = Math.Min(nearest, (r.X[i] - x) * (r.X[i] - x) + (r.Z[i] - z) * (r.Z[i] - z));
            off = Math.Min(off, Math.Sqrt(nearest) - r.VergeHalf);
        }
        return off;
    }

    // Where a person stands by a start line: `back` cells before it along the lap, off the roads to one side (the first of `sides` with
    // ground there near the road's height, `clear` cells past every road's verge), facing the line. Null when neither side has room.
    // (cells between Raph's parked car, which he talks from, and anyone else who talks by the storm track's start line: his reach and
    // theirs end to end -- 1500 each, Flick's 1800 -- and a little more)
    private const double RaphApart = 6.5;

    private static (double X, double Z, double Y, int Beta)? Beside(RaceTrackReport report, (double X, double Z, double Y, double DirX, double DirZ) s, double back, double clear, int[] sides)
    {
        foreach (var side in sides)
            for (var d = 3.0; d <= 24; d += 0.5)
            {
                double x = s.X - s.DirX * back - s.DirZ * side * d, z = s.Z - s.DirZ * back + s.DirX * side * d;
                if (OffRoads(report, x, z) < clear) continue;
                if (report.GroundAfter?.Invoke(x, z) is not { } g || g < 200 || Math.Abs(g - s.Y) > 500) continue;
                return (x, z, g, RaceTrackMath.Turn(Math.Atan2(s.X - x, s.Z - z)));
            }
        return null;
    }

    // Where the Esmer of the landing stands: by the foot of their ship's ramp, in the crook of the town circuit (CitadelLanding, scene 48),
    // his back to it. (In scene 42 until 2026-12-28, where the game's landing cutscene puts Twinsen: the ship wasn't there -- the user, "I
    // think we've removed it, we need to log this and look to see if we can add it back".)
    private static (double X, double Z, double Y, int Beta) Landing(SceneModel model, RaceTrackReport town) =>
        LandingPlace(model, town, Citadel.CitadelLanding.Esmer, (2 * Citadel.CitadelLanding.Esmer.X - Citadel.CitadelLanding.Ship.X, 2 * Citadel.CitadelLanding.Esmer.Z - Citadel.CitadelLanding.Ship.Z));

    // Someone at the landing, at an island cell on its ground, facing another
    private static (double X, double Z, double Y, int Beta) LandingPlace(SceneModel model, RaceTrackReport town, (double X, double Z) at, (double X, double Z) to)
    {
        if ((int)Math.Floor(at.X / 64) != model.CubeX || (int)Math.Floor(at.Z / 64) != model.CubeY) throw new NotTheGames("the landing's not in this scene");
        if (town.GroundAfter?.Invoke(at.X, at.Z) is not { } y) throw new NotTheGames("no ground at the landing");
        return (at.X, at.Z, y, RaceTrackMath.Turn(Math.Atan2(to.X - at.X, to.Z - at.Z)));
    }

    // ---- Celebration Island: the souvenir seller -------------------------------------------------------------------------------------
    // The user's (2026-10-03, later): Twinsen has to beat the souvenir seller to get the information he needs. In the game the seller (scene
    // 95, actor 5: the Franco who came back from Island CX, BODY.HQR 307) tells it when Twinsen walks up to him: what he saw there (171),
    // and to "How can I get there?" Rick's gang, at the bar by Otringal's harbour (172, with its holomap arrow, 136; game variable 124 goes
    // to 1). Now, until Twinsen has beaten him, he answers with a challenge instead and takes him to the lava lake's race (its scene, 223:
    // the lava lake is the island before the statue rises, as it is when Twinsen meets him). There he races as the one to beat, three laps.
    // Out of his car after the race, the seller tells him what he saw if he won, or laughs at him if not, and he is back by the dock (scene
    // 95's start); a race lost, the challenge stands.
    // (Photo: the black car's photo, once he has told what he saw on Island CX -- its case file's page, RaceTrackStory.CaseFile)
    private enum Seller { Challenge, Beaten, Rematch, Photo }
    private static readonly string[][] SellerLines =
    {
        new[]
        {
            "What I saw over there? That'll cost you more than a statuette, mister. Race me round the lava lake, and if you beat me I'll tell you everything. Come on, the cars are waiting!",
            "Ce que j'ai vu là-bas ? Ça vous coûtera plus qu'une statuette, monsieur. Faites-moi la course autour du lac de lave, et si vous me battez je vous dirai tout. Venez, les voitures attendent !",
            "Was ich dort gesehen habe? Das kostet dich mehr als eine Statuette, mein Freund. Fahr mit mir ein Rennen um den Lavasee, und wenn du mich schlägst, erzähle ich dir alles. Komm, die Wagen warten!",
            "¿Lo que vi allí? Eso te costará más que una estatuilla, amigo. Échame una carrera alrededor del lago de lava, y si me ganas te lo contaré todo. ¡Vamos, los coches esperan!",
            "Quello che ho visto laggiù? Ti costerà più di una statuetta, amico. Sfidami in una corsa intorno al lago di lava, e se mi batti ti racconterò tutto. Vieni, le auto aspettano!",
            "O que eu vi lá? Isso vai custar-te mais do que uma estatueta, amigo. Corre contra mim à volta do lago de lava, e se me venceres conto-te tudo. Anda, os carros estão à espera!",
        },
        new[]
        {
            "You beat me fair and square, mister! A deal's a deal: here's what I saw on Island CX.",
            "Vous m'avez battu à la régulière, monsieur ! Marché conclu : voici ce que j'ai vu sur l'île CX.",
            "Du hast mich ehrlich geschlagen, mein Freund! Abgemacht ist abgemacht: Das habe ich auf der Insel CX gesehen.",
            "¡Me has ganado limpiamente, amigo! Lo prometido es deuda: esto es lo que vi en la isla CX.",
            "Mi hai battuto lealmente, amico! Un patto è un patto: ecco cosa ho visto sull'isola CX.",
            "Venceste-me com justiça, amigo! O prometido é devido: eis o que vi na ilha CX.",
        },
        new[]
        {
            // (asked, 2026-12-18: Twinsen's answers LavaLine.RaceNow and RaceLater -- the after-race controller)
            "Ha! Not fast enough, mister. Fancy another go?",
            "Ha ! Pas assez rapide, monsieur. On remet ça ?",
            "Ha! Nicht schnell genug, mein Freund. Noch eine Runde?",
            "¡Ja! No eres lo bastante rápido, amigo. ¿Otra carrera?",
            "Ah! Non abbastanza veloce, amico. Un'altra corsa?",
            "Ah! Não foste rápido que chegue, amigo. Mais uma corrida?",
        },
        new[]
        {
            "And that black car everyone asks about? I took its picture as it came off the shuttle. Here, keep it, nobody buys that one. See the sticker on the bumper? Fuel from the refinery on the Island of the Francos.",
            "Et cette voiture noire dont tout le monde parle ? Je l'ai prise en photo quand elle est descendue de la navette. Tenez, gardez-la, personne ne l'achète. Vous voyez l'autocollant sur le pare-chocs ? Du carburant de la raffinerie de l'île des Francos.",
            "Und dieser schwarze Wagen, nach dem alle fragen? Den habe ich fotografiert, als er aus der Fähre kam. Hier, behalt das Bild, das kauft sowieso keiner. Siehst du den Aufkleber auf der Stoßstange? Treibstoff von der Raffinerie auf der Insel der Francos.",
            "¿Y ese coche negro por el que pregunta todo el mundo? Le hice una foto cuando bajó de la lanzadera. Toma, quédatela, nadie la compra. ¿Ves la pegatina del parachoques? Combustible de la refinería de la isla de los Francos.",
            "E quell'auto nera di cui chiedono tutti? L'ho fotografata quando è scesa dalla navetta. Tieni, prendila, tanto nessuno la compra. Vedi l'adesivo sul paraurti? Carburante della raffineria dell'isola dei Francos.",
            "E aquele carro preto de que toda a gente fala? Tirei-lhe uma fotografia quando saiu do vaivém. Toma, fica com ela, ninguém a compra. Vês o autocolante no para-choques? Combustível da refinaria da ilha dos Francos.",
        },
    };
    // (the seller is the game's actor 5 of scene 95, entity 213; a track's build that took the others off the road renumbered him)
    public const int SellerEntity = 213;
    private const int CelebrationScene = 95, CelebrationTexts = 3 + 5;
    private const int Told = 124, RickArrow = 136;

    // The first id free in a file of TEXT.HQR, in every language (one past the highest any of them has) ...
    private static int NextId(HqrArchive text, int languages, int file) =>
        Enumerable.Range(0, languages).Max(l => Lba2TextBank.Load(text, l, file).Texts.Where(t => t.Id < RaceTrackStory.OpenerBase).Select(t => t.Id).DefaultIfEmpty(0).Max()) + 1;

    // Raph's yell at the townsman on the storm track (the user, 2026-11-06: "This guy still walks on the track whilst Raph is driving" --
    // their choice: Raph stops and yells at him as he yells at Twinsen, then drives on). Its text goes in last of all Citadel Island's
    // (RaceTrackService.Story: after the island's retelling and its postcards), so no text before it moves; the story's info gets its id
    // and the townsman's entity for the race file's parade_walker= (RACEMOD.CPP, ParadeStep). The info as it was if the townsman isn't
    // in the storm track's start scene.
    public static (List<string> Log, RaceTrackService.StoryInfo? Info) RaphWalkerLine(string gameDirectory, RaceTrackService.StoryInfo? info, RaceTrackScenes.Result scenes)
    {
        var log = new List<string>();
        if (info is null || info.RaphYell < 0) return (log, info);
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (scenes.StartScene < 0 || !store.SceneExists(scenes.StartScene) || store.Load(scenes.StartScene).Actors.All(a => a.Entity != TownsmanEntity))
        {
            log.Add($"Raph's yell at the townsman on the track left out: no townsman (entity {TownsmanEntity}) in the storm track's start scene");
            return (log, info);
        }
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var id = NextId(text, languages, CitadelTexts);
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < languages; lang++)
        {
            var bank = Lba2TextBank.Load(text, lang, CitadelTexts);
            var words = lang < WalkerYellLine.Length ? lang : 0;
            bank.Texts.Add(new Lba2TextBank.Text { Id = id, Attribute = bank.Find(0)?.Attribute ?? Lba2TextBank.NormalAttribute, Bytes = Dos.GetBytes(WalkerYellLine[words]) });
            hqr = bank.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        log.Add($"Raph's yell at the townsman (entity {TownsmanEntity}) who walks across the storm track while he laps: text {id} of Citadel Island's");
        return (log, info with { WalkerYell = id, Walkers = new[] { TownsmanEntity } });
    }

    // ... and texts added to a language's bank from it on: each line's words in that language (`words`, its column of `lines`)
    private static void AddTexts(Lba2TextBank bank, int first, byte attribute, string[][] lines, int words)
    {
        for (var k = 0; k < lines.Length; k++)
            bank.Texts.Add(new Lba2TextBank.Text { Id = first + k, Attribute = attribute, Bytes = Dos.GetBytes(lines[k][words]) });
    }

    // A person the story adds speaks in a colour of their own. Dialogue colour 0 is the palette's first row, which the typewriter cycles
    // through as a rainbow while the line types out (MESSAGE.CPP TestCoulDial): the game gives it to people who never speak -- the landing
    // crowd's quetch and grobo copied for the Esmers' landing said their lines in it (the user, 2026-11-06). Such a person is given the
    // colour the game gives the same entity where it does speak (the commonest, in the scenes as they were before any build; Zoe's, 4,
    // which the radio's picture goes by, last), or DefaultVoice. `store`: the build's scenes; without them, DefaultVoice.
    internal const int DefaultVoice = 9, ZoeVoice = 4;
    // (ENGINE-set, read only: 1 while Twinsen is in the air -- falling, or in a jump -- RACEMOD.CPP HERO_AIR_VAR)
    internal const int HeroAirVar = 337;
    // (ENGINE-set, read only: 1 while Twinsen is free on his feet -- seen, the player's to move, not in the air nor in the car -- HERO_FREE_VAR)
    internal const int HeroFreeVar = 338;
    // Q_TRIAL: 1 once Twinsen has told Mr. Paul (or Raph) he's ready to beat Raph's time with his gloves on (the user, 2026-12-01: "the lap
    // time counter must NOT start unless Twinsen has spoken to the grobo/Raph first"). No gate on it since 2026-12-07 -- the user: "we also
    // have to speak to Raph on the start line to trigger the lap timer, this is counter intuitive" -- the gloves alone open the line; kept
    // for the talks' answers (and old saves)
    internal const int TrialReady = 339;
    // Mr. Paul's lesson on the storm track, chapter 1 (the user, 2026-12-14): 0 not yet, 1 Twinsen driven up to him -- the car stopped by the
    // engine, then 2 -- his lesson, 3 the tips on the screen for a few seconds, + 1 a mini-turbo had, + 2 a trick: 6 over (RACEMOD.CPP drive_tips=)
    internal const int DriveTipsVar = 361, DriveTipsAsked = 1;
    private const int DriveTipsLesson = DriveTipsAsked + 1, DriveTipsShown = DriveTipsAsked + 2, DriveTipsReach = 3000;
    private static readonly Dictionary<string, Dictionary<int, int>> voices = new(StringComparer.OrdinalIgnoreCase);
    internal static void GiveVoice(SceneActorModel actor, SceneStore? store = null)
    {
        if (actor.CoulObj is > 0 and < 15) return;
        actor.CoulObj = store is not null && Voices(store).TryGetValue(actor.Entity, out var own) ? own : DefaultVoice;
    }
    private static Dictionary<int, int> Voices(SceneStore store)
    {
        if (voices.TryGetValue(store.Directory, out var known)) return known;
        var originals = RaceTrackService.OriginalScenes(store);
        var counts = new Dictionary<int, Dictionary<int, int>>();
        for (var s = 0; s < 256; s++)
        {
            SceneModel m;
            try { if (!originals.SceneExists(s)) continue; m = originals.Load(s); }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or IOException) { continue; }
            foreach (var a in m.Actors.Skip(1).Where(a => a.CoulObj is > 0 and < 15))
            {
                if (!counts.TryGetValue(a.Entity, out var c)) counts[a.Entity] = c = new Dictionary<int, int>();
                c[a.CoulObj] = c.GetValueOrDefault(a.CoulObj) + 1;
            }
        }
        return voices[store.Directory] = counts.ToDictionary(e => e.Key, e => e.Value.OrderByDescending(c => c.Value).ThenBy(c => c.Key == ZoeVoice ? 1 : 0).ThenBy(c => c.Key).First().Key);
    }

    // An actor stood at a place in island cells, in the scene's cube, with its height and facing.
    private static void Place(SceneActorModel actor, SceneModel model, (double X, double Z, double Y, int Beta) at)
    {
        actor.X = RaceTrackScenes.CubeLocal(at.X, model.CubeX); actor.Z = RaceTrackScenes.CubeLocal(at.Z, model.CubeY);
        actor.Y = (int)Math.Round(at.Y); actor.Beta = at.Beta;
    }

    // `scenes`: what the lava lake's scenes were given (its start scene, 223, is its race's). Returns lines for the log.
    // (`report`: the lava lake's track, for chapter 6's statuettes beside it -- RaceTrackStory.LavaLake.cs)
    // (`travels`: the build's doors past scene 255, put in once every track is built -- RaceTrackStory.Travels.cs)
    public static List<string> ApplyCelebration(string gameDirectory, RaceTrackScenes.Result scenes, RaceTrackReport? report = null, List<PendingTravel>? travels = null,
        bool francosComing = false)
    {
        var log = new List<string>();
        if (scenes.StartScene < 0) { log.Add("no story: the lava lake's track has no start scene"); return log; }
        // the lines, at the end of Celebration Island's texts
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var first = NextId(text, languages, CelebrationTexts);
        int Id(Seller line) => first + (int)line;
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < languages; lang++)
        {
            var words = lang < SellerLines[0].Length ? lang : 0;
            var lines = Lba2TextBank.Load(text, lang, CelebrationTexts);
            AddTexts(lines, first, lines.Find(170)?.Attribute ?? Lba2TextBank.NormalAttribute, SellerLines, words);
            // (chapter 6's lines after them: RaceTrackStory.LavaLake.cs)
            AddTexts(lines, first + SellerLines.Length, lines.Find(170)?.Attribute ?? Lba2TextBank.NormalAttribute, LavaLines, words);
            hqr = lines.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        var lava = first + SellerLines.Length;
        log.Add($"the souvenir seller's {SellerLines.Length} lines are texts {first}-{first + SellerLines.Length - 1} of Celebration Island's, chapter 6's {LavaLines.Length} texts {lava}-{lava + LavaLines.Length - 1}, in all {languages} languages");

        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        // (on to the Francos by the giant taxi: its start, scene 257, in the folder already, or the Island of the Francos built later in this
        // build -- its door then put in once every track is built, RaceTrackStory.Travels)
        var francos = store.SceneExists(FrancosStart) || (travels is not null && francosComing);
        // (the dive into the lava past the jump: RaceTrackStory.LavaLake.cs)
        log.AddRange(LavaDive(store, report, lava));
        var changes = new List<SceneChange>();
        // the seller: a challenge before he is beaten, what he knows after
        try
        {
            var model = store.Load(CelebrationScene);
            var sellerActor = model.Actors.FindIndex(a => a.Entity == SellerEntity);
            if (sellerActor < 1) throw new NotTheGames($"no souvenir seller (entity {SellerEntity})");
            // (the start line's door into the race, open while he drives with the seller's four statuettes had and the seller not yet
            // beaten: RaceTrackStory.LavaLake.cs)
            var (lineSwitch, lineAway) = LavaLineDoor(model, scenes.StartScene, scenes.Grid);
            var scripts = SceneScripts.Load(SceneSerializer.Write(model), CelebrationScene);
            scripts.SetText(lineSwitch, ScriptKind.Life, LavaLineDoorLife(lineAway, $"{StallDone} == var_game({QStall}) && 0 == var_game({SellerBeaten})"));
            scripts.SetText(lineSwitch, ScriptKind.Track, "label(0);\nstop();\n");
            var seller = scripts.GetText(sellerActor, ScriptKind.Life);
            int from = seller.IndexOf($"set_var_game({Told}, 1);", StringComparison.Ordinal), to = seller.IndexOf($"set_holo_pos({RickArrow});", StringComparison.Ordinal);
            if (from < 0 || to < from) throw new NotTheGames("the seller's lines");
            to += $"set_holo_pos({RickArrow});".Length;
            // (chapter 6: his stall and the four statuettes first -- RaceTrackStory.LavaLake.cs. Beaten, he sends Twinsen to the Francos'
            // refinery: the arrow's De La Fontaine's there -- 2026-12-27; the game's, Rick's Café on Otringal, only without that island)
            seller = seller[..from] + $@"if (0 == var_game({SellerBeaten}))
            {{
                {LavaSeller(lava, Id(Seller.Challenge))}
            }}
            else
            {{
                set_var_game({Told}, 1);
                message(170);
                message_obj(0, 6);
                message(171);
                message_obj(0, 7);
                message(172);
                set_holo_pos({(francos ? FontaineArrow : RickArrow)});
                if (0 == var_game({ClueSeller}))
                {{
                    message({Id(Seller.Photo)});
                    {Clue(ClueSeller)}
                }}
            }}" + seller[to..];
            scripts.SetText(sellerActor, ScriptKind.Life, seller);
            var built = scripts.Build();
            if (!built.Ok) throw new NotTheGames(string.Join("; ", built.Errors));
            changes.Add(new(CelebrationScene, SceneSerializer.Parse(SceneGame.Lba2, built.Record!), null));
            log.Add($"scene {CelebrationScene}: the souvenir seller challenges Twinsen to the lava lake's race (scene {scenes.StartScene}) until he is beaten (variable {SellerBeaten}); Twinsen drives onto the start line's grid for it (switch {LavaLineSwitch}, actor {lineSwitch})");
        }
        catch (Exception e) when (e is NotTheGames or ScriptCompileException or InvalidDataException or ArgumentException)
        {
            log.Add($"scene {CelebrationScene}: the souvenir seller left as he was: {e.Message}");
            return log;
        }
        // the race's scene: once Twinsen is out of his car after the race, what the seller says, and back to the dock
        try
        {
            var model = store.Load(scenes.StartScene);
            var colour = store.Load(CelebrationScene).Actors.FirstOrDefault(a => a.Entity == SellerEntity)?.CoulObj ?? 4;
            var index = SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2, colour));
            var scripts = SceneScripts.Load(SceneSerializer.Write(model), scenes.StartScene);
            scripts.SetText(index, ScriptKind.Life, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (1 == var_game({SellerRaced}) && {Driving} != comportement_hero())
    {{
        set_var_game({SellerRaced}, 0);
        if (1 == var_game({SellerBeaten}))
        {{
            message({Id(Seller.Beaten)});
            message(171);
            message_obj(0, 7);
            message(172);
            set_var_game({Told}, 1);
            set_var_game({SellerBeaten}, 2);
            {LavaWon(lava, francos)}
        }}
        else
        {{
            add_choice({lava + (int)LavaLine.RaceNow});
            add_choice({lava + (int)LavaLine.RaceLater});
            ask_choice({Id(Seller.Rematch)});
            if ({lava + (int)LavaLine.RaceNow} == choice())
            {{
                change_cube({scenes.StartScene});
            }}
            else
            {{
                message({lava + (int)LavaLine.ToTheLine});
                change_cube({CelebrationScene});
            }}
        }}
    }}
}}
");
            scripts.SetText(index, ScriptKind.Track, "label(0);\nstop();\n");
            var built = scripts.Build();
            if (!built.Ok) throw new NotTheGames(string.Join("; ", built.Errors));
            changes.Add(new(scenes.StartScene, SceneSerializer.Parse(SceneGame.Lba2, built.Record!), null));
            log.Add($"scene {scenes.StartScene}: after the race the seller tells Twinsen what he saw if he won (variable {SellerBeaten}), or asks whether Twinsen wants another go: the race again at once (scene {scenes.StartScene} afresh), or back to scene {CelebrationScene}, where the start line's door takes him in");
        }
        catch (Exception e) when (e is NotTheGames or ScriptCompileException or InvalidDataException or ArgumentException)
        {
            log.Add($"scene {scenes.StartScene}: the race's end left out: {e.Message}");
        }
        store.SaveMany(changes, allowErrors: true);
        // (chapter 6's arrival, radio and statuettes in scene 95)
        log.AddRange(LavaLakeBeats(gameDirectory, report, lava, travels, francos));
        // (the fifth statuette, an easter egg: RaceTrackStory.Eggs.Celebration.cs)
        log.AddRange(FifthStatuette(gameDirectory, report, lava));
        return log;
    }

    // Returns lines for the log and what the race-track mode needs (the tired line's text). `storm`: the storm track's build (CITADEL),
    // `town`: the town circuit's (CITABAU); `scenes`, `townScenes`: what the scenes were given for each. Their start lines must have been placed.
    public static (List<string> Log, RaceTrackService.StoryInfo? Info) Apply(string gameDirectory, RaceTrackReport storm, RaceTrackReport town,
        RaceTrackScenes.Result scenes, RaceTrackScenes.Result townScenes)
    {
        var log = new List<string>();
        if (storm.StartLine.Count == 0 || town.StartLine.Count == 0) { log.Add("no story: a track has no start line"); return (log, null); }

        // the texts
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var first = NextId(text, languages, CitadelTexts); var labelFirst = NextId(text, languages, HolomapTexts);
        int Id(Line line) => first + (int)line;
        // (the new story's lines after these: RaceTrackStory.Chapters.cs)
        int Say(ChapterLine line) => first + Lines.Length + (int)line;
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < languages; lang++)
        {
            var words = lang < Lines[0].Length ? lang : 0;       // (a language this doesn't know gets the English)
            var lines = Lba2TextBank.Load(text, lang, CitadelTexts);
            AddTexts(lines, first, lines.Find(0)?.Attribute ?? Lba2TextBank.NormalAttribute, Lines, words);
            AddChapterTexts(text, lang, lines, first + Lines.Length, lines.Find(0)?.Attribute ?? Lba2TextBank.NormalAttribute, words);
            hqr = lines.WriteInto(hqr);
            var labels = Lba2TextBank.Load(text, lang, HolomapTexts);
            AddTexts(labels, labelFirst, LabelAttribute, Labels, words);
            // (and the racing licence's, item 38 -- RaceTrackStory.Licence.cs)
            LicenceTexts(labels, words);
            // (and the burgermaster's key's description, item 37 -- RaceTrackStory.Francos.cs)
            BurgermasterKeyTexts(labels, words);
            // (file 2 is also the inventory's: the gloves' found message, name and description, each moved out of its voiced place)
            var item = new[] { GlovesSlot, 100 + GlovesSlot, 200 + GlovesSlot };
            for (var k = 0; k < item.Length; k++)
            {
                var own = labels.Find(item[k]);
                var itemAttribute = own?.Attribute ?? Lba2TextBank.NormalAttribute;
                if (own is not null) own.Id = Retired + item[k];
                labels.Texts.Add(new Lba2TextBank.Text { Id = item[k], Attribute = itemAttribute, Bytes = Dos.GetBytes(GlovesTexts[words][k]) });
            }
            hqr = labels.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        log.Add($"the story's {Lines.Length + ChapterLines.Length + EveningLines.Length + DartsTalkLines.Length + CitadelLaterLines.Length} lines are texts {first}-{first + Lines.Length + ChapterLines.Length + EveningLines.Length + DartsTalkLines.Length + CitadelLaterLines.Length - 1} of Citadel Island's, the start lines' holomap labels texts {labelFirst}-{labelFirst + 1}, in all {languages} languages (shown, not spoken)");

        // the arrows: the storm track's start line, the town circuit's
        var holoPath = Path.Combine(gameDirectory, RaceTrackHolomap.File);
        var arrows = HqrArchive.Open(holoPath).Read(12);
        arrows = Arrow(arrows, StartArrow, storm.StartLine[0], labelFirst);
        arrows = Arrow(arrows, TownArrow, town.StartLine[0], labelFirst + 1);
        File.WriteAllBytes(holoPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(holoPath), 12, HqrWriter.StoredEntry(arrows)));
        log.Add($"holomap arrows {StartArrow} (the storm track's start line, cell {storm.StartLine[0].X:0.0}, {storm.StartLine[0].Z:0.0}) and {TownArrow} (the town circuit's, {town.StartLine[0].X:0.0}, {town.StartLine[0].Z:0.0})");

        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        log.AddRange(Gloves(gameDirectory, store));
        // (Rosa's tail and the Wizard's beard strand modelled, not drawn as lines -- seen from the lighthouse's telescope they crossed him as
        // white strokes -- before the two are made one body for that shot: Citadel/CitadelCowTail)
        log.AddRange(Citadel.CitadelCowTail.Install(gameDirectory));
        log.AddRange(Citadel.CitadelLighthouse.Install(gameDirectory));
        // (chapter 2's props: the old tyre, the umbrella on its hook, the tin of bait -- Citadel/CitadelProps)
        log.AddRange(Citadel.CitadelProps.Install(gameDirectory));
        log.Add(Citadel.CitadelProps.InstallGiantTaxiPilot(gameDirectory));
        // (Stella Entities' seven performers: bodies and dances of the hero's entity)
        log.AddRange(StellaPerformers.Install(gameDirectory));
        log.AddRange(StellaStaff.Install(gameDirectory));
        log.AddRange(StellaPosters.Install(gameDirectory));
        // (and its corridors' lamps, stars, posters, ropes, palms and the way in's sign: StellaWingProps)
        log.AddRange(StellaWingProps.Install(gameDirectory));
        log.AddRange(HangarProps.Install(gameDirectory));
        // (the Imperial Hotel's upper floor's furniture: OtringalHotel)
        log.AddRange(HotelProps.Install(gameDirectory));
        log.AddRange(MonkStatuette.Install(gameDirectory));
        // (the racing licence's card in the inventory -- LicenceCard)
        log.AddRange(LicenceCard.Install(gameDirectory));
        // (Twinsen's swimming: the Imperial Hotel's pool -- PoolSwim)
        log.AddRange(PoolSwim.Install(gameDirectory));
        // (the people copied are the game's own, from the scenes as they were before any track's build)
        var originals = RaceTrackService.OriginalScenes(store);

        // every scene edited, once each: loaded, then each step's edits of its actors and scripts in turn, saved together at the end
        var models = new Dictionary<int, SceneModel>();
        SceneModel Model(int scene) => models.TryGetValue(scene, out var m) ? m : models[scene] = store.Load(scene);
        // (`edit` changes the scene's actors and zones, then gives what it does to the scripts, which are read with those changes)
        void Edit(int scene, string what, Func<SceneModel, Action<SceneScripts>> edit)
        {
            try
            {
                var model = SceneSerializer.Parse(SceneGame.Lba2, SceneSerializer.Write(Model(scene)));
                var scriptEdit = edit(model);
                var scripts = SceneScripts.Load(SceneSerializer.Write(model), scene);
                scriptEdit(scripts);
                var built = scripts.Build();
                if (!built.Ok) { log.Add($"scene {scene}: {what}: the scripts would not compile: {string.Join("; ", built.Errors)}"); return; }
                models[scene] = SceneSerializer.Parse(SceneGame.Lba2, built.Record!);
                log.Add($"scene {scene}: {what}");
            }
            catch (Exception e) when (e is NotTheGames or ScriptCompileException or InvalidDataException or ArgumentException or SceneEditException)
            {
                log.Add($"scene {scene}: {what} left out: {(e is NotTheGames ? "the script isn't the game's own: " : "")}{e.Message}");
            }
        }
        // a person (or anyone) added to a scene, with a life script of its own (set once the scripts are read)
        Action<SceneScripts> Add(SceneModel model, SceneActorModel actor, string life)
        {
            actor.Life = new byte[] { 0 }; actor.Track = new byte[] { 0 };
            GiveVoice(actor, store);
            var index = SceneOps.AddActor(model, actor);
            return scripts =>
            {
                scripts.SetText(index, ScriptKind.Life, life);
                scripts.SetText(index, ScriptKind.Track, "label(0);\nstop();\n");
            };
        }

        // 1. Zoe sends Twinsen to the Weather Wizard and tells him his gloves are gone; and his bed, where he sleeps once the spell is cast
        // -- the night: the screen fades to black and the scene starts again with Twinsen asleep in it, for the morning (Chapters.cs, Morning)
        Edit(OpeningScene, "Zoe sends Twinsen to the Weather Wizard (his tent's arrow) and tells of the stolen gloves; Action at Twinsen's bed sleeps the night once he is tired", model =>
        {
            // the bed: a zone of its own round its three open sides, and Action there (it was out in the room, beside the bed's foot: the user
            // couldn't find it, 2026-11-06 -- the bed itself is cells x 9-11, z 1-4; RaceTrackStory.Evening.cs, BedSides, the night's house's too)
            foreach (var (x0, x1, z0, z1) in BedSides)
                model.Zones.Add(new SceneZoneModel { Type = 2, Num = BedZone, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 1 }, X0 = x0, Y0 = BedY0, Z0 = z0, X1 = x1, Y1 = BedY1, Z1 = z1 });
            return scripts =>
        {
            var zoe = scripts.GetText(Zoe, ScriptKind.Life);
            if (!zoe.Contains("message(0);") || !zoe.Contains("set_holo_pos(22);")) throw new NotTheGames("Zoe's opening");
            // (only the opening's arrow: her later reminder -- "found your gloves yet?" -- loses its arrow to the pharmacy in Chapters.cs, RetoldGates)
            var said = zoe.IndexOf("message(0);", StringComparison.Ordinal);
            var arrow = zoe.IndexOf("set_holo_pos(22);", said, StringComparison.Ordinal);
            zoe = zoe[..arrow] + $"set_holo_pos({WizardArrow});" + zoe[(arrow + "set_holo_pos(22);".Length)..];
            // (woken from the dream -- the dream's variable set -- first what she saw of it: caught FunFrock, DREAM_CAUGHT 1, or not; then her
            // opening. Not the gloves: they're for once he's been told he needs them, his question to her then -- Q_GLOVES, the user,
            // 2026-11-30: "Zoe shouldn't mention it in the opening scene")
            scripts.SetText(Zoe, ScriptKind.Life, zoe.Replace("message(0);", $@"if (0 < var_game({LBAAssembler.Terrain.Polar.PolarDream.DreamVar}))
                {{
                    if (1 == var_game({DreamCaught}))
                    {{
                        message({Say(ChapterLine.ZoeSmiling)});
                    }}
                    else
                    {{
                        message({Say(ChapterLine.ZoeShouting)});
                    }}
                }}
                message({Id(Line.Zoe)});"));
            var hero = scripts.GetText(0, ScriptKind.Life);
            // (to bed in his pyjamas only: dressed -- they're on the chair by the bed then, RaceTrackStory.Pyjamas -- his word instead; the
            // user, 2026-12-20: "We should force Twinsen to always change into pyjamas before he gets into bed". Kept to a house with the
            // chair, the bathroom's)
            var pyjamasChair = store.SceneExists(Citadel.CitadelHouseRooms.Bathroom);
            var undressed = pyjamasChair ? $" && {PyjamasOff} != var_game({PyjamaVar})" : "";
            var dressed = pyjamasChair ? $@"
                    else if ({Tired} == var_game({DayVar}))
                    {{
                        message_obj(0, {EveningId(Say, EveningLine.TwinsenPyjamasFirst)});
                    }}" : "";
            hero = Once(hero, "case 4:", $@"case {BedZone}:
                    if ({Tired} == var_game({DayVar}){undressed})
                    {{
                        message({Id(Line.Sleep)});
                        set_var_game({DayVar}, {Night});
                        fade_to_pal(3);
                        change_cube({OpeningScene});
                    }}{dressed}
                    break;
                case 4:");
            scripts.SetText(0, ScriptKind.Life, hero);
        };
        });

        // 2. Raph isn't held in the Tralu's cave (nor does Zoe come to fetch Twinsen there): he is at the race track
        Edit(TraluCave, "Raph and Zoe are no longer in the Tralu's cave (Raph is at the race track)", _ => scripts =>
        {
            scripts.SetText(CaveRaph, ScriptKind.Life, Once(scripts.GetText(CaveRaph, ScriptKind.Life), $"if (1 < var_game({KeeperPlot}))", $"if (0 <= var_game({KeeperPlot}))"));
            scripts.SetText(CaveZoe, ScriptKind.Life, Once(scripts.GetText(CaveZoe, ScriptKind.Life), $"if (2 < var_game({StormPlot}))", $"if (0 <= var_game({StormPlot}))"));
        });

        // 3. the Weather Wizard: Raph won't let him up the lighthouse; the arrow to the start line
        Edit(WizardTent, "the Weather Wizard tells of Raph at the race track (the start line's arrow), and once Raph is back at the lighthouse to meet him there", _ => scripts =>
        {
            var wizard = scripts.GetText(Wizard, ScriptKind.Life);
            // (and the storm's step on to Raph -- STORM_STEP 1: the Wizard's word that he needs Raph, the user, 2026-12-11)
            wizard = Once(wizard, "message(26);", $@"if (3 > var_game({StormPlot}))
                {{
                    message({Id(Line.Wizard)});
                    set_holo_pos({StartArrow});
                    {StormStepTo(StepRaph)}
                }}
                else
                {{
                    message({Id(Line.WizardAfter)});
                }}");
            // (the game's next line was Twinsen's: he had seen the keeper held in the cave)
            wizard = Once(wizard, "message_obj(0, 306);", $"set_var_game({StormPlot}, 2);");
            scripts.SetText(Wizard, ScriptKind.Life, wizard);
        });

        // 4. Raph and Mr. Paul at the storm track's start line, in the storm
        var raph = originals.Load(TraluCave).Actors.ElementAtOrDefault(CaveRaph)?.Clone();
        var paul = originals.Load(PaulHouse).Actors.ElementAtOrDefault(PaulActor)?.Clone();
        var start = storm.StartLine[0];
        int[]? raphPark = null;
        // (where Raph stands on his break beside his parked car -- a track point of the start line's scene -- and which way he faces)
        var restSpot = -1; var restBeta = 0;
        // (where the lap of honour pulls up once Raph's time is beaten -- the race file's victory_lap=: Raph's place beside Zoe, world units)
        int[]? victoryStop = null;
        if (scenes.StartScene >= 0 && raph is not null && paul is not null)
            Edit(scenes.StartScene, "Raph and Mr. Paul stand by the storm track's start line", model =>
            {
                var sides = new[] { 1, -1 };
                if (Beside(storm, start, 1, 1, sides) is not { } p || Beside(storm, start, 3, 1, sides) is not { } r) throw new NotTheGames("no room beside the start line");
                Place(raph, model, r); Place(paul, model, p);
                // (the start line, the lap's and the pit lane's, two cells either way: a scenaric zone of its own -- the scene's next
                // number -- where Mr. Paul stops a car driven without gloves; he and Raph stand at its end, off the roads)
                var startZone = model.Zones.Where(z => z.Type == 2).Select(z => z.Num).DefaultIfEmpty(0).Max() + 1;
                var across = (storm.StartCurbs is { } curbs ? Math.Max(curbs.Left, curbs.Right) : 12) + 1;
                var corners = new[] { (-across, -2.0), (-across, 2.0), (across, -2.0), (across, 2.0) }
                    .Select(c => (X: start.X - start.DirZ * c.Item1 + start.DirX * c.Item2, Z: start.Z + start.DirX * c.Item1 + start.DirZ * c.Item2)).ToList();
                static int Local(double cell, int cube) => Math.Clamp(RaceTrackScenes.CubeLocal(cell, cube), 0, IslandFile.CubeSize - 1);
                model.Zones.Add(new SceneZoneModel
                {
                    Type = 2, Num = startZone, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 1 },
                    X0 = Local(corners.Min(c => c.X), model.CubeX), X1 = Local(corners.Max(c => c.X), model.CubeX),
                    Z0 = Local(corners.Min(c => c.Z), model.CubeY), Z1 = Local(corners.Max(c => c.Z), model.CubeY),
                    Y0 = (int)Math.Round(start.Y) - 500, Y1 = (int)Math.Round(start.Y) + 1500,
                });
                // (his car's place once he has stopped lapping: beside the road by the start line, along it -- and out of reach of the others
                // who talk there (Tim on the Tavern's doorstep, Mr. Paul, Flick at her plinth): Raph talks from his car, unseen, to anyone
                // within 1500 of it, so beside Tim -- where five cells past the line put it, three steps from him -- Action at Tim had Raph
                // say "beat my time ... I'll come with you to the lighthouse" too, and it read as the waiter's (the user, 2026-11-06). The
                // first place, past the line or before it, either side of the road, in the start line's scene, RaphApart or more from each
                // of them: no one within reach of two of them)
                var others = new List<(double X, double Z)> { (p.X, p.Z) };
                if (OffRoad(storm, TavernDoor.X, TavernDoor.Z, 1) is { } timAt) others.Add((timAt.X, timAt.Z));
                if (storm.Marshal is { Length: >= 10 } flag) others.Add((flag[6] / 512.0, flag[7] / 512.0));
                // (and clear of the scene's doors by three cells: east of the line, past it, the car stood in the mouth of the sewers' lift)
                bool InScene((double X, double Z, double Y, int Beta) at)
                {
                    if (at.X < model.CubeX * 64 + 1 || at.X > model.CubeX * 64 + 63 || at.Z < model.CubeY * 64 + 1 || at.Z > model.CubeY * 64 + 63) return false;
                    double lx = (at.X - model.CubeX * 64) * 512, lz = (at.Z - model.CubeY * 64) * 512;
                    return model.Zones.Where(z => z.Type == 0).All(z =>
                        Math.Max(Math.Max(z.X0 - lx, lx - z.X1), 0) is var ox && Math.Max(Math.Max(z.Z0 - lz, lz - z.Z1), 0) is var oz && Math.Sqrt(ox * ox + oz * oz) >= 3 * 512);
                }
                (double X, double Z, double Y, int Beta)? parkAt = null;
                double parkBack = -5; var parkSide = sides[0];
                foreach (var back in new[] { -5.0, -7, -9, -11, 5, 7, 9 })
                {
                    foreach (var side in sides)
                        if (Beside(storm, start, back, 1.5, new[] { side }) is { } at && InScene(at)
                            && others.All(o => Math.Sqrt((at.X - o.X) * (at.X - o.X) + (at.Z - o.Z) * (at.Z - o.Z)) >= RaphApart))
                        {
                            parkAt = at;
                            parkBack = back; parkSide = side;
                            break;
                        }
                    if (parkAt is not null) break;
                }
                parkAt ??= Beside(storm, start, -5, 1.5, sides);
                // (Zoe watching the practice, from the moment she leaves home -- the yard's Zoe walks off up the path: YardZoeLeaves -- off the
                // road a few cells along from his park: out of reach of him in his car and of everyone else who talks there; and where Raph,
                // his time beaten, walks over to her, out of his car)
                static double Apart(double ax, double az, double bx, double bz) => Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
                (double X, double Z, double Y, int Beta)? zoeAt = null;
                if (parkAt is { } pk)
                    foreach (var along in new[] { 5.0, -5.0, 6.0, -6.0, 7.0, -7.0, 4.5, -4.5 })
                    {
                        foreach (var side in new[] { parkSide, -parkSide })
                            if (Beside(storm, start, parkBack + along, 2.0, new[] { side }) is { } at && InScene(at) && Apart(at.X, at.Z, pk.X, pk.Z) >= 4.4
                                && others.All(o => Apart(at.X, at.Z, o.X, o.Z) >= RaphApart))
                            {
                                zoeAt = at;
                                break;
                            }
                        if (zoeAt is not null) break;
                    }
                var raphOut = -1; var raphRun = new List<SceneTrackPoint>(); var runFirst = -1;
                var talkSpot = -1; var talkBeta = 0; var victoryCamOn = ""; var victoryCamOff = "";
                if (zoeAt is { } zw && parkAt is { } pr)
                {
                    double d = Apart(pr.X, pr.Z, zw.X, zw.Z), bx = zw.X + (pr.X - zw.X) / d * 1.3, bz = zw.Z + (pr.Z - zw.Z) / d * 1.3;
                    // (where Twinsen is walked to, out of his car after the lap of honour: before the two of them, TalkBack cells across the line
                    // between Zoe and Raph's place, on the side his car pulls up on, facing them -- VictoryTalk)
                    {
                        double mx = (zw.X + bx) / 2, mz = (zw.Z + bz) / 2, lx = bx - zw.X, lz = bz - zw.Z, ll = Math.Max(1e-6, Math.Sqrt(lx * lx + lz * lz));
                        double nx = -lz / ll, nz = lx / ll;
                        if ((pr.X - mx) * nx + (pr.Z - mz) * nz < 0) { nx = -nx; nz = -nz; }
                        double tx = mx + nx * TalkBack, tz = mz + nz * TalkBack;
                        // (the lap of honour pulls up by this place, right by the two of them -- not by Raph's car, parked some 4 cells off
                        // them: the user, 2026-12-01, "it must stop EXACTLY by them"; aimed at his car it stood against it, 2,700 from them)
                        victoryStop = new[] { (int)Math.Round(tx * 512), (int)Math.Round(tz * 512) };
                        talkSpot = model.TrackPoints.Count;
                        model.TrackPoints.Add(new SceneTrackPoint(RaceTrackScenes.CubeLocal(tx, model.CubeX), (int)Math.Round(storm.GroundAfter?.Invoke(tx, tz) ?? zw.Y), RaceTrackScenes.CubeLocal(tz, model.CubeY)));
                        talkBeta = RaceTrackMath.Turn(Math.Atan2(mx - tx, mz - tz));
                        // (the cut scene's shot: from Zoe's side of the road, off it, looking across at the three of them and the road -- the
                        // start line's banner over the road behind them, not across the picture in front: the user, 2026-11-24, "we should
                        // also change the camera angle on this so it's more visible and not blocked by the start/finish line". A camera
                        // zone round them, on while the cut scene plays -- VictoryCamera)
                        double cx = (mx + tx) / 2, cz = (mz + tz) / 2;
                        var groundY = (int)Math.Round(storm.GroundAfter?.Invoke(cx, cz) ?? zw.Y);
                        int lx0 = RaceTrackScenes.CubeLocal(cx, model.CubeX), lz0 = RaceTrackScenes.CubeLocal(cz, model.CubeY);
                        // (its target in the scene's own cells, as the island's camera zones have it)
                        var shot = new[] { lx0 / 512, groundY / 256 + 3, lz0 / 512, VictoryShot[0], RaceTrackMath.Turn(Math.Atan2(pr.X - zw.X, pr.Z - zw.Z)), 0, VictoryShot[1], 8 };
                        model.Zones.Add(new SceneZoneModel { Type = 1, Num = VictoryCamera, X0 = lx0 - 6144, X1 = lx0 + 6144, Y0 = groundY - 2000, Y1 = groundY + 3000, Z0 = lz0 - 6144, Z1 = lz0 + 6144, Info = shot });
                        victoryCamOn = $"set_camera({VictoryCamera}, 1);\n        ";
                        victoryCamOff = $"set_camera({VictoryCamera}, 0);\n        ";
                    }
                    raphOut = model.TrackPoints.Count;
                    // (with no place before them, Raph's car, parked by them on the road: the lap of honour pulls up just short of it)
                    victoryStop ??= new[] { (int)Math.Round(pr.X * 512), (int)Math.Round(pr.Z * 512) };
                    model.TrackPoints.Add(new SceneTrackPoint(RaceTrackScenes.CubeLocal(bx, model.CubeX), (int)Math.Round(storm.GroundAfter?.Invoke(bx, bz) ?? zw.Y), RaceTrackScenes.CubeLocal(bz, model.CubeY)));
                    // (and the way he runs off to the lighthouse: first round behind Zoe, on her side away from the road, and on past her --
                    // Twinsen's car pulls up between the two of them and the road, and running straight for the road he ran into it and pushed
                    // it down the road ahead of him (the user, 2026-12-19: "he runs into the car and pushes it") -- then down the road from
                    // there, the way that goes towards the lighthouse, out of sight)
                    var (awayX, awayZ) = AwayFromRoad(storm, zw.X, zw.Z);
                    double ux = (zw.X - bx) / Math.Max(1e-6, Apart(zw.X, zw.Z, bx, bz)), uz = (zw.Z - bz) / Math.Max(1e-6, Apart(zw.X, zw.Z, bx, bz));
                    double behindX = zw.X + awayX * RaphRoundZoe, behindZ = zw.Z + awayZ * RaphRoundZoe;
                    double pastX = behindX + ux * RaphPastZoe, pastZ = behindZ + uz * RaphPastZoe;
                    raphRun = new[] { (behindX, behindZ), (pastX, pastZ) }
                        .Select(q => new SceneTrackPoint(RaceTrackScenes.CubeLocal(q.Item1, model.CubeX), (int)Math.Round(storm.GroundAfter?.Invoke(q.Item1, q.Item2) ?? zw.Y), RaceTrackScenes.CubeLocal(q.Item2, model.CubeY)))
                        .Concat(AlongRoad(storm, model, pastX, pastZ, LighthouseCells.X, LighthouseCells.Z, 4, 6)).ToList();
                    runFirst = model.TrackPoints.Count;
                    model.TrackPoints.AddRange(raphRun);
                    log.Add($"scene {scenes.StartScene}: Zoe watches the practice at cell ({zw.X:0.0}, {zw.Z:0.0}); Raph out of his car beside her, then off down the road ({raphRun.Count} points)");
                }
                else log.Add($"scene {scenes.StartScene}: Zoe watching the practice left out: no room by the start line");
                if (parkAt is { } park) log.Add($"scene {scenes.StartScene}: Raph's car parks at cell ({park.X:0.0}, {park.Z:0.0}), {others.Min(o => Math.Sqrt((park.X - o.X) * (park.X - o.X) + (park.Z - o.Z) * (park.Z - o.Z))):0.0} cells from the nearest who talks there");
                if (parkAt is { } c)
                {
                    raphPark = new[] { scenes.StartScene, RaceTrackScenes.CubeLocal(c.X, model.CubeX), (int)Math.Round(c.Y), RaceTrackScenes.CubeLocal(c.Z, model.CubeY),
                                       RaceTrackMath.Turn(Math.Atan2(start.DirX, start.DirZ)) };
                    // (his car has him at its wheel: he talks from it -- the game's own Raph, out of sight, where it parks)
                    raph.X = raphPark[1]; raph.Y = raphPark[2]; raph.Z = raphPark[3]; raph.Beta = raphPark[4];
                    // (on a break, the race-track mode's parade_rest= -- from the Wizard's word that he needs Raph till Raph is off to the
                    // lighthouse: his car parked and he out of it, standing beside it on its side away from the road, facing the track --
                    // the user, 2026-12-19, "After Twinsen has spoken to the weather wizard let's have Raph taking a break from driving at
                    // the side of the track to make it easier for Twinsen to talk to him")
                    var (rax, raz) = AwayFromRoad(storm, c.X, c.Z);
                    double rx = c.X + rax * RaphRestOut, rz = c.Z + raz * RaphRestOut;
                    if (InScene((rx, rz, c.Y, 0)))
                    {
                        restSpot = model.TrackPoints.Count;
                        model.TrackPoints.Add(new SceneTrackPoint(RaceTrackScenes.CubeLocal(rx, model.CubeX), (int)Math.Round(storm.GroundAfter?.Invoke(rx, rz) ?? c.Y), RaceTrackScenes.CubeLocal(rz, model.CubeY)));
                        restBeta = RaceTrackMath.Turn(Math.Atan2(c.X - rx, c.Z - rz));
                        log.Add($"scene {scenes.StartScene}: Raph on a break beside his parked car at cell ({rx:0.0}, {rz:0.0}), from the Wizard's word till he's off to the lighthouse");
                    }
                    else log.Add($"scene {scenes.StartScene}: Raph's break beside his car left out: no room off the road's side of it -- he talks from his parked car");
                }
                var shown = raphPark is null ? 0 : 1;
                // (unseen, he is walked through: obj_col(0) whenever he is invisible -- his car, parked there, is solid of itself, and with
                // it out lapping again his empty spot by the start line was an invisible wall: the user, 2026-12-14, "twinsen has something
                // invisible in front of him", Twinsen's obj_col this actor)
                // Raph laps the track in his car (the race-track mode's parade=, RaphHere 0), until Twinsen stands on the start line on foot
                // (its zone; the user, 2026-10-27: "let's have him keep driving laps until Twinsen is standing on the start/finish line when he
                // drives by, then have him pulling up next to Twinsen with a screech of the tyres and yelling at Twinsen to get off the track":
                // parade_stop=, RaphYell) -- then he pulls up beside him, yells, and parks by the start line, and he talks from it (the game's own
                // Raph is the one who speaks, out of sight where the car stands; with no room for the car, he stands by the start line, seen
                // only once he has stopped). With a car and driving gloves (HasCar, the gloves' slot) he says his time; without, what it takes. Raph's time beaten (BeatVar 1, the race-track mode's beat=): he
                // is out of his car -- it out of sight, in no one's way: one Raph at a time -- and over beside Zoe; Twinsen talks to him (the
                // user, 2026-11-06: "Twinsen has to talk to Raph to set things off"): he is off to the lighthouse, running down the road and
                // gone, and Zoe joins Twinsen -- the two of them walking together, as when the game's Raph was freed from the Tralu (behaviour
                // 5) -- and they walk there, no change of scene (scene 46: 51 and 56 at 3, the wizard at its door; RaceTrackStory.Evening.cs).
                var raphIndex = model.Actors.Count;
                // (he runs off to the lighthouse along the road's points at a run, and the game's turning speed for him -- SRot 30, 51200 / 30
                // a second -- is a walker's: at a run the next point stayed inside his turn and he ran round it in circles. 12 turns him a
                // full turn a second. And no collisions with the others as he runs: Twinsen, who has just talked to him, stood in his way.
                // The user, 2026-11-07: "Raph the lighthouse keeper is just running around in circles instead of off to the lighthouse")
                raph.SRot = 12;
                // (his talk, comportement_2: the Wizard not met yet -- STORM_STEP 0 -- no deal, nothing asked of him; his deal once the Wizard
                // has sent Twinsen, said again till the gloves are found as "still no gloves?" -- the user, 2026-12-11: the Wizard first,
                // then Raph, then the gloves)
                var raphScript = Add(model, raph, $@"void comportement_0()
{{
    if (1 < chapter() || 2 < var_game({KeeperPlot}))
    {{
        suicide();
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    {(restSpot >= 0 ? $@"if ({StepRaph} <= var_game({StormStep}) && {StepLighthouse} > var_game({StormStep}) && 0 == var_game({BeatVar}))
    {{
        set_var_game({RaphHere}, 1);
        invisible(0);
        obj_col(1);
        set_track(label_{RaphRestLabel});
        set_comportement(comportement_2);
    }}
    else " : "")}if (0 == var_game({RaphHere}))
    {{
        invisible(1);
        obj_col(0);
        if ({Driving} != comportement_hero() && {startZone} == zone_obj(0))
        {{
            set_var_game({RaphHere}, 1);
            invisible({shown});
            obj_col({1 - shown});
            set_comportement(comportement_2);
        }}
    }}
    else
    {{
        invisible({shown});
        obj_col({1 - shown});
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (0 == var_game({RaphHere}))
    {{
        set_comportement(comportement_1);
    }}
    if (1 == var_game({BeatVar}))
    {{
        invisible(0);
        obj_col(1);
        set_track(label_{RaphOutLabel});
        set_comportement(comportement_3);
    }}
    swif (1 == action())
    {{
        if (1500 > distance(0) && {Driving} != comportement_hero() && {StepRaph} > var_game({StormStep}))
        {{
            message({CitadelLaterId(Say, CitadelLater.RaphBusy)});
        }}
        else if (1500 > distance(0) && {Driving} != comportement_hero())
        {{
            if (0 < var_game({GlovesSlot}) && 0 < var_game({HasCar}))
            {{
                message({Id(Line.RaphTime)});
                message({Id(Line.TrialGoodLuck)});
                set_var_game({TrialReady}, 1);
            }}
            else if (0 == var_game({GlovesSlot}) && 1 == var_game({RaphDealTold}))
            {{
                message({CitadelLaterId(Say, CitadelLater.RaphNoGloves)});
            }}
            else
            {{
                message({Id(Line.Raph)});
                if (0 == var_game({GlovesSlot}) && {GlovesNeeded} > var_game({QGloves}))
                {{
                    set_var_game({QGloves}, {GlovesNeeded});
                }}
            }}
            set_var_game({RaphDealTold}, 1);
            if (2 > var_game({StormPlot}))
            {{
                set_var_game({StormPlot}, 2);
            }}
            {StormStepTo(StepGloves)}
        }}
    }}
}}

void comportement_3()
{{
    swif (1 == action())
    {{
        if (1500 > distance(0) && {Driving} != comportement_hero())
        {{
            message({Id(Line.RaphBeaten)});
            set_var_game({StormPlot}, 3);
            set_var_game({KeeperPlot}, 3);
            {StormStepTo(StepLighthouse)}
            set_var_game({BeatVar}, 2);
            obj_col(0);
            set_track(label_{RaphRunsLabel});
            set_comportement(comportement_4);
        }}
    }}
}}

void comportement_4()
{{
    if ({RaphGoneLabel} == l_track() || 9000 < distance(0))
    {{
        invisible(1);
        suicide();
    }}
}}

// (the cut scene's: told by Zoe's life once he has said he's off to the lighthouse -- he runs, and only once he's gone is Twinsen the
// player's again and Zoe at his side: BeatVar 2, her life's)
void comportement_5()
{{
    obj_col(0);
    set_track(label_{RaphRunsLabel});
    set_comportement(comportement_6);
}}

void comportement_6()
{{
    if ({RaphGoneLabel} == l_track() || 9000 < distance(0))
    {{
        set_var_game({BeatVar}, 2);
        invisible(1);
        suicide();
    }}
}}
");
                var raphTrack = $@"label(0);
stop();

label({RaphOutLabel});
{(raphOut >= 0 ? $"anim(1);\ngoto_point({raphOut});\n" : "")}anim(0);
face_twinsen(-1);

label({RaphOutLabel + 1});
stop();
{(restSpot >= 0 ? $"\nlabel({RaphRestLabel});\npos_point({restSpot});\nbeta({restBeta});\nanim(0);\nstop();\n" : "")}
label({RaphRunsLabel});
anim(129);
{(raphRun.Count > 0 ? string.Join("\n", Enumerable.Range(runFirst, raphRun.Count).Select(k => $"goto_point({k});")) : "wait_nb_second(3);")}

label({RaphGoneLabel});
stop();
";
                // (Zoe by the start line: watching, her word to Twinsen; Raph's time beaten, Raph out of his car beside her -- and once he has
                // said he's off to the lighthouse, she says so too and takes Twinsen's arm: the two of them walking together, as when the
                // game's Raph was freed from the Tralu, behaviour 5 -- her own body gone into theirs)
                var zoeWatch = zoeAt is not null ? originals.Load(OpeningScene).Actors.ElementAtOrDefault(Zoe)?.Clone() : null;
                Action<SceneScripts>? zoeScript = null;
                if (zoeWatch is not null && zoeAt is { } zz)
                {
                    Place(zoeWatch, model, zz);
                    // (still on her way from the yard when Twinsen comes into this scene -- he followed her up the path, or went ahead of her
                    // -- she comes in a little ahead of where the yard's path does, and walks on to her place: ZoeOnHerWay)
                    var zoeIn = model.TrackPoints.Count;
                    model.TrackPoints.Add(new SceneTrackPoint(YardPathIn.X, YardPathIn.Y, YardPathIn.Z));
                    var zoeSpot = model.TrackPoints.Count;
                    model.TrackPoints.Add(new SceneTrackPoint(zoeWatch.X, zoeWatch.Y, zoeWatch.Z));
                    zoeWatch.Flags &= ~1u;   // (no one in her way stops her: CHECK_OBJ_COL off)
                    var zoeIndex = model.Actors.Count;
                    var zoeLife = Add(model, zoeWatch, $@"void comportement_0()
{{
    if (2 > chapter() && 2 < var_game(40) && 3 > var_game({KeeperPlot}) && 2 > var_game({BeatVar}))
    {{
        body(18);
        if (1 == var_game({ZoeOnHerWay}))
        {{
            set_var_game({ZoeOnHerWay}, 2);
            pos_point({zoeIn});
            set_track(label_1);
        }}
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if (1 == var_game({BeatVar}))
    {{
        set_comportement(comportement_2);
    }}
    swif (1 == action())
    {{
        if (700 > distance(0) && {Driving} != comportement_hero())
        {{
            // (his gloves asked for once he's been told he needs them: where they'll be -- in his car, or stolen; asked again, found yet?
            // the user, 2026-11-30. Before, the Wizard not found yet: has he? -- STORM_STEP 0, 2026-12-11)
            if ({StepRaph} > var_game({StormStep}))
            {{
                message({CitadelLaterId(Say, CitadelLater.ZoeSeekWizard)});
            }}
            else if (0 == var_game({GlovesSlot}) && {GlovesNeeded} == var_game({QGloves}))
            {{
                message_obj(0, {Say(ChapterLine.TwinsenGlovesZoe)});
                message({Say(ChapterLine.ZoeGloves)});
                set_var_game({QGloves}, {GlovesGone});
                if (0 == var_game({QThief}))
                {{
                    set_var_game({QThief}, {ThiefTold});
                }}
                set_holo_pos({HarbourPos});
            }}
            else if (0 == var_game({GlovesSlot}) && {GlovesGone} == var_game({QGloves}))
            {{
                message(916);
                message_obj(0, 303);
            }}
            else if (0 == var_game({GlovesSlot}))
            {{
                message({EveningId(Say, EveningLine.ZoeWatching)});
            }}
            else
            {{
                message({EveningId(Say, EveningLine.ZoeWatchingReady)});
                set_var_game({RaphDealTold}, 1);
            }}
        }}
    }}
}}

void comportement_2()
{{
    if (2 == var_game({BeatVar}))
    {{
        message({Id(Line.ZoeJoins)});
        comportement_hero({TwinsenAndZoe});
        {victoryCamOff}cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        invisible(1);
        suicide();
    }}
    // (the cut scene, out of his car after the lap of honour, Raph out of his beside her: Twinsen walked up to the two of them, her kiss and
    // her word, Raph's, and Raph off to the lighthouse -- the player's again only once he's gone. The user, 2026-11-24: after the victory
    // lap walk him to Zoe and Raph and have him talk to them as part of the scripted cut scene, his control scripted till Raph runs off)
    if ({Driving} != comportement_hero() && {RaphOutLabel + 1} == l_track_obj({raphIndex}))
    {{
        {victoryCamOn}cinema_mode(1);
        set_dir_obj(0, NO_MOVE);
        set_track_obj(0, label_{VictoryWalk});
        set_var_cube({VictoryTick}, 0);
        set_var_cube({VictoryWait}, 0);
        set_comportement(comportement_3);
    }}
    // (talked to before Raph is: her kiss -- the track's label 2, the game's animation 84 -- then her congratulations and Raph's promise)
    swif (1 == action())
    {{
        if (700 > distance(0) && {Driving} != comportement_hero() && 2 != l_track() && 102 != l_track())
        {{
            set_track(label_2);
        }}
    }}
    swif (102 == l_track())
    {{
        message({Id(Line.ZoeCongrats)});
        set_track(label_0);
    }}
}}

void comportement_3()
{{
    if ({VictoryWalk + 1} == l_track_obj(0) || {VictoryWalk + 3} == l_track_obj(0))
    {{
        set_track(label_2);
        set_comportement(comportement_4);
    }}
    else
    {{
        add_var_cube({VictoryTick}, 1);
        if (10 < var_cube({VictoryTick}))
        {{
            set_var_cube({VictoryTick}, 0);
            add_var_cube({VictoryWait}, 1);
        }}
        if ({VictoryTimeout} == var_cube({VictoryWait}))
        {{
            set_track_obj(0, label_{VictoryWalk + 2});
        }}
    }}
}}

void comportement_4()
{{
    if (102 == l_track())
    {{
        message({Id(Line.ZoeCongrats)});
        set_track(label_0);
        message_obj({raphIndex}, {Id(Line.RaphBeaten)});
        set_var_game({StormPlot}, 3);
        set_var_game({KeeperPlot}, 3);
        {StormStepTo(StepLighthouse)}
        set_comportement_obj({raphIndex}, comportement_5);
        set_comportement(comportement_6);
    }}
}}

void comportement_6()
{{
    if (2 == var_game({BeatVar}))
    {{
        set_comportement(comportement_2);
    }}
}}
");
                    zoeScript = scripts => { zoeLife(scripts); scripts.SetText(zoeIndex, ScriptKind.Track, $"label(0);\nanim(88);\nstop();\n\nlabel(1);\nanim(89);\ngoto_point({zoeSpot});\nanim(88);\nbeta({zoeWatch.Beta});\nstop();\n\nlabel(2);\nface_twinsen(-1);\nanim({ZoeKissAnim});\nwait_anim();\nanim(88);\nlabel(102);\nstop();\n"); };
                }
                // (and his car, while he is out of it -- at the lighthouse, till the spell is cast and he walks back to it: out of sight, and
                // in no one's way -- the race-track mode keeps it parked: one Raph at a time, the user, 2026-11-06)
                var car = townScenes.Drivers.FirstOrDefault(d => d.Driver.Name == "Raph").Actors is { } carActors && carActors.TryGetValue(scenes.StartScene, out var ci) ? ci : -1;
                if (car < 0) log.Add($"scene {scenes.StartScene}: Raph's car not found to put out of sight while he's out of it");
                var paulScript = Add(model, paul, $@"void comportement_0()
{{
    if (1 < chapter())
    {{
        suicide();
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    // (the start line's gate driven up to without gloves -- the race mode's ""driving gloves first!"": told he needs them, Q_GLOVES 1 -- once
    // Raph's deal is told: the gloves are for beating his time, the user, 2026-12-11: ""Raph tells Twinsen he'll only come if Twinsen beats
    // his time. Twinsen gets told he needs racing gloves, then Twinsen tries to find his racing gloves"")
    if ({Driving} == comportement_hero() && {startZone} == zone_obj(0) && 0 == var_game({GlovesSlot}) && {GlovesNeeded} > var_game({QGloves}) && 1 == var_game({RaphDealTold}))
    {{
        set_var_game({QGloves}, {GlovesNeeded});
    }}
    // (his lesson, the first time Twinsen drives up to him -- the user, 2026-12-14, ""When Twinsen is on Citadel 1 and is driving on the track
    // for the first time, let's have Mr. Paul explain racing to him"": asked, the engine stops the car -- RACEMOD.CPP drive_tips= -- and
    // says so; then the lesson, and the tips on the screen for a few seconds. Out of the car before it had
    // stopped: asked again the next time)
    if (0 == var_game({DriveTipsVar}) && {Driving} == comportement_hero() && {DriveTipsReach} > distance(0))
    {{
        set_var_game({DriveTipsVar}, {DriveTipsAsked});
    }}
    else if ({DriveTipsAsked} == var_game({DriveTipsVar}) && {Driving} != comportement_hero())
    {{
        set_var_game({DriveTipsVar}, 0);
    }}
    if ({DriveTipsLesson} == var_game({DriveTipsVar}))
    {{
        cinema_mode(1);
        message({CitadelLaterId(Say, CitadelLater.PaulLessonHello)});
        message({CitadelLaterId(Say, CitadelLater.PaulLessonHandbrake)});
        message({CitadelLaterId(Say, CitadelLater.PaulLessonTurbo)});
        message({CitadelLaterId(Say, CitadelLater.PaulLessonTrick)});
        message({CitadelLaterId(Say, CitadelLater.PaulLessonStart)});
        message_obj(0, {CitadelLaterId(Say, CitadelLater.TwinsenLessonThanks)});
        cinema_mode(0);
        set_var_game({DriveTipsVar}, {DriveTipsShown});
    }}
    // (no call over to say he's ready any more, Line.PaulTellMeFirst: the gloves on, the line times his lap -- RaceCarEngineFile, 2026-12-07)
    swif (1 == action())
    {{
        if (1500 > distance(0) && {Driving} != comportement_hero())
        {{
            // (before Raph's deal -- STORM_STEP under 2: no word of gloves, Raph out lapping; after it, no gloves yet: still none -- no
            // Twinsen's word that he's ready to beat Raph's time without them. The user, 2026-12-11)
            if ({StepGloves} > var_game({StormStep}))
            {{
                message({CitadelLaterId(Say, CitadelLater.PaulEarly)});
            }}
            else if (0 == var_game({GlovesSlot}))
            {{
                if (1 == var_game({RaphDealTold}))
                {{
                    message({Id(Line.PaulStillGloves)});
                }}
                else
                {{
                    message({Id(Line.PaulGloves)});
                }}
                if ({GlovesNeeded} > var_game({QGloves}) && 1 == var_game({RaphDealTold}))
                {{
                    set_var_game({QGloves}, {GlovesNeeded});
                }}
            }}
            else if (0 == var_game({TrialReady}) && 0 == var_game({BeatVar}))
            {{
                message_obj(0, {Id(Line.TwinsenTrialReady)});
                message({Id(Line.TrialGoodLuck)});
                set_var_game({TrialReady}, 1);
                set_var_game({RaphDealTold}, 1);
            }}
            else
            {{
                message({Id(Line.PaulReady)});
                set_var_game({RaphDealTold}, 1);
            }}
        }}
    }}
}}
");
                return scripts =>
                {
                    raphScript(scripts);
                    scripts.SetText(raphIndex, ScriptKind.Track, raphTrack);
                    zoeScript?.Invoke(scripts);
                    // (Twinsen's walk up to them, the cut scene's -- Zoe's life sets him on it)
                    if (zoeScript is not null && talkSpot >= 0)
                        scripts.SetText(0, ScriptKind.Track, scripts.GetText(0, ScriptKind.Track).TrimEnd() +
                            $"\n\nlabel({VictoryWalk});\nanim(1);\ngoto_point({talkSpot});\nanim(0);\nbeta({talkBeta});\n\nlabel({VictoryWalk + 1});\nstop();\n" +
                            // (not there in time -- the start line's post, his own car in the way: put there, as the prize at the town
                            // circuit's line does)
                            $"\nlabel({VictoryWalk + 2});\npos_point({talkSpot});\nbeta({talkBeta});\nanim(0);\n\nlabel({VictoryWalk + 3});\nstop();\n");
                    paulScript(scripts);
                    // (Raph's car, parked by the start line: in sight while he stands by Zoe after his time is beaten -- the lap of honour pulls
                    // up by it, the user, 2026-11-10: "Raph should be standing next to Zoe but Raph's car should be there next to him" -- and
                    // gone once he has run off to the lighthouse; it went the moment his time was beaten until then)
                    if (car > 0)
                        scripts.SetText(car, ScriptKind.Life, $@"void comportement_0()
{{
    if (2 > chapter())
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if (3 == var_game({KeeperPlot}))
    {{
        invisible(1);
        obj_col(0);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
}}
");
                };
            });
        else log.Add("Raph and Mr. Paul left out: no start scene, or the game's own Raph (scene 2) or Mr. Paul (scene 7) not found");

        // 5. the Esmers' landing, the morning after the spell (chapter 2: the game's landing cutscene, which waits for var 70, never runs -- the
        // morning has set it): one of them, by their ship (CitadelLanding), speaks to him as he comes near the first time -- the game's
        // greeting (384, retold: their thanks for the rain cleared) and the new track and the Cup (EsmersSpoke 1) -- and greets him after
        var alien = originals.Load(AliensScene).Actors.ElementAtOrDefault(Alien)?.Clone();
        if (alien is not null)
            Edit(Citadel.CitadelLanding.Scene, "an Esmer by their ship in the crook of the town circuit speaks to Twinsen the morning they land: the rain cleared, the new circuit and the Tavern put back, the Cup", model =>
            {
                Place(alien, model, Landing(model, town));
                var alienScript = Add(model, alien, $@"void comportement_0()
{{
    if (2 != chapter())
    {{
        suicide();
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if (0 == var_game({EsmersSpoke}) && 2500 > distance(0) && {Driving} != comportement_hero())
    {{
        set_var_game({EsmersSpoke}, 1);
        message({EsmerGreeting});
        message({Id(Line.EsmerTrack)});
        message({Say(ChapterLine.EsmerCup)});
    }}
    swif (1 == action())
    {{
        if (1000 > distance(0) && {Driving} != comportement_hero())
        {{
            message({AlienGreeting});
        }}
    }}
}}
");
                return alienScript;
            });

        // 6. the town circuit won: Mr. Paul's prize, once Twinsen is out of his car -- in whichever of the island's outside scenes that is: the
        // Cup's purse and the island winner's trophy, and the herald's word that Twinsen has won the island's race (no Cup to lead yet: 2026-11-18). (No racing licence since 2026-11-17:
        // it is the Desert race's prize -- the user, "Winning the Citadel race grants the right to participate in the Desert Island race for
        // the chance to race Emerald Moon and Zeelich"; RaceTrackStory.Desert, the race won.)
        // Not the ferry ticket since 2026-11-16 (the user: "Let's make Twinsen have to buy the ferry ticket instead of giving it to him for
        // winning the race, His race prize is the racing licence and the right to participate in the intergalactical racing"): the ferry
        // office sells it once the race is won (RaceTrackStory.Retired, scene 8's clerk, the game's 10 kashes). And the island winner's trophy
        // (the errands' slot, ErrandTrophy: shown to Flick at the Desert's line -- RaceTrackStory.Desert), and the magic slate if the herald's
        // wasn't taken before the race (the user, 2026-11-16: "Let's have Twinsen given the magic slate at the end of the Citadel 2 race if
        // he doesn't pick it up before. For winning Citadel 2 he gets an island winners trophy that he has to present to be allowed to enter
        // the desert race")
        // (2026-11-24: the prize is given at the town circuit's start line, by Mr. Paul and the herald, seen -- Twinsen walked up to them:
        // RaceTrackStory.Chapters PrizeAtLine. Here, everywhere else on the island, only his car noted; the prize spoken from nowhere only
        // with no start line to give it at)
        var prizeHere = townScenes.StartScene < 0;
        var paulColour = paul?.CoulObj ?? 4;
        for (var scene = RaceTrackIsland.Citadel.FirstScene; scene <= RaceTrackIsland.Citadel.LastScene; scene++)
        {
            if (!store.SceneExists(scene) || scene == townScenes.StartScene) continue;
            Edit(scene, prizeHere ? "Mr. Paul hands over his prize, the purse and the island winner's trophy, after a win on the town circuit; Twinsen driving here means he has his car" : "Twinsen driving here means he has his car (the town circuit's prize given at its start line)", model =>
            {
                var prize = RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2, paulColour);
                var given = prizeHere ? $@"
    if (1 == var_game({WonVar}) && {Driving} != comportement_hero())
    {{
        message({Id(Line.PaulTicket)});
        add_gold_pieces({Purse});
        message({Say(ChapterLine.PaulTrophy)});
        set_var_game({ErrandSlot}, {ErrandTrophy});
        found_object({ErrandSlot});
        if (0 == var_game({Slate}))
        {{
            message({Say(ChapterLine.HeraldSlate)});
            found_object({Slate});
            set_var_game({Slate}, 1);
        }}
        message({Say(ChapterLine.HeraldLeads)});
        set_var_game({WonVar}, 2);
    }}" : "";
                return Add(model, prize, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({Driving} == comportement_hero() && 0 == var_game({HasCar}))
    {{
        set_var_game({HasCar}, 1);
    }}
{given}
}}
");
            });
        }

        // 7. the ferry: not there in the storm, nor before the town circuit is won (the user, 2026-10-27: "Citadel island has a bug that lets
        // Twinsen take the ferry in the rain by selecting his ferry ticket from his inventory, let's add a fix so this doesn't happen, and
        // keep the ferry invisible until after the Citabau track is beaten") -- the ferry hidden, and the ticket shown to the ferryman or
        // used at the quay doing nothing, until then
        // The ladder from the Tralu's cave's ledge up to the town circuit's road (RaceTrackIsland.TwinLadders: in the fine weather's file
        // only, where the road was built over the ledge's way in): its zone on only in the fine weather -- the storm's file has no ladder
        // there, and its ledge runs on east under where the zone is (LBRA issue #12)
        // The Spider Cave's way out by the blue egg (scene 51, its door 0 into scene 47 -- towards the Tralu's caves): locked in the fine
        // weather, the island's CITABAU, open in the storm's, CITADEL (the user, 2026-11-17: "we need the exit to the Tralu caves blocked when
        // we enter from citabau.ile but accessible when we enter from citadel.ile Let's just add a locked door here similar in style to the ones
        // in the Tralu cave"): the Tralu caves' own padlocked gate (scene 2's actor 8, sprite 183) in its archway (the wall's column x 16, cells
        // z 34-35, the floor 1280), its screen clip moved with it, and the door's zone switched off while it stands
        var spiderGate = originals.SceneExists(TraluGateScene) ? originals.Load(TraluGateScene).Actors.ElementAtOrDefault(TraluGateActor)?.Clone() : null;
        if (spiderGate is not null)
            Edit(SpiderCaveScene, $"the Spider Cave's way out by the blue egg: the Tralu caves' padlocked gate across it in the fine weather", model =>
            {
                var door = model.Zones.FirstOrDefault(z => z.Type == 0 && z.Num == SpiderCaveOut && z.X0 == 8192);
                if (door is null) throw new NotTheGames("the Spider Cave's way out by the egg");
                door.Info[4] = SpiderGateSwitch;
                var gate = spiderGate.Clone();
                int dx = SpiderGateAt.X - gate.X, dy = SpiderGateAt.Y - gate.Y, dz = SpiderGateAt.Z - gate.Z;
                (gate.X, gate.Y, gate.Z) = SpiderGateAt;
                // (the clip rectangle is the iso projection's: x by (x - z) * 24 / 512, y by (x + z) * 12 / 512 - y * 15 / 256)
                int sx = (dx - dz) * 24 / 512, sy = (dx + dz) * 12 / 512 - dy * 15 / 256;
                gate.Info = new[] { gate.Info[0] + sx, gate.Info[1] + sy, gate.Info[2] + sx, gate.Info[3] + sy };
                gate.Life = new byte[] { 0 }; gate.Track = new byte[] { 0 };
                // (and the arch is wider than one gate: the plain barred one, sprite 124, beside it over the rest, z 36-37, its clip moved on)
                var bars = gate.Clone();
                bars.Z += 1024; bars.Sprite = TraluBarsSprite;
                int bsx = -1024 * 24 / 512, bsy = 1024 * 12 / 512;
                bars.Info = new[] { gate.Info[0] + bsx, gate.Info[1] + bsy, gate.Info[2] + bsx, gate.Info[3] + bsy };
                string Life(bool switches) => $@"void comportement_0()
{{
    if (1 == var_game({WeatherVar}))
    {{
{(switches ? $"        set_change_cube({SpiderGateSwitch}, 0);\n" : "")}    }}
    else
    {{
{(switches ? $"        set_change_cube({SpiderGateSwitch}, 1);\n" : "")}        invisible(1);
        suicide();
    }}
}}
";
                var addGate = Add(model, gate, Life(true));
                var addBars = Add(model, bars, Life(false));
                return scripts => { addGate(scripts); addBars(scripts); };
            });

        Edit(TraluLedgeScene, $"the ladder up from the Tralu's cave's ledge: its zone ({TraluLadderZone}) on in the fine weather only", model =>
            Add(model, RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2, 9), $@"void comportement_0()
{{
    if (1 == var_game({WeatherVar}))
    {{
        echelle({TraluLadderZone}, 1);
    }}
    else
    {{
        echelle({TraluLadderZone}, 0);
    }}
}}
"));

        Edit(FerryScene, "the ferry is there, and the ticket takes Twinsen aboard, only in the fine weather once the town circuit is won", _ => scripts =>
        {
            var hero = scripts.GetText(0, ScriptKind.Life);
            var board = System.Text.RegularExpressions.Regex.Match(hero, $@"if \(1 == var_game\({FerryTicket}\) && \(0 == l_track_obj\((\d+)\) \|\| 1 == use_inventory\({FerryTicket}\)\)\)");
            if (!board.Success) throw new NotTheGames("the ferry's boarding");
            var ferry = int.Parse(board.Groups[1].Value);
            var open = $"0 < var_game({WonVar}) && 1 == var_game({WeatherVar})";
            hero = Once(hero, $"if (1 == use_inventory({FerryTicket}))", $"if (1 == use_inventory({FerryTicket}) && {open})");
            hero = Once(hero, board.Value, $"if (1 == var_game({FerryTicket}) && (0 == l_track_obj({ferry}) || 1 == use_inventory({FerryTicket})) && {open})");
            scripts.SetText(0, ScriptKind.Life, hero);
            if (scripts.GetText(ferry, ScriptKind.Life).Contains("comportement_1")) throw new NotTheGames("the ferry's own script");
            scripts.SetText(ferry, ScriptKind.Life, $@"void comportement_0()
{{
    if ({open})
    {{
        invisible(0);
    }}
    else
    {{
        invisible(1);
    }}
}}
");
        });

        // 7b. the car ferry (RaceTrackStory.Ferry.cs): Twinsen drives aboard at Citadel's quay, the ticket shown to Mr. Paul from the car
        CarFerryCitadel(Edit, Add, Say);
        FerryEveryChapter(Edit, FerryScene, AltQuay);
        // (and the hovercraft the island draws at the mooring, seen from every cube about: the car ferry)
        log.AddRange(FerryDecor(gameDirectory));
        CitadelFerryAwayScenes(Edit, store);

        // (Twinsen's duvet on his bed, and his getting into bed: the trial of 2026-12-12 -- Citadel/HouseDuvet.cs)
        log.AddRange(Citadel.HouseDuvet.Install(gameDirectory));

        // 8. the new story's beats, chapters 1 and 2 (RaceTrackStory.Chapters.cs)
        var parts = new StoryParts(store, originals, storm, town, scenes, townScenes, log, Edit, Add, Say, Id);
        Chapters(parts);
        // 9. the island's easter eggs (RaceTrackStory.Eggs.Citadel.cs)
        CitadelEggs(parts, gameDirectory);
        // (and the bathroom window's: Zoe singing in the shower -- RaceTrackStory.Eggs.Bathroom.cs)
        BathroomPeekEgg(parts, gameDirectory);

        store.SaveMany(models.Select(m => new SceneChange(m.Key, m.Value, null)).ToList(), allowErrors: true);
        log.Add($"the race-track mode: Mr. Paul's gloves gate the storm track (variable {GlovesSlot}), Raph's time beaten sets {BeatVar}; the town circuit opens once {DayVar} is {Rested}, " +
                $"{RaceLaps} laps, a win sets {WonVar}; while {DayVar} is {Tired} everyone says text {Id(Line.Tired)}");
        log.Add($"Raph laps the storm track in his car until Twinsen comes to the start line on foot (variable {RaphHere}){(raphPark is null ? " -- no room for his car by the start line: it goes out of sight" : "")}; he tells his time (text {Id(Line.RaphTime)}) once Twinsen has a car (variable {HasCar}) and driving gloves; Mr. Paul puts Twinsen out of his car on the start line without them");
        return (log, new RaceTrackService.StoryInfo(Id(Line.Tired), TownArrow, RaphTime: Id(Line.RaphTime), RaphPark: raphPark, VictoryStop: victoryStop, RaphYell: Id(Line.RaphYell), RaphEntity: raph?.Entity ?? -1,
            TiredKeep: TiredKeep(Say), RaphBusy: CitadelLaterId(Say, CitadelLater.RaphBusy)));
    }
}
