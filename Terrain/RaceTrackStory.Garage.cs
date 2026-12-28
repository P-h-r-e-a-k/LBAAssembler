using System.IO;
using System.Numerics;
using System.Text;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The White Leaf Desert's racers' garage and the sand filters (item 6 of the Nov 7 notes; the user, 2026-11-07: "a massive tent with
// the racers inside working on their cars"; "Twinsen collects the sand filters from Baldino and takes them to Zoe, who installs them";
// Baldino "can be in the garage/tent instead" of his house, "never in two places at once"; "without the filters Twinsen may still
// start the race, but the car breaks down part-way through ... smoke coming out of the car ... then he must race a second time"):
//   - the tent is the island's (RaceTrackBuilder.GarageTent, report.Garage); in its scene: three of the racers' cars along its back
//     wall with a mechanic at work by two of them, Baldino by the right-hand end and Zoe by the left;
//   - Baldino is there in chapter 3 till the race is won, out of his house (he's never in both: his house's talker only when he isn't
//     at the garage); talked to, he gives the sand filters (item FiltersSlot -- the game's Protection spell's, which the story never
//     gives -- and Q_FILTERS 1), and once Zoe has fitted them his tune and his tip (the house's old lines);
//   - Zoe, talked to with the filters, fits them (the item gone, Q_FILTERS 2); before, she sends Twinsen to Baldino; after, the car's
//     ready;
//   - the race file's breakdown= (RACEMOD.CPP): without the filters fitted, past the lap's second checkpoint, the car slows to a crawl,
//     smoking, to the race's end -- lost; raced again once they're in. Its inv_kinds= shows the filters' own model in the slot, and the
//     game's spell for that slot is never cast (PERSO.CPP).
internal static partial class RaceTrackStory
{
    // Q_FILTERS: 0 nothing, 1 Baldino has given the filters, 2 Zoe has fitted them (a spare game variable: RaceTrackStory.Eggs.cs's list)
    public const int QFilters = 106, FiltersGiven = 1, FiltersFitted = 2;
    public const int FiltersSlot = 39, FiltersModel = 156;
    // (an actor's height in its scene's file over CubeShift: a cube past one of its cube's edges -- the band of CubeShiftBand it's in: +x, +z,
    // -x, -z -- its height in the band its own: RACEMOD.CPP cube_shift_marks)
    internal const int CubeShift = 24576, CubeShiftBand = 2048;
    // The garage's people and cars drawn from every cube but the tent's own (the race file's figure= and figure_cubes=, RACEMOD.CPP
    // DrawFigures): there they're the scenes' actors, seen only from those cubes -- the user, 2026-11-16, "Our racers on Desert Island need
    // to be visible from all cubes" (DesertGarage writes them)
    internal const string GarageFiguresFile = "GARAGEFIG.TXT";
    // (the game's chapter variable, FLAG_CHAPTER, and the Desert's last chapter: its talkers' "4 > chapter()")
    private const int ChapterVar = 253, DesertChapterLast = 3;
    // (a racer, a mechanic, Baldino beside a bay's car: this share of the bay's width off its middle -- clear of the lift's posts, 905 out)
    private const double RacerOut = 0.42, RacerFront = 600;
    // the breakdown: after which checkpoint of the first lap, and how fast the car goes then (units a second: about 13 km/h)
    private const int BreakdownCheckpoint = 2, BreakdownSpeed = 1800;
    private const string BreakdownText = "Sand in the engine! Zoe needs Baldino's sand filters: back to the garage.";

    // The Desert race file's lines for the filters
    internal static string GarageRaceLines() =>
        $"cube_shift_marks=1\n{FiltersKindsLine()}{DryerSlotLine()}breakdown={QFilters} {FiltersFitted} {BreakdownCheckpoint} {BreakdownSpeed} {BreakdownText}\nfigures={GarageFiguresFile}\n" +
        // (and Chedil Amiradoo on his magic carpet, round the island: on the ground as the game had him, but never under the track's raised
        // ground nor stopped by its decors, and well over the road wherever he comes near it -- F14, the user, 2026-11-08: "raise his
        // actors path above ground", "check that during a race he won't be in the way of the track at any point": RACEMOD.CPP hover=)
        $"hover={CarpetPeddler} 0 {CarpetOverRoad} {CarpetRoadReach}\n";
    // (1200 over the road -- a car clears under him -- within half the reach of the lap's line, easing down to his own height over the
    // ground at 3200: the user, 2026-11-08, "Our wizard fix has left him high in the air" -- 1600 anywhere within 5000, over the beach too)
    private const int CarpetPeddler = 169, CarpetOverRoad = 1200, CarpetRoadReach = 3200;

    private static readonly string[][] FiltersTexts =
    {
        new[] { "Baldino gave you a pair of sand filters. Zoe will fit them to your car.", "Sand filters", "Baldino's sand filters, to keep the desert's sand out of your engine. Zoe will fit them." },
        new[] { "Baldino t'a donné une paire de filtres à sable. Zoé les posera sur ta voiture.", "Filtres à sable", "Les filtres à sable de Baldino, pour garder le sable du désert hors de ton moteur. Zoé les posera." },
        new[] { "Baldino hat dir ein Paar Sandfilter gegeben. Zoe baut sie in dein Auto ein.", "Sandfilter", "Baldinos Sandfilter, damit der Wüstensand nicht in deinen Motor kommt. Zoe baut sie ein." },
        new[] { "Baldino te ha dado un par de filtros de arena. Zoe los pondrá en tu coche.", "Filtros de arena", "Los filtros de arena de Baldino, para que la arena del desierto no entre en tu motor. Zoe los pondrá." },
        new[] { "Baldino ti ha dato un paio di filtri per la sabbia. Zoe li monterà sulla tua macchina.", "Filtri per la sabbia", "I filtri per la sabbia di Baldino, per tenere la sabbia del deserto fuori dal motore. Li monterà Zoe." },
        new[] { "O Baldino deu-te um par de filtros de areia. A Zoe monta-os no teu carro.", "Filtros de areia", "Os filtros de areia do Baldino, para manter a areia do deserto fora do motor. A Zoe monta-os." },
    };

    // The filters into the game folder: their inventory model and texts
    private static void FiltersInstall(string gameDirectory, List<string> log)
    {
        var objfixPath = Path.Combine(gameDirectory, "OBJFIX.HQR");
        var objfix = HqrArchive.Open(objfixPath);
        var header = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var bytes = File.ReadAllBytes(objfixPath);
        var count = HqrArchive.CountEntries(objfixPath);
        var filler = HqrWriter.StoredEntry(objfix.Read(0));
        while (count < FiltersModel + 1) { bytes = HqrWriter.AppendEntry(bytes, filler); count++; }
        bytes = HqrWriter.ReplaceEntry(bytes, FiltersModel, HqrWriter.StoredEntry(InventorySized(FiltersBody(header)).Write()));
        File.WriteAllBytes(objfixPath, bytes);
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < languages; lang++)
        {
            var bank = Lba2TextBank.Load(text, lang, HolomapTexts);
            var words = FiltersTexts[lang < FiltersTexts.Length ? lang : 0];
            for (var k = 0; k < 3; k++)
            {
                var id = FiltersModel + 100 * k;
                var wanted = Dos.GetBytes(words[k]);
                if (bank.Find(id) is { } have) have.Bytes = wanted;
                else bank.Texts.Add(new Lba2TextBank.Text { Id = id, Attribute = Lba2TextBank.NormalAttribute, Bytes = wanted });
            }
            hqr = bank.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        log.Add($"the sand filters: item {FiltersSlot}, OBJFIX.HQR {FiltersModel}, texts {FiltersModel}/+100/+200");
    }

    // A pair of round air filters, one on the other: pleated paper rings (ochre, in folds) between dark caps, a steel rim round each
    private static Body FiltersBody(byte[] header)
    {
        var m = new CarMesh("the sand filters", new[] { -1 });
        m.Light = 0.6f;
        const int Around = 16;
        const float R = 900, Inner = 380, High = 520;
        const int Paper = 98, PaperDark = 96, Cap = 49, Rim = 56;
        foreach (var y0 in new[] { 0f, High + 60 })
        {
            var lo = m.Loop(0, new Vector3(0, y0, 0), new Vector3(R, 0, 0), new Vector3(0, 0, R), Around);
            var hi = m.Loop(0, new Vector3(0, y0 + High, 0), new Vector3(R, 0, 0), new Vector3(0, 0, R), Around);
            var loIn = m.Loop(0, new Vector3(0, y0, 0), new Vector3(Inner, 0, 0), new Vector3(0, 0, Inner), Around);
            var hiIn = m.Loop(0, new Vector3(0, y0 + High, 0), new Vector3(Inner, 0, 0), new Vector3(0, 0, Inner), Around);
            var middle = new Vector3(0, y0 + High / 2, 0);
            for (var i = 0; i < Around; i++)
            {
                var n = (i + 1) % Around;
                m.Out(new[] { lo[i], lo[n], hi[n], hi[i] }, i % 2 == 0 ? Paper : PaperDark, middle);
                m.Both(new[] { hi[i], hi[n], hiIn[n], hiIn[i] }, Cap, 0);
                m.Both(new[] { lo[i], lo[n], loIn[n], loIn[i] }, Cap, 0);
            }
            var rim = m.Loop(0, new Vector3(0, y0 + High + 20, 0), new Vector3(R + 40, 0, 0), new Vector3(0, 0, R + 40), Around);
            for (var i = 0; i < Around; i++) m.Both(new[] { hi[i], hi[(i + 1) % Around], rim[(i + 1) % Around], rim[i] }, Rim, -1);
        }
        return m.ToBody(header);
    }

    // The racer in a bay's car (the Desert track's own, body 0; the LBA1 entrants, theirs) and their line in the garage
    private static DesertLine? RacerLine(int body)
    {
        if (body == 0) return DesertLine.RacerTalk;
        var k = Array.FindIndex(RaceTrackCharacterCars.Lba1Entrants, e => e.Generic == body);
        var lines = new[] { DesertLine.BobTalk, DesertLine.GrapTalk, DesertLine.RabbibunnyTalk, DesertLine.HipsterTalk, DesertLine.PainterTalk };
        return k >= 0 && k < lines.Length ? lines[k] : null;
    }
    // (a car stays whatever the time: its racer answers Action beside it, on foot, while it's garage time -- nearer than the bays are apart)
    // (and after the race a word of it, not nothing: the user, 2026-11-20, "We should make sure Twinsen can speak to all of them"; within
    // 1,400 -- a car up on its lift is talked to from beside the lift's posts)
    // (`helmet`: the Desert's own racer's word when Twinsen's asking after a helmet -- HelmetTrail; -1 none)
    private static string RacerTalker(string garageTime, int line, int after, int helmet = -1) => $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({TalkReach} > distance(0) && {Driving} != comportement_hero())
        {{
            if ({garageTime})
            {{
{(helmet >= 0 ? $@"                if ({HelmetTrail})
                {{
                    message({helmet});
                }}
                else
                {{
                    message({line});
                }}" : $"                message({line});")}
            }}
            else
            {{
                message({after});
            }}
        }}
    }}
}}
";
    private const int TalkReach = 1400;
    // (a mechanic at work: a word any time Twinsen's on foot by him)
    private static string MechanicTalker(int line) => $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if (1000 > distance(0) && {Driving} != comportement_hero())
        {{
            message({line});
        }}
    }}
}}
";

    // The garage's people and cars, each in the scene of the cube it stands in (the tent may reach over a cube's edge: the Desert's does);
    // and Baldino's house without him while he's there. `desert`: the island's chapters (the story's); `baldino`: a copy of the game's
    // Baldino (null: none); `startScene`: the start line's (its grid cars, whose bodies the tent's cars are)
    private static void DesertGarage(string gameDirectory, IslandBeatsA b, RaceTrackReport report, Func<DesertLine, int> say, string desert, SceneActorModel? baldino, int startScene, List<string> log, DryerTalk dryer, int towThanks = -1)
    {
        if (report.Garage is not { } g) { log.Add("the racers' garage left out: the island has no tent (RaceTrackBuilder.GarageTent)"); return; }
        FiltersInstall(gameDirectory, log);
        log.AddRange(SpannerInstall(gameDirectory));
        var garageTime = $"{desert} && {PagesWon} > var_game({QPages})";
        var facingOut = RaceTrackMath.Turn(Math.Atan2(g.OutX, g.OutZ));
        var stand = "void comportement_0()\n{\n}\n";
        // who stands where: `u` along the tent, `v` from its middle towards its open front (world units)
        var people = new List<(SceneActorModel Actor, double U, double V, int Beta, string Life, string Who)>();
        var towCar = -1;   // (the towed racer's car among them: its bay the tow's drop)
        // (raised: a car on a lift -- its people's index, how far over the floor)
        var rise = new Dictionary<int, int>();
        // (the cars up on lifts, being worked on -- the user, 2026-11-13 -- in these bays; the mechanic at work there: the moon base's Esmer
        // mechanic, no gun -- scene 23's actor 14, as Stella Entities' barman)
        var liftBays = new HashSet<int> { 2, 5 };
        var liftMechanic = Copy(b.Originals, 23, 14);
        var start = b.Store.Load(startScene);
        var grid = start.Actors.Where(a => a.Entity == RaceTrackScenes.RacerEntity && a.Body >= 0).Take(Math.Max(5, report.GarageSize.Bays - 1)).ToList();
        var mechanic = start.Actors.FirstOrDefault(a => a.Entity == 30 && a.Body >= 0);
        var size = report.GarageSize;
        // where Baldino and Zoe stand: the tent's ends, or (with its bays) Zoe in Twinsen's bay and Baldino in the aisle before the bays
        double baldinoU = 2050, baldinoV = 500, zoeU = -2050, zoeV = 500;
        var baldinoBeta = facingOut;
        if (size.Bays > 0)
        {
            // A bay for each car (the user, 2026-11-11: "A specific garage space for every car with room around them to be worked on"):
            // the tent's back, size.Bays of them side by side, each car in the middle of its own nose out, its racer standing beside it --
            // the car empty (RaceTrackCharacterCars.EmptyOnes), no Esmer mechanics (the user, 2026-11-12: "There's also an Esmer Sup with a gun
            // standing next to each racer, let's just have each racer next to their car instead").
            // The first bay, the end nearest the start line, is Twinsen's: his car is out on the road, Zoe waits in it with the tools.
            double hl = size.Long * 256, hd = size.Deep * 256, w = 2 * hl / size.Bays, bayV = -hd + size.BayDeep * 512 / 2;
            var kinds = Lba2EntityTable.Load(gameDirectory);
            // (turned from (fu, fv) to (tu, tv), the tent's u and v)
            int TurnTo(double fu, double fv, double tu, double tv) =>
                RaceTrackMath.Turn(Math.Atan2(g.AlongX * (tu - fu) + g.OutX * (tv - fv), g.AlongZ * (tu - fu) + g.OutZ * (tv - fv)));
            for (var k = 0; k < size.Bays; k++)
            {
                var u = -hl + w * (k + 0.5);
                // (a lift in every bay, Twinsen's too -- raised where a car's up on it, lowered under the rest: the user, 2026-11-16, "Let's add
                // in a car lift for every racer, even if the car isn't on it, they should have one")
                // (walked past, not into: a lift's box is the whole of it, posts and ramps -- wider than its posts, it shut the way between
                // the bays at the same depth in every one, invisible: the user, 2026-11-20, "some of the stands appear to have invisible blocks
                // between them stopping Twinsen from walking through")
                var lift = Citadel.CitadelProps.Actor(liftBays.Contains(k) ? Citadel.CitadelProps.CarLift : Citadel.CitadelProps.CarLiftDown, 0, 0, 0);
                lift.Armor = WalkOverArmour;
                people.Add((lift, u, bayV, facingOut, stand, liftBays.Contains(k) ? "a car lift" : "a car lift, lowered"));
                if (k == 0 || k - 1 >= grid.Count) continue;
                var car = grid[k - 1].Clone();
                car.Flags &= ~1u;
                // (and walked past: a race car's box is the racers' entity's, square to its length -- wider than the car is -- and, the lifts'
                // walked through, the cars side by side still shut the way between the bays at their depth: walls no one could see. The
                // racer in one is talked to from beside it, by distance)
                car.Armor = WalkOverArmour;
                // (Baldino's rocket car: empty, Baldino at work on it -- not in it and in the aisle as well)
                var baldinos = car.Body == RaceTrackBaldinoCar.Generic;
                var who = RaceTrackCharacterCars.OfGeneric(car.Body);
                var empty = RaceTrackCharacterCars.EmptyGeneric(car.Body);
                var racer = who is not null && kinds?.KindForBody(who.Character) is { } kind ? kind : ((int Entity, int Body, int Anim)?)null;
                if (empty is { } e && (racer is not null || baldinos)) car.Body = e;
                if (liftBays.Contains(k)) rise[people.Count] = Citadel.CitadelProps.CarLiftHigh;
                var carAt = people.Count;
                // (the racer beached at the Temple bend: his bay empty till he's towed out -- RaceTrackStory.Tow)
                var towBay = IsTowRacer(grid[k - 1].Body);
                string Bay(string life) => towBay ? TowBayLife(life) : life;
                // (his thanks from the racer by the car, towed home -- and the car's own place, the tow's drop: tow_drop=)
                string BayRacer(string life) => towBay ? TowBayLife(life, towThanks) : life;
                if (towBay) towCar = people.Count;
                people.Add((car, u, bayV, facingOut, Bay(stand), baldinos ? "Baldino's car, empty" : empty is not null && racer is not null ? $"{who!.Name}, empty" : "a car in its bay"));
                var side = k % 2 == 0 ? 1 : -1;
                if (liftBays.Contains(k) && liftMechanic is not null)
                {
                    // (beside the raised car, on the other side from its racer, turned to it)
                    var mech = liftMechanic.Clone();
                    mech.Move = 0;
                    people.Add((mech, u - side * w * RacerOut, bayV - 250, TurnTo(u - side * w * RacerOut, bayV - 250, u, bayV - 250), MechanicTalker(say(DesertLine.MechanicLift)), "a mechanic at the lift"));
                }
                if (baldinos)
                {
                    // (beside it, a little towards its front, turned to it)
                    baldinoU = u + side * w * RacerOut; baldinoV = bayV + RacerFront;
                    baldinoBeta = TurnTo(baldinoU, baldinoV, u, bayV + RacerFront * 0.5);
                    continue;
                }
                if (racer is { } r && empty is not null && mechanic is not null)
                {
                    // (its racer by its side, a little towards the front -- clear of the lift's posts -- turned to the tent's way out, the side
                    // alternating bay by bay)
                    var man = mechanic.Clone();
                    man.Entity = r.Entity; man.Body = r.Body; man.Anim = r.Anim;
                    // (talked to where they stand, their own word -- the car's racer, by the car as it was: the car itself is the empty one now)
                    var standing = RacerLine(grid[k - 1].Body) is { } own ? RacerTalker(garageTime, say(own), say(DesertLine.RacerAfter), own == DesertLine.RacerTalk ? say(DesertLine.RacerHelmet) : -1) : MechanicTalker(say(DesertLine.RacerAfter));
                    people.Add((man, u + side * w * RacerOut, bayV + RacerFront, facingOut, BayRacer(standing), who!.Driver));
                }
                else
                {
                    // (a racer in the car -- the Desert track's own, an LBA1 entrant -- talked to there: a word of their own and where they're
                    // from -- the user, 2026-11-17: RacerLines)
                    if (RacerLine(car.Body) is { } line) people[carAt] = people[carAt] with { Life = BayRacer(RacerTalker(garageTime, say(line), say(DesertLine.RacerAfter), line == DesertLine.RacerTalk ? say(DesertLine.RacerHelmet) : -1)) };
                    else log.Add($"the racers' garage: bay {k + 1}'s car (body {grid[k - 1].Body}) has no empty copy or no racer to stand by it -- the car as it is");
                }
            }
            // (Zoe in Twinsen's bay, by its lift's post nearer the tent's end, clear of it)
            zoeU = -hl + w * (0.5 - RacerOut); zoeV = bayV + RacerFront;
        }
        else
        {
            // three of the racers' cars along the back, nose out (the start line's grid cars' bodies), a mechanic at work by two of them
            foreach (var (u, k) in new[] { (-1700.0, 0), (0.0, 2), (1700.0, 4) })
                if (k < grid.Count)
                {
                    var car = grid[k].Clone();
                    car.Flags &= ~1u;
                    people.Add((car, u, -700, facingOut, stand, "a car"));
                }
            if (mechanic is not null)
                foreach (var u in new[] { -1150.0, 550.0 }) people.Add((mechanic.Clone(), u, -350, (facingOut + 1024) % 4096, MechanicTalker(say(DesertLine.MechanicLift)), "a mechanic"));
        }
        // Baldino: the filters and the rheostat he wants for the Hoverboard (RaceTrackStory.HairDryer), then (fitted) his tune and tip --
        // while it's garage time. The hair dryer brought: the board, first of all.
        // (and after the race for as long as his rheostat is wanted -- asked for, or the hair dryer bought: with a few jumps and a few blows the
        // spikes to Kash's helmet are crossed on foot, so the race is won without the board, and he was gone from here with the race and never
        // in his house, the hair dryer left with Twinsen for good. The user, 2026-12-28: "Could you change my hair dryer into a hoverboard")
        var rheostatWanted = $"3 < chapter() && {DryerAsked} <= var_game({QDryer}) && {DryerGiven} > var_game({QDryer})";
        if (baldino is not null)
            people.Add((baldino.Clone(), baldinoU, baldinoV, baldinoBeta, Talker($"({garageTime}) || ({rheostatWanted})", $@"            if ({DryerBought} == var_game({QDryer}))
            {{
{dryer.Handover}
            }}
            else if (0 == var_game({QFilters}))
            {{
                message({say(DesertLine.BaldinoFilters)});
                set_var_game({FiltersSlot}, 1);
                found_object({FiltersSlot});
                set_var_game({QFilters}, {FiltersGiven});
                if (0 == var_game({QDryer}))
                {{
{dryer.Ask}
                }}
            }}
            else if ({DryerAsked} == var_game({QDryer}))
            {{
{dryer.Remind}
            }}
            else if (0 == var_game({QDryer}))
            {{
{dryer.Ask}
            }}
            else if (3 < chapter())
            {{
{dryer.Done}
            }}
            else if ({FiltersFitted} > var_game({QFilters}))
            {{
                message({say(DesertLine.BaldinoFilters)});
            }}
            else
            {{
                message({say(DesertLine.BaldinoTuned)});
                message({say(DesertLine.BaldinoRacing)});
            }}"), "Baldino"));
        // Zoe: she fits the filters -- with the special spanner she hasn't got, since 2026-12-01 (RaceTrackStory.SpannerChain): given the
        // filters, she keeps them and asks for it; with it, she fits them
        if (Copy(b.Originals, OpeningScene, Zoe) is { } zoe)
            people.Add((zoe, zoeU, zoeV, facingOut, Talker(desert, $@"            if (1 == var_game({FiltersSlot}))
            {{
                message({say(DesertLine.ZoeNeedSpanner)});
                set_var_game({FiltersSlot}, 0);
                if ({SpannerAsked} > var_game({QSpanner}))
                {{
                    set_var_game({QSpanner}, {SpannerAsked});
                }}
            }}
            else if ({SpannerInSlot} == var_game({FiltersSlot}))
            {{
                message({say(DesertLine.ZoeSpannerFit)});
                set_var_game({FiltersSlot}, 0);
                set_var_game({QFilters}, {FiltersFitted});
                set_var_game({QSpanner}, {SpannerUsed});
            }}
            else if ({FiltersGiven} == var_game({QFilters}))
            {{
                message({say(DesertLine.ZoeWaitSpanner)});
            }}
            else if ({FiltersFitted} > var_game({QFilters}))
            {{
                message({say(DesertLine.ZoeNoFilters)});
            }}
            else
            {{
                message({say(DesertLine.ZoeReady)});
            }}"), "Zoe"));
        // each into the scene of every cube the tent reaches, so all are seen from any of them (the user, 2026-11-12: "not all racers are in
        // view at the same time, some of them turn invisible" -- the tent stands over the cube's edge); placed past a cube's far edge, the
        // scene's file can't hold it: marked by its height (RACEMOD.CPP cube_shift_marks, the race file's: RaceKeysA)
        double hlong = size.Long * 256 + 512, hdeep = size.Deep * 256 + 512;
        var reached = new HashSet<(int, int)>();
        foreach (var (cu, cv) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1), (0, 0) })
        {
            double wx = g.X * 512 + g.AlongX * hlong * cu + g.OutX * hdeep * cv, wz = g.Z * 512 + g.AlongZ * hlong * cu + g.OutZ * hdeep * cv;
            reached.Add(((int)Math.Floor(wx / IslandFile.CubeSize), (int)Math.Floor(wz / IslandFile.CubeSize)));
        }
        var scenes = b.OutsideScenes.ToDictionary(s => (b.Store.Load(s).CubeX, b.Store.Load(s).CubeY));
        // (the racers -- and their cars, and Baldino, who races too -- away at the race: out of sight from the grid's forming till the others
        // are off the lap, the mechanics and Zoe staying -- the user, 2026-11-26, "During the desert island race the racers are still visible
        // in the garage tent area"; "Baldino needs to go from the tent as he's driving in the race": RACEMOD.CPP racer_hide=, a figure's "away")
        static bool AwayAtRace(string who) => who != "Zoe" && !who.StartsWith("a mechanic") && !who.StartsWith("a car lift");
        var racerHides = new List<(int Scene, int Actor)>();
        foreach (var cube in reached)
        {
            if (!scenes.TryGetValue(cube, out var scene)) { log.Add($"the racers' garage: no outside scene for cube {cube}"); continue; }
            b.Edit(scene, $"the racers' garage: {string.Join(", ", people.Select(p => p.Who))}", model =>
            {
                var edits = new List<Action<SceneScripts>>();
                for (var pi = 0; pi < people.Count; pi++)
                {
                    var (actor0, u, v, beta, life, who) = people[pi];
                    var actor = actor0.Clone();
                    double wx = g.X * 512 + g.AlongX * u + g.OutX * v, wz = g.Z * 512 + g.AlongZ * u + g.OutZ * v;
                    int x = (int)Math.Round(wx - cube.Item1 * IslandFile.CubeSize), z = (int)Math.Round(wz - cube.Item2 * IslandFile.CubeSize), y = (int)Math.Round(g.Y) + (rise.TryGetValue(pi, out var up) ? up : 0);
                    // (one cube past an edge: its band's height over CubeShift, the place a cube back -- or, inside, as it is)
                    int band = x >= IslandFile.CubeSize ? 0 : z >= IslandFile.CubeSize ? 1 : x < 0 ? 2 : z < 0 ? 3 : -1;
                    if (band >= 0)
                    {
                        if (band == 0) x -= IslandFile.CubeSize; else if (band == 1) z -= IslandFile.CubeSize; else if (band == 2) x += IslandFile.CubeSize; else z += IslandFile.CubeSize;
                        if (x < 0 || z < 0 || x >= IslandFile.CubeSize || z >= IslandFile.CubeSize || y < 0 || y >= CubeShiftBand) { log.Add($"the racers' garage: {who} too far from scene {scene}'s cube"); continue; }
                        y += CubeShift + band * CubeShiftBand;
                    }
                    actor.X = x; actor.Y = y; actor.Z = z;
                    actor.Beta = beta;
                    if (AwayAtRace(who)) racerHides.Add((scene, model.Actors.Count));
                    edits.Add(IslandBeatsA.Add(model, actor, life));
                }
                return scripts => { foreach (var e in edits) e(scripts); };
            });
        }
        // ... and drawn from every other cube (figure=; not in the cubes reached, where they're the scenes' own): Baldino and Zoe while
        // their talkers are there -- the chapter (FLAG_CHAPTER, 253) the Desert's, and Baldino's till the race is won
        var figures = new StringBuilder($"figure_cubes={string.Join(" ", reached.Select(c => $"{c.Item1} {c.Item2}"))}\n");
        for (var pi = 0; pi < people.Count; pi++)
        {
            var (actor, u, v, beta, _, who) = people[pi];
            double wx = g.X * 512 + g.AlongX * u + g.OutX * v, wz = g.Z * 512 + g.AlongZ * u + g.OutZ * v;
            var y = (int)Math.Round(g.Y) + (rise.TryGetValue(pi, out var up) ? up : 0);
            // (the cars and the lifts posed as they stand: no animation)
            var anim = actor.Entity == RaceTrackScenes.RacerEntity || actor.Entity == Citadel.CitadelProps.Prop ? -1 : actor.Anim;
            var when = who == "Baldino" ? $" {ChapterVar} 0 {DesertChapterLast} {QPages} 0 {PagesWon - 1}" : who == "Zoe" ? $" {ChapterVar} 0 {DesertChapterLast}" : "";
            void Figure(string seen) => figures.Append($"figure={actor.Entity} {actor.Body & 255} {anim} {(int)Math.Round(wx)} {y} {(int)Math.Round(wz)} {beta}{seen}{(AwayAtRace(who) ? " away" : "")}\n");
            Figure(when);
            if (who == "Baldino") Figure($" {ChapterVar} {DesertChapterLast + 1} 99 {QDryer} {DryerAsked} {DryerBought}");   // (after the race: his rheostat)
        }
        foreach (var (scene, actor) in racerHides) figures.Append($"racer_hide={scene} {actor}\n");
        // (the tow's drop: the towed racer's bay -- RACEMOD.CPP tow_drop=, the car drawn on the bar till it's this near its bay)
        if (towCar >= 0)
        {
            var (_, tu, tv, _, _, _) = people[towCar];
            figures.Append($"tow_drop={(int)Math.Round(g.X * 512 + g.AlongX * tu + g.OutX * tv)} {(int)Math.Round(g.Z * 512 + g.AlongZ * tu + g.OutZ * tv)} {TowDropReach}\n");
        }
        File.WriteAllText(Path.Combine(gameDirectory, GarageFiguresFile), figures.ToString());
        log.Add($"the racers' garage: {people.Count} placed (Baldino {(baldino is null ? "left out" : "there")} while {garageTime}), and drawn as figures from every cube but {string.Join(", ", reached)}; {people.Count(p => AwayAtRace(p.Who))} away at the race ({racerHides.Count} scene actors)");
    }
}
