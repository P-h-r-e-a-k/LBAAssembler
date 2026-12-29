using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Chapter 1's evening on Citadel Island, from Raph's time beaten to bed (the user's fix list of 2026-11-06, items 1 and 10-16, 21 -- one
// flow, no teleports in it: docs/LBRA_WALKTHROUGH.md chapter 1, 10-12):
//   - the storm track (RaceTrackStory.Apply step 4): Zoe watches the practice by the start line from the moment she leaves home (the
//     yard's Zoe walks off up the path, YardZoeLeaves); Raph's time beaten, he gets out of his car -- the car out of sight while he is out
//     of it: one Raph at a time -- and walks over to her; Twinsen has to talk to him: "I'm off to the lighthouse", and he runs off down the
//     road; Zoe takes Twinsen's arm (the game's behaviour of the two of them walking together, 5) and they walk there, slowly, together.
//     The yard on the way (scene 49) no longer puts them back at its north edge (the game's own walk to the lighthouse came in there).
//   - the lighthouse (Chapters.cs Lighthouse, and here): the spell as it was, then no change of scene -- Twinsen and Zoe are left on its
//     top together, each their own again; Raph walks off down the hill towards the storm track (back to his car there: its line), the Weather
//     Wizard goes home to his tent his own way (a flash, as he came), and on a later visit neither is there. Going down, Zoe asks Twinsen
//     if he's coming home: "Yes, let's go home" -- arm in arm again, down and home together; "I'll come home soon" -- she goes on ahead.
//   - the Tavern's doorstep: Tim's lights over the sea, "I'm going home" -- and he goes, along the road and out of sight, not to come back
//     that night.
//   - home (Citadel/CitadelNightHouse: the house at night, scene NightHouse -- the day's house sends Twinsen there while he is tired):
//     Zoe is there either way (come in with him, or waiting); his bed, from any of its three open sides (the day's house's bed zone was
//     beside the bed, out in the room: the user couldn't sleep, 2026-11-06): "What a day!", into bed, Zoe's goodnight, his, the candle
//     out -- the dark -- and the morning in the day's house (Morning), in whatever he wore to bed: the spell's cutscene no longer
//     dresses him in his everyday clothes after taking his body (body(1), the game's own way after a cutscene: his tunic once he has it).
//   - the alien with his two dogs by the Tavern is the game's for after the rain: there from chapter 2, not from the spell on (the game
//     moved on to chapter 2 at the spell, the story at the morning).
internal static partial class RaceTrackStory
{
    // Q_EVENING: 1 Zoe has left the lighthouse's top (her question answered), 2 Tim has gone home from the Tavern's doorstep (in that order:
    // Twinsen comes down from the top first). Game variable 58: a spare one (RaceTrackStory.Eggs.cs's list) -- no script, race file or engine
    // code uses it (235-237 are the videos seen, PLAYACF.CPP)
    public const int QEvening = 58, ZoeLeftTop = 1, TimGoneHome = 2;
    public const int NightHouse = Citadel.CitadelNightHouse.Scene;
    // (the bathroom's and the kitchen's ways out: into the day's house, and into the night's while he is tired -- their zones' switches)
    private const int RoomOutDay = 11, RoomOutNight = 12;
    // DayVar away from Tired while one of the evening's own lines is said: the race-track mode's tired= says its line in place of anyone's
    // while Twinsen is tired (Tim's lights over the sea are said so too)
    private const int TiredAside = 4;
    // a per-visit flag of a scene's own (var_cube): Zoe beside Twinsen on the lighthouse's top / come home with him
    private const int Once5 = 44;
    // the game's walk of the two of them in the yard: its scene start put them on the path from the storm track (its point 15)
    private const int YardWalkIn = 15;

    private enum EveningLine
    {
        ZoeWatching, ZoeWatchingReady, FlickReady, FlickWon, ZoeComingHome, YesHome, HomeSoon, ZoeAhead, WizardHome, ZoeAtHome, ZoeGoodnight,
        TwinsenGoodnight,
        // (home from the Tralu's bar: the secret chamber -- RaceTrackStory.SecretChamber, 2026-11-08)
        ZoeCaught, TwinsenExcuse, ZoeStoreroom, ZoeScold, TwinsenOw, ZoeScoldMore, ZoeBed, DoorLocked,
        // (the chamber made over and the spanking redone, 2026-11-09)
        Landslide, ZoeNotInCharge, TwinsenYesMaam, ZoeNoMoreBars, TwinsenPromise,
        // (the chamber's lower room as a store, 2026-11-09: LBA1's catamaran)
        Boat,
        // (chapter 2: the replies to Luc's round on him once the wheel is fitted -- Twinsen's after the spanking, and Zoe's; at the end of
        // the bank's lines so that no other text's number moves, 2026-11-09)
        TwinsenLemonade, ZoeNoDrink,
        // (the Tralu in his bar the evening after the lighthouse: his moan, before he too tells Twinsen to go home -- 2026-11-09)
        TraluEvening,
        // (the bar's celebration the evening after the lighthouse: the regulars cheer Twinsen's win, Luc brings him a drink -- 2026-11-10)
        PatCheer, FabCheer, BunnyCheer, TwinsenJustOne, LucServes, TwinsenCheers,
        // (Zoe, the car left abandoned in another of the island's scenes: she has had it brought home -- 2026-11-11, LBRA issue #17)
        ZoeCarHome,
        // (the pharmacy's customer, her umbrella back -- RaceTrackStory.Chapters.cs PharmacyCustomer, 2026-11-11)
        CustomerThanks, CustomerTip,
        // (Zoe as companion's hints, chapter 2 -- RaceTrackStory.Companion.cs, 2026-11-11)
        ZoeHintWheel, ZoeHintRace, ZoeHintFerry,
        // (the spanking's third round, for the driving gloves left in the car and stolen -- RaceTrackStory.SecretChamber, 2026-11-16)
        ZoeGloves,
        // (up from the chamber, sent to wash and to bed; and the next morning in his pyjamas at the front door -- RaceTrackStory.Pyjamas,
        // 2026-11-17)
        ZoeTeeth, TwinsenDressFirst,
        // (Flick at the storm track's start line after the lighthouse: a lap session started and stopped -- RaceTrackStory.Chapters' storm
        // marshal, RACEMOD.CPP lap_session=, 2026-11-20)
        FlickSessionOn, FlickSessionOff,
        // (Action at a bed of his house while dressed: pyjamas first -- RaceTrackStory.Pyjamas, the user, 2026-12-20: "We should force
        // Twinsen to always change into pyjamas before he gets into bed")
        TwinsenPyjamasFirst,
    }
    private static readonly string[][] EveningLines =
    {
        new[]
        {
            // (no gloves in it: said before he's been told he needs them -- the user, 2026-11-30)
            "Raph's been lapping since breakfast, rain or no rain. Go on, Twinsen, show him how it's done!",
            "Raph enchaîne les tours depuis le petit déjeuner, pluie ou pas. Vas-y, Twinsen, montre-lui comment on fait !",
            "Raph dreht seit dem Frühstück seine Runden, Regen hin oder her. Los, Twinsen, zeig ihm, wie man fährt!",
            "Raph lleva dando vueltas desde el desayuno, llueva o no. ¡Venga, Twinsen, enséñale cómo se hace!",
            "Raph gira in pista dalla colazione, pioggia o non pioggia. Dai, Twinsen, fagli vedere come si fa!",
            "O Raph anda às voltas desde o pequeno-almoço, com chuva ou sem ela. Vá lá, Twinsen, mostra-lhe como se faz!",
        },
        new[]
        {
            "Gloves on? Then go and beat his time! I'll be watching from right here.",
            "Tu as tes gants ? Alors va battre son temps ! Je regarde d'ici.",
            "Handschuhe an? Dann los, schlag seine Zeit! Ich schaue von hier aus zu.",
            "¿Ya tienes los guantes? ¡Pues ve a batir su tiempo! Yo miro desde aquí.",
            "Hai i guanti? Allora va' a battere il suo tempo! Io guardo da qui.",
            "Já tens as luvas? Então vai bater o tempo dele! Eu fico a ver daqui.",
        },
        new[]
        {
            "Gloves on, I see. Drive up to the line whenever you're ready, and I'll drop the flag for you.",
            "Tu as tes gants, je vois. Avance jusqu'à la ligne quand tu veux, et j'abaisserai le drapeau pour toi.",
            "Handschuhe an, wie ich sehe. Fahr an die Linie, wenn du so weit bist, und ich senke die Flagge für dich.",
            "Ya llevas los guantes, ya veo. Acércate a la línea cuando quieras y bajaré la bandera para ti.",
            "Vedo che hai i guanti. Porta la macchina sulla linea quando vuoi, e abbasserò la bandiera per te.",
            "Já tens as luvas, estou a ver. Avança até à linha quando quiseres, e eu baixo a bandeira para ti.",
        },
        new[]
        {
            "Raph's lap record, beaten in the pouring rain! I'll chalk your time on my plinth, before the rain washes it off.",
            "Le record de Raph, battu sous une pluie battante ! J'écris ton temps à la craie sur mon socle, avant que la pluie ne l'efface.",
            "Raphs Rundenrekord, geschlagen im strömenden Regen! Ich schreibe deine Zeit mit Kreide auf meinen Sockel, bevor der Regen sie wegwäscht.",
            "¡El récord de vuelta de Raph, batido bajo un aguacero! Apuntaré tu tiempo con tiza en mi pedestal, antes de que la lluvia lo borre.",
            "Il record sul giro di Raph, battuto sotto la pioggia battente! Scrivo il tuo tempo col gesso sul mio piedistallo, prima che la pioggia lo cancelli.",
            "O recorde de volta do Raph, batido debaixo de chuva torrencial! Vou escrever o teu tempo a giz no meu pedestal, antes que a chuva o apague.",
        },
        new[]
        {
            "Are you coming home, Twinsen?",
            "Tu rentres à la maison, Twinsen ?",
            "Kommst du mit nach Hause, Twinsen?",
            "¿Vienes a casa, Twinsen?",
            "Vieni a casa, Twinsen?",
            "Vens para casa, Twinsen?",
        },
        new[] { "Yes, let's go home.", "Oui, rentrons.", "Ja, gehen wir nach Hause.", "Sí, vamos a casa.", "Sì, andiamo a casa.", "Sim, vamos para casa." },
        new[] { "I'll come home soon.", "Je rentre bientôt.", "Ich komme bald nach.", "Iré a casa pronto.", "Torno a casa presto.", "Vou para casa daqui a pouco." },
        new[]
        {
            "Don't stay up here too long, then. I'll light the candle by the bed for you.",
            "Ne reste pas trop longtemps là-haut, alors. J'allumerai la bougie près du lit pour toi.",
            "Bleib nicht zu lange hier oben. Ich zünde dir die Kerze am Bett an.",
            "Entonces no te quedes aquí arriba mucho rato. Te encenderé la vela junto a la cama.",
            "Allora non restare quassù troppo a lungo. Ti accendo la candela accanto al letto.",
            "Então não fiques aqui em cima muito tempo. Acendo-te a vela ao pé da cama.",
        },
        new[]
        {
            "And now, home to my tent. Mind the puddles on your way down, Twinsen!",
            "Et maintenant, je rentre sous ma tente. Attention aux flaques en descendant, Twinsen !",
            "Und nun nach Hause in mein Zelt. Pass beim Hinuntergehen auf die Pfützen auf, Twinsen!",
            "Y ahora, a casa, a mi tienda. ¡Cuidado con los charcos al bajar, Twinsen!",
            "E ora, a casa nella mia tenda. Attento alle pozzanghere scendendo, Twinsen!",
            "E agora, para casa, para a minha tenda. Cuidado com as poças ao descer, Twinsen!",
        },
        new[]
        {
            "Bed, Twinsen. The Wizard said by morning, and morning comes quicker when you're asleep.",
            "Au lit, Twinsen. Le Mage a dit demain matin, et le matin arrive plus vite quand on dort.",
            "Ab ins Bett, Twinsen. Der Magier hat gesagt, bis morgen früh, und der Morgen kommt schneller, wenn man schläft.",
            "A la cama, Twinsen. El Mago dijo que por la mañana, y la mañana llega antes cuando duermes.",
            "A letto, Twinsen. Il Mago ha detto domattina, e la mattina arriva prima quando si dorme.",
            "Para a cama, Twinsen. O Mago disse de manhã, e a manhã chega mais depressa quando se dorme.",
        },
        new[]
        {
            "Goodnight, Twinsen. Don't forget the candle.",
            "Bonne nuit, Twinsen. N'oublie pas la bougie.",
            "Gute Nacht, Twinsen. Vergiss die Kerze nicht.",
            "Buenas noches, Twinsen. No te olvides de la vela.",
            "Buonanotte, Twinsen. Non dimenticare la candela.",
            "Boa noite, Twinsen. Não te esqueças da vela.",
        },
        new[] { "Goodnight, Zoe.", "Bonne nuit, Zoé.", "Gute Nacht, Zoe.", "Buenas noches, Zoe.", "Buonanotte, Zoe.", "Boa noite, Zoe." },
        new[]
        {
            "Twinsen! And where have you been till now? You smell of the Tralu's ale -- with drink banned on the whole island!",
            "Twinsen ! Et où étais-tu passé jusqu'à maintenant ? Tu sens la bière du Tralu -- alors que l'alcool est interdit sur toute l'île !",
            "Twinsen! Und wo warst du bis jetzt? Du riechst nach dem Bier des Tralu -- wo doch auf der ganzen Insel Alkohol verboten ist!",
            "¡Twinsen! ¿Y dónde has estado hasta ahora? Hueles a la cerveza del Tralu... ¡con la bebida prohibida en toda la isla!",
            "Twinsen! E dove sei stato fino adesso? Puzzi della birra del Tralu... con l'alcol vietato su tutta l'isola!",
            "Twinsen! E onde é que estiveste até agora? Cheiras à cerveja do Tralu... com a bebida proibida na ilha inteira!",
        },
        new[]
        {
            "I only had the one, Zoe... the regulars insisted.",
            "Je n'en ai bu qu'une, Zoé... les habitués ont insisté.",
            "Ich hatte nur eins, Zoe... die Stammgäste haben darauf bestanden.",
            "Solo me tomé una, Zoe... los habituales insistieron.",
            "Ne ho bevuta solo una, Zoe... i clienti abituali hanno insistito.",
            "Só bebi uma, Zoe... os habituais insistiram.",
        },
        new[]
        {
            "The storeroom. Now. You and I are going to have a little talk downstairs.",
            "Le débarras. Tout de suite. Toi et moi, on va avoir une petite discussion en bas.",
            "In die Abstellkammer. Sofort. Wir beide unterhalten uns jetzt mal unten.",
            "Al trastero. Ahora. Tú y yo vamos a tener una charlita ahí abajo.",
            "Nel ripostiglio. Subito. Io e te facciamo due chiacchiere di sotto.",
            "Para a arrecadação. Já. Tu e eu vamos ter uma conversinha lá em baixo.",
        },
        new[]
        {
            "Racing all day without so much as asking me -- and then off drinking, while your pregnant wife sits up waiting for you!",
            "À faire la course toute la journée sans même me demander -- et ensuite à boire, pendant que ta femme enceinte t'attend !",
            "Den ganzen Tag Rennen fahren, ohne mich auch nur zu fragen -- und dann noch trinken gehen, während deine schwangere Frau auf dich wartet!",
            "Todo el día de carreras sin ni siquiera preguntarme... ¡y luego a beber, mientras tu mujer embarazada te espera despierta!",
            "Tutto il giorno a correre senza nemmeno chiedermelo... e poi a bere, mentre tua moglie incinta ti aspetta sveglia!",
            "O dia inteiro a correr sem sequer me perguntar... e depois a beber, enquanto a tua mulher grávida fica à tua espera!",
        },
        new[] { "Ow! Ow! Zoe, I'm sorry!", "Aïe ! Aïe ! Zoé, je suis désolé !", "Au! Au! Zoe, es tut mir leid!", "¡Ay! ¡Ay! ¡Zoe, lo siento!", "Ahi! Ahi! Zoe, mi dispiace!", "Ai! Ai! Zoe, desculpa!" },
        new[]
        {
            "And that's for the ale. Don't you ever worry me like that again, Twinsen.",
            "Et ça, c'est pour la bière. Ne me refais jamais une peur pareille, Twinsen.",
            "Und das ist für das Bier. Mach mir nie wieder solche Sorgen, Twinsen.",
            "Y esto por la cerveza. No vuelvas a preocuparme así nunca más, Twinsen.",
            "E questo è per la birra. Non farmi mai più preoccupare così, Twinsen.",
            "E isto é pela cerveja. Nunca mais me preocupes assim, Twinsen.",
        },
        new[]
        {
            "Now upstairs, and straight to bed. The front door's locked for the night.",
            "Maintenant, en haut, et au lit tout de suite. La porte d'entrée est fermée pour la nuit.",
            "Und jetzt nach oben und sofort ins Bett. Die Haustür ist für heute Nacht abgeschlossen.",
            "Ahora arriba, y derechito a la cama. La puerta de casa está cerrada por esta noche.",
            "Adesso di sopra, e dritto a letto. La porta di casa è chiusa per stanotte.",
            "Agora lá para cima, e direitinho para a cama. A porta da rua está trancada esta noite.",
        },
        new[]
        {
            "Zoe's locked the front door. I'd better go to bed.",
            "Zoé a fermé la porte d'entrée à clé. Je ferais mieux d'aller me coucher.",
            "Zoe hat die Haustür abgeschlossen. Ich gehe wohl besser ins Bett.",
            "Zoe ha cerrado la puerta con llave. Será mejor que me vaya a la cama.",
            "Zoe ha chiuso a chiave la porta di casa. Farei meglio ad andare a letto.",
            "A Zoe trancou a porta da rua. É melhor ir para a cama.",
        },
        // (the chamber made over, 2026-11-09: LBA1's old way out, filled with rock)
        new[]
        {
            "This exit is no longer usable: there's been a landslide.",
            "Cette sortie n'est plus utilisable : il y a eu un éboulement.",
            "Dieser Ausgang ist nicht mehr benutzbar: Es hat einen Erdrutsch gegeben.",
            "Esta salida ya no se puede usar: ha habido un derrumbe.",
            "Quest'uscita non è più utilizzabile: c'è stata una frana.",
            "Esta saída já não pode ser usada: houve um desabamento.",
        },
        // (the spanking redone, 2026-11-09: Zoe tells him off between the slaps -- the user: "Just because you once saved the world, doesn't
        // mean you can do whatever you want, you're not in charge in this house" / "Yes Ma'am, sorry Zoe")
        new[]
        {
            "Just because you once saved the world doesn't mean you can do whatever you want. You're not in charge in this house!",
            "Ce n'est pas parce que tu as sauvé le monde une fois que tu peux faire tout ce que tu veux. Ce n'est pas toi qui commandes dans cette maison !",
            "Nur weil du einmal die Welt gerettet hast, heißt das nicht, dass du tun kannst, was du willst. In diesem Haus hast du nicht das Sagen!",
            "Que hayas salvado el mundo una vez no significa que puedas hacer lo que quieras. ¡En esta casa no mandas tú!",
            "Solo perché una volta hai salvato il mondo non vuol dire che puoi fare quello che vuoi. In questa casa non comandi tu!",
            "Lá por teres salvado o mundo uma vez, não quer dizer que possas fazer o que te apetece. Nesta casa não és tu quem manda!",
        },
        new[]
        {
            "Yes, Ma'am. Sorry, Zoe.",
            "Oui, Madame. Pardon, Zoé.",
            "Ja, Ma'am. Entschuldige, Zoe.",
            "Sí, señora. Perdón, Zoe.",
            "Sì, signora. Scusa, Zoe.",
            "Sim, minha senhora. Desculpa, Zoe.",
        },
        new[]
        {
            "And no more sneaking off to bars while I'm carrying your child. Understood?",
            "Et plus question de filer en douce dans les bars pendant que je porte ton enfant. Compris ?",
            "Und kein Herumschleichen mehr in Bars, während ich dein Kind trage. Verstanden?",
            "Y nada de escaparte a los bares mientras llevo a tu hijo. ¿Entendido?",
            "E basta sgattaiolare nei bar mentre porto in grembo tuo figlio. Capito?",
            "E nada de fugires para os bares enquanto trago o teu filho na barriga. Entendido?",
        },
        new[]
        {
            "Understood. I promise, Zoe.",
            "Compris. Je te le promets, Zoé.",
            "Verstanden. Ich verspreche es, Zoe.",
            "Entendido. Te lo prometo, Zoe.",
            "Capito. Te lo prometto, Zoe.",
            "Entendido. Prometo, Zoe.",
        },
        // (the chamber's lower room, 2026-11-09: Twinsen at LBA1's catamaran -- the user: "This boat took me around the world, but since the
        // cave collapse I'm unable to use it, but fond memories")
        new[]
        {
            "This boat took me around the world... but since the cave collapsed I can't take her out any more. Fond memories, though.",
            "Ce bateau m'a fait faire le tour du monde... mais depuis l'éboulement de la grotte, je ne peux plus le sortir. Que de bons souvenirs, quand même.",
            "Mit diesem Boot bin ich um die ganze Welt gesegelt... aber seit dem Einsturz der Höhle kann ich es nicht mehr hinausbringen. Schöne Erinnerungen trotzdem.",
            "Este barco me llevó a dar la vuelta al mundo... pero desde el derrumbe de la cueva ya no puedo sacarlo. Aun así, qué buenos recuerdos.",
            "Questa barca mi ha portato in giro per il mondo... ma da quando la grotta è crollata non posso più tirarla fuori. Che bei ricordi, però.",
            "Este barco levou-me à volta do mundo... mas desde que a gruta desabou já não o posso tirar daqui. Mas que boas recordações.",
        },
        new[]
        {
            "Er, not for me thanks, Luc. Just a lemonade.",
            "Euh, pas pour moi, merci Luc. Juste une limonade.",
            "Äh, für mich nicht, danke, Luc. Nur eine Limonade.",
            "Eh, para mí no, gracias, Luc. Solo una limonada.",
            "Ehm, non per me, grazie Luc. Solo una limonata.",
            "Hã, para mim não, obrigado, Luc. Só uma limonada.",
        },
        new[]
        {
            "No drinking for me at the moment, Luc. I'm pregnant!",
            "Pas d'alcool pour moi en ce moment, Luc. Je suis enceinte !",
            "Für mich gerade keinen Alkohol, Luc. Ich bin schwanger!",
            "Nada de alcohol para mí por ahora, Luc. ¡Estoy embarazada!",
            "Niente alcol per me in questo periodo, Luc. Sono incinta!",
            "Nada de álcool para mim por agora, Luc. Estou grávida!",
        },
        new[]
        {
            "Grrrr... YOU again. A hundred years in these caves, and tonight the whole island is in my back room: drums, singing, toasts to some race. A Tralu can't even hear his own ale go down.",
            "Grrrr... ENCORE toi. Cent ans dans ces grottes, et ce soir toute l'île est dans mon arrière-salle : des tambours, des chansons, des toasts à je ne sais quelle course. Un Tralu n'entend même plus sa bière descendre.",
            "Grrrr... DU schon wieder. Hundert Jahre in diesen Höhlen, und heute Abend ist die ganze Insel in meinem Hinterzimmer: Trommeln, Gesang, Trinksprüche auf irgendein Rennen. Ein Tralu hört nicht mal mehr sein eigenes Bier hinunterlaufen.",
            "Grrrr... TÚ otra vez. Cien años en estas cuevas, y esta noche toda la isla está en mi trastienda: tambores, canciones, brindis por no sé qué carrera. Un Tralu ya ni oye bajar su propia cerveza.",
            "Grrrr... ANCORA tu. Cent'anni in queste grotte, e stasera tutta l'isola è nel mio retrobottega: tamburi, canti, brindisi a chissà quale gara. Un Tralu non sente nemmeno più scendere la sua birra.",
            "Grrrr... TU outra vez. Cem anos nestas grutas, e esta noite a ilha inteira está na minha sala dos fundos: tambores, cantorias, brindes a uma corrida qualquer. Um Tralu já nem ouve a própria cerveja a descer.",
        },
        new[]
        {
            "Hey, it's Twinsen! The kid beat Raph's time in the storm -- and Raph's still talking about it!",
            "Hé, c'est Twinsen ! Le petit a battu le temps de Raph sous l'orage -- et Raph n'en revient toujours pas !",
            "He, das ist Twinsen! Der Kleine hat Raphs Zeit im Sturm geschlagen -- und Raph redet immer noch davon!",
            "¡Eh, es Twinsen! El chaval batió el tiempo de Raph en plena tormenta... ¡y Raph todavía no se lo cree!",
            "Ehi, è Twinsen! Il ragazzo ha battuto il tempo di Raph sotto la tempesta -- e Raph ne sta ancora parlando!",
            "Ei, é o Twinsen! O miúdo bateu o tempo do Raph no meio da tempestade -- e o Raph ainda não se calou com isso!",
        },
        new[]
        {
            "A drink for the champion! Luc, his first one's on us!",
            "Un verre pour le champion ! Luc, sa première tournée est pour nous !",
            "Ein Drink für den Champion! Luc, sein erstes geht auf uns!",
            "¡Una copa para el campeón! Luc, ¡la primera la pagamos nosotros!",
            "Da bere per il campione! Luc, il suo primo lo offriamo noi!",
            "Uma bebida para o campeão! Luc, a primeira é por nossa conta!",
        },
        new[]
        {
            "To Twinsen! [hic!] ...and to the drums!",
            "À Twinsen ! [hic !] ...et aux tambours !",
            "Auf Twinsen! [hicks!] ...und auf die Trommeln!",
            "¡Por Twinsen! [¡hip!] ...¡y por los tambores!",
            "A Twinsen! [hic!] ...e ai tamburi!",
            "Ao Twinsen! [hic!] ...e aos tambores!",
        },
        new[]
        {
            "Well... just the one, then. Zoe will be waiting.",
            "Bon... juste un, alors. Zoé m'attend.",
            "Na gut... nur einen. Zoe wartet sicher schon.",
            "Bueno... solo uno, entonces. Zoe me estará esperando.",
            "Va bene... solo uno, allora. Zoe mi starà aspettando.",
            "Pronto... só um, então. A Zoe deve estar à minha espera.",
        },
        new[]
        {
            "Here you are, champion: the house's finest. And not a word to the mayor!",
            "Et voilà, champion : ce que la maison a de meilleur. Et pas un mot au maire !",
            "Bitte schön, Champion: das Beste vom Haus. Und kein Wort zum Bürgermeister!",
            "Aquí tienes, campeón: lo mejor de la casa. ¡Y ni una palabra al alcalde!",
            "Ecco qua, campione: il meglio della casa. E non una parola al sindaco!",
            "Aqui tens, campeão: o melhor da casa. E nem uma palavra ao presidente da câmara!",
        },
        new[]
        {
            "Cheers, everyone!",
            "Santé, tout le monde !",
            "Prost, alle zusammen!",
            "¡Salud a todos!",
            "Salute a tutti!",
            "Saúde, pessoal!",
        },
        new[]
        {
            "By the way, I found your car abandoned on the other side of the island. I've had it brought back to the house: it's under the carport.",
            "Au fait, j'ai trouvé ta voiture abandonnée de l'autre côté de l'île. Je l'ai fait ramener à la maison : elle est sous l'abri.",
            "Übrigens, ich hab dein Auto verlassen auf der anderen Seite der Insel gefunden. Ich hab's zum Haus zurückbringen lassen: Es steht unterm Carport.",
            "Por cierto, encontré tu coche abandonado al otro lado de la isla. Lo he hecho traer de vuelta a casa: está bajo el cobertizo.",
            "A proposito, ho trovato la tua macchina abbandonata dall'altra parte dell'isola. L'ho fatta riportare a casa: è sotto la tettoia.",
            "A propósito, encontrei o teu carro abandonado do outro lado da ilha. Mandei-o trazer de volta para casa: está debaixo do telheiro.",
        },
        new[]
        {
            "My umbrella! You caught him! Thank you, young man. I promised you something useful, and a promise is a promise.",
            "Mon parapluie ! Vous l'avez attrapé ! Merci, jeune homme. Je vous avais promis quelque chose d'utile, et chose promise, chose due.",
            "Mein Regenschirm! Sie haben ihn erwischt! Danke, junger Mann. Ich habe Ihnen etwas Nützliches versprochen, und versprochen ist versprochen.",
            "¡Mi paraguas! ¡Lo ha atrapado! Gracias, joven. Le prometí algo útil, y lo prometido es deuda.",
            "Il mio ombrello! L'ha preso! Grazie, giovanotto. Le avevo promesso qualcosa di utile, e ogni promessa è debito.",
            "O meu guarda-chuva! Apanhou-o! Obrigada, meu jovem. Prometi-lhe uma coisa útil, e promessa é dívida.",
        },
        new[]
        {
            "If you add two vials of gallic acid to your vehicle, it'll help it go at rocket speed!",
            "Si vous ajoutez deux fioles d'acide gallique à votre véhicule, il ira à la vitesse d'une fusée !",
            "Wenn Sie Ihrem Fahrzeug zwei Fläschchen Gallussäure geben, fährt es so schnell wie eine Rakete!",
            "¡Si le añade dos frascos de ácido gálico a su vehículo, irá a la velocidad de un cohete!",
            "Se aggiunge due fiale di acido gallico al suo veicolo, andrà alla velocità di un razzo!",
            "Se juntar dois frascos de ácido gálico ao seu veículo, ele vai à velocidade de um foguetão!",
        },
        new[]
        {
            "Luc's barrel car is a wheel short. Felix the fisherman, by the harbour's scrap heap, might have a tyre.",
            "La voiture-tonneau de Luc n'a plus qu'une roue arrière. Felix le pêcheur, près du tas de ferraille du port, aura peut-être un pneu.",
            "Lucs Fasswagen fehlt ein Rad. Felix, der Fischer am Schrotthaufen im Hafen, hat vielleicht einen Reifen.",
            "Al coche-barril de Luc le falta una rueda. Felix, el pescador de la chatarra del puerto, quizá tenga un neumático.",
            "Alla macchina-botte di Luc manca una ruota. Felix il pescatore, al mucchio di rottami del porto, forse ha uno pneumatico.",
            "Ao carro-barril do Luc falta uma roda. O pescador Felix, na sucata do porto, talvez tenha um pneu.",
        },
        new[]
        {
            "The town circuit's open, Twinsen. Let's go and win that race!",
            "Le circuit de la ville est ouvert, Twinsen. Allons gagner cette course !",
            "Die Stadtstrecke ist offen, Twinsen. Gewinnen wir das Rennen!",
            "El circuito de la ciudad está abierto, Twinsen. ¡Vamos a ganar esa carrera!",
            "Il circuito della città è aperto, Twinsen. Andiamo a vincere quella corsa!",
            "O circuito da cidade está aberto, Twinsen. Vamos ganhar essa corrida!",
        },
        new[]
        {
            "We've won here! Now a ticket from the ferry office, and the ferry from the harbour takes us to the desert.",
            "On a gagné ici ! Maintenant un billet au bureau du ferry, et le ferry du port nous emmène au désert.",
            "Hier haben wir gewonnen! Jetzt eine Fahrkarte aus dem Fährbüro, und die Fähre bringt uns vom Hafen in die Wüste.",
            "¡Aquí hemos ganado! Ahora un billete en la oficina del ferry, y el ferry del puerto nos lleva al desierto.",
            "Qui abbiamo vinto! Ora un biglietto all'ufficio del traghetto, e il traghetto dal porto ci porta al deserto.",
            "Aqui ganhámos! Agora um bilhete no escritório do ferry, e o ferry do porto leva-nos até ao deserto.",
        },
        new[]
        {
            "And these are for your driving gloves! How many times have I told you not to leave them in the car? And now they've been stolen!",
            "Et ça, c'est pour tes gants de pilote ! Combien de fois je t'ai dit de ne pas les laisser dans la voiture ? Et maintenant, on te les a volés !",
            "Und die hier sind für deine Fahrhandschuhe! Wie oft habe ich dir gesagt, du sollst sie nicht im Auto liegen lassen? Und jetzt sind sie gestohlen!",
            "¡Y estos son por tus guantes de conducir! ¿Cuántas veces te he dicho que no los dejes en el coche? ¡Y ahora te los han robado!",
            "E queste sono per i tuoi guanti da pilota! Quante volte ti ho detto di non lasciarli in macchina? E adesso te li hanno rubati!",
            "E estas são pelas tuas luvas de condução! Quantas vezes te disse para não as deixares no carro? E agora roubaram-tas!",
        },
        new[]
        {
            "Bathroom, now. Brush your teeth, then straight to bed!",
            "À la salle de bain, tout de suite. Brosse-toi les dents, et ensuite droit au lit !",
            "Ab ins Badezimmer. Zähne putzen, und dann sofort ins Bett!",
            "Al baño, ya. ¡Lávate los dientes y directo a la cama!",
            "In bagno, subito. Lavati i denti, e poi dritto a letto!",
            "Para a casa de banho, já. Lava os dentes e depois direto para a cama!",
        },
        new[]
        {
            // (his clothes, not the racing suit: the first morning the suit is still in the museum -- the user's words, 2026-11-20)
            "I can't go out in my pyjamas, that'd be inappropriate and undignified, I should probably get changed first. My clothes should be on the chair by the bed.",
            "Je ne peux pas sortir en pyjama, ce serait inconvenant et indigne, je devrais d'abord me changer. Mes vêtements doivent être sur la chaise près du lit.",
            "Im Schlafanzug kann ich nicht rausgehen, das wäre unangebracht und würdelos, ich sollte mich erst umziehen. Meine Sachen müssten auf dem Stuhl neben dem Bett liegen.",
            "No puedo salir en pijama, sería inapropiado e indigno, debería cambiarme primero. Mi ropa debería estar en la silla junto a la cama.",
            "Non posso uscire in pigiama, sarebbe inappropriato e poco dignitoso, dovrei prima cambiarmi. I miei vestiti dovrebbero essere sulla sedia accanto al letto.",
            "Não posso sair de pijama, seria inapropriado e indigno, devia mudar de roupa primeiro. A minha roupa deve estar na cadeira ao lado da cama.",
        },
        new[]
        {
            "Some practice laps? Off you go, I'll time every lap from the line. Come and tell me when you've had enough.",
            "Quelques tours d'entraînement ? Vas-y, je chronomètre chaque tour depuis la ligne. Viens me dire quand tu en as assez.",
            "Ein paar Trainingsrunden? Los geht's, ich stoppe jede Runde ab der Linie. Sag mir Bescheid, wenn du genug hast.",
            "¿Unas vueltas de práctica? Adelante, cronometraré cada vuelta desde la línea. Avísame cuando hayas tenido bastante.",
            "Qualche giro di prova? Vai pure, cronometro ogni giro dalla linea. Vieni a dirmelo quando ne hai abbastanza.",
            "Umas voltas de treino? Vai lá, eu cronometro cada volta a partir da linha. Vem dizer-me quando tiveres tido o suficiente.",
        },
        new[]
        {
            "That's the session over. Come back any time you want a few more laps timed.",
            "La séance est terminée. Reviens quand tu veux pour faire chronométrer quelques tours de plus.",
            "Die Sitzung ist vorbei. Komm jederzeit wieder, wenn du noch ein paar Runden gestoppt haben willst.",
            "Se acabó la sesión. Vuelve cuando quieras que te cronometre unas cuantas vueltas más.",
            "La sessione è finita. Torna quando vuoi per farti cronometrare qualche altro giro.",
            "A sessão terminou. Volta quando quiseres que te cronometre mais umas voltas.",
        },
        new[]
        {
            "Not in my clothes. My pyjamas are on the chair by the bed, I'll change first.",
            "Pas tout habillé. Mon pyjama est sur la chaise près du lit, je vais d'abord me changer.",
            "Nicht in meinen Sachen. Mein Schlafanzug liegt auf dem Stuhl neben dem Bett, ich ziehe mich erst um.",
            "Vestido no. Mi pijama está en la silla junto a la cama, primero me cambio.",
            "Non vestito così. Il mio pigiama è sulla sedia accanto al letto, prima mi cambio.",
            "Assim vestido, não. O meu pijama está na cadeira ao lado da cama, vou mudar de roupa primeiro.",
        },
    };
    // (after the chapters' lines in Citadel Island's texts)
    private static int EveningId(Func<ChapterLine, int> say, EveningLine line) => say(ChapterLine.ZoeSmiling) + ChapterLines.Length + (int)line;
    // (the lines the race-track mode's tired= says as they are while Twinsen is tired, not as the go-home line: RACEMOD.CPP)
    private static int[] TiredKeep(Func<ChapterLine, int> say) => new[] { EveningLine.TraluEvening, EveningLine.PatCheer, EveningLine.FabCheer, EveningLine.BunnyCheer,
        EveningLine.LucServes, EveningLine.FlickSessionOn, EveningLine.FlickSessionOff }.Select(l => EveningId(say, l)).Concat(HuntKeep()).ToArray();

    // A line said as the one saying it would, while Twinsen is tired (not the tired line in its place)
    private static string Aside(string said) => $@"set_var_game({DayVar}, {TiredAside});
            {said}
            set_var_game({DayVar}, {Tired});";

    // Points along a track's road from the place on it nearest (x, z) -- island cells -- the way along it whose end comes nearer (toX, toZ),
    // every `step` cells, up to `count`, on the road (its height), inside the scene's cube; its raised deck, bridges and jumps end them.
    // Scene-local track points (none when there's no road there).
    private static List<SceneTrackPoint> AlongRoad(RaceTrackReport report, SceneModel model, double x, double z, double toX, double toZ, double step, int count)
    {
        (int R, int K, double D) best = (-1, -1, double.MaxValue);
        for (var r = 0; r < report.Roads.Count; r++)
            for (var k = 0; k < report.Roads[r].X.Length; k++)
            {
                var d = (report.Roads[r].X[k] - x) * (report.Roads[r].X[k] - x) + (report.Roads[r].Z[k] - z) * (report.Roads[r].Z[k] - z);
                if (d < best.D) best = (r, k, d);
            }
        if (best.R < 0) return new();
        var road = report.Roads[best.R];
        bool Flagged(bool[] flags, int k) => k < flags.Length && flags[k];
        List<(double X, double Z, double Y)> Walk(int dir)
        {
            var points = new List<(double X, double Z, double Y)>();
            int n = road.X.Length, k = best.K;
            double gone = 0, next = step;
            for (var guard = 0; guard < n && points.Count < count; guard++)
            {
                var j = k + dir;
                if (j < 0 || j >= n) { if (!road.Closed) break; j = (j + n) % n; }
                gone += Math.Sqrt((road.X[j] - road.X[k]) * (road.X[j] - road.X[k]) + (road.Z[j] - road.Z[k]) * (road.Z[j] - road.Z[k]));
                k = j;
                if (Flagged(road.Deck, k) || Flagged(road.Bridge, k) || Flagged(road.Jump, k) || Flagged(road.Gap, k) || Flagged(road.Void, k)) break;
                if (road.X[k] < model.CubeX * 64 + 1 || road.X[k] > model.CubeX * 64 + 63 || road.Z[k] < model.CubeY * 64 + 1 || road.Z[k] > model.CubeY * 64 + 63) break;
                if (gone >= next) { points.Add((road.X[k], road.Z[k], k < road.H.Length ? road.H[k] : 0)); next += step; }
            }
            return points;
        }
        double Far(List<(double X, double Z, double Y)> p) => p.Count == 0 ? double.MaxValue : (p[^1].X - toX) * (p[^1].X - toX) + (p[^1].Z - toZ) * (p[^1].Z - toZ);
        var ahead = Walk(1); var back = Walk(-1);
        var way = Far(ahead) <= Far(back) ? ahead : back;
        return way.Select(p => new SceneTrackPoint(RaceTrackScenes.CubeLocal(p.X, model.CubeX), (int)Math.Round(p.Y), RaceTrackScenes.CubeLocal(p.Z, model.CubeY))).ToList();
    }

    // The way off the road at (x, z) -- island cells: a unit step from the road's point nearest it towards it ((1, 0) with no road)
    private static (double X, double Z) AwayFromRoad(RaceTrackReport report, double x, double z)
    {
        (double X, double Z, double D) best = (x, z, double.MaxValue);
        foreach (var road in report.Roads)
            for (var k = 0; k < road.X.Length; k++)
            {
                var d = (road.X[k] - x) * (road.X[k] - x) + (road.Z[k] - z) * (road.Z[k] - z);
                if (d < best.D) best = (road.X[k], road.Z[k], d);
            }
        var len = Math.Sqrt(best.D);
        return best.D == double.MaxValue || len < 1e-6 ? (1, 0) : ((x - best.X) / len, (z - best.Z) / len);
    }

    // (Raph's run off to the lighthouse begins round behind Zoe: this many cells out past her, away from the road, then this many on past
    // her along the two of them -- clear of her, and of Twinsen and his car on the road's side of them)
    private const double RaphRoundZoe = 1.2, RaphPastZoe = 2.5;

    // Raph's labels by the storm track's start line (his track there is the story's own): out of his car and over to Zoe, off to the
    // lighthouse, gone
    private const int RaphOutLabel = 10, RaphRunsLabel = 20, RaphGoneLabel = 21;
    // (... and on his break beside his parked car: his label, and how far he stands from the car's middle, cells -- clear of it, and his
    // walk from there over to Zoe once his time is beaten clear of its front)
    private const int RaphRestLabel = 12;
    private const double RaphRestOut = 2.0;
    // the lighthouse's door, in island cells (scene 46's cube: 7, 10) -- where Raph runs off to, and Tim doesn't
    private static readonly (double X, double Z) LighthouseCells = (7 * 64 + 16600 / 512.0, 10 * 64 + 11150 / 512.0);

    private static void Evening(StoryParts p)
    {
        AliensAfterRain(p);
        YardWayIn(p);
        LighthouseEvening(p);
        NightHouseStory(p);
    }

    // ---- the alien with his two dogs (scene 42) -------------------------------------------------------------------------------------
    // The game's Esmer who walks two dogs by the Tavern (scene 42's actors of entities 30 and 32: he and his dogs) is there from Raph freed
    // on (var 51 at 3) -- in the game the spell came next and moved the game on to chapter 2, the rain gone; the story's Raph is won over
    // at the race, and the rain stays the night (the user, 2026-11-06: "After the lighthouse scene, while it is still raining, he is
    // already there with his two dogs"). Now from chapter 2 on (as before, not chapter 4).
    private const int DogWalker = 30, Dog = 32;
    private static void AliensAfterRain(StoryParts p) => p.Edit(AliensScene, "the alien with his two dogs by the Tavern once the rain has cleared (chapter 2), not from Raph won over in the storm", model => scripts =>
    {
        const string gate = "4 == chapter() || 3 > var_game(51)";
        var n = 0;
        for (var i = 1; i < model.Actors.Count; i++)
        {
            if (model.Actors[i].Entity is not (DogWalker or Dog)) continue;
            var life = scripts.GetText(i, ScriptKind.Life);
            if (!life.Contains(gate)) continue;
            scripts.SetText(i, ScriptKind.Life, Once(life, gate, "4 == chapter() || 2 > chapter()"));
            n++;
        }
        if (n == 0) throw new NotTheGames("the alien and his dogs");
    });

    // ---- the yard on the way to the lighthouse (scene 49) -----------------------------------------------------------------------------
    // The game's walk of Twinsen and Zoe to the lighthouse came into the yard by a cut, put on the path down from the storm track (its
    // point 15) -- the story's two come down that path themselves, where they please: they are left where they come in (the game's
    // short walk on, and its way out west to the lighthouse, as they were).
    private static void YardWayIn(StoryParts p) => p.Edit(CarScene, "Twinsen and Zoe walking to the lighthouse come into the yard where they walk in, not put on its path", _ => scripts =>
    {
        var hero = scripts.GetText(0, ScriptKind.Life);
        hero = Loose(hero, $"set_camera(2, 1);\npos_point({YardWalkIn});", "set_camera(2, 1);");
        scripts.SetText(0, ScriptKind.Life, hero);
    });

    // ---- the lighthouse (scene 46): after the spell ------------------------------------------------------------------------------------
    // (Zoe on the top: beside Twinsen at its point 5, on the walkway round the lamp room; the lamp room's door, where the way down is --
    // Twinsen faces it, east, to go down (LighthouseClimb); Raph's way off down the hill from the door, towards the storm track: out of the
    // door's recess onto the ledge, along it and down past the bend in the path, where he is out of sight)
    // (the two of them a step out from the lamp room's wall once the spell's done -- the user, 2026-12-01: "Raph tends to get stuck walking
    // into Twinsen and Zoe and has to be teleported to the door, let's fix this so it's clean". The door's recess opens off the walkway at
    // its edge, z 10869, between x 13250 and the wall (its scenario zones 63, DoorFront, and 62, LampDoor, the way down); the game's point
    // 5 -- where the spell's one body of the two of them stood, and Twinsen with it after -- is 140 from the door, Zoe was in the recess's
    // mouth, and the walkway's 860 deep: Raph walking in along the wall ran into them and stood till his 250 frames were up, then went.
    // Now the spell's one body stands out on the walkway, TwinsenZoeOnTop, and parts there -- Twinsen at TwinsenOnTop, Zoe at ZoeOnTop --
    // so the lane along the wall to the recess is clear: probed headless 2026-12-02, the walkway at x 12850..13650 from z 10869 on, the
    // recess down to z 10677 from x 13250, nothing but a drop below z 10400)
    private static readonly (int X, int Y, int Z) ZoeOnTop = (12975, 7629, 10900), TwinsenOnTop = (12975, 7628, 11192), TwinsenZoeOnTop = (12975, 7628, 11046),
        LampRoomDoor = (13470, 7629, 10990), ZoeDoorAim = (13550, 7629, 10600);
    private static readonly (int X, int Y, int Z)[] RaphDownHill = { (17800, 2950, 11250), (18300, 2500, 12500), (17550, 1700, 13850), (16400, 1500, 13950) };
    // (Raph's way in from point 8, along the walkway's wall and into the recess, in two gentle legs -- he turns slowly as he walks, and
    // a sharp corner swung him out across the walkway through where Twinsen stands (headless, 2026-12-02): west along the wall's end,
    // then aimed deep into the recess (each point is reached 500 short of it), so he comes down along the wall and is gone as he steps
    // into the door's own zone, LampDoor)
    private static readonly (int X, int Y, int Z)[] RaphToDoor = { (13550, 7629, 11980), (13600, 7629, 10000) };
    private const int TwinsenAndZoeBody = 12, TwinsenAndZoeEntity = 116;
    // (Twinsen's own, Zoe's and Raph's labels and behaviours there: new)
    internal const int RaphHome = 170, RaphHomeDone = 171, RaphGoes = 2, WizardGoes = 5, WizardGone = 12, WizardHomeLabel = 11;
    // (Raph on the top for the spell: put there in its fade -- Chapters.cs Lighthouse -- at the walkway's point 8, east of Twinsen and Zoe,
    // facing them; after it he goes in at the lamp room's door, gone once there or after some 5 seconds, a scene variable counting his
    // frames as Zoe's does. The user, 2026-11-10: "Raph doesn't seem to be present at the top of the lighthouse during this scene, but he
    // still appears to speak" -- he spoke from the door at its foot, the camera down there for his line)
    internal const int RaphOnTop = 172, RaphTopPoint = 8;
    private const int RaphLeaving = 47;
    // (Zoe's question asked of her own once the Wizard and Raph have gone -- some 5 seconds after the spell, a scene variable counting her
    // frames -- Twinsen held still till then: the user, 2026-11-10, "After the wizard and Raph have gone, let's have Zoe automatically
    // talk to Twinsen and ask him the question of if he's coming home or not before giving the player control again")
    private const int ZoeWaits = 45, ZoeAsksAfter = 240;   // (a scene variable holds 255 at most)
    private const int ZoeDown = 190, ZoeGoneDown = 191;
    // (her way down ahead of him, certain to end: F13, the user's game, 2026-11-08 -- Twinsen in the doorway, she walked into him and
    // stood wedged there for good, and with her the way down; the user: "we just need to make sure she reaches the door and correctly
    // suicides". So she's seen as she goes -- she was already invisible there -- walks through him (no object collision), and is gone
    // after some 5 seconds whatever happens: a scene variable counting her frames)
    private const int ZoeLeaving = 46;
    private static void LighthouseEvening(StoryParts p)
    {
        var zoe = Copy(p.Originals, OpeningScene, Zoe);
        if (zoe is null) { p.Log.Add("the lighthouse's evening left out: no Zoe (scene 0's actor 4)"); return; }
        p.Edit(LighthouseScene, "after the spell: Twinsen and Zoe on the top together, Raph down the hill, the Wizard home; going down, Zoe's \"coming home?\"", model =>
        {
            var first = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(LampRoomDoor.X, LampRoomDoor.Y, LampRoomDoor.Z));
            foreach (var (x, y, z) in RaphDownHill) model.TrackPoints.Add(new SceneTrackPoint(x, y, z));
            int door = first, downHill = first + 1;
            var raphWay = model.TrackPoints.Count;
            foreach (var (x, y, z) in RaphToDoor) model.TrackPoints.Add(new SceneTrackPoint(x, y, z));
            var twinsenTop = SceneOps.AddTrackPoint(model, new SceneTrackPoint(TwinsenOnTop.X, TwinsenOnTop.Y, TwinsenOnTop.Z));
            // (the spell's one body of the two of them, out on the walkway between where they part)
            if (model.Actors.Count <= TwinsenAndZoeBody || model.Actors[TwinsenAndZoeBody].Entity != TwinsenAndZoeEntity) throw new NotTheGames("the lighthouse top's Twinsen and Zoe (actor 12)");
            (model.Actors[TwinsenAndZoeBody].X, model.Actors[TwinsenAndZoeBody].Z) = (TwinsenZoeOnTop.X, TwinsenZoeOnTop.Z);
            // (Raph and Zoe gone the moment they step into the door's zone: an actor tests the scene's zones only with the game's
            // CHECK_ZONE flag, 1 << 2, which neither had -- Raph stood a second and a half at the door, till his frames were up)
            model.Actors[LighthouseKeeper].Flags |= 1u << 2;
            // (Zoe ahead of him: turned to the door and walking into it a moment -- she stands nearer it than goto_point's 500, which
            // had her there at once and gone on the spot)
            var toDoor = RaceTrackMath.Turn(Math.Atan2(ZoeDoorAim.X - ZoeOnTop.X, ZoeDoorAim.Z - ZoeOnTop.Z));
            (zoe.X, zoe.Y, zoe.Z) = ZoeOnTop;
            zoe.Flags |= 1u << 2;
            zoe.Beta = 0;
            var zoeIndex = model.Actors.Count;
            int ask = EveningId(p.Say, EveningLine.ZoeComingHome), yes = EveningId(p.Say, EveningLine.YesHome), soon = EveningId(p.Say, EveningLine.HomeSoon),
                ahead = EveningId(p.Say, EveningLine.ZoeAhead);
            // (her question: from her own script when Twinsen talks to her, from the climb's helper when he goes to go down -- "Yes" and they
            // are arm in arm, her own body gone into theirs, and home at once: the night's house (NightHouseStory: in by its front door, each
            // their own again, she beside him) -- the walk home arm in arm went at her pace, the user, 2026-12-21, from a friend's play: "If
            // Twinsen chooses "Let's go home" when Zoe asks him at the top of the lighthouse let's teleport them both back to inside the night
            // house instead of forcing them to walk as Twinsen with Zoe walks slowly"; "soon" and she goes down ahead of him)
            string Question(bool self, string down) => $@"set_var_game({DayVar}, {TiredAside});
            add_choice({yes});
            add_choice({soon});
            ask_choice_obj({zoeIndex}, {ask});
            set_var_game({QEvening}, {ZoeLeftTop});
            if ({yes} == choice())
            {{
                set_var_game({DayVar}, {Tired});
                comportement_hero({TwinsenAndZoe});
                change_cube({NightHouse});
                {(self ? "invisible(1);\n                suicide();" : $"set_comportement_obj({zoeIndex}, comportement_4);")}
            }}
            else
            {{
                message_obj({zoeIndex}, {ahead});
                message_obj({zoeIndex}, {CitadelLaterId(p.Say, CitadelLater.ZoeStraightHome)});
                set_var_game({DayVar}, {Tired});
                {(self ? $"set_track(label_{ZoeDown});\n                set_comportement(comportement_3);" : $"set_track_obj({zoeIndex}, label_{ZoeDown});\n                set_comportement_obj({zoeIndex}, comportement_3);")}
            }}";
            // (her own Action's "Yes": down together at once, as the helper takes Twinsen down -- its index known once the scripts are read)
            string ZoeLife(string down) => $@"void comportement_0()
{{
    if (2 > chapter() && 3 == var_game({KeeperPlot}))
    {{
        body(18);
        invisible(1);
        set_comportement(comportement_1);
    }}
    else if (2 > chapter() && {Tired} == var_game({DayVar}) && 0 == var_game({QEvening}))
    {{
        body(18);
        set_comportement(comportement_2);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if (1 == var_cube({Once5}))
    {{
        invisible(0);
        set_comportement(comportement_5);
    }}
}}

void comportement_2()
{{
    swif (1 == action())
    {{
        if (900 > distance(0) && {Driving} != comportement_hero() && {TwinsenAndZoe} != comportement_hero() && 0 == var_game({QEvening}) && {LampDoor} != zone_obj(0) && {DoorFront} != zone_obj(0))
        {{
            {Question(true, down)}
        }}
    }}
}}

void comportement_3()
{{
    invisible(0);
    obj_col(0);
    add_var_cube({ZoeLeaving}, 1);
    if ({ZoeGoneDown} == l_track() || {LampDoor} == zone() || 250 < var_cube({ZoeLeaving}))
    {{
        invisible(1);
        suicide();
    }}
}}

void comportement_4()
{{
    invisible(1);
    suicide();
}}

void comportement_5()
{{
    add_var_cube({ZoeWaits}, 1);
    if ({ZoeAsksAfter} < var_cube({ZoeWaits}))
    {{
        set_comportement(comportement_2);
        set_dir_obj(0, MOVE_MANUAL);
        if (0 == var_game({QEvening}))
        {{
            {Question(true, down)}
        }}
    }}
}}
";
            var zoeLife = p.Add(model, zoe, ZoeLife(""));
            return scripts =>
            {
                zoeLife(scripts);
                scripts.SetText(zoeIndex, ScriptKind.Track, $@"label(0);
anim(88);
stop();

label({ZoeDown});
anim(89);
beta({toDoor});
wait_nb_dizieme(14);

label({ZoeGoneDown});
stop();
");
                // the spell's end (Chapters.cs Lighthouse: Twinsen himself again on the top, the ways out open): the two of them in one body
                // there (actor 12) each their own again -- Zoe beside him -- Raph off down the hill, the Wizard home
                var hero = scripts.GetText(0, ScriptKind.Life);
                // (Twinsen put out on the walkway with the spell's one body of them, not at the game's point 5 by the door)
                hero = Loose(hero, "invisible(0);\npos_point(5);", $"invisible(0);\npos_point({twinsenTop});");
                hero = Loose(hero, "set_change_cube(1, 1);", $@"set_change_cube(1, 1);
        kill_obj(12);
        set_var_cube({Once5}, 1);
        set_track_obj({LighthouseKeeper}, label_{RaphHome});
        set_comportement_obj({LighthouseKeeper}, comportement_{RaphGoes});
        set_comportement_obj({LighthouseWizard}, comportement_{WizardGoes});");
                scripts.SetText(0, ScriptKind.Life, hero);
                // Raph (actor 5): at the door only while the spell is to come (on a later visit he's gone back to his car); after it, off down
                // the hill, out of sight past the bend
                var raph = scripts.GetText(LighthouseKeeper, ScriptKind.Life);
                if (!raph.Contains("if (3 > var_game(56))")) throw new NotTheGames("the lighthouse's Raph");
                raph = Loose(raph, "if (3 > var_game(56))", "if (3 != var_game(56))");
                scripts.SetText(LighthouseKeeper, ScriptKind.Life, raph.TrimEnd() + $@"

void comportement_{RaphGoes}()
{{
    obj_col(0);
    add_var_cube({RaphLeaving}, 1);
    if ({RaphHomeDone} == l_track() || {LampDoor} == zone() || 250 < var_cube({RaphLeaving}))
    {{
        invisible(1);
        suicide();
    }}
}}
");
                scripts.SetText(LighthouseKeeper, ScriptKind.Track, scripts.GetText(LighthouseKeeper, ScriptKind.Track).TrimEnd() + $@"

label({RaphOnTop});
pos_point({RaphTopPoint});
beta(3072);
anim(0);
stop();

label({RaphHome});
anim(1);
goto_point({raphWay});
goto_point({raphWay + 1});

label({RaphHomeDone});
stop();
");
                // (Raph up on the top with them for the spell's lines, put there in its fade -- RaphOnTop: his track's label is there now)
                scripts.SetText(0, ScriptKind.Life, Loose(scripts.GetText(0, ScriptKind.Life), "body_obj(12, 0);", $"body_obj(12, 0);\n        set_track_obj({LighthouseKeeper}, label_{RaphOnTop});"));
                // the Wizard (actor 4): there for the spell only, not after it in the storm; after it, his word and home in a flash
                var wizard = scripts.GetText(LighthouseWizard, ScriptKind.Life);
                wizard = Loose(wizard, "else if (2 > chapter() && 2 < var_game(56))", "else if (2 > chapter() && 3 == var_game(56))");
                scripts.SetText(LighthouseWizard, ScriptKind.Life, wizard.TrimEnd() + $@"

void comportement_{WizardGoes}()
{{
    {Aside($"message({EveningId(p.Say, EveningLine.WizardHome)});")}
    set_track(label_{WizardHomeLabel});
    set_comportement(comportement_{WizardGoes + 1});
}}

void comportement_{WizardGoes + 1}()
{{
    if ({WizardGone} == l_track())
    {{
        eclair(7);
        invisible(1);
        suicide();
    }}
}}
");
                scripts.SetText(LighthouseWizard, ScriptKind.Track, scripts.GetText(LighthouseWizard, ScriptKind.Track).TrimEnd() + $@"

label({WizardHomeLabel});
anim(266);
wait_anim();
anim(0);

label({WizardGone});
stop();
");
                // the climb's helper (LighthouseClimb): Twinsen going down from the top, Zoe there -- her question first
                var helper = Enumerable.Range(1, scripts.ActorCount - 1).FirstOrDefault(i => scripts.GetText(i, ScriptKind.Life).Contains($"set_track_obj(0, label_{Down});"));
                if (helper <= 0) throw new NotTheGames("the climb's helper");
                // (walked down: the cut-scene bars, off again as he is down -- the climb helper's comportement_2; the user, 2026-11-18)
                scripts.SetText(zoeIndex, ScriptKind.Life, ZoeLife($"set_dir_obj(0, NO_MOVE);\n                cinema_mode(1);\n                set_track_obj(0, label_{Down});\n                set_comportement_obj({helper}, comportement_2);"));
                var down = $"set_dir_obj(0, NO_MOVE);\n            cinema_mode(1);\n            set_track_obj(0, label_{Down});\n            set_comportement(comportement_2);";
                var text = scripts.GetText(helper, ScriptKind.Life);
                // (every way down from the top goes through the climb's comportement_3: there, the night after the spell, Zoe's question
                // first -- "Yes" and down together, "soon" and Twinsen stays: back to waiting, his walk into the door counted again only once
                // he's stepped out of it)
                text = Loose(text, $"void comportement_3()\n{{\nset_dir_obj(0, NO_MOVE);\ncinema_mode(1);\nset_track_obj(0, label_{Down});\nset_comportement(comportement_2);\n}}",
                    $@"void comportement_3()
{{
    if (2 > chapter() && {Tired} == var_game({DayVar}) && 0 == var_game({QEvening}))
    {{
        set_var_cube({TopAway}, 0);
        set_comportement(comportement_1);
        {Question(false, down)}
    }}
    else
    {{
        {down}
    }}
}}");
                scripts.SetText(helper, ScriptKind.Life, text);
            };
        });
    }

    // ---- home at night (scene NightHouse; scene 0) -----------------------------------------------------------------------------------------
    // The day's house sends Twinsen to the night's while he is tired (whichever way he comes in: the front door, the attic's stairs, a game
    // loaded there). The night's: Twinsen come in with Zoe arm in arm is himself again and she beside him by the door; or she is waiting by
    // the dining room's chairs. His bed (zone 5 round its three open sides: the left, the foot, the right below the bedside table -- and on
    // it, should he jump up): "What a day!", he walks round to its west side, turns the duvet down, gets in and draws it up over him, all of
    // it seen (Citadel/HouseDuvet.GetIn.cs, the user, 2026-12-29: "remove the black totally and fully animate everything"); Zoe's
    // goodnight and his, the candle out (the screen goes black), and it is the night (DayVar Night): the day's house, his bed, the
    // morning (Morning). His body stays what it was.
    private static readonly (int X, int Y, int Z) ZoeWaiting = (10240, 2048, 3584), ZoeByTheDoor = (12032, 768, 9728);
    // the bed's three open sides, a cell and a half deep (round the bed's cells x 9-11, z 1-4: x 7.5-12 and z 1-6.5; the right side only
    // below the bedside table, z 2 on, to x 13.5), on the upper floor (layer 7, 2048) up to standing on the bed (3072) and a little over
    internal static readonly (int X0, int X1, int Z0, int Z1)[] BedSides = { (3840, 6143, 512, 3327), (6144, 6911, 1024, 3327) };
    internal const int BedY0 = 2048, BedY1 = 3839;
    // (each side a zone of its own: the way he walks to its west side -- BedZone the west, these the foot and the east. The day's house's
    // are BedZone all three)
    private const int BedFootZone = 96, BedEastZone = 97;
    // (his way there: from the east side round the foot, from the foot, from beside it; stood facing the bed; then getting in and lying
    // down -- the whole duvet his, the couple's before Zoe, beside her)
    private const int FromEast = 200, FromFoot = 201, ToBedside = 202, AtBedside = 203, IntoBed = 204, IntoBedOurs = 205, IntoBedBeside = 206;
    private const int LainDown = 207, Goodnight = 208, CandleOut = 209;
    private static readonly (int X, int Z) BedFootEast = (6600, 3000), BedFootWest = (4150, 2900);
    // Zoe in the bed with him (the user, 2026-12-16: "now we have the duvet looking good for Twinsen we shoudl do the other variants" --
    // those of 2026-12-11: home on his own and sober, Zoe is in bed already and he gets in beside her; home with her, or sent to bed
    // after the spanking, he gets in and she comes to bed after him). The bed's duvet is the couple's then, a half each
    // (Citadel/HouseDuvet.Couple.cs): the bed made, or hers over her as she lies; each turns their own down, gets in and draws it up.
    // The scene's variable ZoeInBedCube: 1 she is in bed as he comes home, 2 she has come to bed after him, 0 not yet.
    private const int ZoeInBedCube = 52;
    // (hers: asleep in bed as he comes in. Or -- the user, 2026-12-29, of the screen black while she was put in the bed: "fully animate
    // everything" -- up to bed herself: home with him, up the stairs a moment after they are in; after the spanking, behind him from the lift;
    // into the bathroom, out in her nightdress, and she waits by the bed's foot till he is in it; then round to her side and in)
    private const int ZoeLying = 41, ZoeUpstairs = 42, ZoeWalksUp = 43, ZoeJoined = 44;
    private const int ZoeFromLift = 48, ZoeWalksOver = 49, ZoeChanging = 50, ZoeBackOut = 51, ZoeByTheBed = 52, ZoeRound = 53, ZoeAtHerSide = 54, ZoeGetsIn = 55, ZoePastFoot = 56;
    // (her way: from the front door up the stairs and along to the bedroom; to the bathroom's door; back out and to the bed's foot; round to
    // her side -- each a scene point, walked to within ZoeNear)
    private static readonly (int X, int Y, int Z)[] ZoeUpWay = { (11264, 768, 8600), (11264, 2048, 5600), (9984, 2048, 4400), (7936, 2048, 3584), (4300, 2048, 3300) };
    private static readonly (int X, int Z)[] ZoeBathWay = { (3584, 1800), (3584, 700) }, ZoeBackWay = { (3584, 1800), (4300, 3050), (6700, 3100), (7300, 2900) }, ZoeSideWay = { (6700, 2300) };
    // (her own speed back first: the lift's, ZoeLiftRise, is how fast she turns too -- a fifth of a turn in ten seconds, she walked past the
    // steps)
    // (up from the chamber: from the lift down the storeroom's two steps -- his way, BathWay, her own points -- to the bathroom's door)
    private static readonly (int X, int Z)[] ZoeLiftWay = { (5640, 8100), (5640, 7300), (5640, 5990), (5640, 4490) };
    private const int WalkNear = 200, StandNear = 60, ZoeChangeSeconds = 2, ZoeWaitSeconds = 1;
    // The race file's lines: those ways walked right up to each point, not to 500 short of it (RACEMOD.CPP exact_point=)
    internal static string BedWalkLines => $"exact_point={NightHouse} {WalkNear} {string.Join(" ", new[] { BedFootEast, BedFootWest }.Concat(ZoeUpWay.Select(w => (w.X, w.Z))).Concat(ZoeLiftWay).Concat(ZoeBathWay).Concat(ZoeBackWay).Concat(ZoeSideWay).Distinct().Select(w => $"{w.Item1} {w.Item2}"))}\n"
        + $"exact_point={NightHouse} {StandNear} {Citadel.HouseDuvet.ClimbStand(false).X} {Citadel.HouseDuvet.ClimbStand(false).Z} {Citadel.HouseDuvet.ClimbStand(true).X} {Citadel.HouseDuvet.ClimbStand(true).Z}\n";
    // (hers at the goodnights: she puts the candle out -- leaning over to it, her half of the duvet left where it lies, the flame out as
    // she leans, lying back down -- the user, 2026-12-19: "let's have Zoe sleep on the side of the bed with the candle and extinguish it
    // herself"; 2026-12-20: "She also shouldn't lift the duvet back to blow out the candle, instead let's give her an animation where she
    // leans over to blow it out".
    // Lying, the bedside table is at her side now: Citadel/HouseDuvet.Couple.cs ZoeBed)
    private const int ZoeCandle = 45, ZoeCandleOut = 46, ZoeCandleDone = 47;
    // (how long she sits up, the flame out, before she lies down again: tenths of a second)
    private const int ZoeCandleSit = 8;
    // (his goodnight said lying down: his talking animation the sleeping one for it -- the game's own, 28, back after; a hero who talks
    // plays it, and he stood up out of bed to answer Zoe's "Don't forget the candle": the user, 2026-11-13)
    private const int TalkAnim = 28;
    // (the front door's scenario zone, round its door, and a per-visit flag: Zoe's locked door said once each time he comes to it)
    private const int FrontDoorTry = 71, Once6 = 45;
    // the candle's flame on the bedside table (Citadel/CitadelNightHouse's candle: cell 12, layer 12, z 1 -- its wick's top), flickering
    // between the props' two flames a tenth of a second at a time, and out at the goodnights (the user, 2026-11-07: "make sure the
    // candle is actually lit")
    private static readonly (int X, int Y, int Z) Wick = (12 * 512 + 276, 12 * 256 + 220, 1 * 512 + 236);
    // the back room's flickering candle flame (scene 1's actor 6, one of its three alike on candles of bricks: body 28, its flicker's
    // animation), put on the bedside candle's wick in place of the props' flame -- as it stands on its own candle there: at its top brick's
    // corner, (16, 144, -16) from it (scene 1: the candle's bricks at cell 1, layers 7-8, z 4; the flame at (528, 2192, 2032)), its model
    // reaching to the wick; the bedside candle the same bricks at cell 12, layers 11-12, z 1
    private const int BackRoom = 1, BackRoomCandle = 6;
    private static readonly (int X, int Y, int Z) BackFlameAt = (12 * 512 + 16, 12 * 256 + 144, 1 * 512 - 16);
    // (a duvet's life in the bed's scenes: the whole one gone while Zoe is home for the night -- the chapter before the landing, the
    // day Tired in the night's house, Night in the day's: the night with her and its morning -- the couple's halves while she isn't.
    // Looked at as the scene starts, once: the morning's end is the landing's chapter, the bed as it was)
    internal static string CoupleGone(bool halves, int day) => $@"void comportement_0()
{{
    if ({(halves ? $"1 < chapter() || {day} != var_game({DayVar})" : $"2 > chapter() && {day} == var_game({DayVar})")})
    {{
        suicide();
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
}}
";
    private static void NightHouseStory(StoryParts p)
    {
        if (!p.Store.SceneExists(NightHouse)) { p.Log.Add($"home at night left out: no scene {NightHouse} (Citadel/CitadelNightHouse)"); return; }
        var zoe = Copy(p.Originals, OpeningScene, Zoe);
        if (zoe is null) { p.Log.Add("home at night left out: no Zoe (scene 0's actor 4)"); return; }
        p.Edit(OpeningScene, $"the day's house sends Twinsen to the night's (scene {NightHouse}) while he is tired", _ => scripts =>
        {
            var hero = scripts.GetText(0, ScriptKind.Life);
            hero = Loose(hero, "void comportement_0()\n{", $@"void comportement_0()
{{
    if ({Tired} == var_game({DayVar}))
    {{
        change_cube({NightHouse});
    }}
    else");
            scripts.SetText(0, ScriptKind.Life, hero);
        });
        // the bathroom and the kitchen out into the night's house while Twinsen is tired (the user, 2026-11-17: "Let's add the kitchen and
        // bathroom doors into the night house now please" -- CitadelNightHouse keeps their doors): each room's way out a second time, into
        // the night's house at the same place, switched on by the room as it starts while the day is Tired -- the day's house would send him
        // on there by its front door (its hero's life), not by the room's doorway
        foreach (var room in new[] { Citadel.CitadelHouseRooms.Bathroom, Citadel.CitadelHouseRooms.Kitchen })
        {
            if (!p.Store.SceneExists(room)) continue;
            p.Edit(room, $"the {(room == Citadel.CitadelHouseRooms.Bathroom ? "bathroom" : "kitchen")}'s way out into the night's house (scene {NightHouse}) while Twinsen is tired", model =>
            {
                var day = model.Zones.FirstOrDefault(z => z.Type == 0 && z.Num == OpeningScene) ?? throw new NotTheGames("no way back into the house");
                day.Info[4] = RoomOutDay;
                var night = new SceneZoneModel { Type = 0, Num = NightHouse, X0 = day.X0, X1 = day.X1, Y0 = day.Y0, Y1 = day.Y1, Z0 = day.Z0, Z1 = day.Z1, Info = (int[])day.Info.Clone() };
                night.Info[4] = RoomOutNight;
                night.Info[7] = 0;
                model.Zones.Add(night);
                // (and the kitchen's window dark: the night through it, not the opening film's sun -- HouseKitchen.WindowRunNight)
                var window = room == Citadel.CitadelHouseRooms.Kitchen
                    ? model.Actors.FindIndex(a => a.Body == Citadel.HouseKitchen.WindowRun && a.X == Citadel.HouseKitchen.WindowX && a.Z == Citadel.HouseKitchen.WindowZ) : -1;
                var dark = window >= 0 ? $"\n        body_obj({window}, {Citadel.HouseKitchen.WindowRunNight});" : "";
                return p.Add(model, RaceTrackScenes.InvisibleHelper(0, Citadel.CitadelHouseRooms.FloorY, 0), $@"void comportement_0()
{{
    if ({Tired} == var_game({DayVar}))
    {{
        set_change_cube({RoomOutDay}, 0);
        set_change_cube({RoomOutNight}, 1);{dark}
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
}}
");
            });
        }
        p.Edit(NightHouse, "the house at night: Zoe home, the bed from its three sides, into bed, the candle out, the night", model =>
        {
            // (the west side's and the foot's apart, z 2,560 between them: BedFootZone)
            foreach (var (num, x0, x1, z0, z1) in new[] { (BedZone, BedSides[0].X0, BedSides[0].X1, BedSides[0].Z0, 2559), (BedFootZone, BedSides[0].X0, BedSides[0].X1, 2560, BedSides[0].Z1), (BedEastZone, BedSides[1].X0, BedSides[1].X1, BedSides[1].Z0, BedSides[1].Z1) })
                model.Zones.Add(new SceneZoneModel { Type = 2, Num = num, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 1 }, X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Y0 = BedY0, Y1 = BedY1 });
            string AtBed = $"({BedZone} == zone() || {BedFootZone} == zone() || {BedEastZone} == zone())", NotAtBed = $"{BedZone} != zone_obj(0) && {BedFootZone} != zone_obj(0) && {BedEastZone} != zone_obj(0)";
            var first = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(BedSpot.X, BedSpot.Y, BedSpot.Z));
            model.TrackPoints.Add(new SceneTrackPoint(ZoeByTheDoor.X, ZoeByTheDoor.Y, ZoeByTheDoor.Z));
            model.TrackPoints.Add(new SceneTrackPoint(Citadel.CitadelHouseLift.Middle.X, Citadel.CitadelHouseLift.Middle.Y + 4, Citadel.CitadelHouseLift.Middle.Z));
            // (up from the chamber after the scolding, Zoe beside him on the platform, rising with it: her place on it under the floor,
            // and at the floor -- as in the chamber, RaceTrackStory.SecretChamber)
            var foot = Citadel.CitadelHouseLift.Foot;
            model.TrackPoints.Add(new SceneTrackPoint(foot.X - 250, foot.Y - HouseLiftUp + Citadel.CitadelProps.LiftTop + 4, foot.Z + 330));
            model.TrackPoints.Add(new SceneTrackPoint(foot.X - 250, foot.Y + Citadel.CitadelProps.LiftTop + 4, foot.Z + 330));
            int bed = first, byDoor = first + 1, onLift = first + 2, zoeUnder = first + 3, zoeUp = first + 4;
            int Point(int x, int y, int z) { model.TrackPoints.Add(new SceneTrackPoint(x, y, z)); return model.TrackPoints.Count - 1; }
            // (his way round to the bed's west side, and where he stands there; hers, up to bed: ZoeUpWay on)
            const int Floor = Citadel.CitadelHouseRooms.FloorY;
            int footEast = Point(BedFootEast.X, Floor, BedFootEast.Z), footWest = Point(BedFootWest.X, Floor, BedFootWest.Z), stand = Point(Citadel.HouseDuvet.ClimbStand(false).X, Floor, Citadel.HouseDuvet.ClimbStand(false).Z);
            var herStand = Point(Citadel.HouseDuvet.ClimbStand(true).X, Floor, Citadel.HouseDuvet.ClimbStand(true).Z);
            string Walk(IEnumerable<(int X, int Y, int Z)> way) => string.Concat(way.Select(w => $"goto_point({Point(w.X, w.Y, w.Z)});\n"));
            string WalkUpstairs(IEnumerable<(int X, int Z)> way) => Walk(way.Select(w => (w.X, Floor, w.Z)));
            string upWay = Walk(ZoeUpWay), bathDoorWay = WalkUpstairs(ZoeBathWay), backWay = WalkUpstairs(ZoeBackWay.SkipLast(1)), waitWay = WalkUpstairs(ZoeBackWay.TakeLast(1)), sideWay = WalkUpstairs(ZoeSideWay);
            var byTheBed = model.TrackPoints.Count - 1 - ZoeSideWay.Length;
            var liftWay = WalkUpstairs(ZoeLiftWay);
            // (Zoe's side of the bed: where she lies)
            var zoeBed = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(Citadel.HouseDuvet.ZoeBed.X, Citadel.HouseDuvet.ZoeBed.Y, Citadel.HouseDuvet.ZoeBed.Z));
            // (the duvet on the bed: turned down -- thrown back since the morning -- till he has lain down. With Zoe home -- the chapter
            // before the landing -- the couple's, a half each: Citadel/HouseDuvet.Couple.cs)
            var duvetEntity = Citadel.HouseDuvet.Entity(p.Store.Directory);
            var couple = duvetEntity >= 0 && Citadel.HouseDuvet.CoupleReady(p.Store.Directory);
            // (to bed in his pyjamas only -- dressed, Action at the bed is his word that they're on the chair, where Action puts them on:
            // RaceTrackStory.Pyjamas; kept to a house whose chair is there, the bathroom's -- the user, 2026-12-20)
            var pyjamasChair = p.Store.SceneExists(Citadel.CitadelHouseRooms.Bathroom);
            var wearing = pyjamasChair ? $" && {PyjamasOn} == var_game({PyjamaVar})" : "";
            var notYet = pyjamasChair ? $@"
        else if ({AtBed} && {Driving} != comportement_hero() && {Tired} == var_game({DayVar}))
        {{
            message_obj(0, {EveningId(p.Say, EveningLine.TwinsenPyjamasFirst)});
        }}" : "";
            var duvetLife = duvetEntity < 0 ? null : p.Add(model, Citadel.HouseDuvet.Actor(duvetEntity), couple ? CoupleGone(false, Tired) : "void comportement_0()\n{\n}\n");
            var halvesLife = !couple ? new List<Action<SceneScripts>>() : new[] { Citadel.HouseDuvet.HerEntity(p.Store.Directory), Citadel.HouseDuvet.HisEntity(p.Store.Directory) }
                .Select(entity => p.Add(model, Citadel.HouseDuvet.Actor(entity), CoupleGone(true, Tired))).ToList();
            // (up from the chamber, sent to wash: his way from the lift in the storeroom down its two steps, across the bedroom and in at the
            // bathroom's door -- RaceTrackStory.Pyjamas)
            var toBath = model.TrackPoints.Count;
            foreach (var (x, z) in BathWay) model.TrackPoints.Add(new SceneTrackPoint(x, Citadel.CitadelHouseRooms.FloorY, z));
            // (the lift down to the secret chamber, and the front door: a switch of its own, locked once Zoe has had her word -- and Action
            // there says so: RaceTrackStory.SecretChamber)
            var (lift, liftHelper) = AddLift(p, model);
            // (the timekeeper: the seconds a walk may take before whoever is on it is put where it leads -- by the clock, as a count of the
            // game's frames is over sooner the faster they come)
            var watch = model.Actors.Count;
            var watchLife = p.Add(model, RaceTrackScenes.InvisibleHelper(0, Floor, 0), "void comportement_0()\n{\n}\n");
            var front = model.Zones.FirstOrDefault(z => z.Type == 0 && z.Num == Citadel.CitadelNightHouse.Yard);
            if (front is not null)
            {
                front.Info[4] = FrontDoorSwitch;
                model.Zones.Add(new SceneZoneModel { Type = 2, Num = FrontDoorTry, X0 = front.X0 - 256, X1 = front.X1 + 256, Y0 = front.Y0, Y1 = front.Y1, Z0 = front.Z0 - 256, Z1 = front.Z1 + 256, Info = new int[8] });
            }
            (zoe.X, zoe.Y, zoe.Z) = ZoeWaiting;
            zoe.Flags |= RaceTrackScenes.CarrierFlag;   // (a carrier: goto_point_3d glides her up the shaft with the platform)
            zoe.Beta = RaceTrackMath.Turn(Math.Atan2(BedSpot.X - ZoeWaiting.X, BedSpot.Z - ZoeWaiting.Z));
            // (the candle's flame: the back room's flickering one -- an actor on its candle's bricks there -- copied onto the wick of the
            // bedside table's candle (bricks too): the user, 2026-11-11, "The candle I meant that flickers is the one in Twinsen's back room
            // directly opposite the door ... replace the one by the bed with the one that flickers". Its own animation flickers it. Without
            // it, the props' flame on the wick, flickered by its track)
            var backCandle = Copy(p.Originals, BackRoom, BackRoomCandle);
            var flame = backCandle ?? Citadel.CitadelProps.Actor(Citadel.CitadelProps.Flame, Wick.X, Wick.Y, Wick.Z);
            if (backCandle is not null) (flame.X, flame.Y, flame.Z) = BackFlameAt;
            else flame.Move = 3; // (a track runs only for an actor whose move is "follow its track")
            var flameIndex = model.Actors.Count;
            var flameLife = p.Add(model, flame, $@"void comportement_0()
{{
    if ({Tired} != var_game({DayVar}))
    {{
        suicide();
    }}
}}
");
            var zoeIndex = model.Actors.Count;
            var zoeLife = p.Add(model, zoe, $@"void comportement_0()
{{
    if (2 > chapter() && {Tired} == var_game({DayVar}))
    {{
        body(0);{(couple ? $@"
        // (the bed made, her side of it too)
        set_var_game({Citadel.HouseDuvet.ZoeDuvetVar}, 0);" : "")}
        if (1 == var_cube({Once5}) || {TwinsenAndZoe} == comportement_hero())
        {{
            pos_point({byDoor});
            beta(3072);{(couple ? $@"
            set_track(label_{ZoeUpstairs});" : "")}
        }}{(couple ? $@"
        else
        {{
            if ({DrankTonight} != var_game({Drunk}) && {Scolded} != var_game({Drunk}))
            {{
                // (in bed, on its side by the bedside table, she lies past the bed's cells, over the floor: she would fall to it)
                fallable(0);
                set_var_cube({ZoeInBedCube}, 1);
                set_anim_dial({Citadel.HouseDuvet.ZoeAsleep});
                body({Citadel.HouseDuvet.ZoeBedBody});
                shadow_obj({zoeIndex}, 0);
                // (lying there from the first picture on -- Polar/PolarDream.cs)
                anim_set({Citadel.HouseDuvet.ZoeAsleep});
                set_track(label_{ZoeLying});
            }}
        }}" : "")}
        if ({Scolded} == var_game({Drunk}))
        {{
            if ({LiftShaftZone} == zone_obj(0))
            {{{(couple ? @"
                fallable(0);" : "")}
                set_track(label_{ZoeLiftRise});
            }}{(couple ? $@"
            else
            {{
                // (come back to the house later that evening: ready for bed, by its foot)
                body({Citadel.HouseDuvet.ZoeBedBody});
                pos_point({byTheBed});
                set_track(label_{ZoeByTheBed});
            }}" : "")}
        }}
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{{(couple ? $@"
    // (in bed, she talks lying there: a speaker plays their talking animation -- the game's own, standing -- and she stood up in the
    // bed to say goodnight, the user, 2026-12-19: ""she also stood up to talk to him"")
    if (0 != var_cube({ZoeInBedCube}))
    {{
        set_anim_dial({Citadel.HouseDuvet.ZoeAsleep});
    }}
    // (up to bed: walking, she passes by who stands in her way -- the doors are narrow; gone in the bathroom's doorway, and back out of it
    // in her nightdress; at her side of the bed, the floor's pull off till she is in it, and the bed's bricks no wall to her)
    swif ({ZoeWalksUp} == l_track() || {ZoeWalksOver} == l_track())
    {{
        fallable(1);
        obj_col(0);
    }}
    swif ({ZoeChanging} == l_track())
    {{
        invisible(1);
        body({Citadel.HouseDuvet.ZoeBedBody});
    }}
    swif ({ZoeBackOut} == l_track())
    {{
        invisible(0);
    }}
    // (he is getting in already as she comes round the bed's foot: straight on to her side, no wait)
    swif ({ZoePastFoot} == l_track())
    {{
        if ({ToBedside} <= l_track_obj(0) && {CandleOut} > l_track_obj(0))
        {{
            set_track(label_{ZoeRound});
        }}
    }}
    swif ({ZoeByTheBed} == l_track())
    {{
        obj_col(1);
    }}
    swif ({ZoeRound} == l_track())
    {{
        obj_col(0);
    }}
    swif ({ZoeGetsIn} == l_track())
    {{
        fallable(0);
        brick_col(0);
        invisible(0);
        body({Citadel.HouseDuvet.ZoeBedBody});
        shadow_obj({zoeIndex}, 0);
    }}" : "")}
    swif (1 == action())
    {{
        if (1200 > distance(0) && {Driving} != comportement_hero() && {Tired} == var_game({DayVar}) && {NotAtBed})
        {{
            {Aside($"message({EveningId(p.Say, EveningLine.ZoeAtHome)});")}
        }}{(couple ? $@"
        else
        {{
            if (1 == var_cube({ZoeInBedCube}) && 2400 > distance(0) && {Driving} != comportement_hero() && {NotAtBed})
            {{
                {Aside($"message({EveningId(p.Say, EveningLine.ZoeAtHome)});")}
            }}
        }}" : "")}
    }}
}}
");
            // (his collisions and his shadow back before the morning's house)
            const string OutOfBedAgain = "brick_col(1);\n        obj_col(1);\n        fallable(1);\n        shadow_obj(0, 1);";
            string GetIn(int climb, int lieDown) => $"beta(1024);\nanim({climb});\nwait_anim();\npos_point({bed});\nbeta(0);\nanim({lieDown});\nwait_anim();\npos_point({bed});\nanim({Asleep});\n";
            return scripts =>
            {
                flameLife(scripts);
                duvetLife?.Invoke(scripts);
                halvesLife.ForEach(life => life(scripts));
                if (backCandle is null) scripts.SetText(flameIndex, ScriptKind.Track, $@"label(0);
body({Citadel.CitadelProps.Flame});
wait_nb_dizieme(1);
body({Citadel.CitadelProps.Flame2});
wait_nb_dizieme(1);
goto(label_0);
");
                zoeLife(scripts);
                liftHelper(scripts);
                watchLife(scripts);
                scripts.SetText(watch, ScriptKind.Track, $"label(0);\nstop();\n\nlabel({WatchHisWalk});\nwait_nb_second({HisWalkSeconds});\n\nlabel({HisWalkOver});\nstop();\n\nlabel({WatchHerWay});\nwait_nb_second({HerWaySeconds});\n\nlabel({HerWayOver});\nstop();\n");
                scripts.SetText(0, ScriptKind.Life, $@"void comportement_0()
{{
    // (the bed made: he turns the duvet down himself)
    set_var_game({Citadel.HouseDuvet.DuvetVar}, 0);
    if ({TwinsenAndZoe} == comportement_hero())
    {{
        set_var_cube({Once5}, 1);
        comportement_hero(0);
    }}
    if ({DrankTonight} == var_game({Drunk}))
    {{
        set_dir(NO_MOVE);
        cinema_mode(1);
        set_var_game({DayVar}, {TiredAside});
        message_obj({zoeIndex}, {EveningId(p.Say, EveningLine.ZoeCaught)});
        message({EveningId(p.Say, EveningLine.TwinsenExcuse)});
        message_obj({zoeIndex}, {EveningId(p.Say, EveningLine.ZoeStoreroom)});
        set_var_game({DayVar}, {Tired});
        cinema_mode(0);
        set_dir(MOVE_MANUAL);
        pos_point({onLift});
        set_dir(NO_MOVE);
        anim(0);
        set_change_cube({LiftSwitch}, 1);
        {Ride(lift)}
    }}
    if ({Scolded} == var_game({Drunk}))
    {{
        set_change_cube({FrontDoorSwitch}, 0);
    }}
    if ({PyjamasWash} == var_game({PyjamaVar}))
    {{
        set_var_game({PyjamaVar}, {PyjamasOn});
        body({Citadel.CitadelPyjamas.PyjamaBody});
        // (out of the bathroom mid-stride, the bathroom's track walking him through its way out: the walk came with him and, the player's
        // again with no key pressed, never stopped -- he strode on into the wall opposite, the user, 2026-11-17. Stood still, his)
        anim(0);
        set_dir(MOVE_MANUAL);
    }}
    // (not yet sent to wash tonight: 0 -- or 3, dressed again after the game's first morning, which a played game has always had before the
    // spanking: with 0 only, the walk to the bathroom never came in the user's game, 2026-11-23)
    // (and 2, already in his pyjamas: since 2026-11-24 he can put them on at the chair any time)
    if ({Scolded} == var_game({Drunk}) && (0 == var_game({PyjamaVar}) || {PyjamasOff} == var_game({PyjamaVar}) || {PyjamasOn} == var_game({PyjamaVar})) && {LiftShaftZone} == zone())
    {{
        set_var_cube({PyjamaWait}, 0);
        set_comportement(comportement_10);
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

// (up from the chamber after the spanking: the lift up, a moment, then Zoe sends him to wash and to bed -- and he goes, into the bathroom;
// RaceTrackStory.Pyjamas, the user, 2026-11-17)
void comportement_10()
{{
    if ({LiftRisen} == l_track_obj({lift[0]}))
    {{
        set_var_cube({PyjamaWait}, 0);
        set_comportement(comportement_12);
    }}
}}

// (a few frames after: the lift's helper gives him back to the player as it is up -- after that)
void comportement_12()
{{
    add_var_cube({PyjamaWait}, 1);
    if (5 < var_cube({PyjamaWait}))
    {{
        // (the walk's way is from the lift: wherever he stands as it begins, he is put on the lift first -- off it, the straight line to
        // the way's first point ran him into what stands between and he walked on the spot for good, the user, 2026-11-30: ""Twinsen's
        // scripting gets stuck when Zoe sends him to the bathroom to brush his teeth and then to bed"")
        pos_point({onLift});
        set_dir(NO_MOVE);
        anim(0);
        set_track_obj({watch}, label_{WatchHisWalk});
        // (a scene he watches, the bars across: to the bathroom's doorway and back out in his pyjamas -- the user, 2026-11-18: all cut
        // scenes where Twinsen is frozen need to have the cut scene bars)
        cinema_mode(1);
        {Aside($"message_obj({zoeIndex}, {EveningId(p.Say, EveningLine.ZoeTeeth)});")}
        set_var_game({PyjamaVar}, {PyjamasWash});
        set_track(label_{ToBath});{(couple ? $@"
        // (she comes after him: her turn in the bathroom as he is out of it)
        set_track_obj({zoeIndex}, label_{ZoeFromLift});" : "")}
        set_comportement(comportement_11);
    }}
}}

// (in the bathroom's doorway, the bathroom never loaded -- the user, 2026-11-18: instead of watching him going in there, have him turn
// invisible at the doorway, then a few seconds later reappear in the doorway facing the other way, dressed in his pyjamas -- gone at the
// door; his track waits and turns him back to the room; there again, in his pyjamas)
void comportement_11()
{{
    if ({ToBath + 1} == l_track())
    {{
        invisible(1);
        set_comportement(comportement_13);
    }}
    else
    {{
        // (a walk that never gets there -- pushed off its way, something standing in it -- ends in the doorway all the same: after about
        // half a minute he is put there and the doorway's moment goes on, never walking on the spot for good -- the user, 2026-11-30)
        if ({HisWalkOver} == l_track_obj({watch}))
        {{
            pos_point({toBath + BathWay.Length - 1});
            anim(0);
            set_track(label_{ToBath + 1});
        }}
    }}
}}

void comportement_13()
{{
    if ({ToBath + 2} == l_track())
    {{
        set_var_game({PyjamaVar}, {PyjamasOn});
        body({Citadel.CitadelPyjamas.PyjamaBody});
        anim(0);
        invisible(0);
        cinema_mode(0);
        set_dir(MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if ({FrontDoorTry} == zone() && {Scolded} == var_game({Drunk}))
    {{
        if (0 == var_cube({Once6}))
        {{
            set_var_cube({Once6}, 1);
            {Aside($"message({EveningId(p.Say, EveningLine.DoorLocked)});")}
        }}
    }}
    else
    {{
        set_var_cube({Once6}, 0);
    }}
    swif (1 == action())
    {{
        // (in his pyjamas only: dressed, his word -- the pyjamas on the chair by the bed, RaceTrackStory.Pyjamas; the user, 2026-12-20: ""We
        // should force Twinsen to always change into pyjamas before he gets into bed"")
        if ({AtBed} && {Driving} != comportement_hero() && {Tired} == var_game({DayVar}){wearing})
        {{
            set_dir(NO_MOVE);
            cinema_mode(1);
            message({p.Said(Line.Sleep)});
            comportement_hero(0);
            obj_col(0);
            if ({BedEastZone} == zone())
            {{
                set_track(label_{FromEast});
            }}
            else if ({BedFootZone} == zone())
            {{
                set_track(label_{FromFoot});
            }}
            else
            {{
                set_track(label_{ToBedside});
            }}
            set_comportement(comportement_2);
        }}{notYet}
    }}
}}

// (round to the bed's west side: the last steps up to it with its bricks no wall to him -- it is drawn a little in from them -- and the floor's
// pull off till the night)
void comportement_2()
{{
    if ({ToBedside} == l_track())
    {{
        brick_col(0);
        fallable(0);
        set_comportement(comportement_5);
    }}
}}

// (stood facing the bed: the duvet turned down, in, and the duvet drawn up)
void comportement_5()
{{
    if ({AtBedside} == l_track())
    {{
        shadow_obj(0, 0);{(couple ? $@"
        if (2 > chapter())
        {{
            if (1 == var_cube({ZoeInBedCube}))
            {{
                set_track(label_{IntoBedBeside});
            }}
            else
            {{
                set_track(label_{IntoBedOurs});
                if ({ZoeByTheBed} == l_track_obj({zoeIndex}))
                {{
                    set_track_obj({zoeIndex}, label_{ZoeRound});
                }}
            }}
        }}
        else
        {{
            set_track(label_{IntoBed});
        }}" : $@"
        set_track(label_{IntoBed});")}
        set_comportement(comportement_4);
    }}
}}

// (lain down: the duvet over him -- RACEMOD.CPP pull= -- and the goodnights; Zoe not in bed yet, she comes first)
void comportement_4()
{{
    if ({LainDown} == l_track())
    {{
        set_var_game({Citadel.HouseDuvet.DuvetVar}, 0);{(couple ? $@"
        if (0 == var_cube({ZoeInBedCube}) && 2 > chapter())
        {{
            set_track_obj({watch}, label_{WatchHerWay});
            set_comportement(comportement_6);
        }}
        else
        {{
            set_track(label_{Goodnight});
            set_comportement(comportement_3);
        }}" : $@"
        set_track(label_{Goodnight});
        set_comportement(comportement_3);")}
    }}
}}{(couple ? $@"

// (she comes round to her side -- from the bed's foot, where she waits, or from her way up to bed still -- and gets in. Should something
// hold her up most of a minute, she is put there: he never lies there for good)
void comportement_6()
{{
    if ({ZoeByTheBed} == l_track_obj({zoeIndex}))
    {{
        set_track_obj({zoeIndex}, label_{ZoeRound});
    }}
    if ({ZoeAtHerSide} == l_track_obj({zoeIndex}) || {HerWayOver} == l_track_obj({watch}))
    {{
        set_var_cube({ZoeInBedCube}, 2);
        set_track_obj({zoeIndex}, label_{ZoeGetsIn});
        set_comportement(comportement_7);
    }}
}}

void comportement_7()
{{
    if ({ZoeJoined} == l_track_obj({zoeIndex}))
    {{
        set_track(label_{Goodnight});
        set_comportement(comportement_3);
    }}
}}" : "")}

void comportement_3()
{{
    if ({CandleOut} == l_track())
    {{{(couple ? $@"
        // (her away, from the landing on: the flame out of itself as his eyes close, and the night)
        if (2 > chapter())
        {{
        {Aside($"message_obj({zoeIndex}, {CitadelLaterId(p.Say, CitadelLater.ZoeCandleMine)});")}
        set_anim_dial({Asleep});
        message({EveningId(p.Say, EveningLine.TwinsenGoodnight)});
        set_anim_dial({TalkAnim});
        set_track_obj({zoeIndex}, label_{ZoeCandle});
        set_comportement(comportement_8);
        }}
        else
        {{
        set_anim_dial({Asleep});
        message({EveningId(p.Say, EveningLine.TwinsenGoodnight)});
        set_anim_dial({TalkAnim});
        kill_obj({flameIndex});
        fade_to_pal(3);
        {OutOfBedAgain}
        set_var_game({DayVar}, {Night});
        change_cube({OpeningScene});
        }}" : $@"
        {Aside($"message_obj({zoeIndex}, {EveningId(p.Say, EveningLine.ZoeGoodnight)});")}
        set_anim_dial({Asleep});
        message({EveningId(p.Say, EveningLine.TwinsenGoodnight)});
        set_anim_dial({TalkAnim});
        kill_obj({flameIndex});
        fade_to_pal(3);
        {OutOfBedAgain}
        set_var_game({DayVar}, {Night});
        change_cube({OpeningScene});")}
    }}
}}{(couple ? $@"

// (Zoe leant over to the bedside table: the flame out -- then, lain back down, the night)
void comportement_8()
{{
    if ({ZoeCandleOut} == l_track_obj({zoeIndex}))
    {{
        kill_obj({flameIndex});
        set_comportement(comportement_9);
    }}
}}

void comportement_9()
{{
    if ({ZoeCandleDone} == l_track_obj({zoeIndex}))
    {{
        fade_to_pal(3);
        {OutOfBedAgain}
        set_var_game({DayVar}, {Night});
        change_cube({OpeningScene});
    }}
}}" : "")}
");
                scripts.SetText(0, ScriptKind.Track, $@"label(0);
stop();

label({FromEast});
anim(1);
goto_point({footEast});

label({FromFoot});
anim(1);
goto_point({footWest});

label({ToBedside});
anim(1);
wait_nb_dizieme(1);
goto_point({stand});
anim(0);
pos_point({stand});
angle(1024);

label({AtBedside});
stop();

label({IntoBed});
{GetIn(Citadel.HouseDuvet.ClimbWhole, Citadel.HouseDuvet.BedLieDown)}goto(label_{LainDown});

label({IntoBedOurs});
{GetIn(Citadel.HouseDuvet.ClimbCorner, Citadel.HouseDuvet.CornerLieDown)}goto(label_{LainDown});

label({IntoBedBeside});
{GetIn(Citadel.HouseDuvet.ClimbBeside, Citadel.HouseDuvet.CornerLieDownBeside)}
label({LainDown});
stop();

label({Goodnight});
anim({Asleep});
wait_nb_dizieme(15);

label({CandleOut});
stop();

label({ToBath});
beta({BathStartBeta});
anim(1);
{string.Concat(Enumerable.Range(0, BathWay.Length).Select(k => $"goto_point({toBath + k});\n"))}anim(0);
beta(2048);

label({ToBath + 1});
wait_nb_second({BathDoorSeconds});
beta(0);

label({ToBath + 2});
stop();
");
                scripts.SetText(zoeIndex, ScriptKind.Track, $"label(0);\nanim(0);\nstop();\n\nlabel({ZoeLiftRise});\nanim(0);\npos_point({zoeUnder});\nbeta(512);\nspeed({LiftSpeed});\ngoto_point_3d({zoeUp});\nstop();\n"
                    + (couple ? $@"
label({ZoeLying});
pos_point({zoeBed});
beta(0);
anim({Citadel.HouseDuvet.ZoeAsleep});
stop();

label({ZoeUpstairs});
anim(0);
wait_nb_second({ZoeWaitSeconds});

label({ZoeWalksUp});
anim(1);
wait_nb_dizieme(1);
{upWay}goto(label_{ZoeWalksOver + 100});

label({ZoeFromLift});
anim(0);
speed({zoe.SRot});
angle({RaceTrackMath.Turn(Math.Atan2(ZoeLiftWay[0].X - (Citadel.CitadelHouseLift.Foot.X - 250), ZoeLiftWay[0].Z - (Citadel.CitadelHouseLift.Foot.Z + 330)))});
wait_nb_second(1);

label({ZoeWalksOver});
anim(1);
wait_nb_dizieme(1);
{liftWay}
label({ZoeWalksOver + 100});
{bathDoorWay}anim(0);

label({ZoeChanging});
wait_nb_second({ZoeChangeSeconds});
beta(0);

label({ZoeBackOut});
anim(1);
wait_nb_dizieme(1);
{backWay}
label({ZoePastFoot});
{waitWay}anim(0);
angle(3072);

label({ZoeByTheBed});
anim(0);
stop();

label({ZoeRound});
anim(1);
wait_nb_dizieme(1);
{sideWay}goto_point({herStand});
anim(0);
angle(3072);

label({ZoeAtHerSide});
stop();

label({ZoeGetsIn});
pos_point({herStand});
beta(3072);
anim({Citadel.HouseDuvet.ZoeClimb});
wait_nb_dizieme(1);
wait_anim();
pos_point({zoeBed});
beta(0);
anim({Citadel.HouseDuvet.ZoeLieDown});
wait_anim();
anim({Citadel.HouseDuvet.ZoeAsleep});

label({ZoeJoined});
stop();

label({ZoeCandle});
anim({Citadel.HouseDuvet.ZoeLeanOver});
wait_anim();

label({ZoeCandleOut});
wait_nb_dizieme({ZoeCandleSit});
anim({Citadel.HouseDuvet.ZoeLeanBack});
wait_anim();
anim({Citadel.HouseDuvet.ZoeAsleep});

label({ZoeCandleDone});
stop();
" : ""));
            };
        });
    }
}
