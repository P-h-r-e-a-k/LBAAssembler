using System.IO;
using System.Numerics;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The Desert's sand filters get a chain (the user, 2026-11-30, SecretIdeas.txt's "Expand Desert"; in place of the velodrome bike's part
// of 2026-11-30 -- "The desert's spanner chain should replace it"):
//   - Zoe, in the garage tent, given Baldino's filters: "Sure Twinsen I can fit the sand filters but I need a special spanner that I don't
//     have" -- she keeps the filters (Q_SPANNER 1, SpannerAsked);
//   - Citadel Cycles (back on Citadel by the car ferry): a spanner? "normally they're 80, but currently I'm asking for 1000" -- no, or not
//     the kashes: run an errand instead; yes with them: "I've changed my mind, run an errand for me instead". The errand: parts to a
//     customer's riders at the velodrome, the spanner then at its 80; "don't forget to collect payment" (2, the parts box in the filters'
//     slot);
//   - the Comets' owner in the velodrome: "I can't pay you, I bet all my money on this race and now one of my riders is injured would you
//     step in for me?" (3) -- yes, the spare bike and the race (4, RACEMOD.CPP VeloRaceFrame: three laps against the Comets' other rider
//     and the Express's two, the injured one sitting out); lost (5): "I bet on them to lose, they always lose, easy money, here you go
//     Twinsen and a little extra for yourself"; won (6): "We're rich, filthy stinking rich, here's the money for the parts, and a 100 kashes
//     for yourself" -- the payment held (7);
//   - Citadel Cycles again: the payment handed over, the spanner for 80 kashes (8, the spanner in the slot); Zoe fits the filters with it
//     (9; Q_FILTERS 2, the race's breakdown gone).
// The Comets' coach lends his spare bike once the race is ridden (it was in bits, waiting on those parts). Kashes, not zlitos: Twinsun's.
// (Open, the user's: "Should the hydroglyder person require a tool too?" -- not done.)
internal static partial class RaceTrackStory
{
    // Q_SPANNER, a wide game variable (the next free: reference 2026-12-01; 332, the bike's part's, no longer used)
    public const int QSpanner = 335, SpannerAsked = 1, SpannerParts = 2, SpannerRaceAsked = 3, SpannerRaceOn = 4, SpannerRaceLost = 5,
                     SpannerRaceWon = 6, SpannerPaid = 7, SpannerHeld = 8, SpannerUsed = 9;
    // the filters' slot's other kinds (inv_kinds=: 1 the filters, 2 the love letter, 3 the reply -- Otringal's -- 4 the parts, 5 the spanner)
    public const int PartsInSlot = 4, SpannerInSlot = 5, PartsModel = 165, SpannerModel = 166;
    // the prices: the spanner dear, then at its own; what the owner adds for Twinsen, lost or won
    private const int SpannerDear = 1000, SpannerPrice = 80, OwnerExtraLost = 30, OwnerExtraWon = 100;
    // The race file's inv_kinds= for the filters' slot, on every island it's carried on (the Desert, Citadel, Otringal)
    internal static string FiltersKindsLine() => $"inv_kinds={FiltersSlot} {FiltersModel} {LoveLetterModel} {ReplyModel} {PartsModel} {SpannerModel}\n";

    private static readonly (int Model, string[][] Texts)[] SpannerItems =
    {
        (PartsModel, new[]
        {
            new[] { "Citadel Cycles' owner gave you a box of bike parts for the Comets at the velodrome.", "Bike parts", "A box of bike parts for one of the Comets' riders, at the Dome of the Slate. Don't forget to collect the payment!" },
            new[] { "Le patron de Citadel Cycles t'a donné une boîte de pièces de vélo pour les Comets, au vélodrome.", "Pièces de vélo", "Une boîte de pièces de vélo pour un des coureurs des Comets, au Dôme de l'Ardoise. N'oublie pas de te faire payer !" },
            new[] { "Der Besitzer von Citadel Cycles hat dir eine Kiste Fahrradteile für die Comets im Velodrom gegeben.", "Fahrradteile", "Eine Kiste Fahrradteile für einen Fahrer der Comets, im Dom des Schiefers. Vergiss nicht, das Geld zu kassieren!" },
            new[] { "El dueño de Citadel Cycles te ha dado una caja de piezas de bici para los Comets, en el velódromo.", "Piezas de bici", "Una caja de piezas de bici para un corredor de los Comets, en la Cúpula de la Pizarra. ¡No olvides cobrar!" },
            new[] { "Il proprietario di Citadel Cycles ti ha dato una scatola di pezzi di bici per i Comets, al velodromo.", "Pezzi di bici", "Una scatola di pezzi di bici per un corridore dei Comets, alla Cupola dell'Ardesia. Non dimenticare di farti pagare!" },
            new[] { "O dono da Citadel Cycles deu-te uma caixa de peças de bicicleta para os Comets, no velódromo.", "Peças de bicicleta", "Uma caixa de peças de bicicleta para um ciclista dos Comets, na Cúpula da Ardósia. Não te esqueças de cobrar!" },
        }),
        (SpannerModel, new[]
        {
            new[] { "You bought the special spanner. Zoe can fit the sand filters now.", "Special spanner", "The special spanner Zoe needs to fit the sand filters to your car." },
            new[] { "Tu as acheté la clé spéciale. Zoé peut maintenant poser les filtres à sable.", "Clé spéciale", "La clé spéciale dont Zoé a besoin pour poser les filtres à sable sur ta voiture." },
            new[] { "Du hast den Spezialschlüssel gekauft. Jetzt kann Zoe die Sandfilter einbauen.", "Spezialschlüssel", "Der Spezialschlüssel, den Zoe braucht, um die Sandfilter in dein Auto einzubauen." },
            new[] { "Has comprado la llave especial. Ahora Zoe puede montar los filtros de arena.", "Llave especial", "La llave especial que Zoe necesita para montar los filtros de arena en tu coche." },
            new[] { "Hai comprato la chiave speciale. Ora Zoe può montare i filtri per la sabbia.", "Chiave speciale", "La chiave speciale che serve a Zoe per montare i filtri per la sabbia sulla tua macchina." },
            new[] { "Compraste a chave especial. Agora a Zoe pode montar os filtros de areia.", "Chave especial", "A chave especial de que a Zoe precisa para montar os filtros de areia no teu carro." },
        }),
    };

    // Into the game folder: the parts box's and the spanner's models and texts (a second pass finds them there and leaves them)
    internal static List<string> SpannerInstall(string gameDirectory)
    {
        var log = new List<string>();
        var objfixPath = Path.Combine(gameDirectory, "OBJFIX.HQR");
        var objfix = HqrArchive.Open(objfixPath);
        var bodyHeader = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var bytes = File.ReadAllBytes(objfixPath);
        var count = HqrArchive.CountEntries(objfixPath);
        var filler = HqrWriter.StoredEntry(objfix.Read(0));
        while (count < SpannerModel + 1) { bytes = HqrWriter.AppendEntry(bytes, filler); count++; }
        bytes = HqrWriter.ReplaceEntry(bytes, PartsModel, HqrWriter.StoredEntry(InventorySized(PartsBox(bodyHeader)).Write()));
        bytes = HqrWriter.ReplaceEntry(bytes, SpannerModel, HqrWriter.StoredEntry(InventorySized(Spanner(bodyHeader)).Write()));
        File.WriteAllBytes(objfixPath, bytes);
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < languages; lang++)
        {
            var bank = Lba2TextBank.Load(text, lang, HolomapTexts);
            foreach (var (model, texts) in SpannerItems)
            {
                var words = texts[lang < texts.Length ? lang : 0];
                for (var k = 0; k < 3; k++)
                {
                    var id = model + 100 * k;
                    var wanted = Dos.GetBytes(words[k]);
                    if (bank.Find(id) is { } have) have.Bytes = wanted;
                    else bank.Texts.Add(new Lba2TextBank.Text { Id = id, Attribute = Lba2TextBank.NormalAttribute, Bytes = wanted });
                }
            }
            hqr = bank.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        log.Add($"the Desert's spanner: OBJFIX.HQR {PartsModel} the bike parts' box, {SpannerModel} the special spanner (the filters' slot {FiltersSlot}, kinds {PartsInSlot} and {SpannerInSlot}); texts +100, +200");
        return log;
    }

    // A cardboard box of bike parts, taped shut, a chainring and a crank lying on its lid
    private static Body PartsBox(byte[] header)
    {
        var m = new CarMesh("the bike parts' box", new[] { -1 });
        m.Light = 0.65f;
        const int Card = 98, CardSide = 96, Tape = 56, Steel = 56, SteelDark = 54;
        const float W = 1000, H = 520, D = 760;
        m.Box(0, new Vector3(0, H / 2, 0), new Vector3(W, H, D), Card, CardSide);
        m.Box(0, new Vector3(0, H + 6, 0), new Vector3(W + 10, 12, 170), Tape, Tape);
        // the chainring: a toothed ring lying flat on the lid
        const int Teeth = 16;
        var c = new Vector3(-120, H + 14, 60);
        var outer = m.Loop(0, c + new Vector3(0, 40, 0), new Vector3(300, 0, 0), new Vector3(0, 0, 300), Teeth * 2);
        var inner = m.Loop(0, c + new Vector3(0, 40, 0), new Vector3(190, 0, 0), new Vector3(0, 0, 190), Teeth * 2);
        var outerLo = m.Loop(0, c, new Vector3(300, 0, 0), new Vector3(0, 0, 300), Teeth * 2);
        for (var i = 0; i < Teeth * 2; i++)
        {
            var n = (i + 1) % (Teeth * 2);
            m.Both(new[] { outer[i], outer[n], inner[n], inner[i] }, Steel, 0);
            m.Out(new[] { outerLo[i], outerLo[n], outer[n], outer[i] }, SteelDark, c);
            // (a tooth on every other step)
            if (i % 2 == 0)
            {
                var a = (i + 0.5) * Math.PI * 2 / (Teeth * 2);
                var tip = c + new Vector3((float)(360 * Math.Cos(a)), 40, (float)(360 * Math.Sin(a)));
                m.Both(new[] { outer[i], outer[n], m.P(0, tip) }, Steel, 0);
            }
        }
        // the crank arm beside it
        m.Box(0, new Vector3(260, H + 40, -160), new Vector3(420, 50, 90), Steel, SteelDark);
        return m.ToBody(header);
    }

    // A combination spanner lying flat: the handle, an open jaw at one end, a ring at the other
    private static Body Spanner(byte[] header)
    {
        var m = new CarMesh("the special spanner", new[] { -1 });
        m.Light = 0.7f;
        const int Steel = 56, SteelDark = 54;
        const float T = 90;
        m.Box(0, new Vector3(0, T / 2, 0), new Vector3(1500, T, 230), Steel, SteelDark);
        // the open jaw: its head, and two prongs either side of the gap
        m.Box(0, new Vector3(830, T / 2, 0), new Vector3(200, T, 620), Steel, SteelDark);
        m.Box(0, new Vector3(1030, T / 2, 230), new Vector3(260, T, 160), Steel, SteelDark);
        m.Box(0, new Vector3(1030, T / 2, -230), new Vector3(260, T, 160), Steel, SteelDark);
        // the ring
        const int Around = 14;
        var c = new Vector3(-940, 0, 0);
        var oLo = m.Loop(0, c, new Vector3(320, 0, 0), new Vector3(0, 0, 320), Around);
        var oHi = m.Loop(0, c + new Vector3(0, T, 0), new Vector3(320, 0, 0), new Vector3(0, 0, 320), Around);
        var iLo = m.Loop(0, c, new Vector3(180, 0, 0), new Vector3(0, 0, 180), Around);
        var iHi = m.Loop(0, c + new Vector3(0, T, 0), new Vector3(180, 0, 0), new Vector3(0, 0, 180), Around);
        for (var i = 0; i < Around; i++)
        {
            var n = (i + 1) % Around;
            m.Both(new[] { oHi[i], oHi[n], iHi[n], iHi[i] }, Steel, 0);
            m.Out(new[] { oLo[i], oLo[n], oHi[n], oHi[i] }, SteelDark, c + new Vector3(0, T / 2, 0));
            m.Both(new[] { iLo[i], iLo[n], iHi[n], iHi[i] }, SteelDark, 0);
        }
        return m.ToBody(header);
    }

    // ---- Citadel Cycles' owner: the spanner's price, the errand, the payment and the spanner (RaceTrackStory.CycleShop's hero script, Action
    // before the owner while the chain wants him)
    private static string ShopSpannerTalk(StoryParts p)
    {
        int Later(CitadelLater line) => CitadelLaterId(p.Say, line);
        int buy = Later(CitadelLater.TwinsenSpannerBuy), dear = Later(CitadelLater.TwinsenSpannerDear);
        return $@"
            else if ({NearOwner} > distance_message({ShopOwner}) && {SpannerAsked} == var_game({QSpanner}))
            {{
                add_choice({buy});
                add_choice({dear});
                ask_choice_obj({ShopOwner}, {Later(CitadelLater.ShopSpannerPrice)});
                if ({buy} == choice() && {SpannerDear} <= nb_gold_pieces())
                {{
                    message_obj({ShopOwner}, {Later(CitadelLater.ShopChangedMind)});
                }}
                else
                {{
                    message_obj({ShopOwner}, {Later(CitadelLater.ShopErrandInstead)});
                }}
                message_obj({ShopOwner}, {Later(CitadelLater.ShopErrand)});
                set_var_game({FiltersSlot}, {PartsInSlot});
                found_object({FiltersSlot});
                set_var_game({QSpanner}, {SpannerParts});
            }}
            else if ({NearOwner} > distance_message({ShopOwner}) && {SpannerParts} <= var_game({QSpanner}) && {SpannerRaceWon} >= var_game({QSpanner}))
            {{
                message_obj({ShopOwner}, {Later(CitadelLater.ShopErrandRemind)});
            }}
            else if ({NearOwner} > distance_message({ShopOwner}) && {SpannerPaid} == var_game({QSpanner}))
            {{
                message({Later(CitadelLater.TwinsenPayment)});
                if ({SpannerPrice} <= nb_gold_pieces())
                {{
                    give_gold_pieces({SpannerPrice});
                    message_obj({ShopOwner}, {Later(CitadelLater.ShopSpannerSold)});
                    set_var_game({FiltersSlot}, {SpannerInSlot});
                    found_object({FiltersSlot});
                    set_var_game({QSpanner}, {SpannerHeld});
                }}
                else
                {{
                    message_obj({ShopOwner}, {Later(CitadelLater.ShopSpannerShort)});
                }}
            }}";
    }

    // ---- the Comets' owner in the velodrome: his team, the parts and his ask, the race (the engine's: VELOMAP.TXT's race line, written with
    // the room by DomeVelodrome), his word and his pay as it ends -- said there and then, whoever he's facing
    private static string CometsOwnerTalk(StoryParts p)
    {
        int Line(CitadelLater line) => CitadelLaterId(p.Say, line);
        int ride = Line(CitadelLater.TwinsenRide), notNow = Line(CitadelLater.TwinsenNotNow);
        return $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({SpannerRaceLost} == var_game({QSpanner}))
    {{
        message({Line(CitadelLater.OwnerLost)});
        add_gold_pieces({OwnerExtraLost});
        set_var_game({QSpanner}, {SpannerPaid});
    }}
    if ({SpannerRaceWon} == var_game({QSpanner}))
    {{
        message({Line(CitadelLater.OwnerWon)});
        add_gold_pieces({OwnerExtraWon});
        set_var_game({QSpanner}, {SpannerPaid});
    }}
    swif (1 == action())
    {{
        if ({NearPerson} > distance(0) && {Driving} != comportement_hero() && {SpannerRaceOn} != var_game({QSpanner}))
        {{
            if ({SpannerParts} == var_game({QSpanner}))
            {{
                message_obj(0, {Line(CitadelLater.TwinsenParts)});
                set_var_game({FiltersSlot}, 0);
                set_var_game({QSpanner}, {SpannerRaceAsked});
            }}
            if ({SpannerRaceAsked} == var_game({QSpanner}))
            {{
                add_choice({ride});
                add_choice({notNow});
                ask_choice({Line(CitadelLater.OwnerAsk)});
                if ({ride} == choice())
                {{
                    message({Line(CitadelLater.OwnerGo)});
                    set_var_game({Citadel.TwinsenBike.BikeVar}, 1);
                    set_var_game({QSpanner}, {SpannerRaceOn});
                }}
                else
                {{
                    message({Line(CitadelLater.OwnerWait)});
                }}
            }}
            else if ({SpannerPaid} <= var_game({QSpanner}))
            {{
                message({Line(CitadelLater.OwnerAfter)});
            }}
            else
            {{
                message({Line(CitadelLater.OwnerHello)});
            }}
        }}
    }}
}}
";
    }
}
