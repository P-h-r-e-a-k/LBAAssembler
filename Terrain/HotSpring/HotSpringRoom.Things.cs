using System.Collections.Generic;

namespace LBAAssembler.Terrain.HotSpring;

// What stands in the hot spring's cave, and what is said there.
internal static partial class HotSpringRoom
{
    private static IEnumerable<Placement> Things()
    {
        const int C = 512;
        // the cave mouth up the bridge's far bank, in the rock across its end (the bridge takes him out before he reaches the bank)
        yield return new Placement(Kind.Backdrop, HotSpringProps.CaveMouth, MouthX, FloorY, BankZ0 * C);
        yield return new Placement(Kind.Prop, HotSpringProps.Lantern, (BankX1 + 1) * C - 256, FloorY, (DoorCellZ + DoorCells) * C - 256);
        // by the door: the towels on their rail on the reed mat, a stool of them, a bucket
        yield return new Placement(Kind.Prop, HotSpringProps.TowelRack, 38 * C + 256, FloorY, 32 * C + 256);
        yield return new Placement(Kind.Prop, HotSpringProps.Stool, 35 * C + 256, FloorY, 31 * C + 256);
        yield return new Placement(Kind.Prop, HotSpringProps.Bucket, 36 * C + 200, FloorY, 32 * C + 300);
        // the warm pool: a bench against the north wall, one against the west wall, a bucket at its corner
        yield return new Placement(Kind.Prop, HotSpringProps.Bench, 14 * C + 256, FloorY, 9 * C);
        yield return new Placement(Kind.Prop, HotSpringProps.Bench, 9 * C, FloorY, 14 * C, 1024);
        yield return new Placement(Kind.Prop, HotSpringProps.Bucket, 20 * C + 256, FloorY, 11 * C);
        // the hot pool: a bench west of it and one south, a stool of towels
        yield return new Placement(Kind.Prop, HotSpringProps.Bench, 9 * C, FloorY, 23 * C + 256, 1024);
        yield return new Placement(Kind.Prop, HotSpringProps.Bench, 15 * C, FloorY, 29 * C + 256, 2048);
        yield return new Placement(Kind.Prop, HotSpringProps.Stool, 19 * C + 256, FloorY, 28 * C + 256);
        // the hottest pool: its steps down into the water at its south edge, where the boards come to it (in the water's first row,
        // their foot at its surface); the spirit's gauge and its best mark; a bench to watch from, north of it
        yield return new Placement(Kind.Flat, HotSpringProps.PoolSteps, (FiercePool.X0 + FiercePool.X1 + 1) * 256, PoolSurface, (FiercePool.Z1 + 1) * C - 256, 2048);
        yield return new Placement(Kind.Prop, HotSpringProps.Gauge, GaugeAt.X, FloorY, GaugeAt.Z, 0, "gauge");
        yield return new Placement(Kind.Flat, HotSpringProps.Marker, GaugeAt.X, FloorY + HotSpringProps.GaugeFoot, GaugeAt.Z, 0, "marker");
        yield return new Placement(Kind.Prop, HotSpringProps.Bench, 31 * C + 256, FloorY, 14 * C + 256);
        // the sauna: its benches along the north wall, its stove, its screen towards the pools
        yield return new Placement(Kind.Prop, HotSpringProps.SaunaBench, 40 * C, FloorY, NorthFace);
        yield return new Placement(Kind.Prop, HotSpringProps.SaunaStove, 38 * C, FloorY, 13 * C);
        yield return new Placement(Kind.Prop, HotSpringProps.SaunaScreen, 36 * C, FloorY, 10 * C + 256, 1024);
        yield return new Placement(Kind.Prop, HotSpringProps.Bucket, 39 * C + 300, FloorY, 13 * C + 300);
        // the lamps
        foreach (var (x, z) in Lamps) yield return new Placement(Kind.Prop, HotSpringProps.Lantern, x, FloorY, z);
        // the cave's own: stalagmites along the walls and in the corners
        yield return new Placement(Kind.Prop, HotSpringProps.StalagmitesA, 9 * C, FloorY, 9 * C);
        yield return new Placement(Kind.Prop, HotSpringProps.StalagmitesB, 18 * C, FloorY, 9 * C + 100);
        yield return new Placement(Kind.Prop, HotSpringProps.StalagmitesA, 9 * C, FloorY, 20 * C);
        yield return new Placement(Kind.Prop, HotSpringProps.StalagmitesB, 9 * C + 100, FloorY, 34 * C);
        yield return new Placement(Kind.Prop, HotSpringProps.StalagmitesA, 24 * C, FloorY, 34 * C + 200);
        yield return new Placement(Kind.Prop, HotSpringProps.StalagmitesB, 42 * C, FloorY, 34 * C);
        yield return new Placement(Kind.Prop, HotSpringProps.StalagmitesA, 42 * C + 300, FloorY, 23 * C);
        yield return new Placement(Kind.Prop, HotSpringProps.StalagmitesB, 33 * C, FloorY, 9 * C + 100);
    }

    // English, French, German, Spanish, Italian, Portuguese -- all the fire spirit's but the last, the sign's outside
    internal static readonly string[][] Lines =
    {
        new[]   // Intro
        {
            "What? Another one, dripping on my rocks. This is my spring. The big pool is warm, the turquoise one is hot, and the one boiling over the lava vent is mine. Want to prove something? Get in the boiling one and stay in. I'll count. Out by the steps when you've had enough. Nobody lasts.",
            "Quoi ? Encore un qui dégouline sur mes rochers. C'est ma source. Le grand bassin est tiède, le turquoise est chaud, et celui qui bout au-dessus de la cheminée de lave, c'est le mien. Tu veux prouver quelque chose ? Entre dans celui qui bout et restes-y. Je compte. Tu sors par les marches quand tu n'en peux plus. Personne ne tient.",
            "Was? Schon wieder einer, der mir auf die Felsen tropft. Das ist meine Quelle. Das große Becken ist warm, das türkise ist heiß, und das brodelnde über dem Lavaschlot gehört mir. Willst du etwas beweisen? Steig ins brodelnde und bleib drin. Ich zähle. Raus über die Stufen, wenn du genug hast. Keiner hält durch.",
            "¿Qué? Otro más goteando sobre mis rocas. Este es mi manantial. La poza grande está tibia, la turquesa está caliente, y la que hierve sobre la chimenea de lava es la mía. ¿Quieres demostrar algo? Métete en la que hierve y quédate dentro. Yo cuento. Sales por los escalones cuando no puedas más. Nadie aguanta.",
            "Cosa? Un altro che mi gocciola sulle rocce. Questa è la mia sorgente. La vasca grande è tiepida, quella turchese è calda, e quella che ribolle sopra il camino di lava è mia. Vuoi dimostrare qualcosa? Entra in quella che ribolle e restaci. Conto io. Esci dai gradini quando non ne puoi più. Non resiste nessuno.",
            "O quê? Mais um a pingar nas minhas rochas. Esta é a minha nascente. A poça grande está morna, a turquesa está quente, e a que ferve por cima da chaminé de lava é a minha. Queres provar alguma coisa? Entra na que ferve e fica lá dentro. Eu conto. Sais pelos degraus quando não aguentares mais. Ninguém aguenta.",
        },
        new[]   // Again
        {
            "Back for more? The boiling pool is where it always was. In you get. I'm counting.",
            "Encore toi ? Le bassin qui bout n'a pas bougé. Allez, dedans. Je compte.",
            "Schon wieder da? Das brodelnde Becken ist, wo es immer war. Rein mit dir. Ich zähle.",
            "¿Otra vez? La poza que hierve sigue donde estaba. Adentro. Yo cuento.",
            "Di nuovo qui? La vasca che ribolle è dov'è sempre stata. Dentro. Conto io.",
            "Outra vez? A poça que ferve está onde sempre esteve. Para dentro. Eu conto.",
        },
        new[]   // AgainProud
        {
            "You again. The gold mark on my gauge is yours, and I haven't forgiven you for it. In you get, then. I'm counting.",
            "Encore toi. La marque dorée sur ma jauge, c'est la tienne, et je ne te l'ai pas pardonnée. Allez, dedans. Je compte.",
            "Du schon wieder. Die goldene Marke an meinem Messrohr ist deine, und das habe ich dir nicht verziehen. Also rein mit dir. Ich zähle.",
            "Tú otra vez. La marca dorada de mi medidor es tuya, y no te la he perdonado. Venga, adentro. Yo cuento.",
            "Ancora tu. Il segno d'oro sul mio misuratore è tuo, e non te l'ho perdonato. Su, dentro. Conto io.",
            "Tu outra vez. A marca dourada no meu medidor é tua, e ainda não ta perdoei. Vá, para dentro. Eu conto.",
        },
        new[]   // Unasked
        {
            "Oi! That pool is mine! ... Hmph. Well, you're in it now. Stay as long as you dare. I'm counting. Out by the steps.",
            "Hé ! Ce bassin est à moi ! ... Hmpf. Bon, tu y es. Reste tant que tu oses. Je compte. On sort par les marches.",
            "He! Das Becken gehört mir! ... Hmpf. Na gut, jetzt bist du drin. Bleib, solange du dich traust. Ich zähle. Raus geht es über die Stufen.",
            "¡Eh! ¡Esa poza es mía! ... Hum. Bueno, ya estás dentro. Quédate mientras te atrevas. Yo cuento. Se sale por los escalones.",
            "Ehi! Quella vasca è mia! ... Uff. Be', ormai ci sei dentro. Resta finché ne hai il coraggio. Conto io. Si esce dai gradini.",
            "Ei! Essa poça é minha! ... Hum. Bom, já lá estás. Fica enquanto tiveres coragem. Eu conto. Sai-se pelos degraus.",
        },
        new[]   // Dipped
        {
            "In and out like a dipped biscuit. That wasn't a bath, that was a mistake.",
            "Dedans, dehors, comme un biscuit qu'on trempe. Ce n'était pas un bain, c'était une erreur.",
            "Rein und raus wie ein eingetunkter Keks. Das war kein Bad, das war ein Versehen.",
            "Dentro y fuera como una galleta mojada. Eso no ha sido un baño, ha sido un error.",
            "Dentro e fuori come un biscotto inzuppato. Quello non era un bagno, era uno sbaglio.",
            "Dentro e fora como uma bolacha molhada. Isso não foi um banho, foi um engano.",
        },
        new[]   // Few
        {
            "A few seconds. My kettle lasts longer, and it complains less.",
            "Quelques secondes. Ma bouilloire tient plus longtemps, et elle se plaint moins.",
            "Ein paar Sekunden. Mein Kessel hält länger durch, und er jammert weniger.",
            "Unos segundos. Mi tetera aguanta más, y se queja menos.",
            "Qualche secondo. Il mio bollitore resiste di più, e si lamenta di meno.",
            "Uns segundos. A minha chaleira aguenta mais, e queixa-se menos.",
        },
        new[]   // Tourist
        {
            "Hmph. Longer than the tourists. Still pink, though. Still soft.",
            "Hmpf. Plus longtemps que les touristes. Mais encore tout rose. Encore tendre.",
            "Hmpf. Länger als die Touristen. Aber immer noch rosa. Immer noch weich.",
            "Hum. Más que los turistas. Pero sigues rosado. Sigues blando.",
            "Uff. Più dei turisti. Ma sei ancora rosa. Ancora tenero.",
            "Hum. Mais do que os turistas. Mas ainda estás cor-de-rosa. Ainda estás mole.",
        },
        new[]   // Twenty
        {
            "Twenty and more. Fine. Fine! The spring will put you right: there, good as new. Don't tell anyone I was nice.",
            "Vingt et plus. Bon. Bon ! La source va te remettre d'aplomb : voilà, comme neuf. Ne dis à personne que j'ai été gentil.",
            "Zwanzig und mehr. Gut. Gut! Die Quelle bringt dich wieder in Ordnung: da, wie neu. Sag keinem, dass ich nett war.",
            "Veinte y más. Vale. ¡Vale! El manantial te dejará bien: ahí tienes, como nuevo. No le digas a nadie que he sido amable.",
            "Venti e passa. Va bene. Va bene! La sorgente ti rimette a posto: ecco, come nuovo. Non dire a nessuno che sono stato gentile.",
            "Vinte e mais. Está bem. Está bem! A nascente põe-te em forma: pronto, como novo. Não digas a ninguém que fui simpático.",
        },
        new[]   // Thirty
        {
            "Thirty?! In MY pool? Nobody does thirty. ... Hmph. The spring has put you right. Now go and drip somewhere else.",
            "Trente ?! Dans MON bassin ? Personne ne fait trente. ... Hmpf. La source t'a remis d'aplomb. Maintenant va dégouliner ailleurs.",
            "Dreißig?! In MEINEM Becken? Keiner schafft dreißig. ... Hmpf. Die Quelle hat dich wieder in Ordnung gebracht. Und jetzt tropf woanders.",
            "¡¿Treinta?! ¿En MI poza? Nadie llega a treinta. ... Hum. El manantial te ha dejado bien. Ahora vete a gotear a otra parte.",
            "Trenta?! Nella MIA vasca? Nessuno arriva a trenta. ... Uff. La sorgente ti ha rimesso a posto. Adesso vai a gocciolare da un'altra parte.",
            "Trinta?! Na MINHA poça? Ninguém chega a trinta. ... Hum. A nascente pôs-te em forma. Agora vai pingar para outro lado.",
        },
        new[]   // FortyFive
        {
            "Stop it. You're making the lava look lukewarm. Forty-five and more, and not even a blister. What are you made of, basalt?",
            "Arrête. À côté de toi, la lave a l'air tiède. Quarante-cinq et plus, et pas une cloque. Tu es fait en quoi, en basalte ?",
            "Hör auf. Neben dir sieht die Lava lauwarm aus. Fünfundvierzig und mehr, und nicht eine Blase. Woraus bist du, aus Basalt?",
            "Para ya. A tu lado la lava parece tibia. Cuarenta y cinco y más, y ni una ampolla. ¿De qué estás hecho, de basalto?",
            "Smettila. Vicino a te la lava sembra tiepida. Quarantacinque e passa, e nemmeno una vescica. Di cosa sei fatto, di basalto?",
            "Para com isso. Ao pé de ti a lava parece morna. Quarenta e cinco e mais, e nem uma bolha. De que és feito, de basalto?",
        },
        new[]   // Out
        {
            "OUT! Out, before you boil my spring dry! Sixty. Nobody does sixty. I'm not counting any higher: I have my pride.",
            "DEHORS ! Dehors, avant de faire bouillir toute ma source ! Soixante. Personne ne fait soixante. Je ne compte pas plus haut : j'ai ma fierté.",
            "RAUS! Raus, bevor du mir die Quelle leer kochst! Sechzig. Keiner schafft sechzig. Höher zähle ich nicht: Ich habe meinen Stolz.",
            "¡FUERA! ¡Fuera, antes de que me seques el manantial a hervores! Sesenta. Nadie llega a sesenta. No cuento más: tengo mi orgullo.",
            "FUORI! Fuori, prima che tu mi faccia evaporare la sorgente! Sessanta. Nessuno arriva a sessanta. Non conto oltre: ho il mio orgoglio.",
            "FORA! Fora, antes que me seques a nascente a ferver! Sessenta. Ninguém chega a sessenta. Não conto mais: tenho o meu orgulho.",
        },
        new[]   // Prize
        {
            "Here. A clover box. A dissident left it by the pool and never came back for it. Take it before I change my mind.",
            "Tiens. Une boîte à trèfles. Un dissident l'a laissée au bord du bassin et n'est jamais revenu la chercher. Prends-la avant que je change d'avis.",
            "Hier. Eine Kleeblattdose. Ein Dissident hat sie am Becken liegen lassen und nie wieder abgeholt. Nimm sie, bevor ich es mir anders überlege.",
            "Toma. Una caja de tréboles. Un disidente la dejó junto a la poza y nunca volvió a por ella. Cógela antes de que cambie de idea.",
            "Tieni. Una scatola per quadrifogli. Un dissidente l'ha lasciata accanto alla vasca e non è più tornato a prenderla. Prendila prima che cambi idea.",
            "Toma. Uma caixa de trevos. Um dissidente deixou-a junto à poça e nunca mais veio buscá-la. Leva-a antes que eu mude de ideias.",
        },
        new[]   // Sign
        {
            "HOT SPRING. Three pools: warm, hot, and don't. Towels inside. Complaints will be evaporated. - The Management",
            "SOURCE CHAUDE. Trois bassins : tiède, chaud, et surtout pas. Serviettes à l'intérieur. Les réclamations seront évaporées. - La Direction",
            "HEISSE QUELLE. Drei Becken: warm, heiß und lieber nicht. Handtücher drinnen. Beschwerden werden verdampft. - Die Leitung",
            "AGUAS TERMALES. Tres pozas: tibia, caliente y ni se te ocurra. Toallas dentro. Las quejas serán evaporadas. - La Dirección",
            "SORGENTE CALDA. Tre vasche: tiepida, calda e meglio di no. Asciugamani all'interno. I reclami verranno fatti evaporare. - La Direzione",
            "NASCENTE QUENTE. Três poças: morna, quente e nem penses. Toalhas lá dentro. As reclamações serão evaporadas. - A Gerência",
        },
    };
}
