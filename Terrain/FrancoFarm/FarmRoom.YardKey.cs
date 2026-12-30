namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's manager's key to the refinery's yard (the user, 2026-12-27: "Perhaps Twinsen completing the farm quest could give him a key to
// access the refinery area that's fenced off"; the plan approved 2026-12-28). The farm takes its eggs up to the refinery every morning through
// the south gate, so he has one. Mr. Kurtz reads the can (Q_FUEL 5), Twinsen comes to him for the key, and he gives it once the ten hens are
// down (Q_HENS 2). A saved game from before 2026-12-30 may have the hens asked or down first: with them down he owes him a door opened, and
// hands the key over when the can is read. The key is the errands'
// slot's (RaceTrackStory.YardKey.cs); the gate and what is behind it, RaceTrackStory.FrancoTrail.cs. Asked before the can is read, with the gate
// found shut (its porter's words heard, GateShutVar), he says what he wants first: the user, 2026-12-30, the hens down and the puddle never
// scooped, "the farm boss says if I need a door opening to speak to him, but Twinsen won't talk to him about the gazogem factory gates
// being locked and needing the key, what am I missing?"
internal static partial class FarmRoom
{
    // (the new lines, after the pistol's, in FarmLine's order: English, French, German, Spanish, Italian, Portuguese)
    private static readonly string[][] KeyLines =
    {
        // ManagerKey
        new[]
        {
            "His racing blend, out of the plant at midnight? Roger must hear that from you, not from me. Take my yard key. I take his eggs through that gate every morning, long before anybody's up.",
            "Son mélange de course, sorti de l'usine à minuit ? C'est à toi de le dire à Roger, pas à moi. Prends ma clé de la cour. Je passe ce portail tous les matins avec ses œufs, bien avant que quiconque soit levé.",
            "Seine Rennmischung, um Mitternacht aus dem Werk? Das muss Holger von dir hören, nicht von mir. Nimm meinen Hofschlüssel. Ich bringe ihm jeden Morgen seine Eier durch dieses Tor, lange bevor irgendjemand wach ist.",
            "¿Su mezcla de carreras, salida de la planta a medianoche? Eso tiene que oírlo Roger de ti, no de mí. Toma mi llave del patio. Cada mañana paso por esa puerta con sus huevos, mucho antes de que nadie se levante.",
            "La sua miscela da corsa, fuori dallo stabilimento a mezzanotte? Roger deve sentirlo da te, non da me. Prendi la mia chiave del piazzale. Ogni mattina passo da quel cancello con le sue uova, molto prima che qualcuno sia sveglio.",
            "A mistura de corrida dele, a sair da fábrica à meia-noite? O Roger tem de ouvir isso de ti, não de mim. Leva a minha chave do pátio. Todas as manhãs passo aquele portão com os ovos dele, muito antes de alguém se levantar.",
        },
        // ManagerTurn
        new[]
        {
            "You've done the farm a good turn. If ever you need a door opened on this island, come and ask.",
            "Tu as rendu un fier service à la ferme. Si un jour tu as besoin qu'on t'ouvre une porte sur cette île, viens me voir.",
            "Du hast dem Hof einen großen Gefallen getan. Wenn du auf dieser Insel je eine Tür geöffnet brauchst, komm zu mir.",
            "Le has hecho un gran favor a la granja. Si alguna vez necesitas que te abran una puerta en esta isla, ven a pedírmelo.",
            "Hai fatto un gran favore alla fattoria. Se mai ti servirà una porta aperta su quest'isola, vieni a chiedermelo.",
            "Fizeste um grande favor à quinta. Se alguma vez precisares que te abram uma porta nesta ilha, vem ter comigo.",
        },
        // ManagerKeyHens
        new[]
        {
            "The yard key? Gladly, once there's a farm left to deliver from. Ten hens, Twinsen!",
            "La clé de la cour ? Volontiers, tant qu'il reste une ferme pour livrer. D'abord les dix poules, Twinsen !",
            "Der Hofschlüssel? Gern, wenn dann noch ein Hof zum Liefern übrig ist. Erst die zehn Hühner, Twinsen!",
            "¿La llave del patio? Con mucho gusto, en cuanto haya granja desde la que repartir. ¡Diez gallinas, Twinsen!",
            "La chiave del piazzale? Volentieri, quando ci sarà ancora una fattoria da cui consegnare. Dieci galline, Twinsen!",
            "A chave do pátio? Com todo o gosto, quando ainda houver quinta de onde entregar. Dez galinhas, Twinsen!",
        },
        // ManagerKeyAfter
        new[]
        {
            "Did the key turn? That lock is as stiff as Roger.",
            "La clé a tourné ? Cette serrure est aussi raide que Roger.",
            "Hat sich der Schlüssel gedreht? Das Schloss ist so stur wie Holger.",
            "¿Giró la llave? Esa cerradura es tan dura como Roger.",
            "Ha girato, la chiave? Quella serratura è dura come Roger.",
            "A chave rodou? Aquela fechadura é tão perra como o Roger.",
        },
        // TwinsenGate
        new[]
        {
            "The refinery's south gate is locked. Is there any way to open it?",
            "Le portail sud de la raffinerie est fermé à clé. Y a-t-il moyen de l'ouvrir ?",
            "Das Südtor der Raffinerie ist abgeschlossen. Lässt sich das irgendwie öffnen?",
            "La puerta sur de la refinería está cerrada con llave. ¿Hay alguna manera de abrirla?",
            "Il cancello sud della raffineria è chiuso a chiave. C'è modo di aprirlo?",
            "O portão sul da refinaria está trancado. Há alguma maneira de o abrir?",
        },
        // ManagerReason
        new[]
        {
            "There is: my yard key. But that's Roger's gate, and I won't lend it on a hunch. Bring me something to put under his nose. That black car filled up to the brim, they say, and a tank that full always drips. I'd look where the cars set off.",
            "Oui : ma clé de la cour. Mais c'est le portail de Roger, et je ne la prête pas sur une simple intuition. Trouve quelque chose à lui mettre sous le nez. On dit que cette voiture noire a fait le plein à ras bord, et un réservoir aussi plein goutte toujours. Moi, je chercherais là où les voitures prennent le départ.",
            "Ja: mit meinem Hofschlüssel. Aber das ist Holgers Tor, und auf bloßen Verdacht verleihe ich ihn nicht. Bring etwas, das man ihm unter die Nase halten kann. Der schwarze Wagen hat randvoll getankt, heißt es, und ein so voller Tank tropft immer. Ich würde da suchen, wo die Wagen losfahren.",
            "La hay: mi llave del patio. Pero esa puerta es de Roger, y no la presto por una corazonada. Tráeme algo que ponerle delante de las narices. Dicen que ese coche negro llenó el depósito hasta el borde, y un depósito tan lleno siempre gotea. Yo miraría donde salen los coches.",
            "Sì: la mia chiave del piazzale. Ma quello è il cancello di Roger, e non la presto per un semplice sospetto. Portami qualcosa da mettergli sotto il naso. Dicono che quell'auto nera abbia fatto il pieno fino all'orlo, e un serbatoio così pieno gocciola sempre. Io guarderei dove partono le macchine.",
            "Há: a minha chave do pátio. Mas o portão é do Roger, e não a empresto por um palpite. Traz-me alguma coisa para lhe pôr debaixo do nariz. Dizem que esse carro preto encheu o depósito até acima, e um depósito assim tão cheio pinga sempre. Eu procurava onde os carros arrancam.",
        },
        // ManagerWhose
        new[]
        {
            "So you've found some of that black car's fuel! Now find somebody who can tell you whose blend it is. If it's Roger's business, the key is yours.",
            "Tu as donc trouvé du carburant de cette voiture noire ! Reste à trouver quelqu'un qui puisse te dire de qui est ce mélange. Si ça regarde Roger, la clé est à toi.",
            "Du hast also etwas vom Treibstoff des schwarzen Wagens gefunden! Jetzt such jemanden, der dir sagt, wessen Mischung das ist. Wenn es Holger angeht, gehört der Schlüssel dir.",
            "¡Así que has encontrado combustible de ese coche negro! Ahora busca a alguien que te diga de quién es esa mezcla. Si es asunto de Roger, la llave es tuya.",
            "Allora hai trovato un po' del carburante di quell'auto nera! Adesso cerca qualcuno che ti dica di chi è quella miscela. Se riguarda Roger, la chiave è tua.",
            "Então encontraste combustível desse carro preto! Agora arranja alguém que te diga de quem é essa mistura. Se for assunto do Roger, a chave é tua.",
        },
        // GateNotYet: Twinsen at the barley field's gate, nobody having spoken of the hens
        new[]
        {
            "The barley field's gate. It's shut, and nobody has asked me in.",
            "Le portail du champ d'orge. Il est fermé, et personne ne m'a invité à entrer.",
            "Das Gatter zum Gerstenfeld. Es ist zu, und hereingebeten hat mich niemand.",
            "La cancela del campo de cebada. Está cerrada, y nadie me ha invitado a entrar.",
            "Il cancello del campo d'orzo. È chiuso, e nessuno mi ha invitato a entrare.",
            "A cancela do campo de cevada. Está fechada, e ninguém me convidou a entrar.",
        },
    };

    // (the can read and no key yet -- which only chapter 7 has: Twinsen comes to him for it)
    private static string WantsKey => $"{RaceTrackStory.FuelRead} <= var_game({RaceTrackStory.QFuel}) && 0 == var_game({RaceTrackStory.YardKeyVar})";
    // (the can read, the key in hand or not: a saved game past the gate has the hens still to do, if nobody has asked him)
    private static string HensTime => $"{RaceTrackStory.FuelRead} <= var_game({RaceTrackStory.QFuel})";
    // before the hens: Twinsen asks for the gate, and what the key costs him; his welcome to one who is past it
    private static string KeyBeforeHens(Func<FarmLine, int> say) => $@"                    if (0 == var_game({RaceTrackStory.YardKeyVar}))
                    {{
                        message_obj(0, {say(FarmLine.TwinsenGate)});
                        message({say(FarmLine.ManagerKeyHens)});
                    }}
                    else
                    {{
                        message({say(FarmLine.Manager)});
                    }}
";
    // the gate found shut and the can not read yet: Twinsen asks, and hears what is wanted first
    private static string GateAsked(Func<FarmLine, int> say) => $@"                            message_obj(0, {say(FarmLine.TwinsenGate)});
                            if ({RaceTrackStory.FuelCan} <= var_game({RaceTrackStory.QFuel}))
                            {{
                                message({say(FarmLine.ManagerWhose)});
                            }}
                            else
                            {{
                                message({say(FarmLine.ManagerReason)});
                            }}
";
    // the key into his hand, the holomap's arrow from the hatch to the gate
    private static string KeyGiven(Func<FarmLine, int> say) => $@"                        message({say(FarmLine.ManagerKey)});
                        {RaceTrackStory.YardKeyGiven}
";
    // the hens asked and not down yet: he has it, but the hens first
    private static string KeyAfterHens(Func<FarmLine, int> say) => $@"                if ({WantsKey})
                {{
                    message({say(FarmLine.ManagerKeyHens)});
                }}
";
    // with his thanks: the key, or a door owed
    private static string KeyForThanks(Func<FarmLine, int> say) => $@"                        if ({WantsKey})
                        {{
{KeyGiven(say)}                        }}
                        else
                        {{
                            message({say(FarmLine.ManagerTurn)});
                        }}
";
    // since then: the key once it is wanted, the door still owed till then, how the lock turned, and his word on the hens once De La Fontaine
    // has been met
    private static string KeySince(Func<FarmLine, int> say) => $@"                        if ({WantsKey})
                        {{
{KeyGiven(say)}                        }}
                        else if (0 == var_game({RaceTrackStory.YardKeyVar}) && 1 == var_game({RaceTrackStory.GateShutVar}))
                        {{
{GateAsked(say)}                        }}
                        else if (0 == var_game({RaceTrackStory.YardKeyVar}))
                        {{
                            message({say(FarmLine.ManagerTurn)});
                        }}
                        else if ({RaceTrackStory.PlantBossMet} > var_game({RaceTrackStory.PlantVar}))
                        {{
                            message({say(FarmLine.ManagerKeyAfter)});
                        }}
                        else
                        {{
                            message({say(FarmLine.ManagerAfter)});
                        }}
";
}
