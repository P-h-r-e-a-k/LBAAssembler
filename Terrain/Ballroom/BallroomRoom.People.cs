using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's people into its scene (BallroomDancers makes and casts them): the couples (each partner an actor, carried round the floor
// by the engine from the game folder's DanceFile), the musicians at the bandstand's seats, the people round the room. Each has a word for
// Twinsen on Action whatever the story's state (feedback_characters_always_talk); their lines are Celebration Island's (its text file, 3 + 5),
// added by the room's install -- and the temple's stone's (Carving: Twinsen's, at the stone).
internal static partial class BallroomRoom
{
    // (how near Twinsen is for Action to have a word; a dancer's, as they go by; a horn player's on the gallery, measured through the
    // air -- he is GalleryFloorY - FloorY over the floor, so this reaches some 2,000 round under him)
    private const int TalkReach = 1300, DancerReach = 900, WaiterReach = 1900, GalleryReach = 3600;
    // the engine's couples' file (RACEMOD.CPP BallroomFile)
    public const string DanceFile = "BALLROOM.TXT";

    public enum BallLine { Carving, Mc, Conductor, Musician, DancerA, DancerB, DancerC, GuestA, GuestB, GuestC, GuestD, Waiter }

    // English, French, German, Spanish, Italian, Portuguese
    internal static readonly string[][] Lines =
    {
        new[]
        {
            "Two dancers carved in the stone, one from Twinsun and one from Zeelich, hand in hand... The stone moved when I touched it! It's sinking into the floor!",
            "Deux danseurs sculptés dans la pierre, l'un de Twinsun, l'autre de Zeelich, main dans la main... La pierre a bougé quand je l'ai touchée ! Elle s'enfonce dans le sol !",
            "Zwei Tänzer in den Stein gemeißelt, einer von Twinsun und einer von Zeelich, Hand in Hand ... Der Stein hat sich bewegt, als ich ihn berührt habe! Er versinkt im Boden!",
            "Dos bailarines tallados en la piedra, uno de Twinsun y otro de Zeelich, de la mano... ¡La piedra se ha movido al tocarla! ¡Se hunde en el suelo!",
            "Due ballerini scolpiti nella pietra, uno di Twinsun e uno di Zeelich, mano nella mano... La pietra si è mossa quando l'ho toccata! Sta sprofondando nel pavimento!",
            "Dois bailarinos esculpidos na pedra, um de Twinsun e outro de Zeelich, de mãos dadas... A pedra mexeu-se quando lhe toquei! Está a afundar-se no chão!",
        },
        new[]
        {
            "Welcome to the Fraternity Ball! The Dark Monk bade the races fraternize, so every night we do it the nicest way there is: we dance. Both worlds, one floor. Do find yourself a partner!",
            "Bienvenue au Bal de la Fraternité ! Dark Monk a ordonné aux races de fraterniser, alors chaque soir nous le faisons de la plus jolie des façons : nous dansons. Deux mondes, une seule piste. Trouvez-vous donc un cavalier !",
            "Willkommen zum Ball der Brüderlichkeit! Dark Monk gebot den Völkern, sich zu verbrüdern, und so tun wir es jeden Abend auf die schönste Art: Wir tanzen. Zwei Welten, eine Tanzfläche. Suchen Sie sich doch einen Partner!",
            "¡Bienvenido al Baile de la Fraternidad! Dark Monk ordenó a las razas que fraternizaran, así que cada noche lo hacemos de la forma más bonita que hay: bailando. Dos mundos, una sola pista. ¡Búsquese pareja!",
            "Benvenuto al Ballo della Fratellanza! Dark Monk ordinò alle razze di fraternizzare, così ogni sera lo facciamo nel modo più bello che ci sia: balliamo. Due mondi, una sola pista. Si trovi un cavaliere!",
            "Bem-vindo ao Baile da Fraternidade! Dark Monk ordenou às raças que confraternizassem, por isso todas as noites o fazemos da maneira mais bonita que há: dançamos. Dois mundos, uma só pista. Arranje um par!",
        },
        new[]
        {
            "One-two-three, one-two-three... Please, young man, not while the orchestra is playing! A waltz waits for no one.",
            "Un-deux-trois, un-deux-trois... Je vous en prie, jeune homme, pas pendant que l'orchestre joue ! Une valse n'attend personne.",
            "Eins-zwei-drei, eins-zwei-drei ... Bitte, junger Mann, nicht während das Orchester spielt! Ein Walzer wartet auf niemanden.",
            "Un-dos-tres, un-dos-tres... ¡Por favor, joven, no mientras toca la orquesta! Un vals no espera a nadie.",
            "Un-due-tre, un-due-tre... La prego, giovanotto, non mentre l'orchestra suona! Un valzer non aspetta nessuno.",
            "Um-dois-três, um-dois-três... Por favor, meu jovem, não enquanto a orquestra toca! Uma valsa não espera por ninguém.",
        },
        new[]
        {
            "Shh! We're coming to the best part. Listen... there!",
            "Chut ! On arrive au meilleur passage. Écoute... voilà !",
            "Pst! Gleich kommt die schönste Stelle. Hör mal ... da!",
            "¡Chis! Llega la mejor parte. Escucha... ¡ahí!",
            "Sst! Arriva il pezzo più bello. Ascolta... ecco!",
            "Chiu! Vem aí a melhor parte. Ouve... aí está!",
        },
        new[]
        {
            "Can't stop now, it's our favourite waltz!",
            "Impossible de s'arrêter, c'est notre valse préférée !",
            "Wir können jetzt nicht aufhören, das ist unser Lieblingswalzer!",
            "¡Ahora no podemos parar, es nuestro vals favorito!",
            "Non possiamo fermarci ora, è il nostro valzer preferito!",
            "Agora não podemos parar, é a nossa valsa preferida!",
        },
        new[]
        {
            "Mind your feet, dear, we're turning!",
            "Attention à vos pieds, mon cher, on tourne !",
            "Vorsicht mit den Füßen, mein Lieber, wir drehen uns!",
            "¡Cuidado con los pies, querido, que giramos!",
            "Attento ai piedi, caro, stiamo girando!",
            "Cuidado com os pés, querido, estamos a rodar!",
        },
        new[]
        {
            "My partner's from the other planet. We met right here on this floor, and we haven't missed a ball since!",
            "Mon cavalier vient de l'autre planète. Nous nous sommes rencontrés ici même, sur cette piste, et nous n'avons plus manqué un seul bal !",
            "Mein Partner kommt vom anderen Planeten. Wir haben uns genau hier auf dieser Tanzfläche kennengelernt und seitdem keinen Ball verpasst!",
            "Mi pareja es del otro planeta. Nos conocimos aquí mismo, en esta pista, ¡y desde entonces no nos hemos perdido ni un baile!",
            "Il mio compagno viene dall'altro pianeta. Ci siamo conosciuti proprio qui, su questa pista, e da allora non abbiamo perso un ballo!",
            "O meu par é do outro planeta. Conhecemo-nos aqui mesmo, nesta pista, e desde então não falhámos um único baile!",
        },
        new[]
        {
            "I came all the way from Twinsun for this. Nobody up there would believe me. Have you tried the punch? Try the punch.",
            "Je suis venu de Twinsun exprès pour ça. Là-haut, personne ne me croirait. Vous avez goûté le punch ? Goûtez le punch.",
            "Ich bin extra von Twinsun hergekommen. Dort oben würde mir das keiner glauben. Haben Sie schon den Punsch probiert? Probieren Sie den Punsch.",
            "He venido desde Twinsun solo para esto. Allí arriba nadie me creería. ¿Ha probado el ponche? Pruebe el ponche.",
            "Sono venuto apposta da Twinsun. Lassù nessuno mi crederebbe. Ha assaggiato il punch? Assaggi il punch.",
            "Vim de Twinsun de propósito para isto. Lá em cima ninguém acreditaria. Já provou o ponche? Prove o ponche.",
        },
        new[]
        {
            "They say the Emperor never found this place. Just as well: I hear he dances like a Supergro.",
            "On dit que l'Empereur n'a jamais trouvé cet endroit. Tant mieux : il paraît qu'il danse comme un Supergro.",
            "Man sagt, der Kaiser hat diesen Ort nie gefunden. Auch besser so: Angeblich tanzt er wie ein Supergro.",
            "Dicen que el Emperador nunca encontró este lugar. Mejor así: por lo visto baila como un Supergro.",
            "Dicono che l'Imperatore non abbia mai trovato questo posto. Meglio così: pare che balli come un Supergro.",
            "Dizem que o Imperador nunca encontrou este sítio. Ainda bem: dizem que dança como um Supergro.",
        },
        new[]
        {
            "Aren't the chandeliers divine? Every crystal was carried down that passage by hand, one at a time.",
            "Les lustres ne sont-ils pas divins ? Chaque cristal a été descendu à la main par ce passage, un par un.",
            "Sind die Kronleuchter nicht göttlich? Jeder Kristall wurde einzeln von Hand durch diesen Gang heruntergetragen.",
            "¿No son divinas las arañas? Cada cristal se bajó a mano por ese pasadizo, uno a uno.",
            "Non sono divini i lampadari? Ogni cristallo è stato portato giù a mano per quel passaggio, uno alla volta.",
            "Os lustres não são divinais? Cada cristal foi trazido à mão por aquela passagem, um de cada vez.",
        },
        new[]
        {
            "I'm waiting for someone to ask me to dance... Not you, dear, you're far too young. But you're sweet to ask.",
            "J'attends qu'on m'invite à danser... Pas toi, mon chou, tu es bien trop jeune. Mais c'est gentil d'avoir demandé.",
            "Ich warte darauf, dass mich jemand zum Tanz auffordert ... Nicht du, Schätzchen, du bist viel zu jung. Aber lieb, dass du fragst.",
            "Estoy esperando a que alguien me saque a bailar... Tú no, cielo, eres demasiado joven. Pero es un detalle que lo preguntes.",
            "Aspetto che qualcuno mi inviti a ballare... Non tu, tesoro, sei troppo giovane. Ma è carino che tu me lo chieda.",
            "Estou à espera que alguém me convide para dançar... Tu não, querido, és novo demais. Mas é amoroso da tua parte perguntar.",
        },
        new[]
        {
            "Punch, sir? The pink one is mild. The blue one... rather less so.",
            "Du punch, monsieur ? Le rose est doux. Le bleu... beaucoup moins.",
            "Punsch, der Herr? Der rosa ist mild. Der blaue ... eher weniger.",
            "¿Ponche, señor? El rosa es suave. El azul... bastante menos.",
            "Punch, signore? Quello rosa è leggero. Quello blu... molto meno.",
            "Ponche, senhor? O cor-de-rosa é suave. O azul... bastante menos.",
        },
    };

    // The couples into the scene: each partner an actor at the line of dance's start (the engine carries them from the first frame), walked
    // through (the walk-over armour: nobody bumps), each answering Action as they go by; the couples' file the engine reads
    private static (int Couples, string File) AddDancers(SceneModel model, Dictionary<int, (string Life, string Track)> texts, BallroomDancers.Made cast, Func<int, int> lineOf)
    {
        var file = new System.Text.StringBuilder();
        file.Append($"# The secret ballroom's couples (LBA Assembler, BallroomRoom): RACEDANCE.CPP dance_line=, dance_couple=\n");
        file.Append($"dance_line={Scene} {LineMiddle.X} {LineMiddle.Z} {LineHalfX} {LineHalfZ} {LineCorner} {LinePace} {TurnMs} {HoldReach} {FloorY} {BeatMs}\n");
        // (dance_couple=: its two actors, where along the line it starts -- thousandths of the way round, and as far through its turn -- its
        // hold, how often it turns; a couple on a spot of its own: where)
        var n = 0;
        var spots = 0;
        foreach (var c in cast.Couples)
        {
            var leader = AddDancer(model, texts, c.Leader, lineOf((int)c.Line));
            var follower = AddDancer(model, texts, c.Follower, lineOf((int)c.Line));
            var spot = c.Spot && spots < DanceSpots.Length ? $" {DanceSpots[spots].X} {DanceSpots[spots++].Z}" : "";
            file.Append($"dance_couple={Scene} {leader} {follower} {n * 1000 / Math.Max(1, cast.Couples.Length)} {(c.Hold > 0 ? c.Hold : HoldReach)} {c.TurnMs}{spot}\n");
            n++;
        }
        return (n, file.ToString());
    }

    private static int AddDancer(SceneModel model, Dictionary<int, (string Life, string Track)> texts, BallroomDancers.Dancer d, int line)
    {
        var a = Actor(d, LineMiddle.X, FloorY, LineMiddle.Z - LineHalfZ, 0);
        a.Armor = RaceTrackStory.WalkOverArmour;
        var index = SceneOps.AddActor(model, a);
        texts[index] = (Talk(line, DancerReach), Stop);
        return index;
    }

    // The musicians at the bandstand's seats, the people round the room: how many. The people round the room are solid; the band is walked
    // through -- solid, the conductor shut the one way up onto the bandstand, and ten of the players were out of Twinsen's reach to talk to
    private static int AddPeople(SceneModel model, Dictionary<int, (string Life, string Track)> texts, BallroomDancers.Made cast, Func<int, int> lineOf)
    {
        var n = 0;
        for (var k = 0; k < BandSeats.Length && k < cast.Musicians.Length; k++)
        {
            if (cast.Musicians[k] is not { } m) continue;
            var seat = BandSeats[k];
            var line = seat.What == Instrument.Conductor ? BallLine.Conductor : BallLine.Musician;
            var player = Actor(m, seat.X, FeetAt(seat), seat.Z, seat.Beta);
            player.Armor = RaceTrackStory.WalkOverArmour;
            texts[SceneOps.AddActor(model, player)] = (Talk(lineOf((int)line), TalkReach), Stop);
            n++;
        }
        foreach (var p in cast.People)
        {
            // (the waiter behind the refreshment table: Twinsen in front of it is some 1,300 off him, across its width)
            var reach = p.Line == BallLine.Waiter ? WaiterReach : TalkReach;
            texts[SceneOps.AddActor(model, Actor(p.Who, p.X, p.Y, p.Z, p.Beta))] = (Talk(lineOf((int)p.Line), reach), Stop);
            n++;
        }
        // (the horn players on the gallery over the doors, their feet on its floor -- no bricks under them: they don't fall (Actor's flags);
        // last, so anyone on the floor near Twinsen answers before them. The engine's distance(0) is 32,000 for an actor 1,500 or more over
        // Twinsen, so theirs is measured through the air: distance_3d)
        var horns = cast.Horns ?? Array.Empty<BallroomDancers.Dancer?>();
        for (var k = 0; k < GallerySeats.Length && k < horns.Length; k++)
        {
            if (horns[k] is not { } h) continue;
            var seat = GallerySeats[k];
            texts[SceneOps.AddActor(model, Actor(h, seat.X, GalleryFloorY, seat.Z, seat.Beta))] = (Talk(lineOf((int)BallLine.Musician), GalleryReach, "distance_3d"), Stop);
            n++;
        }
        return n;
    }

    private static SceneActorModel Actor(BallroomDancers.Dancer d, int x, int y, int z, int beta)
    {
        var a = SceneOps.BlankActor(SceneGame.Lba2, x, y, z, d.Entity);
        a.Body = d.Body > 127 ? (sbyte)d.Body : d.Body; a.Anim = d.Anim; a.Beta = beta; a.Flags = 0x1000;
        a.Armor = 51; a.LifePoints = -1; a.Move = 0; a.CoulObj = RaceTrackStory.DefaultVoice;
        a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
        return a;
    }

    // (one answer to one press of Action: the first in reach, in the actors' order, takes the turn -- TalkTurnVar set -- and the rest in
    // reach keep quiet; Twinsen's own life, actor 0's, played before all of theirs each frame, gives the turn back (not actor 1's: the
    // engine's penguin's slot, dead from the scene's load, whose life is never played). On the bandstand the conductor and
    // three players would otherwise each have spoken in turn)
    private const int TalkTurnVar = 1;
    internal static readonly string TalkTurn = $"void comportement_0()\n{{\n    set_var_cube({TalkTurnVar}, 0);\n}}\n";

    private static string Talk(int line, int reach, string distance = "distance") => $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({reach} > {distance}(0))
        {{
            if (0 == var_cube({TalkTurnVar}))
            {{
                set_var_cube({TalkTurnVar}, 1);
                message({line});
            }}
        }}
    }}
}}
";
}
