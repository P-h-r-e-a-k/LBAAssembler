namespace LBAAssembler.Terrain.Beacon;

// The Hall of Queens' lines, into the Mosquibees' text file (BeaconDesign.Texts): the seven queens' whispers as he passes, said over their
// heads while the game goes on (GroupB.MarkSay), the shriek (a message, in its cut-scene) and the eldest's word after it (said), each
// queen's own line when he speaks to her, and the shrine's sign on the plateau. The whispers are docs/LBRA_WALKTHROUGH.md's; the place
// names as the rest of Beacon Head's text has them. English, French, German, Spanish, Italian, Portuguese.
internal static partial class HallOfQueens
{
    public enum QueenLine
    {
        Whisper0, Whisper1, Whisper2, Whisper3, Whisper4, Whisper5, Whisper6,
        Shriek, Again,
        Talk0, Talk1, Talk2, Talk3, Talk4, Talk5, Talk6, Talk7,
        Sign,
    }
    // (the lines said over the speaker's head: the whispers and the eldest's word after her shriek)
    public static IEnumerable<QueenLine> Said => Enumerable.Range((int)QueenLine.Whisper0, 7).Select(i => (QueenLine)i).Append(QueenLine.Again);

    internal static readonly string[][] QueenLines =
    {
        new[]   // Whisper0: the Dowager of the Lantern
        {
            "A visitor... How long has it been?",
            "Un visiteur... Depuis combien de temps n'en était-il pas venu ?",
            "Ein Besucher... Wie lange ist das her?",
            "Un visitante... ¿Cuánto tiempo ha pasado?",
            "Un visitatore... Da quanto tempo non ne veniva uno?",
            "Um visitante... Há quanto tempo não vinha um?",
        },
        new[]   // Whisper1: the Proud Queen
        {
            "Not a queen. Not even a drone. How disappointing.",
            "Pas une reine. Pas même un faux-bourdon. Quelle déception.",
            "Keine Königin. Nicht einmal eine Drohne. Wie enttäuschend.",
            "Ni una reina. Ni siquiera un zángano. Qué decepción.",
            "Non una regina. Nemmeno un fuco. Che delusione.",
            "Nem uma rainha. Nem sequer um zangão. Que desilusão.",
        },
        new[]   // Whisper2: the Rose Queen
        {
            "Mind the glass, young man. I bruise.",
            "Attention à la vitre, jeune homme. Je marque facilement.",
            "Vorsicht mit dem Glas, junger Mann. Ich bekomme schnell blaue Flecken.",
            "Cuidado con el cristal, jovencito. Me salen moratones.",
            "Attento al vetro, giovanotto. Mi vengono i lividi.",
            "Cuidado com o vidro, rapaz. Fico logo com nódoas negras.",
        },
        new[]   // Whisper3: the Iron Queen
        {
            "In my day, visitors bowed.",
            "De mon temps, les visiteurs s'inclinaient.",
            "Zu meiner Zeit haben sich Besucher verbeugt.",
            "En mis tiempos, las visitas hacían una reverencia.",
            "Ai miei tempi, i visitatori si inchinavano.",
            "No meu tempo, as visitas faziam uma vénia.",
        },
        new[]   // Whisper4: the Sky Queen
        {
            "Two legs and no wings. Is that the fashion now?",
            "Deux jambes et pas d'ailes. C'est la mode, maintenant ?",
            "Zwei Beine und keine Flügel. Ist das jetzt Mode?",
            "Dos piernas y ni un ala. ¿Ahora se lleva eso?",
            "Due gambe e niente ali. È questa la moda, adesso?",
            "Duas pernas e nenhuma asa. Agora é essa a moda?",
        },
        new[]   // Whisper5: the Queen Mother
        {
            "Psst. Tell my daughter her crown is crooked.",
            "Psst. Dites à ma fille que sa couronne est de travers.",
            "Psst. Sag meiner Tochter, ihre Krone sitzt schief.",
            "Psst. Dile a mi hija que lleva la corona torcida.",
            "Psst. Di' a mia figlia che ha la corona storta.",
            "Psst. Diz à minha filha que tem a coroa torta.",
        },
        new[]   // Whisper6: the Garden Queen
        {
            "Do come back. We so rarely get to watch anyone.",
            "Revenez donc. Nous avons si rarement quelqu'un à regarder.",
            "Komm doch wieder. Wir haben so selten jemanden zum Anschauen.",
            "Vuelve pronto. Casi nunca tenemos a nadie a quien mirar.",
            "Torna a trovarci. Capita così di rado di avere qualcuno da guardare.",
            "Volta sempre. É tão raro termos alguém para ver.",
        },
        new[]   // Shriek: the eldest, the first time
        {
            "WHO WALKS IN THE HALL OF QUEENS?!",
            "QUI OSE MARCHER DANS LA SALLE DES REINES ?!",
            "WER WANDELT DA IN DER HALLE DER KÖNIGINNEN?!",
            "¿¡QUIÉN ANDA POR LA SALA DE LAS REINAS!?",
            "CHI CAMMINA NELLA SALA DELLE REGINE?!",
            "QUEM ANDA NO SALÃO DAS RAINHAS?!",
        },
        new[]   // Again: the eldest, every time after
        {
            "Oh. It's you again. Carry on.",
            "Oh. C'est encore vous. Continuez.",
            "Ach. Du schon wieder. Weitergehen.",
            "Ah. Eres tú otra vez. Sigue, sigue.",
            "Oh. Sei di nuovo tu. Prosegui pure.",
            "Ah. És tu outra vez. Continua.",
        },
        new[]   // Talk0: the Dowager of the Lantern
        {
            "Forgive me if I stare. There is so little else to do down here.",
            "Pardonnez-moi de vous dévisager. Il y a si peu d'autres choses à faire, ici-bas.",
            "Verzeih, wenn ich starre. Hier unten gibt es so wenig anderes zu tun.",
            "Perdona que te mire tanto. Aquí abajo hay tan poco que hacer.",
            "Perdonami se ti fisso. Quaggiù c'è così poco altro da fare.",
            "Perdoa-me se te fico a olhar. Cá em baixo há tão pouco mais que fazer.",
        },
        new[]   // Talk1: the Proud Queen
        {
            "Move along, wingless thing. You're blocking my light.",
            "Circulez, créature sans ailes. Vous me cachez la lumière.",
            "Weiter, du flügelloses Ding. Du stehst mir im Licht.",
            "Circula, criatura sin alas. Me estás tapando la luz.",
            "Circolare, creatura senz'ali. Mi stai togliendo la luce.",
            "Circula, criatura sem asas. Estás a tapar-me a luz.",
        },
        new[]   // Talk2: the Rose Queen
        {
            "Not so close! You'll fog up the glass.",
            "Pas si près ! Vous allez embuer la vitre.",
            "Nicht so nah! Du beschlägst mir das Glas.",
            "¡No tan cerca! Vas a empañar el cristal.",
            "Non così vicino! Mi appanni il vetro.",
            "Não tão perto! Vais embaciar o vidro.",
        },
        new[]   // Talk3: the Iron Queen
        {
            "A bow, a curtsey, anything at all... No? Young people.",
            "Une révérence, un salut, n'importe quoi... Non ? Ah, la jeunesse.",
            "Eine Verbeugung, ein Knicks, irgendetwas... Nein? Die Jugend von heute.",
            "Una reverencia, un saludo, lo que sea... ¿No? La juventud de hoy.",
            "Un inchino, una riverenza, qualunque cosa... No? I giovani d'oggi.",
            "Uma vénia, uma mesura, qualquer coisa... Não? A juventude de hoje.",
        },
        new[]   // Talk4: the Sky Queen
        {
            "I once flew the whole island in a day. The whole island! It was smaller then, mind you.",
            "Un jour, j'ai survolé toute l'île en une seule journée. Toute l'île ! Elle était plus petite, à l'époque, remarquez.",
            "Ich bin einmal an einem einzigen Tag über die ganze Insel geflogen. Die ganze Insel! Sie war damals allerdings kleiner.",
            "Una vez sobrevolé la isla entera en un solo día. ¡La isla entera! Claro que entonces era más pequeña.",
            "Una volta ho sorvolato l'isola intera in un giorno solo. L'isola intera! Certo, allora era più piccola.",
            "Uma vez sobrevoei a ilha inteira num só dia. A ilha inteira! Bem, nessa altura era mais pequena.",
        },
        new[]   // Talk5: the Queen Mother
        {
            "My daughter sits on the throne now. She never listens to me. You tell her.",
            "C'est ma fille qui est sur le trône, maintenant. Elle ne m'écoute jamais. Dites-le-lui, vous.",
            "Jetzt sitzt meine Tochter auf dem Thron. Auf mich hört sie ja nie. Sag du es ihr.",
            "Ahora mi hija ocupa el trono. A mí nunca me escucha. Díselo tú.",
            "Ora sul trono siede mia figlia. A me non dà mai retta. Diglielo tu.",
            "Agora é a minha filha que está no trono. A mim nunca me ouve. Diz-lhe tu.",
        },
        new[]   // Talk6: the Garden Queen
        {
            "Is it still daytime up there? We lose all track of time down here.",
            "Fait-il encore jour, là-haut ? Ici, on perd toute notion du temps.",
            "Ist oben noch Tag? Hier unten verliert man jedes Zeitgefühl.",
            "¿Todavía es de día ahí arriba? Aquí abajo se pierde la noción del tiempo.",
            "Lassù è ancora giorno? Quaggiù si perde la cognizione del tempo.",
            "Lá em cima ainda é dia? Cá em baixo perde-se a noção do tempo.",
        },
        new[]   // Talk7: the Eldest
        {
            "Yes, yes, I shrieked. One must keep up appearances. Beacon Head is through the door beside me.",
            "Oui, oui, j'ai hurlé. Il faut bien tenir son rang. Le cap du Fanal, c'est par la porte à côté de moi.",
            "Ja, ja, ich habe geschrien. Man muss den Schein wahren. Zum Kap Leuchtfeuer geht es durch die Tür neben mir.",
            "Sí, sí, he chillado. Hay que guardar las apariencias. Al Cabo del Faro se sale por la puerta de al lado.",
            "Sì, sì, ho strillato. Bisogna pur salvare le apparenze. Per Capo del Faro si passa dalla porta qui accanto.",
            "Sim, sim, gritei. Há que manter as aparências. O Cabo do Farol é pela porta aqui ao lado.",
        },
        new[]   // Sign: the shrine's, on the plateau
        {
            "The Hall of Queens. Through to Beacon Head. Hush, and do not tap the glass.",
            "La Salle des Reines. Passage vers le cap du Fanal. Silence, et ne tapotez pas les vitres.",
            "Die Halle der Königinnen. Durchgang zum Kap Leuchtfeuer. Leise, und nicht ans Glas klopfen.",
            "La Sala de las Reinas. Paso al Cabo del Faro. Silencio, y no golpear el cristal.",
            "La Sala delle Regine. Passaggio per Capo del Faro. Silenzio, e non battere sul vetro.",
            "O Salão das Rainhas. Passagem para o Cabo do Farol. Silêncio, e não bater no vidro.",
        },
    };
}
