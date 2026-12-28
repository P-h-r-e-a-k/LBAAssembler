using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LbaBodyStudio;
using Things = LBAAssembler.Terrain.Moon.MoonBaseProps;

namespace LBAAssembler.Terrain;

// The Moon post (the user, 2026-12-28, of the plan "make the moon more alive": "Let's make all of the moon changes. Go with all of your
// suggestions for it"; its section 4.10): four parcels off the lighter, stood by the quartermaster's counter in the base's hall (scene 13), and
// nobody to carry them while HAL is ill, or no time to once he is well. The first time Twinsen asks him anything he has his own word, on
// HAL, and then the parcels are offered, to be taken or left ("Give them here", "Not now"); left, he has his own word again and offers them
// every other time. He says who they are for, never where: the dispatcher (scene 31), the apron marshal (230), the surveyor (232), the
// storeman (23), in whatever order. Each takes his with a line of his own, once, and has it by him from then on; the quartermaster asked again
// names whoever is left, by turns with his own word. All four signed for, his crew have fitted something to the car: the race on the moon is begun
// with a protection spell (RACEMOD.CPP start_item_when=), beside the golden Gazogem of the yard chief at the Temple of Bù if Twinsen has that
// too. After the race it is no longer offered, and four parcels handed over by then are thanked for, no more.
// Carried, they are a thing in Twinsen's inventory with a count, as the Dean's pages and the Dark Monk statuettes are, and in their slot (PagesSlot:
// the pages are the Dean's before the moon, the statuettes not found till after it); the saucer to Otringal leaves with none of them.
internal static partial class RaceTrackStory
{
    // PostVar: 0 never offered, 1 turned down; PostTaken with a bit for each parcel handed over, up to PostRound; PostReady the crew's thanks on
    // the car, waiting for the race; PostDone had, or thanked for after the race
    internal const int PostVar = 404, PostOffered = 1, PostTaken = 2, PostToDispatch = 4, PostToMarshal = 8, PostToSurvey = 16, PostToStore = 32, PostRound = 62, PostReady = 64, PostDone = 65;
    // (the protection spell: RACEMOD.CPP PU_PROTECT; the parcels in the inventory: OBJFIX.HQR's next after the special spanner's, and its texts)
    private const int PostItem = 1, PostModel = 167;
    // (the race file's: the moon's own, read as Twinsen comes to the island or a game saved there is loaded)
    private static string MoonPostKeys() => $"start_item_when={PostVar} {PostReady} {PostItem} {PostDone}\ninv_count={PagesSlot}\ninv_kinds={PagesSlot} {PostModel} {PostModel} {PostModel} {PostModel}\n";

    // a parcel is still in Twinsen's hands, or with whom it is for: the scripts compare and have no bits, so every value it is true of
    private static string PostIs(Func<int, bool> of) => string.Join(" || ", Enumerable.Range(0, 16).Select(k => PostTaken + 4 * k).Where(of).Select(v => $"{v} == var_game({PostVar})"));
    private static string PostHeld(int bit) => PostIs(v => (v & bit) == 0);
    private static string PostGiven(int bit) => $"{PostRound} < var_game({PostVar}) || {PostIs(v => (v & bit) != 0)}";

    // whoever one is for, asked something: his parcel, his line for it, if Twinsen has it; else what he says anyway
    private static string PostOr(int bit, int line, string usual) => $@"if ({PostHeld(bit)})
        {{
            message({line});
            add_var_game({PostVar}, {bit});
            sub_var_game({PagesSlot}, 1);
        }}
        else
        {{
            {usual}
        }}
";

    // a parcel (all four of them) on the ground where someone has it, while `there`
    private static SceneActorModel PostParcel(IslandBeatsA b, int generic, int x, int y, int z, int beta, bool outside = false)
    {
        var a = Citadel.CitadelProps.Actor(generic, x, y, z, beta & 4095);
        a.Entity = Things.Entity(b.GameDirectory); a.Move = 0; a.HitForce = 0; a.Flags = outside ? 0x181000u : 0x1000u;
        // (one by whoever has had his is walked through: it comes to be there with Twinsen standing by)
        if (generic != Things.PostAll) a.Armor = WalkOverArmour;
        return a;
    }
    private static string PostStands(string there) => $@"void comportement_0()
{{
    if ({there})
    {{
        invisible(0);
        set_comportement(comportement_1);
    }}
    else
    {{
        invisible(1);
    }}
}}

void comportement_1()
{{
}}
";
    // the four of them by the counter, till Twinsen takes them or the race is over
    private static string PostWaits() => $@"void comportement_0()
{{
    if (4 > chapter() || {PostTaken} <= var_game({PostVar}) || {HalWon} <= var_game({QHal}))
    {{
        invisible(1);
        suicide();
    }}
}}
";

    // The quartermaster's own life, as MoonCrew and the hall's one-answer turns (MoonHallAlso) have left it: what he does with the press he
    // answers, his own word on HAL as before, with the post round it
    private static void MoonPostman(IslandBeatsA b, Func<MoonBaseLine, int> say)
    {
        var him = Crew.First(c => c.Look == Quartermaster);
        b.Edit(MoonHall, "the Moon post: the quartermaster's four parcels", model =>
        {
            var who = model.Actors.FindIndex(a => a.Entity == him.Look.Entity && a.X == him.X && a.Z == him.Z);
            var stack = model.Actors.FindIndex(a => a.Entity == Things.Entity(b.GameDirectory) && a.Body == Things.PostAll);
            if (who < 0 || stack < 0) { b.Log.Add($"the Moon post left out: {(who < 0 ? "no quartermaster" : "no parcels")} in the hall"); return _ => { }; }
            return scripts =>
            {
                var life = scripts.GetText(who, ScriptKind.Life);
                var asked = $"set_var_cube({MoonTurn}, {MoonAsked});";
                var at = life.IndexOf(asked, StringComparison.Ordinal);
                if (at < 0 || life.IndexOf(asked, at + 1, StringComparison.Ordinal) >= 0) throw new NotTheGames("the quartermaster doesn't take his turn as the hall's people do");
                at += asked.Length;
                int end = at, depth = 0;
                while (life[end] != '}' || depth > 0) { depth += life[end] switch { '{' => 1, '}' => -1, _ => 0 }; end++; }
                scripts.SetText(who, ScriptKind.Life, life[..at] + "\n" + PostTalk(life[at..end].Trim(), stack, say) + life[end..]);
            };
        });
    }

    // (a variable none of the hall's scripts uses: which of the two he has for Twinsen is next -- 0 his own word, 1 the post, 2 the post after this)
    private const int PostTurn = 67;
    // (`stack`: the four on his counter, off it as Twinsen takes them -- their own life would see to it only once the talk is over)
    private static string PostTalk(string usual, int stack, Func<MoonBaseLine, int> say)
    {
        int M(MoonBaseLine l) => say(l);
        string Left(int bit, MoonBaseLine line) => $@"
                if ({PostHeld(bit)})
                {{
                    message({M(line)});
                }}";
        string Offer(MoonBaseLine line) => $@"add_choice({M(MoonBaseLine.TwinsenCarry)});
                    add_choice({M(MoonBaseLine.TwinsenLater)});
                    ask_choice({M(line)});";
        return $@"
        if ({PostRound} < var_game({PostVar}) || ({PostTaken} > var_game({PostVar}) && {HalWon} <= var_game({QHal})))
        {{
            {usual}
        }}
        else if ({PostRound} == var_game({PostVar}))
        {{
            if ({HalWon} > var_game({QHal}))
            {{
                message({M(MoonBaseLine.PostPaid)});
                set_var_game({PostVar}, {PostReady});
            }}
            else
            {{
                message({M(MoonBaseLine.PostWon)});
                set_var_game({PostVar}, {PostDone});
            }}
        }}
        else if ({PostTaken} <= var_game({PostVar}))
        {{
            if (0 != var_cube({PostTurn}))
            {{
                set_var_cube({PostTurn}, 0);
                {usual}
            }}
            else
            {{
                set_var_cube({PostTurn}, 1);
                if ({PostTaken} == var_game({PostVar}))
                {{
                    message({M(MoonBaseLine.PostWho)});
                }}
                else
                {{{Left(PostToDispatch, MoonBaseLine.PostLeftDispatch)}{Left(PostToMarshal, MoonBaseLine.PostLeftMarshal)}{Left(PostToSurvey, MoonBaseLine.PostLeftSurvey)}{Left(PostToStore, MoonBaseLine.PostLeftStore)}
                }}
            }}
        }}
        else
        {{
            if (1 != var_cube({PostTurn}))
            {{
                set_var_cube({PostTurn}, 2);
                {usual}
            }}
            if (0 == var_game({PostVar}) || 1 == var_cube({PostTurn}))
            {{
                set_var_cube({PostTurn}, 0);
                set_var_game({PostVar}, {PostOffered});
                if ({HalMended} > var_game({QHal}))
                {{
                    {Offer(MoonBaseLine.PostHand)}
                }}
                else
                {{
                    {Offer(MoonBaseLine.PostLater)}
                }}
                if ({M(MoonBaseLine.TwinsenCarry)} == choice())
                {{
                    set_var_game({PostVar}, {PostTaken});
                    set_var_game({PagesSlot}, 4);
                    kill_obj({stack});
                    found_object({PagesSlot});
                    message({M(MoonBaseLine.PostWho)});
                }}
            }}
            if (2 == var_cube({PostTurn}))
            {{
                set_var_cube({PostTurn}, 1);
            }}
        }}
        ";
    }

    // (and in the saucer to Otringal, as it lifts off: what is still to be handed over stays on the moon, the slot free for what comes after)
    private static readonly string PostStays = $@"        if ({PostTaken} <= var_game({PostVar}) && {PostRound} >= var_game({PostVar}))
        {{
            set_var_game({PagesSlot}, 0);
            set_var_game({PostVar}, {PostDone});
        }}
";

    // The parcels as Twinsen carries them: their model and their three texts -- found, their name, what they are
    private static readonly string[][] PostTexts =
    {
        new[] { "The quartermaster gave you four parcels to hand round: the Moon post.", "The Moon post", "Parcels off the lighter, each with a name on it: the dispatcher, the apron marshal, the surveyor, the storeman." },
        new[] { "L'intendant t'a confié quatre colis à distribuer : le courrier de la Lune.", "Le courrier de la Lune", "Des colis arrivés par la barge, chacun avec un nom dessus : l'agent du bureau des vols, la signaleuse de la piste, le géomètre, le magasinier." },
        new[] { "Der Quartiermeister hat dir vier Pakete zum Austragen gegeben: die Mondpost.", "Die Mondpost", "Pakete vom Leichter, auf jedem steht ein Name: der Flugleiter, die Einweiserin vom Vorfeld, der Landvermesser, der Lagerist." },
        new[] { "El intendente te ha dado cuatro paquetes para repartir: el correo de la Luna.", "El correo de la Luna", "Paquetes de la barcaza, cada uno con un nombre: el despachador, la señalera de la pista, el topógrafo, el almacenero." },
        new[] { "Il quartiermastro ti ha dato quattro pacchi da consegnare: la posta della Luna.", "La posta della Luna", "Pacchi arrivati con la chiatta, ognuno con un nome sopra: l'addetto ai voli, la segnalatrice della piazzola, il geometra, il magazziniere." },
        new[] { "O intendente deu a você quatro pacotes para entregar: o correio da Lua.", "O correio da Lua", "Pacotes da barcaça, cada um com um nome: o despachante, a sinalizadora da pista, o topógrafo, o almoxarife." },
    };
    private static void MoonPostItem(IslandBeatsA b)
    {
        var objfixPath = Path.Combine(b.GameDirectory, "OBJFIX.HQR");
        var header = Body.Read(HqrArchive.Open(Path.Combine(b.GameDirectory, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var filler = HqrWriter.StoredEntry(HqrArchive.Open(objfixPath).Read(0));
        var bytes = File.ReadAllBytes(objfixPath);
        for (var count = HqrArchive.CountEntries(objfixPath); count < PostModel + 1; count++) bytes = HqrWriter.AppendEntry(bytes, filler);
        File.WriteAllBytes(objfixPath, HqrWriter.ReplaceEntry(bytes, PostModel, HqrWriter.StoredEntry(InventorySized(Things.BuildPost(header)).Write())));
        var textPath = Path.Combine(b.GameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < Lba2TextBank.Languages(textPath); lang++)
        {
            var bank = Lba2TextBank.Load(text, lang, HolomapTexts);
            for (var k = 0; k < 3; k++)
            {
                var wanted = Dos.GetBytes(PostTexts[lang < PostTexts.Length ? lang : 0][k]);
                if (bank.Find(PostModel + 100 * k) is { } have) have.Bytes = wanted;
                else bank.Texts.Add(new Lba2TextBank.Text { Id = PostModel + 100 * k, Attribute = Lba2TextBank.NormalAttribute, Bytes = wanted });
            }
            hqr = bank.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        b.Log.Add($"the Moon post: OBJFIX.HQR {PostModel} the four parcels, in the exam pages' slot {PagesSlot} on the moon; texts {PostModel}, +100, +200");
    }
}
