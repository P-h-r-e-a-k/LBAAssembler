namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's manager's key to the refinery's yard (the user, 2026-12-27: "Perhaps Twinsen completing the farm quest could give him a key to
// access the refinery area that's fenced off"; the plan approved 2026-12-28). The farm takes its eggs up to the refinery every morning through
// the south gate, so he has one. He gives it once the ten hens are down (Q_HENS 2) and Mr. Kurtz has read the can (Q_FUEL 5), in whichever
// order Twinsen did them: with the hens down first he owes him a door opened, and hands it over when the can is read. The key is the errands'
// slot's (RaceTrackStory.YardKey.cs); the gate and what is behind it, RaceTrackStory.FrancoTrail.cs.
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
    };

    // (the can read and no key yet -- which only chapter 7 has: Twinsen comes to him for it)
    private static string WantsKey => $"{RaceTrackStory.FuelRead} <= var_game({RaceTrackStory.QFuel}) && 0 == var_game({RaceTrackStory.YardKeyVar})";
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
