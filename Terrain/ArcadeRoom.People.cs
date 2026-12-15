using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The arcade's people (2026-12-04, the rebuild: an arcade has people in it -- feedback_model_new_spaces_not_reskins): an attendant at the
// prize counter, players at the machines and a few watching, each one of the game's own Zeelich folk -- Island CX is Zeelich's, and its
// money zlitos (the user, 2026-12-15: "We need to change some of the wording and possibly the actors in the arcade scene, one of the NPCs
// references kashes, but this area is to be on Zeelich which uses zilitos": Twinsun's quetches, rabbibunny, grobo and sphero were
// Island CX's Franco, Francos, a wannie child, Zeelich's ant and giraffe, a sup and a mosquibee; their lines' kashes zlitos, Bu's monks
// the Emperor's guards, the sphero's feet the mosquibee's wings) -- each with a word for Twinsen
// whatever the story's state (feedback_characters_always_talk). Their lines are Island CX's (its text file, 3 + 9: the arcade's scene is
// island 9's), added by the room's install; the hint at Encounter's cabinet is a breadcrumb, never its place.
internal static partial class ArcadeRoom
{
    // Island CX's text file
    private const int CxTexts = 3 + 9;
    // (how near Twinsen is for Action to have a word)
    private const int TalkReach = 1300;

    public enum ArcadeLine { Attendant, PinballTeen, CraneKid, HockeyGrobo, HockeyQuetch, Dancer, UprightQuetch, RacerSphero, WackWannie }

    // English, French, German, Spanish, Italian, Portuguese
    internal static readonly string[][] Lines =
    {
        new[]
        {
            "Welcome to the arcade! Nobody up top knows we're down here, so let's keep it that way. Five machines take players today: the old adventure on the back wall, our own three in the middle row, and the wannie table by the corner. The rest are still waiting for their games.",
            "Bienvenue à la salle de jeux ! Personne là-haut ne sait qu'on est ici, alors gardons le secret. Cinq machines acceptent des joueurs aujourd'hui : la vieille aventure au mur du fond, nos trois jeux à nous dans la rangée du milieu, et la table des wannies près du coin. Les autres attendent encore leurs jeux.",
            "Willkommen in der Spielhalle! Oben weiß niemand, dass es uns hier unten gibt, und so soll es bleiben. Fünf Automaten nehmen heute Spieler an: das alte Abenteuer an der hinteren Wand, unsere eigenen drei in der mittleren Reihe und der Wannie-Tisch bei der Ecke. Die anderen warten noch auf ihre Spiele.",
            "¡Bienvenido a los recreativos! Nadie allá arriba sabe que estamos aquí abajo, así que guardemos el secreto. Hoy funcionan cinco máquinas: la vieja aventura en la pared del fondo, nuestras tres propias en la fila del medio y la mesa de los wannies junto a la esquina. Las demás aún esperan sus juegos.",
            "Benvenuto nella sala giochi! Lassù nessuno sa che siamo quaggiù, e teniamolo segreto. Oggi funzionano cinque macchine: la vecchia avventura sulla parete di fondo, i nostri tre nella fila centrale e il tavolo dei wannie vicino all'angolo. Gli altri aspettano ancora i loro giochi.",
            "Bem-vindo à sala de jogos! Ninguém lá em cima sabe que estamos cá em baixo, por isso guardemos o segredo. Hoje cinco máquinas aceitam jogadores: a velha aventura na parede do fundo, as nossas três na fila do meio e a mesa dos wannies junto ao canto. As outras ainda esperam pelos seus jogos.",
        },
        new[]
        {
            "I've lost forty zlitos to this table and I'd happily lose forty more. If you see my little brother, you never saw me down here.",
            "J'ai perdu quarante zlitos sur ce flipper et j'en perdrais bien quarante de plus. Si tu vois mon petit frère, tu ne m'as jamais vu ici.",
            "Ich habe an diesem Flipper vierzig Zlitos verloren und würde gern noch vierzig verlieren. Wenn du meinen kleinen Bruder siehst: Du hast mich hier unten nie gesehen.",
            "He perdido cuarenta zlitos en esta máquina y perdería otros cuarenta con gusto. Si ves a mi hermano pequeño, tú nunca me has visto aquí abajo.",
            "Ho perso quaranta zlitos su questo flipper e ne perderei volentieri altri quaranta. Se vedi il mio fratellino, tu quaggiù non mi hai mai visto.",
            "Já perdi quarenta zlitos nesta máquina e perdia mais quarenta com gosto. Se vires o meu irmão mais novo, nunca me viste cá em baixo.",
        },
        new[]
        {
            "The claw always lets go right at the top. Always! Mum says it's physics. I say it's rigged.",
            "La pince lâche toujours tout juste en haut. Toujours ! Maman dit que c'est la physique. Moi je dis que c'est truqué.",
            "Der Greifer lässt immer ganz oben los. Immer! Mama sagt, das ist Physik. Ich sage, das ist Betrug.",
            "La garra siempre lo suelta justo arriba. ¡Siempre! Mamá dice que es la física. Yo digo que está trucada.",
            "La pinza molla sempre proprio in cima. Sempre! La mamma dice che è la fisica. Io dico che è truccata.",
            "A garra larga sempre mesmo lá em cima. Sempre! A mãe diz que é física. Eu digo que está viciada.",
        },
        new[]
        {
            "First to seven goals wins. He's ahead, but only because the puck likes him better.",
            "Le premier à sept buts a gagné. Il mène, mais seulement parce que le palet le préfère.",
            "Wer zuerst sieben Tore hat, gewinnt. Er führt, aber nur, weil der Puck ihn lieber mag.",
            "Gana el primero que meta siete goles. Va ganando, pero solo porque el disco le tiene más cariño.",
            "Vince chi arriva prima a sette gol. È in vantaggio, ma solo perché il disco preferisce lui.",
            "Ganha quem marcar sete golos primeiro. Ele vai à frente, mas só porque o disco gosta mais dele.",
        },
        new[]
        {
            "I'm not losing, I'm letting him think he's winning. That's tactics. And if you see my big brother, I'm not here.",
            "Je ne perds pas, je le laisse croire qu'il gagne. C'est de la tactique. Et si tu vois mon grand frère, je ne suis pas là.",
            "Ich verliere nicht, ich lasse ihn glauben, dass er gewinnt. Das ist Taktik. Und wenn du meinen großen Bruder siehst: Ich bin nicht hier.",
            "No voy perdiendo, le dejo creer que gana. Es táctica. Y si ves a mi hermano mayor, yo no estoy aquí.",
            "Non sto perdendo, gli lascio credere di vincere. È tattica. E se vedi mio fratello maggiore, io non ci sono.",
            "Não estou a perder, estou a deixá-lo pensar que ganha. É tática. E se vires o meu irmão mais velho, eu não estou cá.",
        },
        new[]
        {
            "Arrow up, step up. Arrow down, step down. The Emperor's guards never marched like this, I promise you.",
            "Flèche en haut, pas en haut. Flèche en bas, pas en bas. Les gardes de l'Empereur n'ont jamais défilé comme ça, je te le promets.",
            "Pfeil nach oben, Schritt nach oben. Pfeil nach unten, Schritt nach unten. So sind die Wachen des Kaisers nie marschiert, versprochen.",
            "Flecha arriba, paso arriba. Flecha abajo, paso abajo. Los guardias del Emperador nunca desfilaron así, te lo prometo.",
            "Freccia su, passo su. Freccia giù, passo giù. Le guardie dell'Imperatore non hanno mai marciato così, te lo giuro.",
            "Seta para cima, passo para cima. Seta para baixo, passo para baixo. Os guardas do Imperador nunca marcharam assim, prometo-te.",
        },
        new[]
        {
            "In the sphero one, the pale ghost nods off now and then, but it wakes up in a hurry, so don't dawdle beside it. And in the wannie one, grab the glove: you can dig in and let the wagons roll over you.",
            "Dans celui du sphero, le fantôme pâle pique un somme de temps en temps, mais il se réveille pressé, alors ne traîne pas à côté de lui. Et dans celui du wannie, prends le gant : tu peux creuser et laisser les wagons te passer dessus.",
            "Beim Sphero-Spiel nickt der blasse Geist ab und zu ein, aber er wacht in großer Eile auf, also trödel nicht neben ihm herum. Und beim Wannie-Spiel schnapp dir den Handschuh: Dann kannst du dich eingraben und die Loren über dich rollen lassen.",
            "En el del sphero, el fantasma pálido se echa una cabezadita de vez en cuando, pero se despierta con prisa, así que no te entretengas a su lado. Y en el del wannie, coge el guante: puedes cavar y dejar que las vagonetas te pasen por encima.",
            "In quello dello sphero il fantasma pallido ogni tanto si appisola, ma si sveglia di gran fretta, quindi non attardarti vicino a lui. E in quello del wannie prendi il guanto: puoi scavare e lasciare che i vagoni ti passino sopra.",
            "No do sphero, o fantasma pálido passa pelas brasas de vez em quando, mas acorda cheio de pressa, por isso não te demores ao pé dele. E no do wannie, apanha a luva: podes escavar e deixar os vagões passar por cima de ti.",
        },
        new[]
        {
            "Two seats, a wheel each, and the loser buys the nectar. I'd race you, but my wings get stuck in the seat.",
            "Deux sièges, un volant chacun, et le perdant paie le nectar. Je ferais bien la course, mais mes ailes se coincent dans le siège.",
            "Zwei Sitze, für jeden ein Lenkrad, und der Verlierer zahlt den Nektar. Ich würde gegen dich fahren, aber meine Flügel bleiben im Sitz stecken.",
            "Dos asientos, un volante cada uno, y el que pierde paga el néctar. Te echaría una carrera, pero se me atascan las alas en el asiento.",
            "Due sedili, un volante a testa, e chi perde paga il nettare. Ti sfiderei, ma le ali mi si incastrano nel sedile.",
            "Dois lugares, um volante cada, e quem perde paga o néctar. Corria contra ti, mas as asas ficam presas no assento.",
        },
        new[]
        {
            "We wannies love this one. Bonk the hard hats as much as you like, the mallet's padded. But leave the fellow with the lantern be, unless you fancy playing in the dark.",
            "Nous, les wannies, on adore celle-là. Tape sur les casques autant que tu veux, le maillet est rembourré. Mais laisse tranquille celui qui tient la lanterne, à moins de vouloir jouer dans le noir.",
            "Wir Wannies lieben dieses Spiel. Hau auf die Helme, so viel du willst, der Hammer ist gepolstert. Aber lass den mit der Laterne in Ruhe, außer du willst im Dunkeln spielen.",
            "A los wannies nos encanta esta. Golpea los cascos todo lo que quieras, el mazo está acolchado. Pero deja en paz al de la linterna, a menos que quieras jugar a oscuras.",
            "Noi wannie adoriamo questo gioco. Colpisci i caschi quanto vuoi, il martello è imbottito. Ma lascia stare quello con la lanterna, a meno che tu non voglia giocare al buio.",
            "Nós, os wannies, adoramos esta. Bate nos capacetes quanto quiseres, o maço é almofadado. Mas deixa em paz o da lanterna, a não ser que queiras jogar às escuras.",
        },
    };

    // Who, which of the game's people (entity and body), where (the floor; units) and facing (0 south, 1024 east, 2048 north, 3072 west),
    // and the animation (0 standing)
    public sealed record Person(ArcadeLine Who, int Entity, int Body, int X, int Z, int Beta, int Anim = 0, int Y = FloorY);

    // (the game's, all Zeelich's -- ScriptRoundTrip entityof, by the body list's names: the Franco survivor from Island CX (BODY.HQR 90);
    // the Franco with the glass, the little Franco's big brother (187); the wannie child (207); the ant with the backpack (257); Franco child
    // #2, the pinball player's little brother (206); the sup in red (its body 48, BODY.HQR 85); the giraffe with the camera (256); mosquibee
    // #1 (192); Wannie guy #1 by WACK-A-WANNIE, west of its front, watching the player. The line names are the first cast's.)
    public static Person[] Cast =
    {
        new(ArcadeLine.Attendant, 53, 0, 9030, 15900, 1024),
        // (at the south pinball, the Dark Monk's: at the north ones the island's north row stood between him and the camera, his head over
        // its cabinets' backs -- the user, 2026-12-15: "We need to make sure that all NPCs in the arcade scene are visible and not hidden
        // behind machines"). Standing in his still idle, GenAnim 358 (ANIM.HQR 928): his first, 0 (925), steps sideways 171 units a loop
        // (frames 7-9, the loop back to 1), so he slid north along the pinballs, a step a second, till the north wall
        new(ArcadeLine.PinballTeen, 127, 0, 10150, 12250, 3072, Anim: 358),
        new(ArcadeLine.CraneKid, 144, 0, 14800, 9500, 2048),
        new(ArcadeLine.HockeyGrobo, 182, 0, 10650, 15450, 1024),
        new(ArcadeLine.HockeyQuetch, 143, 0, 13450, 15450, 3072),
        // (at the dance pad's front, its east corner: west of it, before the pad's middle, the swat game's tower hid him whole)
        new(ArcadeLine.Dancer, 50, 48, 19200, 15800, 2048),
        // (watching the middle row from between the mine game and the saucer game, a step back from their fronts -- by Magic Ball, at its east
        // end, the twin racer stood in front of him)
        new(ArcadeLine.UprightQuetch, 181, 0, 11680, 13250, 2048),
        new(ArcadeLine.RacerSphero, 132, 0, 16900, 14400, 3072),
        new(ArcadeLine.WackWannie, 223, 0, 16850, 18150, 1024),
    };

    // The people into the scene: their actors (each its life a word for Twinsen on Action, `say` its line's text), nobody in anyone's way
    private static void AddPeople(SceneModel model, Dictionary<int, (string Life, string Track)> texts, Func<ArcadeLine, int> say)
    {
        foreach (var p in Cast)
        {
            var a = SceneOps.BlankActor(SceneGame.Lba2, p.X, p.Y, p.Z, p.Entity);
            a.Body = p.Body > 127 ? (sbyte)p.Body : p.Body; a.Anim = p.Anim; a.Beta = p.Beta; a.Flags = 0x1000;
            a.Armor = RaceTrackStory.WalkOverArmour; a.LifePoints = -1; a.Move = 0; a.CoulObj = RaceTrackStory.DefaultVoice;
            a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            texts[SceneOps.AddActor(model, a)] = ($@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({TalkReach} > distance(0))
        {{
            message({say(p.Who)});
        }}
    }}
}}
", "label(0);\nstop();\n");
        }
    }
}
