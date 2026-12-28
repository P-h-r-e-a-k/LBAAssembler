using System.IO;

namespace LBAAssembler.Terrain;

// Twinsen's opening line (the user, 2026-11-22: "We need Twinsen's opening line goal led everywhere. If there's times he isn't explicitly
// goal led then he can just say hello and have the NPCs respond"; before, of the coil: "Twinsen's opening line follows his objective ('Do
// you know where I can get an ignition coil?') and NPCs respond accordingly; generalise to all objectives"). Whoever Twinsen talks to --
// the story's people and the game's own alike -- he speaks first: the race file's opener= lines (RACEMOD.CPP RaceMod_Opener), the first
// whose game variables all hold, his goal on that island in that chapter; none holding, a hello (opener_hello=, in turn). The person then
// says their own lines. Once a scene visit for each person and line: talked to again for the same goal, he doesn't say it again. Zoe is
// never greeted: she's at his side, and her hints answer his goal already (opener_quiet=, the companion's entity).
// The lines are at fixed ids in each island's text bank, past every story line (OpenerBase: NextId leaves them out), so the race file can
// name them whatever order the islands are built in. Each goal is said as a question to the one he talks to (the user, 2026-11-23,
// "Twinsen should be using questions, not statements"), in the polite forms a young man uses to a stranger -- vous, Sie, usted, Lei.
internal static partial class RaceTrackStory
{
    public const int OpenerBase = 3000;
    private const int OpenerChapter = 253, OpenerAny = 32767, StatueVar = 79;
    // Told, for goals no quest variable marks as told (the user, 2026-11-30: "make sure that Twinsen is never asking about something that he
    // has no way of knowing he needs"): RAPH_DEAL_TOLD 1 once Raph's deal -- beat his time on the storm track -- has been told him (Raph's
    // own word, Zoe's or Mr. Paul's); HELMET_TOLD 1 once Flick has said no helmet, no race
    public const int RaphDealTold = 330, HelmetTold = 331;
    // OUTFIT_TOLD 1 once Flick or the Esmer herald has told him the Cup's rules: no racing outfit, no race (the town circuit, chapter 2)
    public const int OutfitTold = 381;

    internal enum OpenerLine
    {
        TwinsenHello, TwinsenHowsItGoing, TwinsenGoodDay,
        TwinsenDreamFunFrock,
        TwinsenSeekWizard, TwinsenSeekRaph, TwinsenSeekGloves, TwinsenBeatRaph, TwinsenToLighthouse, TwinsenToBed,
        TwinsenBaitForFelix, TwinsenWheelForLuc, TwinsenWheelFound, TwinsenEntryFee, TwinsenTownRace, TwinsenFerry,
        TwinsenTrackShut, TwinsenSeekPages, TwinsenPagesFound, TwinsenSandFilters, TwinsenFitFilters, TwinsenSeekHelmet, TwinsenDesertRace, TwinsenToMoon,
        TwinsenFixHal, TwinsenRaceHal, TwinsenToOtringal,
        TwinsenCupRace, TwinsenGridFull, TwinsenQualify, TwinsenNeedRoom, TwinsenSleep, TwinsenAskCoil, TwinsenLetter, TwinsenReply, TwinsenOtringalRace, TwinsenBlackCar,
        TwinsenSellerPicture, TwinsenFontaine, TwinsenFrancosRace, TwinsenRaceMonster, TwinsenSeekGlove, TwinsenGloveFound, TwinsenRaceMiner,
        TwinsenNeedPass, TwinsenRaceQueen, TwinsenSealCracks, TwinsenRaceDissident, TwinsenHallsDoor, TwinsenRaceSoldier, TwinsenSeekStan, TwinsenRaceStan,
        TwinsenBeatFunFrock,
        TwinsenSeekThief,
        // (the Desert's spanner, 2026-12-01 -- RaceTrackStory.SpannerChain)
        TwinsenSeekSpanner, TwinsenDeliverParts, TwinsenCometsOwner, TwinsenBuySpanner, TwinsenSpannerForZoe,
        // (Otringal's way onto the full grid, 2026-12-01 -- RaceTrackStory.OtringalGrid)
        TwinsenSeekGolum, TwinsenBoxTips, TwinsenSeekLift, TwinsenPokerTips,
        // (not an opening line: Twinsen's own word at a fixed id for the race file -- Otringal's race day, his car won't start, car_dead=;
        // the user, 2026-12-01: "needs to be spoken by Twinsen and not just displayed in the middle of the screen")
        TwinsenCoilMissing,
        // (the Desert: the racer beached at the Temple bend, once he knows -- TOW_TOLD, RaceTrackStory.Tow; 2026-12-11)
        TwinsenSeekStranded,
        // (not Twinsen's: the town's answers to his question for the killer blue robot -- OpenerAnswers; 2026-12-11)
        AnswerRobotBack, AnswerRobotEmperor, AnswerRobotRound, AnswerRobotDistance, AnswerRobotNeverSleeps, AnswerRobotNobodyEscaped,
        AnswerRobotNoIdea, AnswerRobotNeverHeard,
        // (not an opening line: Otringal's race day, his car won't go before he has been told why -- car_dead_until=; the user, 2026-12-14:
        // "let's have twinsen voice a line "It's not working, I should speak to the race marshall"")
        TwinsenCarSeeMarshal,
        // (the town circuit, chapter 2: his racing overalls, in Miss Bloop's museum, once Flick or the herald has told him he needs them --
        // the user, 2026-12-14: "Twinsen was supposed to require his racing outfit to take part in the Citadel 2 race")
        TwinsenSeekOutfit,
        // (the Island of the Francos, 2026-12-28, the trail to De La Fontaine's office: with the can, whose fuel it is; Mr. Kurtz's glasses; the
        // yard key; the way up to him -- RaceTrackStory.FrancoTrail)
        TwinsenWhoseFuel, TwinsenGlasses, TwinsenYardKey, TwinsenOffice,
    }

    // English, French, German, Spanish, Italian, Portuguese -- in OpenerLine's order; each goal a question to whoever he talks to, in the
    // polite forms (vous, Sie, usted, Lei) a young man uses to a stranger (the user, 2026-11-23: "Twinsen should be using questions, not
    // statements i.e. 'Hi, do you know where I can find a car tyre?'")
    internal static readonly string[][] OpenerLines =
    {
        new[] { "Hello!", "Bonjour !", "Hallo!", "¡Hola!", "Salve!", "Olá!" },
        new[] { "Hi! How's it going?", "Salut, ça va ?", "Hallo, wie geht's?", "¡Hola! ¿Qué tal?", "Ciao, come va?", "Olá, como vai?" },
        new[] { "Good day!", "Bien le bonjour !", "Guten Tag!", "¡Buenos días!", "Buongiorno!", "Bom dia!" },
        new[] { "Have you seen FunFrock? I have to catch him before he reaches the Sendells!", "Avez-vous vu FunFrock ? Je dois le rattraper avant qu'il n'atteigne les Sendell !", "Haben Sie FunFrock gesehen? Ich muss ihn einholen, bevor er die Sendells erreicht!", "¿Ha visto a FunFrock? ¡Tengo que alcanzarlo antes de que llegue a los Sendell!", "Ha visto FunFrock? Devo raggiungerlo prima che arrivi dai Sendell!", "Viu o FunFrock? Tenho de o apanhar antes que chegue aos Sendell!" },
        // (Citadel's chapter 1 in the user's own words, 2026-11-30: "Hi, do you know where the weather wizard is?", "Hi, do you know where I
        // can find Raph?", "Hi, do you know where I can find some racing gloves?" -- quest-led, like the game's own "Do you know where I can
        // find Raph the lighthouse keeper?")
        new[] { "Hi, do you know where the Weather Wizard is?", "Bonjour, savez-vous où est le Mage Météo ?", "Hallo, wissen Sie, wo der Wettermagier ist?", "Hola, ¿sabe dónde está el Mago Meteo?", "Salve, sa dov'è il Mago Metereologo?", "Olá, sabe onde está o Mago do Tempo?" },
        new[] { "Hi, do you know where I can find Raph?", "Bonjour, savez-vous où je peux trouver Raph ?", "Hallo, wissen Sie, wo ich Raph finde?", "Hola, ¿sabe dónde puedo encontrar a Raph?", "Salve, sa dove posso trovare Raph?", "Olá, sabe onde posso encontrar o Raph?" },
        // (his own gloves, once Raph's deal has him needing them -- the user, 2026-12-11: "Twinsen gets told he needs racing gloves, then
        // Twinsen tries to find his racing gloves")
        new[] { "Hi, have you seen my racing gloves? I need them to beat Raph's time.", "Bonjour, avez-vous vu mes gants de course ? Il me les faut pour battre le temps de Raph.", "Hallo, haben Sie meine Rennhandschuhe gesehen? Ich brauche sie, um Raphs Zeit zu schlagen.", "Hola, ¿ha visto mis guantes de carreras? Los necesito para batir el tiempo de Raph.", "Salve, ha visto i miei guanti da corsa? Mi servono per battere il tempo di Raph.", "Olá, viu as minhas luvas de corrida? Preciso delas para bater o tempo do Raph." },
        new[] { "Hi, any tips for beating Raph's lap time on the storm track?", "Bonjour, un conseil pour battre le temps au tour de Raph sur le circuit de la tempête ?", "Hallo, haben Sie einen Tipp, wie ich Raphs Rundenzeit auf der Sturmstrecke schlage?", "Hola, ¿algún consejo para batir el tiempo por vuelta de Raph en el circuito de la tormenta?", "Salve, qualche consiglio per battere il tempo sul giro di Raph sul circuito della tempesta?", "Olá, algum conselho para bater o tempo de volta do Raph no circuito da tempestade?" },
        new[] { "Hi, is this the way to the lighthouse? The Weather Wizard is waiting for me.", "Bonjour, c'est bien par ici, le phare ? Le Mage Météo m'attend.", "Hallo, geht es hier zum Leuchtturm? Der Wettermagier wartet auf mich.", "Hola, ¿se va por aquí al faro? El Mago Meteo me espera.", "Salve, è da questa parte il faro? Il Mago Metereologo mi aspetta.", "Olá, é por aqui o farol? O Mago do Tempo está à minha espera." },
        new[] { "Is it that late already? I'd better get home to bed.", "Il est déjà si tard ? Je ferais mieux de rentrer me coucher.", "Ist es schon so spät? Ich gehe besser nach Hause ins Bett.", "¿Ya es tan tarde? Mejor me voy a casa a dormir.", "È già così tardi? Farei meglio ad andare a casa a dormire.", "Já é assim tão tarde? É melhor ir para casa dormir." },
        new[] { "Hi, do you know where Felix is? I've got bait for his old tyre.", "Bonjour, savez-vous où est Felix ? J'ai de l'appât pour son vieux pneu.", "Hallo, wissen Sie, wo Felix ist? Ich habe Köder für seinen alten Reifen.", "Hola, ¿sabe dónde está Felix? Tengo cebo para su neumático viejo.", "Salve, sa dov'è Felix? Ho l'esca per il suo vecchio pneumatico.", "Olá, sabe onde está o Felix? Tenho isco para o pneu velho dele." },
        new[] { "Hi, do you know where I can find a car tyre?", "Bonjour, savez-vous où je peux trouver un pneu de voiture ?", "Hallo, wissen Sie, wo ich einen Autoreifen finde?", "Hola, ¿sabe dónde puedo encontrar un neumático de coche?", "Salve, sa dove posso trovare uno pneumatico per auto?", "Olá, sabe onde posso encontrar um pneu de carro?" },
        new[] { "Hi, have you seen Luc? I've got a wheel for his barrel car!", "Bonjour, avez-vous vu Luc ? J'ai une roue pour sa voiture-tonneau !", "Hallo, haben Sie Luc gesehen? Ich habe ein Rad für seinen Faßwagen!", "Hola, ¿ha visto a Luc? ¡Tengo una rueda para su coche-barril!", "Salve, ha visto Luc? Ho una ruota per la sua macchina-botte!", "Olá, viu o Luc? Tenho uma roda para o carro-barril dele!" },
        new[] { "Hi, do you know how much the race entry is?", "Bonjour, savez-vous combien coûte l'inscription à la course ?", "Hallo, wissen Sie, was die Startgebühr kostet?", "Hola, ¿sabe cuánto cuesta la inscripción de la carrera?", "Salve, sa quanto costa l'iscrizione alla gara?", "Olá, sabe quanto custa a inscrição na corrida?" },
        new[] { "Hi! When does the race round the town start?", "Bonjour ! Quand commence la course autour de la ville ?", "Hallo! Wann beginnt das Rennen durch die Stadt?", "¡Hola! ¿Cuándo empieza la carrera por la ciudad?", "Salve! Quando comincia la gara in città?", "Olá! Quando começa a corrida pela cidade?" },
        new[] { "Hi, when's the next ferry to the White Leaf Desert?", "Bonjour, quand part le prochain ferry pour le Désert de la Feuille Blanche ?", "Hallo, wann fährt die nächste Fähre zur Weißblattwüste?", "Hola, ¿cuándo sale el próximo ferry al Desierto de la Hoja Blanca?", "Salve, quando parte il prossimo traghetto per il Deserto della Foglia Bianca?", "Olá, quando sai o próximo ferry para o Deserto da Folha Branca?" },
        new[] { "Hi, do you know how I can get the Dean to open the race track again?", "Bonjour, savez-vous comment convaincre le Recteur de rouvrir le circuit ?", "Hallo, wissen Sie, wie ich den Rektor dazu bringe, die Rennstrecke wieder zu öffnen?", "Hola, ¿sabe cómo puedo convencer al rector de que vuelva a abrir el circuito?", "Salve, sa come posso convincere il Rettore a riaprire il circuito?", "Olá, sabe como posso convencer o Reitor a reabrir o circuito?" },
        new[] { "Hi, have you seen any of the Dean's lost exam pages?", "Bonjour, avez-vous vu des feuilles d'examen perdues du Recteur ?", "Hallo, haben Sie irgendwo die verlorenen Prüfungsblätter des Rektors gesehen?", "Hola, ¿ha visto alguna de las hojas de examen perdidas del rector?", "Salve, ha visto qualcuna delle pagine d'esame perdute del Rettore?", "Olá, viu alguma das páginas de exame perdidas do Reitor?" },
        new[] { "Hi, is the Dean about? I've got all three of his pages!", "Bonjour, le Recteur est-il là ? J'ai ses trois feuilles !", "Hallo, ist der Rektor da? Ich habe alle drei Blätter!", "Hola, ¿está el rector? ¡Tengo sus tres hojas!", "Salve, c'è il Rettore? Ho tutte e tre le sue pagine!", "Olá, o Reitor está por aí? Tenho as três páginas dele!" },
        new[] { "Hi, do you know where I can get sand filters for my car's engine?", "Bonjour, savez-vous où trouver des filtres à sable pour le moteur de ma voiture ?", "Hallo, wissen Sie, wo ich Sandfilter für meinen Motor bekomme?", "Hola, ¿sabe dónde puedo conseguir filtros de arena para el motor de mi coche?", "Salve, sa dove posso trovare dei filtri per la sabbia per il motore?", "Olá, sabe onde posso arranjar filtros de areia para o motor do carro?" },
        new[] { "Hi, could you help me fit these sand filters to my car?", "Bonjour, pourriez-vous m'aider à monter ces filtres à sable sur ma voiture ?", "Hallo, könnten Sie mir helfen, diese Sandfilter in meinen Wagen einzubauen?", "Hola, ¿podría ayudarme a montar estos filtros de arena en mi coche?", "Salve, potrebbe aiutarmi a montare questi filtri per la sabbia sulla mia macchina?", "Olá, podia ajudar-me a montar estes filtros de areia no carro?" },
        new[] { "Hi, do you know where I can find a racing helmet?", "Bonjour, savez-vous où je peux trouver un casque de course ?", "Hallo, wissen Sie, wo ich einen Rennhelm finde?", "Hola, ¿sabe dónde puedo encontrar un casco de carreras?", "Salve, sa dove posso trovare un casco da corsa?", "Olá, sabe onde posso encontrar um capacete de corrida?" },
        new[] { "Hi! When does the race against the Desert champion start?", "Bonjour ! Quand commence la course contre le champion du Désert ?", "Hallo! Wann beginnt das Rennen gegen den Wüstenchampion?", "¡Hola! ¿Cuándo empieza la carrera contra el campeón del Desierto?", "Salve! Quando comincia la gara contro il campione del Deserto?", "Olá! Quando começa a corrida contra o campeão do Deserto?" },
        new[] { "Hi! How do I get to the Emerald Moon from here?", "Bonjour ! Comment aller sur la Lune d'Emeraude d'ici ?", "Hallo! Wie komme ich von hier zum Smaragd-Mond?", "¡Hola! ¿Cómo llego desde aquí a la Luna de Esmeralda?", "Salve! Come si arriva da qui alla Luna di Smeraldo?", "Olá! Como chego daqui à Lua de Esmeralda?" },
        new[] { "Hi, do you know how I can get HAL working again?", "Bonjour, savez-vous comment faire remarcher HAL ?", "Hallo, wissen Sie, wie ich HAL wieder zum Laufen bringe?", "Hola, ¿sabe cómo puedo hacer que HAL vuelva a funcionar?", "Salve, sa come posso far funzionare di nuovo HAL?", "Olá, sabe como posso pôr o HAL a funcionar outra vez?" },
        new[] { "Hi! When does the race against HAL start?", "Bonjour ! Quand commence la course contre HAL ?", "Hallo! Wann beginnt das Rennen gegen HAL?", "¡Hola! ¿Cuándo empieza la carrera contra HAL?", "Salve! Quando comincia la gara contro HAL?", "Olá! Quando começa a corrida contra o HAL?" },
        new[] { "Hi! How do I get to Otringal, on Zeelich?", "Bonjour ! Comment aller à Otringal, sur Zeelich ?", "Hallo! Wie komme ich nach Otringal auf Zeelich?", "¡Hola! ¿Cómo llego a Otringal, en Zeelich?", "Salve! Come si arriva a Otringal, su Zeelich?", "Olá! Como chego a Otringal, em Zeelich?" },
        new[] { "Hi, where do I sign up for the Cup race here?", "Bonjour, où puis-je m'inscrire pour la Coupe ici ?", "Hallo, wo kann ich mich hier für den Cup anmelden?", "Hola, ¿dónde me apunto a la Copa aquí?", "Salve, dove posso iscrivermi alla Coppa qui?", "Olá, onde me inscrevo na Taça aqui?" },
        // (the user's words, 2026-11-30: "Do you know how I can get into the race")
        new[] { "Hi, do you know how I can get into the race?", "Bonjour, savez-vous comment je peux participer à la course ?", "Hallo, wissen Sie, wie ich in das Rennen komme?", "Hola, ¿sabe cómo puedo entrar en la carrera?", "Salve, sa come posso entrare nella gara?", "Olá, sabe como posso entrar na corrida?" },
        new[] { "Hi, where do I drive my qualifying lap?", "Bonjour, où dois-je faire mon tour de qualification ?", "Hallo, wo fahre ich meine Qualifikationsrunde?", "Hola, ¿dónde tengo que dar mi vuelta de clasificación?", "Salve, dove devo fare il mio giro di qualifica?", "Olá, onde faço a minha volta de qualificação?" },
        new[] { "Hi, do you know where I can find a room for the night?", "Bonjour, savez-vous où je peux trouver une chambre pour la nuit ?", "Hallo, wissen Sie, wo ich ein Zimmer für die Nacht finde?", "Hola, ¿sabe dónde puedo encontrar una habitación para esta noche?", "Salve, sa dove posso trovare una camera per la notte?", "Olá, sabe onde posso arranjar um quarto para esta noite?" },
        new[] { "Is it late already? I'd better get some sleep before race day.", "Il est déjà tard ? Je ferais mieux de dormir avant le jour de la course.", "Ist es schon spät? Ich sollte vor dem Renntag lieber schlafen.", "¿Ya es tarde? Mejor duermo un poco antes del día de la carrera.", "È già tardi? Meglio dormire un po' prima del giorno della gara.", "Já é tarde? É melhor dormir antes do dia da corrida." },
        new[] { "Do you know where I can get an ignition coil?", "Vous savez où je pourrais trouver une bobine d'allumage ?", "Wissen Sie, wo ich eine Zündspule bekomme?", "¿Sabe dónde puedo conseguir una bobina de encendido?", "Sa dove posso trovare una bobina d'accensione?", "Sabe onde posso arranjar uma bobina de ignição?" },
        new[] { "Hi, do you know where I can find the singer at Rick's bar? I've a letter for her.", "Bonjour, savez-vous où trouver la chanteuse du bar de Rick ? J'ai une lettre pour elle.", "Hallo, wissen Sie, wo ich die Sängerin aus Ricks Bar finde? Ich habe einen Brief für sie.", "Hola, ¿sabe dónde puedo encontrar a la cantante del bar de Rick? Tengo una carta para ella.", "Salve, sa dove posso trovare la cantante del bar di Rick? Ho una lettera per lei.", "Olá, sabe onde posso encontrar a cantora do bar do Rick? Tenho uma carta para ela." },
        new[] { "Hi, do you know where the gazogem seller is? I've the singer's reply for him.", "Bonjour, savez-vous où est le vendeur de gazogem ? J'ai la réponse de la chanteuse pour lui.", "Hallo, wissen Sie, wo der Gazogem-Verkäufer ist? Ich habe die Antwort der Sängerin für ihn.", "Hola, ¿sabe dónde está el vendedor de gazogem? Tengo la respuesta de la cantante para él.", "Salve, sa dov'è il venditore di gazogem? Ho la risposta della cantante per lui.", "Olá, sabe onde está o vendedor de gazogem? Tenho a resposta da cantora para ele." },
        new[] { "Hi! When does the Otringal race start?", "Bonjour ! Quand commence la course d'Otringal ?", "Hallo! Wann beginnt das Rennen von Otringal?", "¡Hola! ¿Cuándo empieza la carrera de Otringal?", "Salve! Quando comincia la gara di Otringal?", "Olá! Quando começa a corrida de Otringal?" },
        new[] { "Hi, have you seen a black car come this way?", "Bonjour, avez-vous vu passer une voiture noire ?", "Hallo, haben Sie hier einen schwarzen Wagen vorbeifahren sehen?", "Hola, ¿ha visto pasar por aquí un coche negro?", "Salve, ha visto passare di qui una macchina nera?", "Olá, viu passar por aqui um carro preto?" },
        new[] { "Hi, is it true the souvenir seller has a picture of that black car?", "Bonjour, est-ce vrai que le vendeur de souvenirs a une photo de cette voiture noire ?", "Hallo, stimmt es, dass der Souvenirverkäufer ein Bild von diesem schwarzen Wagen hat?", "Hola, ¿es verdad que el vendedor de recuerdos tiene una foto de ese coche negro?", "Salve, è vero che il venditore di souvenir ha una foto di quella macchina nera?", "Olá, é verdade que o vendedor de lembranças tem uma foto daquele carro preto?" },
        new[] { "Hi, have you seen De La Fontaine? I want to ask him about a black car.", "Bonjour, avez-vous vu De la Fontaine ? Je voudrais l'interroger sur une voiture noire.", "Hallo, haben Sie Brunnenschein gesehen? Ich möchte ihn nach einem schwarzen Wagen fragen.", "Hola, ¿ha visto a De la Fontaine? Quiero preguntarle por un coche negro.", "Salve, ha visto De la Fontaine? Vorrei chiedergli di una macchina nera.", "Olá, viu o De La Fontaine? Queria perguntar-lhe por um carro preto." },
        new[] { "Hi! When does the race against De La Fontaine's tanker start?", "Bonjour ! Quand commence la course contre le camion-citerne de De la Fontaine ?", "Hallo! Wann beginnt das Rennen gegen Brunnenscheins Tankwagen?", "¡Hola! ¿Cuándo empieza la carrera contra el camión cisterna de De la Fontaine?", "Salve! Quando comincia la gara contro l'autocisterna di De la Fontaine?", "Olá! Quando começa a corrida contra o camião-cisterna do De La Fontaine?" },
        new[] { "Hi! When does the race against the monkey monster start?", "Bonjour ! Quand commence la course contre le monstre singe ?", "Hallo! Wann beginnt das Rennen gegen das Affenmonster?", "¡Hola! ¿Cuándo empieza la carrera contra el monstruo mono?", "Salve! Quando comincia la gara contro il mostro scimmia?", "Olá! Quando começa a corrida contra o monstro macaco?" },
        new[] { "Hi, have you seen the miner's lost glove?", "Bonjour, avez-vous vu le gant perdu du mineur ?", "Hallo, haben Sie den verlorenen Handschuh des Bergmanns gesehen?", "Hola, ¿ha visto el guante perdido del minero?", "Salve, ha visto il guanto perduto del minatore?", "Olá, viu a luva perdida do mineiro?" },
        new[] { "Hi, do you know where the miner is? I've found his glove!", "Bonjour, savez-vous où est le mineur ? J'ai trouvé son gant !", "Hallo, wissen Sie, wo der Bergmann ist? Ich habe seinen Handschuh gefunden!", "Hola, ¿sabe dónde está el minero? ¡He encontrado su guante!", "Salve, sa dov'è il minatore? Ho trovato il suo guanto!", "Olá, sabe onde está o mineiro? Encontrei a luva dele!" },
        new[] { "Hi! When does the race against the miner's bulldozer start?", "Bonjour ! Quand commence la course contre le bulldozer du mineur ?", "Hallo! Wann beginnt das Rennen gegen die Planierraupe des Bergmanns?", "¡Hola! ¿Cuándo empieza la carrera contra la excavadora del minero?", "Salve! Quando comincia la gara contro il bulldozer del minatore?", "Olá! Quando começa a corrida contra o buldózer do mineiro?" },
        new[] { "Hi, do you know where I can get a pass for the Queen's race?", "Bonjour, savez-vous où obtenir un laissez-passer pour la course de la Reine ?", "Hallo, wissen Sie, wo ich einen Passierschein für das Rennen der Königin bekomme?", "Hola, ¿sabe dónde puedo conseguir un pase para la carrera de la Reina?", "Salve, sa dove posso avere un lasciapassare per la gara della Regina?", "Olá, sabe onde posso arranjar um passe para a corrida da Rainha?" },
        new[] { "Hi! When does the race against the Queen of the Mosquibees start?", "Bonjour ! Quand commence la course contre la Reine des Mosquibees ?", "Hallo! Wann beginnt das Rennen gegen die Königin der Mosquibees?", "¡Hola! ¿Cuándo empieza la carrera contra la Reina de los Mosquibees?", "Salve! Quando comincia la gara contro la Regina dei Mosquibee?", "Olá! Quando começa a corrida contra a Rainha dos Mosquibees?" },
        new[] { "Hi, do you know how I can seal the cracks in the hide-out before the race?", "Bonjour, savez-vous comment boucher les fissures de la cachette avant la course ?", "Hallo, wissen Sie, wie ich die Risse im Versteck vor dem Rennen abdichte?", "Hola, ¿sabe cómo puedo sellar las grietas del escondite antes de la carrera?", "Salve, sa come posso sigillare le crepe del nascondiglio prima della gara?", "Olá, sabe como posso tapar as fendas do esconderijo antes da corrida?" },
        new[] { "Hi! When does the race against the dissident start?", "Bonjour ! Quand commence la course contre le dissident ?", "Hallo! Wann beginnt das Rennen gegen den Dissidenten?", "¡Hola! ¿Cuándo empieza la carrera contra el disidente?", "Salve! Quando comincia la gara contro il dissidente?", "Olá! Quando começa a corrida contra o dissidente?" },
        new[] { "Hi, do you know how I can get through the door to the halls?", "Bonjour, savez-vous comment passer la porte des salles ?", "Hallo, wissen Sie, wie ich durch die Tür zu den Hallen komme?", "Hola, ¿sabe cómo puedo cruzar la puerta de las salas?", "Salve, sa come posso passare la porta delle sale?", "Olá, sabe como posso passar a porta das salas?" },
        new[] { "Hi! When does the race against the Emperor's soldier start?", "Bonjour ! Quand commence la course contre le soldat de l'Empereur ?", "Hallo! Wann beginnt das Rennen gegen den Soldaten des Kaisers?", "¡Hola! ¿Cuándo empieza la carrera contra el soldado del Emperador?", "Salve! Quando comincia la gara contro il soldato dell'Imperatore?", "Olá! Quando começa a corrida contra o soldado do Imperador?" },
        new[] { "Hi, do you know the way through the palace to Stan?", "Bonjour, connaissez-vous le chemin jusqu'à Stan dans le palais ?", "Hallo, kennen Sie den Weg durch den Palast zu Stan?", "Hola, ¿conoce el camino hasta Stan en el palacio?", "Salve, conosce la strada fino a Stan nel palazzo?", "Olá, conhece o caminho até ao Stan no palácio?" },
        new[] { "Hi! When does my race with Stan to the window start?", "Bonjour ! Quand commence la course avec Stan jusqu'à la fenêtre ?", "Hallo! Wann beginnt das Rennen gegen Stan bis zum Fenster?", "¡Hola! ¿Cuándo empieza la carrera con Stan hasta la ventana?", "Salve! Quando comincia la sfida con Stan fino alla finestra?", "Olá! Quando começa a corrida com o Stan até à janela?" },
        new[] { "Have you seen FunFrock? It's time to beat him once and for all!", "Avez-vous vu FunFrock ? Il est temps de le battre une fois pour toutes !", "Haben Sie FunFrock gesehen? Zeit, ihn ein für alle Mal zu schlagen!", "¿Ha visto a FunFrock? ¡Es hora de vencerlo de una vez por todas!", "Ha visto FunFrock? È ora di batterlo una volta per tutte!", "Viu o FunFrock? Está na hora de o vencer de uma vez por todas!" },
        // (Citadel, chapter 1: once he knows his gloves are gone -- Zoe's word, the empty car, Tim's)
        new[] { "Hi, have you seen who took my driving gloves?", "Bonjour, avez-vous vu qui a pris mes gants de conduite ?", "Hallo, haben Sie gesehen, wer meine Fahrhandschuhe genommen hat?", "Hola, ¿ha visto quién se llevó mis guantes de conducir?", "Salve, ha visto chi ha preso i miei guanti da pilota?", "Olá, viu quem levou as minhas luvas de condução?" },
        // (the Desert's spanner: the spanner, the parts to deliver, the Comets' owner's race, the payment and the spanner bought, the
        // spanner for Zoe)
        new[] { "Hi, do you know where I can get a special spanner?", "Bonjour, savez-vous où je peux trouver une clé spéciale ?", "Hallo, wissen Sie, wo ich einen Spezialschlüssel bekomme?", "Hola, ¿sabe dónde puedo conseguir una llave especial?", "Salve, sa dove posso trovare una chiave speciale?", "Olá, sabe onde posso arranjar uma chave especial?" },
        new[] { "Hi, is the Dome of the Slate this way? I've bike parts to deliver.", "Bonjour, le Dôme de l'Ardoise, c'est par ici ? J'ai des pièces de vélo à livrer.", "Hallo, geht es hier zum Dom des Schiefers? Ich muss Fahrradteile abliefern.", "Hola, ¿se va por aquí a la Cúpula de la Pizarra? Tengo que entregar unas piezas de bici.", "Salve, la Cupola dell'Ardesia è da questa parte? Devo consegnare dei pezzi di bici.", "Olá, a Cúpula da Ardósia é por aqui? Tenho peças de bicicleta para entregar." },
        new[] { "Hi, have you seen the Comets' owner? He wants me to ride in his race.", "Bonjour, avez-vous vu le propriétaire des Comets ? Il veut que je coure pour lui.", "Hallo, haben Sie den Besitzer der Comets gesehen? Er will, dass ich in seinem Rennen fahre.", "Hola, ¿ha visto al dueño de los Comets? Quiere que corra en su carrera.", "Salve, ha visto il proprietario dei Comets? Vuole che corra nella sua gara.", "Olá, viu o dono dos Comets? Quer que eu corra na corrida dele." },
        new[] { "Hi, is Citadel Cycles still open? I've its payment, and a spanner to buy.", "Bonjour, Citadel Cycles est encore ouvert ? J'ai son paiement, et une clé à acheter.", "Hallo, hat Citadel Cycles noch offen? Ich habe das Geld für den Laden und muss einen Schlüssel kaufen.", "Hola, ¿sigue abierto Citadel Cycles? Llevo su pago, y tengo una llave que comprar.", "Salve, Citadel Cycles è ancora aperto? Ho il suo pagamento, e una chiave da comprare.", "Olá, a Citadel Cycles ainda está aberta? Tenho o pagamento deles, e uma chave para comprar." },
        new[] { "Hi, have you seen Zoe? I've got the spanner for my sand filters.", "Bonjour, avez-vous vu Zoé ? J'ai la clé pour mes filtres à sable.", "Hallo, haben Sie Zoe gesehen? Ich habe den Schlüssel für meine Sandfilter.", "Hola, ¿ha visto a Zoe? Tengo la llave para mis filtros de arena.", "Salve, ha visto Zoe? Ho la chiave per i miei filtri per la sabbia.", "Olá, viu a Zoe? Tenho a chave para os meus filtros de areia." },
        // (Otringal: the bowling alley Rick told of, his boxer, the killer blue robot by the hidden elevator (the town's answers: OpenerAnswers), the fixer's poker. The first the bowling alley itself, not
        // the Casino's owner: asked of the owner too, the one Rick sent him to for its way, whose answer is "The bowling alley? Sure, I can
        // tell you where it is" -- the user, 2026-12-11: "he currently asks "Do you know where I can find the casino owner", he should be
        // asking "Do you know where I can find the bowling alley"")
        new[] { "Hi, do you know where I can find the bowling alley?", "Bonjour, savez-vous où je peux trouver le bowling ?", "Hallo, wissen Sie, wo ich die Bowlingbahn finde?", "Hola, ¿sabe dónde puedo encontrar la bolera?", "Salve, sa dove posso trovare la sala da bowling?", "Olá, sabe onde posso encontrar o bowling?" },
        new[] { "Hi! Any tips for beating a boxer?", "Bonjour ! Un conseil pour battre un boxeur ?", "Hallo! Haben Sie einen Tipp, wie man einen Boxer schlägt?", "¡Hola! ¿Algún consejo para ganar a un boxeador?", "Salve! Qualche consiglio per battere un pugile?", "Olá! Algum conselho para vencer um pugilista?" },
        new[] { "Hi, do you know where I can find the killer blue robot?", "Bonjour, savez-vous où je peux trouver le robot bleu tueur ?", "Hallo, wissen Sie, wo ich den blauen Killerroboter finde?", "Hola, ¿sabe dónde puedo encontrar al robot azul asesino?", "Salve, sa dove posso trovare il robot blu assassino?", "Olá, sabe onde posso encontrar o robô azul assassino?" },
        new[] { "Hi! Any tips for beating a man at poker?", "Bonjour ! Un conseil pour battre un homme au poker ?", "Hallo! Haben Sie einen Tipp, wie man jemanden beim Poker schlägt?", "¡Hola! ¿Algún consejo para ganar a alguien al póquer?", "Salve! Qualche consiglio per battere qualcuno a poker?", "Olá! Algum conselho para ganhar a alguém no póquer?" },
        // (Otringal's race day: the car won't start)
        new[] { "The engine won't start... the ignition coil's missing!", "Le moteur ne démarre pas... la bobine d'allumage a disparu !", "Der Motor springt nicht an ... die Zündspule fehlt!", "El motor no arranca... ¡falta la bobina de encendido!", "Il motore non parte... manca la bobina d'accensione!", "O motor não pega... falta a bobina de ignição!" },
        // (the Desert's stranded racer)
        new[] { "Hi, have you seen a racer stuck in the sand?", "Bonjour, avez-vous vu un pilote ensablé ?", "Hallo, haben Sie einen Rennfahrer gesehen, der im Sand feststeckt?", "Hola, ¿ha visto a un piloto atascado en la arena?", "Salve, ha visto un pilota insabbiato?", "Olá, viu algum piloto atolado na areia?" },
        // (Otringal: the town's answers to "where can I find the killer blue robot?" -- most the same pointer in their own words, behind the
        // prison, kept there so no one escapes; some don't know. The user, 2026-12-11: "Twinsen should be told it's kept behind the prison as
        // a security measure to prevent people escaping"; "Not everybody Twinsen talks to should use the same line, most should give him
        // similar pointers, some may not know and this is okay also")
        new[] { "The killer blue robot? They keep it behind the prison. Security, so nobody walks out of there.", "Le robot bleu tueur ? On le garde derrière la prison. Par sécurité, pour que personne n'en sorte.", "Der blaue Killerroboter? Den halten sie hinter dem Gefängnis. Zur Sicherheit, damit keiner da rausspaziert.", "¿El robot azul asesino? Lo tienen detrás de la prisión. Por seguridad, para que nadie salga de allí.", "Il robot blu assassino? Lo tengono dietro la prigione. Per sicurezza, così nessuno esce da lì.", "O robô azul assassino? Mantêm-no atrás da prisão. Por segurança, para ninguém sair de lá." },
        new[] { "Behind the prison, last I heard. The Emperor's idea: anyone who escapes runs straight into it.", "Derrière la prison, aux dernières nouvelles. Une idée de l'Empereur : tout évadé tombe droit dessus.", "Hinter dem Gefängnis, soweit ich weiß. Die Idee des Kaisers: Wer ausbricht, läuft ihm direkt in die Arme.", "Detrás de la prisión, que yo sepa. Idea del Emperador: quien se escapa, se topa de frente con él.", "Dietro la prigione, per quel che so. Un'idea dell'Imperatore: chi evade ci finisce dritto addosso.", "Atrás da prisão, pelo que sei. Ideia do Imperador: quem foge vai direitinho contra ele." },
        new[] { "Round the back of the prison, dear. It's there to stop the prisoners escaping, and it's very good at its job.", "Derrière la prison, mon petit. Il est là pour empêcher les prisonniers de s'évader, et il fait très bien son travail.", "Hinten am Gefängnis, mein Junge. Er soll die Gefangenen am Ausbrechen hindern, und das macht er sehr gut.", "En la parte de atrás de la prisión, cielo. Está ahí para que los presos no se escapen, y hace muy bien su trabajo.", "Sul retro della prigione, caro. È lì per impedire ai prigionieri di evadere, e fa benissimo il suo lavoro.", "Nas traseiras da prisão, querido. Está lá para impedir os presos de fugir, e faz muito bem o seu trabalho." },
        new[] { "You'll find it behind the prison, making sure nobody breaks out. I'd keep my distance if I were you.", "Tu le trouveras derrière la prison, à veiller à ce que personne ne s'évade. À ta place, je garderais mes distances.", "Du findest ihn hinter dem Gefängnis, wo er aufpasst, dass keiner ausbricht. An deiner Stelle würde ich Abstand halten.", "Lo encontrarás detrás de la prisión, vigilando que nadie se fugue. Yo que tú, guardaría las distancias.", "Lo troverai dietro la prigione, a controllare che nessuno evada. Fossi in te, starei alla larga.", "Vais encontrá-lo atrás da prisão, a garantir que ninguém foge. No teu lugar, mantinha a distância." },
        new[] { "Behind the prison walls, they say. A guard that never sleeps, so no one ever gets out.", "Derrière les murs de la prison, à ce qu'on dit. Un gardien qui ne dort jamais, pour que personne ne sorte.", "Hinter den Gefängnismauern, heißt es. Ein Wächter, der nie schläft, damit keiner je rauskommt.", "Detrás de los muros de la prisión, dicen. Un guardia que nunca duerme, para que nadie salga jamás.", "Dietro le mura della prigione, dicono. Una guardia che non dorme mai, così nessuno esce più.", "Atrás dos muros da prisão, dizem. Um guarda que nunca dorme, para ninguém sair de lá." },
        new[] { "It guards the back of the prison. Nobody's escaped since they put it there.", "Il garde l'arrière de la prison. Personne ne s'est évadé depuis qu'on l'a mis là.", "Er bewacht die Rückseite des Gefängnisses. Seit er dort steht, ist keiner mehr ausgebrochen.", "Vigila la parte trasera de la prisión. Nadie se ha escapado desde que lo pusieron allí.", "Sorveglia il retro della prigione. Da quando l'hanno messo lì, nessuno è più evaso.", "Guarda as traseiras da prisão. Ninguém fugiu desde que o puseram lá." },
        new[] { "A killer robot? No idea, and I'd rather not find out.", "Un robot tueur ? Aucune idée, et je préfère ne pas le savoir.", "Ein Killerroboter? Keine Ahnung, und ich will's auch gar nicht wissen.", "¿Un robot asesino? Ni idea, y prefiero no saberlo.", "Un robot assassino? Non ne ho idea, e preferisco non saperlo.", "Um robô assassino? Não faço ideia, e prefiro não saber." },
        new[] { "Sorry, never heard of it. Ask someone who's been in trouble with the law.", "Désolé, jamais entendu parler. Demande à quelqu'un qui a eu des ennuis avec la justice.", "Tut mir leid, nie davon gehört. Frag jemanden, der schon mal Ärger mit dem Gesetz hatte.", "Lo siento, nunca he oído hablar de él. Pregunta a alguien que haya tenido problemas con la ley.", "Mi dispiace, mai sentito. Chiedi a qualcuno che ha avuto guai con la legge.", "Desculpa, nunca ouvi falar. Pergunta a alguém que já teve problemas com a lei." },
        // (Otringal's race day: his car won't go, and he hasn't been told why yet -- the marshal at the start line tells him)
        new[] { "It's not working. I should speak to the race marshal.", "Elle ne marche pas. Je devrais parler à la commissaire de course.", "Er läuft nicht. Ich sollte mit der Rennkommissarin sprechen.", "No funciona. Debería hablar con la comisaria de carrera.", "Non funziona. Dovrei parlare con la commissaria di gara.", "Não está funcionando. Devo falar com a comissária da corrida." },
        // (the town circuit: his racing overalls, in the museum)
        new[] { "Hello! Do you know if Miss Bloop's museum is open? I need my racing overalls back for the race.", "Bonjour ! Savez-vous si le musée de Mlle Bloop est ouvert ? Il me faut ma combinaison de course pour la course.", "Hallo! Wissen Sie, ob das Museum von Fräulein Bloop geöffnet hat? Ich brauche meinen Rennoverall für das Rennen.", "¡Hola! ¿Sabe si el museo de la señorita Bloop está abierto? Necesito mi mono de carreras para la carrera.", "Salve! Sa se il museo della signorina Bloop è aperto? Mi serve la mia tuta da corsa per la gara.", "Olá! Sabe se o museu da menina Bloop está aberto? Preciso do meu macacão de corrida para a corrida." },
        // (the Francos' trail to De La Fontaine, 2026-12-28)
        new[] { "Hi, can you tell me whose gazogem this is?", "Bonjour, pouvez-vous me dire de qui vient ce gazogem ?", "Hallo, können Sie mir sagen, von wem dieses Gazogem stammt?", "Hola, ¿puede decirme de quién es este gazogem?", "Salve, sa dirmi di chi è questo gazogem?", "Olá, sabe dizer-me de quem é este gazogem?" },
        new[] { "Hi, do you know where Mr. Kurtz's glasses are?", "Bonjour, savez-vous où sont les lunettes de M. Kurtz ?", "Hallo, wissen Sie, wo Herrn Kurtz' Brille ist?", "Hola, ¿sabe dónde están las gafas del señor Kurtz?", "Salve, sa dove sono gli occhiali del signor Kurtz?", "Olá, sabe onde estão os óculos do senhor Kurtz?" },
        new[] { "Hi, do you know where I can get a yard key for the refinery?", "Bonjour, savez-vous où je peux trouver une clé de la cour de la raffinerie ?", "Hallo, wissen Sie, wo ich einen Hofschlüssel für die Raffinerie bekomme?", "Hola, ¿sabe dónde puedo conseguir una llave del patio de la refinería?", "Salve, sa dove posso trovare una chiave del piazzale della raffineria?", "Olá, sabe onde posso arranjar uma chave do pátio da refinaria?" },
        new[] { "Hi, do you know the way to De La Fontaine's office?", "Bonjour, connaissez-vous le chemin du bureau de De la Fontaine ?", "Hallo, kennen Sie den Weg zu Brunnenscheins Büro?", "Hola, ¿sabe cómo se llega al despacho de De la Fontaine?", "Salve, sa come si arriva all'ufficio di De la Fontaine?", "Olá, sabe o caminho para o escritório do De La Fontaine?" },
    };

    // The town's answers to a goal's question (RACEMOD.CPP opener_answer=: the one asked answers first, the same answer each time from the
    // same person) -- the goal, its answers
    private static readonly (OpenerLine Goal, OpenerLine[] Answers)[] OpenerAnswers =
    {
        (OpenerLine.TwinsenSeekLift, new[] { OpenerLine.AnswerRobotBack, OpenerLine.AnswerRobotEmperor, OpenerLine.AnswerRobotRound, OpenerLine.AnswerRobotDistance,
                                            OpenerLine.AnswerRobotNeverSleeps, OpenerLine.AnswerRobotNobodyEscaped, OpenerLine.AnswerRobotNoIdea, OpenerLine.AnswerRobotNeverHeard }),
    };

    private static readonly OpenerLine[] OpenerHellos = { OpenerLine.TwinsenHello, OpenerLine.TwinsenHowsItGoing, OpenerLine.TwinsenGoodDay };

    // Twinsen's words at a fixed id that are no opening line, and the island whose bank has them: Otringal's race day, the car that won't
    // go (car_dead=, car_dead_until=). (Till 2026-12-14 the coil's line was in no bank -- only goals and hellos were written -- and the
    // engine's Dial of it said nothing.)
    private static readonly (int Island, OpenerLine Line)[] OpenerSaid =
    {
        (RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenCoilMissing),
        (RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenCarSeeMarshal),
    };

    // A goal: the island's text bank (its island byte), Twinsen's line, and the game variables it wants, each within its bounds
    private readonly record struct OpenerGoal(int Island, OpenerLine Line, (int Var, int Lo, int Hi)[] When);
    private static (int, int, int) Is(int var, int value) => (var, value, value);
    private static (int, int, int) In(int var, int lo, int hi) => (var, lo, hi);
    private static (int, int, int) Chapter(int chapter) => (OpenerChapter, chapter, chapter);

    // In each island's order: the first that holds is said
    private static OpenerGoal[] OpenerGoals() => new OpenerGoal[]
    {
        // the dream
        new(RaceTrackIsland.Polar.IslandByte, OpenerLine.TwinsenDreamFunFrock, new[] { Chapter(0) }),
        // the storm: the Wizard Zoe sent him to, Raph at the track, the gloves, Raph's time, the lighthouse, bed -- but the gloves first once
        // he's been told he needs them: the quest he's in (2026-11-23, the user: "We need to be more intelligent with Twinsen's opening line
        // for the quest he's in" -- the sewers' painter, who saw the thief go by, was asked for the Wizard). The gloves only once he's been
        // told he needs them to drive a lap (Q_GLOVES 1: Raph, Mr. Paul, Flick, the start line's gate), the thief once he knows they're gone
        // (2: Zoe's word, the empty car, Tim's -- the user, 2026-11-30: "remove the references to Twinsen's driving gloves until he realises
        // he needs them"); the Wizard till he's met him (StormPlot 1, the game's own), then Raph till Raph stops for him
        // (since 2026-12-11 on the storm's one line of steps, STORM_STEP -- the user: "why not have a single byte that we increment 0 =
        // looking for weather wizard, 1 = talk to raph, 2 = need gloves...." -- the thief only once he knows they're gone, within the gloves'
        // step)
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenSeekThief, new[] { Chapter(1), Is(StormStep, StepGloves), Is(GlovesSlot, 0), Is(QGloves, GlovesGone) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenSeekGloves, new[] { Chapter(1), Is(StormStep, StepGloves), Is(GlovesSlot, 0) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenSeekWizard, new[] { Chapter(1), Is(StormStep, StepWizard) }),
        // (Raph till he has been talked to: STORM_STEP moves on to the gloves then. Not "till he stops for him" -- RaphHere -- since he's
        // on a break by the start line from the Wizard's word, the race-track mode's parade_rest=, his variable set all along)
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenSeekRaph, new[] { Chapter(1), Is(StormStep, StepRaph) }),
        // (each goal said only once he's been told of it -- the user, 2026-11-30, the sweep after "Twinsen wakes up in the imperial hotel and
        // is instantly asking people about an ignition coil even before he knows he needs one"; before it, a hello)
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenBeatRaph, new[] { Chapter(1), Is(StormStep, StepBeat), Is(BeatVar, 0) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenToLighthouse, new[] { Chapter(1), Is(StormStep, StepLighthouse) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenToBed, new[] { Chapter(1), Is(StormStep, StepBed) }),
        // the town circuit: Luc's wheel (Felix's tyre for bait), the entry fee, the race, the ferry
        // (the tyre in hand is the bait traded for it, QBait BaitTraded, whatever Luc's own step -- traded before Luc had told, his step
        // never came to WheelFound and Twinsen went on asking for a tyre with one in hand: the user, 2026-11-23)
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenBaitForFelix, new[] { Chapter(2), In(QLucCar, LucTold, WheelFitted - 1), Is(QBait, BaitHeld) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenWheelForLuc, new[] { Chapter(2), In(QLucCar, LucTold, WheelFound - 1), In(QBait, 0, BaitHeld) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenWheelFound, new[] { Chapter(2), In(QLucCar, 0, WheelFitted - 1), Is(QBait, BaitTraded) }),
        // (the entry not yet paid: a hello -- "I need twenty kashes for the race's entry fee" made no sense as an opening line, least of all
        // before Mr. Paul had told him the fee; the user, 2026-11-22, "Let's have him just say hello". TwinsenEntryFee's line kept in the
        // bank, unsaid, so the lines after it keep their ids; the race line only once the entry is paid)
        // (his racing overalls, once he's been told he needs them: before the race's own line -- the user, 2026-12-14)
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenSeekOutfit, new[] { Chapter(2), Is(Citadel.CitadelOveralls.OverallsSlot, 0), Is(OutfitTold, 1), Is(WonVar, 0) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenTownRace, new[] { Chapter(2), Is(EntryPaid, 1), Is(WonVar, 0) }),
        // (back on Citadel in the Desert's chapter, by the car ferry: the spanner's chain -- RaceTrackStory.SpannerChain)
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenSeekSpanner, new[] { Chapter(3), Is(QSpanner, SpannerAsked) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenDeliverParts, new[] { Chapter(3), Is(QSpanner, SpannerParts) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenCometsOwner, new[] { Chapter(3), In(QSpanner, SpannerRaceAsked, SpannerRaceOn) }),
        // (the payment to Citadel Cycles and the spanner to buy: a hello -- the user, 2026-12-11, of "Hi, is Citadel Cycles still open? I've its
        // payment, and a spanner to buy.": "this line is silly, it can just be replaced with "Hello". Twinsen already knows where Citadel Cycles
        // is, so he doesn't need to ask anybody, and he knows it's open as the owner is waiting for his payment". A hello as the goal, not
        // none, so no later goal of the chapter is said in its place; TwinsenBuySpanner's line kept in the bank, unsaid, so the lines after it
        // keep their ids)
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenHello, new[] { Chapter(3), In(QSpanner, SpannerRaceLost, SpannerPaid) }),
        new(RaceTrackIsland.Citadel.IslandByte, OpenerLine.TwinsenSpannerForZoe, new[] { Chapter(3), Is(QSpanner, SpannerHeld) }),
        // (the race won, the ferry to the Desert next: a hello -- "I've a ferry to catch to the White Leaf Desert" told no one anything; the
        // user, 2026-11-22, "In this instance we can just have Twinsen say hello, as it's clear where he's heading". TwinsenFerry's line kept
        // in the bank, unsaid, so the lines after it keep their ids)
        // the Desert: the Dean, his pages, the filters, the helmet, the race; won (chapter 4 there), the moon
        // (the track shut only once Flick has said so, Q_PAGES 1 -- the user, 2026-11-23: "Twinsen shouldn't tell people he needs the dean
        // to open the race track, until he's been told the dean has shut the race track"; the pages' line with all three in hand, 7)
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenTrackShut, new[] { Chapter(3), Is(QPages, 1), In(PagesFoundVar, 0, 6) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenSeekPages, new[] { Chapter(3), In(QPages, 2, PagesDiploma - 1), In(PagesFoundVar, 0, 6) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenPagesFound, new[] { Chapter(3), In(QPages, 0, PagesDiploma - 1), Is(PagesFoundVar, 7) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenSandFilters, new[] { Chapter(3), Is(QFilters, 0), Is(RadioAnsweredA, 3) }),
        // (the filters with Zoe, the spanner's chain -- here and back on Citadel, by the car ferry: RaceTrackStory.SpannerChain)
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenSeekSpanner, new[] { Chapter(3), Is(QSpanner, SpannerAsked) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenDeliverParts, new[] { Chapter(3), Is(QSpanner, SpannerParts) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenCometsOwner, new[] { Chapter(3), In(QSpanner, SpannerRaceAsked, SpannerRaceOn) }),
        // (a hello, as on Citadel: the payment and the spanner -- the user, 2026-12-11, "it can just be replaced with "Hello"")
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenHello, new[] { Chapter(3), In(QSpanner, SpannerRaceLost, SpannerPaid) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenSpannerForZoe, new[] { Chapter(3), Is(QSpanner, SpannerHeld) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenFitFilters, new[] { Chapter(3), Is(QFilters, FiltersGiven) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenSeekHelmet, new[] { Chapter(3), In(Citadel.CitadelOveralls.GlovesSlot, 0, Citadel.CitadelOveralls.GearBoth - 1), Is(HelmetTold, 1) }),
        // (the racer stranded at the Temple bend, once he knows of him, till they've talked -- RaceTrackStory.Tow)
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenSeekStranded, new[] { Chapter(3), Is(TowTold, 1), Is(QTow, 0) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenDesertRace, new[] { Chapter(3), In(QPages, 0, PagesWon - 1) }),
        new(RaceTrackIsland.Desert.IslandByte, OpenerLine.TwinsenToMoon, new[] { In(OpenerChapter, 3, 4) }),
        // the Emerald Moon: HAL, his race, then Otringal
        new(RaceTrackIsland.Emerald.IslandByte, OpenerLine.TwinsenFixHal, new[] { Chapter(4), In(QHal, 1, HalMended - 1) }),
        new(RaceTrackIsland.Emerald.IslandByte, OpenerLine.TwinsenRaceHal, new[] { Chapter(4), Is(QHal, HalMended) }),
        new(RaceTrackIsland.Emerald.IslandByte, OpenerLine.TwinsenToOtringal, new[] { Chapter(4), In(QHal, HalWon, HalDone) }),
        // Otringal: the Cup's race, full, the bribe, qualifying, the night, the coil, the race; won, the black car
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenCupRace, new[] { Chapter(5), Is(QFee, 0) }),
        // (the full grid's way since 2026-12-01: "Do you know how I can get into the race", then the Casino's owner, his boxer, the hidden
        // elevator, the fixer's poker -- RaceTrackStory.OtringalGrid)
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenGridFull, new[] { Chapter(5), Is(QFee, FeeFull), Is(QGrid, 0) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenSeekGolum, new[] { Chapter(5), Is(QFee, FeeFull), Is(QGrid, GridRickTold) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenBoxTips, new[] { Chapter(5), Is(QFee, FeeFull), In(QGrid, GridBoxOffered, GridBoxLost) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenSeekLift, new[] { Chapter(5), Is(QFee, FeeFull), Is(QGrid, GridLiftTold) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenPokerTips, new[] { Chapter(5), Is(QFee, FeeFull), In(QGrid, GridPokerOffered, GridPokerWon) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenQualify, new[] { Chapter(5), Is(QFee, FeePaid), Is(OtringalDay, 0) }),
        // (a room, and the coil, asked about only once he's been told of them -- the marshal's word after qualifying (Q_NIGHT 1), hers at the
        // line on race day (Q_COIL 1): before, race day's opener was the coil from the moment he woke -- the user, 2026-11-30, "Twinsen wakes
        // up in the imperial hotel and is instantly asking people about an ignition coil even before he knows he needs one")
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenNeedRoom, new[] { Chapter(5), Is(QFee, FeePaid), Is(OtringalDay, DayQualified), Is(QNight, NightTold) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenSleep, new[] { Chapter(5), Is(QFee, FeePaid), Is(OtringalDay, DayQualified) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenAskCoil, new[] { Chapter(5), Is(QFee, FeePaid), Is(OtringalDay, DayRaceDay), Is(QCoil, CoilTold) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenLetter, new[] { Chapter(5), Is(QFee, FeePaid), Is(OtringalDay, DayRaceDay), Is(QCoil, CoilLetter) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenReply, new[] { Chapter(5), Is(QFee, FeePaid), Is(OtringalDay, DayRaceDay), Is(QCoil, CoilAnswer) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenOtringalRace, new[] { Chapter(5), Is(QFee, FeePaid) }),
        new(RaceTrackIsland.Otringal.IslandByte, OpenerLine.TwinsenBlackCar, new[] { Chapter(5) }),
        // the lava lake (Celebration Island), the black car still
        new(RaceTrackIsland.CelebrationLava.IslandByte, OpenerLine.TwinsenSellerPicture, new[] { Chapter(6), Is(SellerBeaten, 0), Is(ClueShuttle, 1) }),
        new(RaceTrackIsland.CelebrationLava.IslandByte, OpenerLine.TwinsenBlackCar, new[] { Chapter(6) }),
        // the Island of the Francos: De La Fontaine, whom nobody has seen; whose fuel is in the can; Mr. Kurtz's glasses; the refinery's yard key;
        // with it, the way up to his office
        new(RaceTrackIsland.Knartas.IslandByte, OpenerLine.TwinsenOffice, new[] { Chapter(7), Is(QFuel, FuelRead), In(YardKeyVar, YardKeyHeld, YardGateOpen) }),
        new(RaceTrackIsland.Knartas.IslandByte, OpenerLine.TwinsenYardKey, new[] { Chapter(7), Is(QFuel, FuelRead) }),
        new(RaceTrackIsland.Knartas.IslandByte, OpenerLine.TwinsenGlasses, new[] { Chapter(7), Is(QFuel, FuelGlasses) }),
        new(RaceTrackIsland.Knartas.IslandByte, OpenerLine.TwinsenWhoseFuel, new[] { Chapter(7), Is(QFuel, FuelCan) }),
        new(RaceTrackIsland.Knartas.IslandByte, OpenerLine.TwinsenFontaine, new[] { Chapter(7), Is(QFuel, 1) }),
        new(RaceTrackIsland.Knartas.IslandByte, OpenerLine.TwinsenHello, new[] { Chapter(7), Is(QFuel, FuelNurse) }),
        new(RaceTrackIsland.Knartas.IslandByte, OpenerLine.TwinsenFrancosRace, new[] { Chapter(7), Is(QFuel, FuelOpen) }),
        new(RaceTrackIsland.Knartas.IslandByte, OpenerLine.TwinsenBlackCar, new[] { Chapter(7) }),
        // the Elevator Platform (a win moves the chapter on)
        new(RaceTrackIsland.Elevator.IslandByte, OpenerLine.TwinsenRaceMonster, new[] { Chapter(8) }),
        // Wannies Island: the miner's glove
        new(RaceTrackIsland.Wannies.IslandByte, OpenerLine.TwinsenSeekGlove, new[] { Chapter(9), Is(QGlove, MinerTold) }),
        new(RaceTrackIsland.Wannies.IslandByte, OpenerLine.TwinsenGloveFound, new[] { Chapter(9), Is(QGlove, GloveFound) }),
        new(RaceTrackIsland.Wannies.IslandByte, OpenerLine.TwinsenRaceMiner, new[] { Chapter(9), In(QGlove, GloveBack, OpenerAny) }),
        // Mosquibees Island: the pass, the Queen
        new(RaceTrackIsland.Mosquibe.IslandByte, OpenerLine.TwinsenNeedPass, new[] { Chapter(10), In(QPass, VentTold, RingShown - 1) }),
        new(RaceTrackIsland.Mosquibe.IslandByte, OpenerLine.TwinsenRaceQueen, new[] { Chapter(10) }),
        // the Island under Celebration: the cracks, the dissident
        new(RaceTrackIsland.Volcano.IslandByte, OpenerLine.TwinsenSealCracks, new[] { Chapter(11), In(QSlabs, SlabsTold, SlabsSealed - 1) }),
        new(RaceTrackIsland.Volcano.IslandByte, OpenerLine.TwinsenRaceDissident, new[] { Chapter(11), Is(QSlabs, SlabsSealed) }),
        // Island CX: the door to the halls, the Emperor's soldier
        new(RaceTrackIsland.CxTower.IslandByte, OpenerLine.TwinsenHallsDoor, new[] { Chapter(12), In(QCxKey, KeyTold, KeyTraded - 1) }),
        new(RaceTrackIsland.CxTower.IslandByte, OpenerLine.TwinsenRaceSoldier, new[] { Chapter(12), Is(QCxKey, KeyTraded) }),
        // the Emperor's palace (island 4, Otringal's bank): Stan, his sprint
        new(RaceTrackIsland.Palace.IslandByte, OpenerLine.TwinsenSeekStan, new[] { Chapter(13), In(QEmperor, 0, StanReady - 1) }),
        new(RaceTrackIsland.Palace.IslandByte, OpenerLine.TwinsenRaceStan, new[] { Chapter(13), Is(StatueVar, 0) }),
        // the final, round the statue (Celebration Island's bank)
        new(RaceTrackIsland.Celebration.IslandByte, OpenerLine.TwinsenBeatFunFrock, new[] { Chapter(14), In(FinalStep, 0, FinalWon - 1) }),
    };

    // (the umbrella thief, the game's scene 48's actor 6, copied for the story's thief: not opened to while he's in the sewers, down the hatch
    // to cornered -- his own lines carry it, "Fine, fine! Here are your gloves" after "I'm looking for the Weather Wizard" made no sense;
    // the town's other people of his entity opened to as before)
    private const int ThiefEntityId = 71;

    // God on his cloud over the Elevator Platform (Heaven.HeavenGod, scene 406 -- island 10's: the Elevator Platform's file is raced there)
    // never opened to: "Hi! When does the race against..." was said to him first. His entity is the build's own, read from the built game as
    // the race file is written; null when the build hasn't made him.
    internal static string? OpenerQuietKeys(string gameDirectory) =>
        Heaven.HeavenGod.Find(gameDirectory) is var god and >= 0 ? $"opener_quiet={god}\n" : null;

    // The race file's keys for an island (RaceCarEngineFile.EngineFile): its goals in the story, the hellos, Zoe never greeted and the thief
    // not in the sewers
    // (`plain`: Citadel's plain greetings, OpenerPlainKeys -- read from the built game as the race file is written)
    internal static string OpenerKeys(RaceTrackIsland island, bool story, string? plain = null, string? quiet = null)
    {
        var text = new System.Text.StringBuilder();
        if (story)
            foreach (var goal in OpenerGoals().Where(g => g.Island == island.IslandByte))
                text.Append($"opener={OpenerBase + (int)goal.Line}{string.Concat(goal.When.Select(w => $" {w.Var} {w.Lo} {w.Hi}"))}\n");
        text.Append($"opener_hello={string.Join(' ', OpenerHellos.Select(h => OpenerBase + (int)h))}\n");
        text.Append($"opener_quiet={CompanionEntityId}\n");
        if (story) text.Append($"opener_quiet={ThiefEntityId} {OpenerChapter} 1 1 {QThief} {ThiefDown} {ThiefCornered}\n");
        if (story && island.IslandByte == RaceTrackIsland.Elevator.IslandByte && quiet is not null) text.Append(quiet);
        if (story && island.IslandByte == RaceTrackIsland.Citadel.IslandByte && plain is not null) text.Append(plain);
        // (the town's answers to the island's goals that have them)
        if (story)
            foreach (var (goal, answers) in OpenerAnswers.Where(a => OpenerGoals().Any(g => g.Island == island.IslandByte && g.Line == a.Goal)))
                text.Append($"opener_answer={OpenerBase + (int)goal} {string.Join(' ', answers.Select(a => OpenerBase + (int)a))}\n");
        return text.ToString();
    }

    // Twinsen's own plain greetings in Citadel's game scenes -- "Hello.", "Hello Mr. Paul.", "Hello Mrs. Brune." -- said by his own life
    // before the other's answer, where no opener= line reaches: in chapter 1 his goal said in their place (the user, 2026-12-11: "Twinsen's
    // opening lines, and the response he gets from NPCs should reflect this and follow this story line" -- RACEMOD.CPP opener_plain=). The
    // game's ids; a retold one ("Hello Miss.": IslandRetell.Citadel) under its new id, found in the built bank by its words. Not the
    // Wizard's "Good day, Master": his own goal. Not the gloves' and thief's goals: the scripts ask about the thief after the hello
    // themselves then (ThiefHunt).
    private static readonly int[] CitadelPlainHellos = { 100, 101, 326, 425, 500, 501, 502, 503, 504, 505, 506, 507, 508, 509, 510 };
    private static readonly OpenerLine[] PlainGoals =
        { OpenerLine.TwinsenSeekWizard, OpenerLine.TwinsenSeekRaph, OpenerLine.TwinsenBeatRaph, OpenerLine.TwinsenToLighthouse, OpenerLine.TwinsenToBed };

    internal static string? OpenerPlainKeys(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, "TEXT.HQR");
        if (!File.Exists(path)) return null;
        var hqr = HqrArchive.Open(path);
        var bank = Lba2TextBank.Load(hqr, Lba2TextBank.English(hqr), RaceTrackIsland.Citadel.IslandByte + 3);
        var ids = new SortedSet<int>();
        foreach (var retail in CitadelPlainHellos)
        {
            if (bank.Find(retail) is { } own && own.Value.Length > 0) ids.Add(retail);
            if (IslandRetell.Citadel.FirstOrDefault(l => l.Retail == retail).Words is [var words, ..] &&
                bank.Texts.FirstOrDefault(t => t.Id < OpenerBase && t.Value == words) is { } retold) ids.Add(retold.Id);
        }
        return ids.Count == 0 ? null
            : $"opener_plain={string.Join(' ', ids)}\nopener_plain_goal={string.Join(' ', PlainGoals.Select(g => OpenerBase + (int)g))}\n";
    }

    // The set's own (the story file, read on every island): the hellos and Zoe never greeted, for wherever no island's file is raced --
    // Celebration Island before the statue rises (the ballroom, 405), the moon outside its track's scenes, a game loaded there: no island's
    // file, and Twinsen said nothing first (the user, 2026-11-22: "We need Twinsen's opening line goal led everywhere. If there's times he
    // isn't explicitly goal led then he can just say hello"). An island's own file puts its goals in place of these as it loads.
    internal static string OpenerSetKeys() =>
        $"opener_hello={string.Join(' ', OpenerHellos.Select(h => OpenerBase + (int)h))}\nopener_quiet={CompanionEntityId}\n";

    // The lines into the island's text bank, every language (RaceTrackService.Story, each island's track): the hellos and the island's goals
    // at OpenerBase + their number -- the bank's earlier ones there first taken out, so a build made again puts the same in
    internal static List<string> OpenerTexts(string gameDirectory, RaceTrackIsland island)
    {
        var log = new List<string>();
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        if (!File.Exists(textPath)) return log;
        var lines = OpenerHellos.Concat(OpenerGoals().Where(g => g.Island == island.IslandByte).Select(g => g.Line))
            .Concat(OpenerSaid.Where(f => f.Island == island.IslandByte).Select(f => f.Line)).Distinct().OrderBy(l => (int)l).ToList();
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var file = island.IslandByte + 3;
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < languages; lang++)
        {
            var bank = Lba2TextBank.Load(text, lang, file);
            bank.Texts.RemoveAll(t => t.Id >= OpenerBase);
            foreach (var line in lines)
                bank.Texts.Add(new Lba2TextBank.Text { Id = OpenerBase + (int)line, Attribute = Lba2TextBank.NormalAttribute, Bytes = Dos.GetBytes(OpenerLines[(int)line][lang < OpenerLines[(int)line].Length ? lang : 0]) });
            // (and a lost race's official's word, RaceTrackStory.Rerun: Mr. Paul's and the flag marshal's, at RerunBase)
            for (var r = 0; r < RerunLines.Length; r++)
                bank.Texts.Add(new Lba2TextBank.Text { Id = RerunBase + r, Attribute = Lba2TextBank.NormalAttribute, Bytes = Dos.GetBytes(RerunLines[r][lang < RerunLines[r].Length ? lang : 0]) });
            // (and the demo's end at the ferry office, Citadel Island's: RaceTrackStory.Rerun DemoFerryLine)
            if (island.IslandByte == RaceTrackIsland.Citadel.IslandByte)
                bank.Texts.Add(new Lba2TextBank.Text { Id = DemoFerryText, Attribute = Lba2TextBank.NormalAttribute, Bytes = Dos.GetBytes(DemoFerryLine[lang < DemoFerryLine.Length ? lang : 0]) });
            hqr = bank.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        log.Add($"Twinsen's opening lines: {lines.Count} in file {file} ({island.Name}), texts {OpenerBase}+, in all {languages} languages");
        return log;
    }
}
