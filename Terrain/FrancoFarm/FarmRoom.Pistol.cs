namespace LBAAssembler.Terrain.FrancoFarm;

// The laser pistol and the clockwork hens (the user, 2026-12-14: "Let's require the laser pistol for the chicken hunt, let's have Twinsen
// given the laser pistol in the farm, but told it requires a red crystal to make it work"). The game's own pistol and its own variable:
// item 9, game variable PistolVar (130) -- 0 neither, 1 a red crystal alone, 2 the pistol without its crystal, 3 both: it fires -- and the
// inventory's model by state_inventory(9, n): 0 the crystal, 1 the pistol with no crystal, 2 the pistol whole (INVENT.CPP TabObj3D
// {49, 9, 50}; it is used only at 2). As the game's own giver has it (the weapon smith's, scene 148): no crystal yet, 130 2 and state 1;
// a crystal in his pocket already, 130 3 and state 2.
//   - the manager, with his ask about the hens (or in his reminder's place, asked already by somebody else): the farm's old pistol, and
//     where red crystal is -- the island of the volcano under Celebration, down the lift in the floor of the Dark Monk's temple
//     (CrystalLift), a pick-axe from the village's bazaar; till the pistol fires, that again;
//   - the gate to the barley field (FarmRoom.Field.cs): shut to him -- a stop across the way between its open halves -- till he has been
//     asked about the hens and the pistol fires, Twinsen's own word on it as he walks up to it; open from then on, and to anyone whose hens are down already (Q_HENS 2 and
//     more: a game saved past the hunt, before the pistol was asked for).
internal static partial class FarmRoom
{
    // (the game's: 0 nothing, 1 a crystal, 2 the pistol, 3 the pistol with its crystal)
    public const int PistolVar = 130, PistolItem = 9, PistolWorks = 3;
    // (the gate's stop's own scene variable: Twinsen's word said this time up to it)
    private const int GateSaidCube = 13, GateReach = 900;

    internal static readonly string[][] PistolLines =
    {
        // ManagerPistol: the manager, giving it
        new[]
        {
            "One thing more. A ball only bounces off their brass: it takes a laser bolt to stop a clockwork hen. Here, take the farm's old laser pistol.",
            "Encore une chose. Une balle ne fait que rebondir sur leur laiton : il faut un tir de laser pour arrêter une poule mécanique. Tiens, prends le vieux pistolet laser de la ferme.",
            "Noch etwas. Ein Ball prallt an ihrem Messing nur ab: Ein Uhrwerkhuhn hält man nur mit einem Laserschuss auf. Hier, nimm die alte Laserpistole vom Hof.",
            "Una cosa más. Una bola solo rebota en su latón: hace falta un disparo de láser para parar a una gallina de cuerda. Toma, llévate la vieja pistola láser de la granja.",
            "Ancora una cosa. Una palla rimbalza soltanto sul loro ottone: ci vuole un colpo di laser per fermare una gallina a molla. Tieni, prendi la vecchia pistola laser della fattoria.",
            "Mais uma coisa. Uma bola só faz ricochete no latão delas: é preciso um tiro de laser para travar uma galinha de corda. Toma, leva a velha pistola laser da quinta.",
        },
        // ManagerCrystal: the manager, after it, when Twinsen has no crystal
        new[]
        {
            "Mind you, it won't fire: its red crystal burnt out years ago. Red crystal grows on the island of the volcano, under Celebration Island. In the Dark Monk's temple there, a round plate in the floor is a lift: it goes all the way down to the crystal. Take a pick-axe, the bazaar in our village sells them, and the yellow taxi will carry you over.",
            "Attention, il ne tire plus : son cristal rouge a grillé il y a des années. Le cristal rouge pousse sur l'île du volcan, sous l'île de la Célébration. Là-bas, dans le temple du Moine Noir, une plaque ronde dans le sol est un ascenseur : il descend jusqu'au cristal. Emporte une pioche, le bazar de notre village en vend, et le taxi jaune t'y conduira.",
            "Allerdings schießt sie nicht: Ihr roter Kristall ist vor Jahren durchgebrannt. Roter Kristall wächst auf der Vulkaninsel unter der Insel der Feierlichkeiten. Dort, im Tempel des Dunklen Mönchs, ist eine runde Platte im Boden ein Aufzug: Er fährt ganz hinunter bis zum Kristall. Nimm eine Spitzhacke mit, der Basar in unserem Dorf verkauft sie, und das gelbe Taxi bringt dich hinüber.",
            "Eso sí, no dispara: su cristal rojo se quemó hace años. El cristal rojo crece en la isla del volcán, bajo la Isla de la Celebración. Allí, en el templo del Monje Oscuro, una placa redonda en el suelo es un ascensor: baja hasta el cristal. Llévate un pico, el bazar de nuestro pueblo los vende, y el taxi amarillo te llevará.",
            "Bada, però, che non spara: il suo cristallo rosso si è bruciato anni fa. Il cristallo rosso cresce sull'isola del vulcano, sotto l'Isola della Celebrazione. Là, nel tempio del Monaco Nero, una piastra rotonda nel pavimento è un ascensore: scende fino al cristallo. Portati un piccone, il bazar del nostro villaggio li vende, e il taxi giallo ti porterà di là.",
            "Mas olha que não dispara: o cristal vermelho queimou-se há anos. O cristal vermelho cresce na ilha do vulcão, por baixo da Ilha da Celebração. Lá, no templo do Monge Negro, uma placa redonda no chão é um elevador: desce até ao cristal. Leva uma picareta, o bazar da nossa aldeia vende-as, e o táxi amarelo leva-te até lá.",
        },
        // ManagerPistolFits: the manager, after it, when Twinsen has a red crystal on him already
        new[]
        {
            "Well I never, you've a splinter of red crystal on you already! In it goes... and listen to that hum. It works. Off you go to the barley field!",
            "Ça alors, tu as déjà un éclat de cristal rouge sur toi ! Je le mets en place... et écoute-moi ce bourdonnement. Il marche. File au champ d'orge !",
            "Na so was, du hast ja schon einen Splitter roten Kristall bei dir! Rein damit... und hör dir dieses Summen an. Sie funktioniert. Ab mit dir ins Gerstenfeld!",
            "¡Vaya, si ya llevas encima una esquirla de cristal rojo! Adentro con ella... y escucha ese zumbido. Funciona. ¡Corre al campo de cebada!",
            "Ma guarda, hai già con te una scheggia di cristallo rosso! Dentro... e senti che ronzio. Funziona. Via, al campo d'orzo!",
            "Ora esta, já trazes contigo uma lasca de cristal vermelho! Lá para dentro... e ouve só esse zumbido. Funciona. Toca a andar para o campo de cevada!",
        },
        // ManagerNoCrystal: the manager's reminder while the pistol has no crystal
        new[]
        {
            "That pistol won't stop a hen without its red crystal, lad. The Dark Monk's temple on Celebration Island: the round plate in its floor is a lift down to the volcano's crystal. A pick-axe from the bazaar, the yellow taxi over, and come back when it hums.",
            "Ce pistolet n'arrêtera pas une poule sans son cristal rouge, mon garçon. Le temple du Moine Noir, sur l'île de la Célébration : la plaque ronde dans son sol est un ascenseur qui descend au cristal du volcan. Une pioche du bazar, le taxi jaune pour y aller, et reviens quand il bourdonnera.",
            "Ohne ihren roten Kristall hält diese Pistole kein Huhn auf, mein Junge. Der Tempel des Dunklen Mönchs auf der Insel der Feierlichkeiten: Die runde Platte in seinem Boden ist ein Aufzug hinunter zum Kristall des Vulkans. Eine Spitzhacke vom Basar, mit dem gelben Taxi hinüber, und komm wieder, wenn sie summt.",
            "Esa pistola no parará a ninguna gallina sin su cristal rojo, muchacho. El templo del Monje Oscuro, en la Isla de la Celebración: la placa redonda de su suelo es un ascensor que baja al cristal del volcán. Un pico del bazar, el taxi amarillo hasta allí, y vuelve cuando zumbe.",
            "Quella pistola non fermerà nessuna gallina senza il suo cristallo rosso, ragazzo. Il tempio del Monaco Nero, sull'Isola della Celebrazione: la piastra rotonda nel pavimento è un ascensore che scende al cristallo del vulcano. Un piccone dal bazar, il taxi giallo fin là, e torna quando ronza.",
            "Essa pistola não trava galinha nenhuma sem o cristal vermelho, rapaz. O templo do Monge Negro, na Ilha da Celebração: a placa redonda no chão é um elevador que desce até ao cristal do vulcão. Uma picareta do bazar, o táxi amarelo até lá, e volta quando ela zumbir.",
        },
        // GateNoPistol: Twinsen at the field's gate, with no pistol
        new[]
        {
            "The barley field's gate. I'd better have a word with the farm's manager before I walk in among his hens.",
            "Le portail du champ d'orge. Je ferais mieux de parler au gérant de la ferme avant d'entrer au milieu de ses poules.",
            "Das Gatter zum Gerstenfeld. Ich sollte lieber erst mit dem Verwalter des Hofs reden, bevor ich zu seinen Hühnern hineingehe.",
            "La cancela del campo de cebada. Más vale que hable con el encargado de la granja antes de meterme entre sus gallinas.",
            "Il cancello del campo d'orzo. Meglio che parli con il fattore prima di entrare in mezzo alle sue galline.",
            "A cancela do campo de cevada. É melhor falar com o capataz da quinta antes de me meter no meio das galinhas dele.",
        },
        // GateNoCrystal: Twinsen at the field's gate, the pistol dead
        new[]
        {
            "No use going in there with a pistol that won't fire. A red crystal first: the lift in the Dark Monk's temple, on Celebration Island.",
            "Inutile d'entrer là-dedans avec un pistolet qui ne tire pas. D'abord un cristal rouge : l'ascenseur du temple du Moine Noir, sur l'île de la Célébration.",
            "Sinnlos, da mit einer Pistole hineinzugehen, die nicht schießt. Erst ein roter Kristall: der Aufzug im Tempel des Dunklen Mönchs, auf der Insel der Feierlichkeiten.",
            "De nada sirve entrar ahí con una pistola que no dispara. Primero un cristal rojo: el ascensor del templo del Monje Oscuro, en la Isla de la Celebración.",
            "Inutile entrare là dentro con una pistola che non spara. Prima un cristallo rosso: l'ascensore nel tempio del Monaco Nero, sull'Isola della Celebrazione.",
            "Não adianta entrar ali com uma pistola que não dispara. Primeiro um cristal vermelho: o elevador do templo do Monge Negro, na Ilha da Celebração.",
        },
    };

    // The manager gives the pistol (his script's lines, sixteen spaces in): with a crystal on Twinsen already it fires at once
    private static string PistolGiven(Func<FarmLine, int> say) => $@"                message({say(FarmLine.ManagerPistol)});
                if (1 == var_game({PistolVar}))
                {{
                    set_var_game({PistolVar}, {PistolWorks});
                    state_inventory({PistolItem}, 2);
                    found_object({PistolItem});
                    set_var_game({PistolItem}, 1);
                    message({say(FarmLine.ManagerPistolFits)});
                }}
                else
                {{
                    set_var_game({PistolVar}, 2);
                    state_inventory({PistolItem}, 1);
                    found_object({PistolItem});
                    set_var_game({PistolItem}, 1);
                    message({say(FarmLine.ManagerCrystal)});
                }}
";

    // The gate's stop's life: gone once the pistol fires or the hens are down; till then it stands across the gate, and Twinsen says why as
    // he comes up to it -- once each time he does. (It was sent under the floor: an actor in a room goes no lower than the room's bottom,
    // and its box, taller than the floor there, still barred the way -- the full playthrough, 2026-12-24)
    private static string GateStopLife(Func<FarmLine, int> say) => $@"void comportement_0()
{{
    if ((1 <= var_game({HensVar}) && {PistolWorks} == var_game({PistolVar})) || 2 <= var_game({HensVar}))
    {{
        suicide();
    }}
    else
    {{
        if ({GateReach} > distance(0))
        {{
            if (0 == var_cube({GateSaidCube}))
            {{
                set_var_cube({GateSaidCube}, 1);
                if (0 == var_game({HensVar}))
                {{
                    message_obj(0, {say(FarmLine.GateNotYet)});
                }}
                else
                {{
                    if (2 == var_game({PistolVar}))
                    {{
                        message_obj(0, {say(FarmLine.GateNoCrystal)});
                    }}
                    else
                    {{
                        message_obj(0, {say(FarmLine.GateNoPistol)});
                    }}
                }}
            }}
        }}
        else
        {{
            if (1 == var_cube({GateSaidCube}))
            {{
                set_var_cube({GateSaidCube}, 0);
            }}
        }}
    }}
}}
";
}
