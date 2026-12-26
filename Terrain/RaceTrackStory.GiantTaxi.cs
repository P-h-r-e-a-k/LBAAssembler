using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The giant taxi (L26, the user 2026-12-01): Otringal's harbour taxi, big enough for Twinsen AND his car -- "like the Citadel car ferry
// (the car driven aboard, the fare, departure, the crossing with the car on deck, arrival on the far quay) but a taxi". Its body:
// Citadel/CitadelProps.GiantTaxi (a flying boat under a balloon, the car deck amidships, ferry-style ramps on both sides). The car ferry's
// engine carries it (RACEMOD.CPP car_ferry=, its ferry -1: the taxi's own actor, moved by its own track -- FerryHere):
//   - Otringal's harbour (scene 87): moored where the game's harbour boat stood on its plinth (the user, 2026-12-11: "I want the giant
//     taxi moved onto the quay where the boat was"; the boat itself gone, RaceTrackIsland's DropDecors) -- afloat beside that quay's west
//     edge, side on, its +x ramp let down onto the quay -- driven across the quay where the boat stood and onto its deck (until 12-12 it
//     was moored at the wooden jetty's west end, further south). Till chapter 5 is won it waits;
//     the Cup's winner told (Q_FEE 4), the harbour taxi's driver sends him to it (no longer flying him on foot, his car left behind), and
//     his car aboard and still (the engine's aboard variable): the ramps up (the hold), the lift-off told, the taxi up off the water and
//     away (its track: goto_point_3d, a carrier's glide) -- the fare the Cup's (Q_FEE 5, inc_chapter) -- and on to Celebration Island in
//     his car on its deck (the in-car variable).
//   - Celebration Island (scene 95, from chapter 6): off the north shore, its +x ramp onto the edge of the lava lake's road along it --
//     the dock is the corner of the island's only cube, the sea by it within the cube nowhere wider (a deck past the cube's edge takes the
//     car out of the scene). Coming in: down from over the island onto its mooring, the car held on the deck, then let go, the ramp let
//     down, and he drives off onto the road. In chapter 7 (the lava lake won) it goes on: its pilot says so (until 12-26 the harbour
//     taxi's driver at the dock, his cab by him), his car aboard and still, the ramps up, the lift-off told, up and back
//     east the way it came in, and there a door round it switched on (set_change_cube(ShipSwitch, 1): a change_cube names a scene up to
//     255 only) into the Francos' start, scene 257 -- in his car on its deck (the in-car variable).
//   - The Island of the Francos (scene 257, from chapter 7; L26 phase 4, 2026-12-03): beside the race's loop south of the refinery, at the
//     bottom of its bend, side on, its +x ramp let down onto the road's outer edge -- the road there on stilts, 7,000 over the sea, the
//     hull hanging under its balloon beside it. Coming in as at Celebration: from the east, down onto its mooring, the car let go; he
//     drives off onto the loop, the start line up the road to the north.
// Both ways between the Francos and Celebration Island (the user, 2026-12-14: "The small yellow taxi already spawns at the island of the
// franco's at its original location, this should be okay to ferry twinsen around, he doesn't need to bring the car, or if he wishes to use
// the big taxi he should be able to bring the car also, let's have the big taxi be 100 for a ride though to discourage it being used"):
//   - The giant taxi, the car aboard: from chapter 7 on, at Celebration Island and at the Francos' start alike, the car driven aboard and
//     still, the pilot asks (TaxiFareLines: the hundred zlitos, or not now; Esc is not now, EscChoices) -- paid, the lift-off and the
//     crossing as the first one; short of the fare, he says so and the car stays put. Once each time the car is on the deck: driven off
//     and on again, he asks again. Free still where the story sends Twinsen: Otringal's (the Cup's, chapter 5) and the first crossing from
//     Celebration Island to the Francos in chapter 7 (Lyra's: TaxiLyraPaid). From the Francos: up off the loop's bend and back east the
//     way it came in, and in his car on its deck down onto Celebration Island's mooring (change_cube(95): no door needed).
//   - The little cab, on foot, 5 zlitos (the game's own price): the Francos' (scene 109, its drivers the game's, Celebration Island only
//     -- RaceTrackStory.Travels) and the harbour taxi's driver at Celebration Island's dock (LavaLake's TaxiStand), flying him in the
//     game's own cab (scene 95's, entity 197) to the Francos' village, where the game flies it in. His car waits on the Francos
//     (CarWaitsFrancos): Celebration Island doesn't make it again at its start line as an island he comes to without it would.
internal static partial class RaceTrackStory
{
    // the car ferry's variables for it (the wide ones: next free was 340): the car held on the deck; the car aboard and still (the engine's);
    // the next scene's arrival in the car on its deck
    internal const int TaxiHold = 340, TaxiAboard = 341, TaxiInCar = 342;
    // (the scene variable counting the frames of the ramps' raising before the lift-off)
    private const int TaxiWait = 70, TaxiRampFrames = 45;
    // the fare, in zlitos (Zeelich's money: nb_gold_pieces counts zlitos there), and the free first crossing from Celebration Island to the
    // Francos flown (chapter 7, Lyra's: a wide game variable, 370); the pilot's question asked for this time the car is on the deck (a scene
    // variable, 0 again once the car is off it; set as the taxi lands with the car, so it isn't asked as he arrives)
    internal const int TaxiFare = 100, TaxiLyraPaid = 370;
    private const int TaxiAsked = 71;
    // Twinsen flown from the Francos by the little cab, on foot: his car waits on the Francos (a wide game variable, 371: Celebration
    // Island's car's script doesn't make it again at its start line while it's 1; 0 again whenever he is in the Francos' village, 109)
    internal const int CarWaitsFrancos = 371;
    // the little cab's fare, the game's own
    private const int CabFare = 5;
    private const int OtringalTaxiScene = 87, CelebrationTaxiScene = 95;   // (and the Francos' start, FrancosStart: 257)
    // its moorings: the actor's place (the keel's middle; the main deck GiantTaxiDeck over it) and facing. At Otringal the deck at the
    // quay's top, its +x side (beta 0: world +x) east to it, the let-down ramp's outer 300 on the quay. The quay (cube (6,8): island cells
    // x 411-419, z 522-531, all 1,400 high, the game's boat stood on it on a plinth): its west edge the grid line x 411 (cube-local
    // 13,824), the cell west of it its wall down to the stone at the sea's level (x 409-410), the sea past that; the car comes onto it from
    // the harbour path through its south-east corner (cells x 417-419). The hull afloat along the edge, its car deck's middle at the quay's
    // (z 527: the deck z 525-529, the hull's ends past the quay's corners over the stone and the sea); the ground's blocking on the wall
    // under the ramp counts for nothing on a car ferry's deck (RACEMOD.CPP RaisedCol: FerryDeckAt). At Celebration the deck at the road's
    // edge's height, the hull deep in the sea, its +x side (beta 3072: world +z) south to the road.
    private const int OtringalQuayEdgeX = (411 - 6 * 64) * 512, OtringalQuayTop = 1400, OtringalQuayMiddleZ = (527 - 8 * 64) * 512;
    private static readonly (int X, int Y, int Z, int Beta) OtringalMooring = (
        OtringalQuayEdgeX + 300 - Citadel.CitadelProps.GiantTaxiHalfWide - Citadel.CitadelProps.GiantTaxiRamp,
        OtringalQuayTop - Citadel.CitadelProps.GiantTaxiDeck, OtringalQuayMiddleZ, 0);
    private static readonly (int X, int Y, int Z, int Beta) CelebrationMooring = (6200, -1361, 358, 3072);
    // At the Francos the deck at the road's height, its +x side (beta 1024: world -z) north to the road, the let-down ramp's outer 300 on
    // its edge. The road there (the race file of the island, track4_raceraised.txt, 2026-12-03): the bend's bottom, its middle at z 25,600
    // for x 23,345 to 24,881, 7,034 high, 2,432 either side of its middle -- the race's line rounds it westwards, then north to the start.
    private const int FrancosRoadY = 7034, FrancosRoadEdgeZ = 25600 + 2432, FrancosBerthX = 24113;
    private static readonly (int X, int Y, int Z, int Beta) FrancosMooring = (FrancosBerthX, FrancosRoadY - Citadel.CitadelProps.GiantTaxiDeck,
        FrancosRoadEdgeZ + Citadel.CitadelProps.GiantTaxiHalfWide + Citadel.CitadelProps.GiantTaxiRamp - 300, 1024);
    // (the flight, low enough for the camera -- it follows the car across, not up -- and inside the cube: an actor's place stops 256 short
    // of its edge, and a glide to a point past it never ends -- found at Otringal, 2026-12-02, the taxi held at x 256 over the sea: up off
    // the quay, then up a little and away north-west over the harbour, the cliffs east of it; into Celebration across from the east over the sea, then straight
    // down onto its mooring)
    private const int TaxiLiftUp = 1300, TaxiAwayUp = 500, TaxiAwayWest = 2800, TaxiAwayNorth = 4500, TaxiArriveHigh = 1700, TaxiArriveFrom = 3200;
    private const int TaxiLiftSpeed = 900, TaxiAwaySpeed = 1500, TaxiDescendSpeed = 800;
    // (each flight watched in cinema mode, whose camera is the game's own, aimed once and still -- at the Francos, where the taxi comes in
    // 7,000 over the sea, it was aimed at the sea under the landing and the taxi never in view, 2026-12-03: each frame of a flight its
    // watcher's camera_center(0), the camera on the car as the taxi carries it)
    // the deck's box in its own frame: across the hull and both ramps, along it from the stern to the cabin
    private static readonly int[] TaxiDeckBox = { -(Citadel.CitadelProps.GiantTaxiHalfWide + Citadel.CitadelProps.GiantTaxiRamp), -Citadel.CitadelProps.GiantTaxiDeckHalfLong,
        Citadel.CitadelProps.GiantTaxiHalfWide + Citadel.CitadelProps.GiantTaxiRamp, Citadel.CitadelProps.GiantTaxiDeckHalfLong };

    // The race file's lines: the taxi a car ferry in its three scenes (its ferry -1: its own actor)
    internal static IEnumerable<string> GiantTaxiLines()
    {
        string Line(int scene) => $"car_ferry={scene} -1 {Citadel.CitadelProps.Prop} {Citadel.CitadelProps.GiantTaxi} {TaxiDeckBox[0]} {TaxiDeckBox[1]} {TaxiDeckBox[2]} {TaxiDeckBox[3]} " +
                                  $"{Citadel.CitadelProps.GiantTaxiDeck} {TaxiHold} {TaxiAboard} {TaxiInCar} 0 {Citadel.CitadelProps.GiantTaxiHalfWide} 1";
        yield return Line(OtringalTaxiScene);
        yield return Line(CelebrationTaxiScene);
        yield return Line(FrancosStart);
        // (its pilot, kept at its helm wherever it goes)
        foreach (var scene in new[] { OtringalTaxiScene, CelebrationTaxiScene, FrancosStart })
            yield return $"ferry_pilot={scene} {Citadel.CitadelProps.TaxiDriverEntity} {Citadel.CitadelProps.GiantTaxiPilot} 0 {Citadel.CitadelProps.GiantTaxiHelmY} {Citadel.CitadelProps.GiantTaxiHelmZ} 0";
    }

    // The pilot (the user, 2026-12-26: "We need to add a taxi driver for the new taxi we added to Otringal"): the harbour taxi's driver in a
    // red coat (CitadelProps.InstallGiantTaxiPilot), at the ship's wheel on the stern castle, where the engine keeps him as the taxi flies
    // (ferry_pilot=). The fare is asked and answered by him, and on foot he talks from there to anyone on the deck or by the ramp: PilotReach.
    // Null without the harbour's driver to copy or his body: the taxi speaks for itself, as it did before.
    private const int PilotReach = 3400;
    private static SceneActorModel? TaxiPilot(SceneStore store)
    {
        if (Copy(store, OtringalTaxiScene, TaxiDriverOf87) is not { } a || a.Entity != Citadel.CitadelProps.TaxiDriverEntity) return null;
        if (RaceTrackGuards.BodyOf(HqrArchive.Open(Path.Combine(store.Directory, "RESS.HQR")).Read(44), a.Entity, Citadel.CitadelProps.GiantTaxiPilot) is null) return null;
        a.Body = Citadel.CitadelProps.GiantTaxiPilot;
        // (nothing under him but the taxi, which the engine puts him on: no falling, no bricks, no water; no shadow of his on the sea; drawn
        // against the ground's depth as the taxi is)
        a.Flags = 0x1000 | ObjZBuffer;
        return a;
    }
    // (put at the helm of the taxi at its mooring; `when` it's there, what he says to Twinsen on foot; his number, the taxi's own without him)
    private static (int Index, Action<SceneScripts> Edit) PutPilot(SceneModel model, SceneActorModel? pilot, (int X, int Y, int Z, int Beta) at, int taxi, string when, string talk)
    {
        if (pilot is null) return (taxi, _ => { });
        var turn = at.Beta * 2 * Math.PI / 4096;
        pilot = pilot.Clone();
        pilot.X = at.X + (int)Math.Round(Citadel.CitadelProps.GiantTaxiHelmZ * Math.Sin(turn));
        pilot.Y = at.Y + Citadel.CitadelProps.GiantTaxiHelmY;
        pilot.Z = at.Z + (int)Math.Round(Citadel.CitadelProps.GiantTaxiHelmZ * Math.Cos(turn));
        pilot.Beta = at.Beta;
        var index = model.Actors.Count;
        // (he is heard from a long way off, the car often parked nearer: not a word as Action takes Twinsen into it -- its script, before
        // his in the scene, says so in the cube's variable 30, the game's own for it)
        return (index, IslandBeatsA.Add(model, pilot, Talker(when, $@"            if (0 == var_cube(30))
            {{
{talk}
            }}", PilotReach)));
    }
    private static string Says(int line) => line < 0 ? "" : $"message({line});";

    // (the door from Celebration Island into the Francos' start: round the place the taxi's flight away ends -- the arrival's first, over
    // the sea to the east, at the deck's height and well over and under it; off until the taxi is there)
    private const int TaxiDoorReach = 1536, TaxiDoorUnder = 0, TaxiDoorOver = 8000;
    internal static (SceneZoneModel Zone, (int X, int Y, int Z) Offset) CelebrationTaxiDoor(SceneModel _)
    {
        var m = CelebrationMooring;
        return DoorRound(m.X + TaxiArriveFrom, m.Z, TaxiDoorReach, m.Y - TaxiDoorUnder, m.Y + TaxiDoorOver, FrancosStart, ShipSwitch, 0);
    }

    // The lava lake's road is a raised road, its rail holding the car on it: driven off the deck onto it went, driven back onto the deck
    // from it was held at its edge (2026-12-03, chapter 7's boarding). Its rail opened where the ramp meets the road (RACEMOD.CPP rail_open=,
    // world units, in scene 95's road's file -- RaceCarEngineFile's drive file): driven off the edge there the car drops onto the deck, 242
    // under the road. Along the deck a little less than its length either way of its middle (the hull's length along world x: beta
    // 3072), from the hull's middle across the road's edge onto the road.
    private const int CelebrationCube = 7;   // (scene 95: Celebration Island's cube (7, 7))
    private const int TaxiRailOpenHalf = 800, TaxiRailOpenReach = 4000, TaxiRailOpenTop = 2000;
    internal static IEnumerable<string> GiantTaxiDriveLines()
    {
        var m = CelebrationMooring;
        const int corner = CelebrationCube * IslandFile.CubeSize;
        int x0 = corner + m.X - TaxiRailOpenHalf, x1 = corner + m.X + TaxiRailOpenHalf, z0 = corner + m.Z, z1 = corner + m.Z + TaxiRailOpenReach;
        yield return $"rail_open=0 {TaxiRailOpenTop} {x0} {z0} {x1} {z0} {x1} {z1} {x0} {z1}";
    }

    // The Francos' loop is a raised road too, 7,000 over the sea by the taxi's mooring, its rail holding the car on it: driven off the deck
    // onto the road went, and back from the road onto the deck it would be held at the road's outer edge. Opened the same way, in the
    // Francos' race file (RaceCarEngineFile): along the deck either way of its middle, from the hull's middle (beta 1024: the ramp to world
    // -z) across the road's edge onto the road, at the road's height
    private const int FrancosCube = 8;   // (scene 257: the Francos' start's cube (8, 8))
    internal static IEnumerable<string> FrancosTaxiDriveLines()
    {
        var m = FrancosMooring;
        const int corner = FrancosCube * IslandFile.CubeSize;
        int x0 = corner + m.X - TaxiRailOpenHalf, x1 = corner + m.X + TaxiRailOpenHalf, z0 = corner + m.Z - TaxiRailOpenReach, z1 = corner + m.Z;
        yield return $"rail_open={FrancosRoadY - 1000} {FrancosRoadY + TaxiRailOpenTop} {x0} {z0} {x1} {z0} {x1} {z1} {x0} {z1}";
    }

    // (where the door from Celebration Island lets Twinsen out at the Francos: on the deck where the taxi's descent begins, as the in-car
    // arrival puts him -- the scene's camera opens there, the taxi coming in under it, not on the start line far up the road)
    internal static (int X, int Y, int Z) FrancosTaxiLanding =>
        (FrancosMooring.X + TaxiArriveFrom, FrancosMooring.Y + TaxiArriveHigh + Citadel.CitadelProps.GiantTaxiDeck, FrancosMooring.Z);

    // a line's id in an island's texts (file `file`, English) by its words; -1 if it isn't there
    private static int TextIdOf(string gameDirectory, int file, string english)
    {
        var bank = Lba2TextBank.Load(HqrArchive.Open(Path.Combine(gameDirectory, "TEXT.HQR")), 0, file);
        var words = System.Text.Encoding.Latin1.GetString(Dos.GetBytes(english));
        return bank.Texts.FirstOrDefault(t => t.Value == words)?.Id ?? -1;
    }

    // the lift-off's line at Celebration Island (LavaLake's LavaLines) -- -1: no lift-off on to the Francos there
    internal static int CelebrationLiftLine(string gameDirectory, SceneStore store) =>
        store.SceneExists(FrancosStart) ? TextIdOf(gameDirectory, CelebrationTexts, LavaLines[(int)LavaLine.GiantTaxiLift][0]) : -1;

    // The fare's lines, in each island's texts: the pilot's question, its two answers, and his word when the zlitos aren't there; then
    // at Celebration Island the dock's driver's offer of his cab (CelebrationCabAsk), at the Francos the lift-off (FrancosTaxiLift)
    internal enum TaxiFareLine { Ask, Pay, NotNow, Short }
    // (and last in each, the pilot's word to Twinsen on foot, once the fare is what the taxi costs: CelebrationPilotFare, FrancosPilotFare)
    internal const int CelebrationCabAsk = 4, CelebrationCabShort = 5, CelebrationPilotFare = 6, FrancosTaxiLift = 4, FrancosPilotFare = 5;
    internal static readonly string[][] CelebrationTaxiLines =
    {
        new[]
        {
            "The Francos, you and your car? A hundred zlitos for the big taxi, champ.",
            "Chez les knartas, toi et ta voiture ? Cent zlitos pour le grand taxi, champion.",
            "Zu den Bifiden, du und dein Auto? Hundert Zlitos für das große Taxi, Champion.",
            "¿A los purlones, tú y tu coche? Cien zlitos por el taxi grande, campeón.",
            "Dai Knartas, tu e la tua macchina? Cento zlitos per il taxi grande, campione.",
            "Para os knartas, tu e o teu carro? Cem zlitos pelo táxi grande, campeão.",
        },
        new[] { "Pay 100 zlitos", "Payer 100 zlitos", "100 Zlitos bezahlen", "Pagar 100 zlitos", "Pagare 100 zlitos", "Pagar 100 zlitos" },
        new[] { "Not now", "Pas maintenant", "Jetzt nicht", "Ahora no", "Non ora", "Agora não" },
        new[]
        {
            "A hundred zlitos, champ, and you haven't got them. The little cab at the dock is five -- just you, no car.",
            "Cent zlitos, champion, et tu ne les as pas. Le petit taxi du quai, c'est cinq -- toi seul, sans la voiture.",
            "Hundert Zlitos, Champion, und die hast du nicht. Das kleine Taxi am Kai kostet fünf -- nur du, ohne Auto.",
            "Cien zlitos, campeón, y no los tienes. El taxi pequeño del muelle cuesta cinco: tú solo, sin el coche.",
            "Cento zlitos, campione, e non li hai. Il taxi piccolo al molo costa cinque: tu da solo, senza la macchina.",
            "Cem zlitos, campeão, e não os tens. O táxi pequeno do cais custa cinco -- só tu, sem o carro.",
        },
        // (the harbour taxi's driver at the dock, once the free crossing is flown: his cab on foot, and where the car's way is)
        new[]
        {
            "Back to the Francos? Five zlitos in my cab, just you. With your car it's the big taxi off the north shore: a hundred zlitos.",
            "Retour chez les knartas ? Cinq zlitos dans mon taxi, toi seul. Avec ta voiture, c'est le grand taxi au large de la rive nord : cent zlitos.",
            "Zurück zu den Bifiden? Fünf Zlitos in meinem Taxi, nur du. Mit deinem Auto ist es das große Taxi vor dem Nordufer: hundert Zlitos.",
            "¿De vuelta a los purlones? Cinco zlitos en mi taxi, tú solo. Con tu coche, es el taxi grande frente a la orilla norte: cien zlitos.",
            "Di nuovo dai Knartas? Cinque zlitos nel mio taxi, tu da solo. Con la macchina c'è il taxi grande al largo della riva nord: cento zlitos.",
            "De volta aos knartas? Cinco zlitos no meu táxi, só tu. Com o carro, é o táxi grande ao largo da margem norte: cem zlitos.",
        },
        // (... and to a passenger who hasn't the five: the coin over the temple's altar, TempleCoin)
        new[]
        {
            "Short of the fare, champ? Folk leave their offerings in the Dark Monk's temple. He's never spent a single one.",
            "Pas assez pour la course, champion ? Les gens laissent leurs offrandes dans le temple du Moine Noir. Il n'en a jamais dépensé une seule.",
            "Reicht es nicht für die Fahrt, Champion? Die Leute lassen ihre Opfergaben im Tempel des Dunklen Mönchs. Er hat noch keine einzige davon ausgegeben.",
            "¿No te llega para el viaje, campeón? La gente deja sus ofrendas en el templo del Monje Oscuro. Él no se ha gastado ni una.",
            "Non ti bastano per la corsa, campione? La gente lascia le offerte nel tempio del Monaco Nero. Lui non ne ha mai spesa una.",
            "Não chega para a viagem, campeão? As pessoas deixam as oferendas no templo do Monge Negro. Ele nunca gastou nem uma.",
        },
        // (the giant taxi's pilot, to Twinsen on foot)
        new[]
        {
            "The Francos, a hundred zlitos for you and your car. Drive her aboard whenever you like, champ. On foot, the little cab at the dock is five.",
            "Les knartas, cent zlitos pour toi et ta voiture. Monte à bord avec elle quand tu veux, champion. À pied, le petit taxi du quai, c'est cinq.",
            "Zu den Bifiden, hundert Zlitos für dich und dein Auto. Fahr an Bord, wann du willst, Champion. Zu Fuß kostet das kleine Taxi am Kai fünf.",
            "A los purlones, cien zlitos por ti y tu coche. Sube a bordo con él cuando quieras, campeón. A pie, el taxi pequeño del muelle cuesta cinco.",
            "Dai Knartas, cento zlitos per te e la tua macchina. Sali a bordo quando vuoi, campione. A piedi, il taxi piccolo al molo costa cinque.",
            "Para os knartas, cem zlitos por ti e pelo teu carro. Entra a bordo com ele quando quiseres, campeão. A pé, o táxi pequeno do cais custa cinco.",
        },
    };
    internal static readonly string[][] FrancosTaxiLines =
    {
        new[]
        {
            "Celebration Island, you and your car? A hundred zlitos for the big taxi, champ.",
            "L'île de la Célébration, toi et ta voiture ? Cent zlitos pour le grand taxi, champion.",
            "Zur Insel der Feierlichkeiten, du und dein Auto? Hundert Zlitos für das große Taxi, Champion.",
            "¿A la isla de la Celebración, tú y tu coche? Cien zlitos por el taxi grande, campeón.",
            "All'isola della Celebrazione, tu e la tua macchina? Cento zlitos per il taxi grande, campione.",
            "Para a Ilha da Celebração, tu e o teu carro? Cem zlitos pelo táxi grande, campeão.",
        },
        new[] { "Pay 100 zlitos", "Payer 100 zlitos", "100 Zlitos bezahlen", "Pagar 100 zlitos", "Pagare 100 zlitos", "Pagar 100 zlitos" },
        new[] { "Not now", "Pas maintenant", "Jetzt nicht", "Ahora no", "Non ora", "Agora não" },
        new[]
        {
            "A hundred zlitos, champ, and you haven't got them. The little cabs in the village are five -- just you, no car.",
            "Cent zlitos, champion, et tu ne les as pas. Les petits taxis du village, c'est cinq -- toi seul, sans la voiture.",
            "Hundert Zlitos, Champion, und die hast du nicht. Die kleinen Taxis im Dorf kosten fünf -- nur du, ohne Auto.",
            "Cien zlitos, campeón, y no los tienes. Los taxis pequeños del pueblo cuestan cinco: tú solo, sin el coche.",
            "Cento zlitos, campione, e non li hai. I taxi piccoli del villaggio costano cinque: tu da solo, senza la macchina.",
            "Cem zlitos, campeão, e não os tens. Os táxis pequenos da aldeia custam cinco -- só tu, sem o carro.",
        },
        new[]
        {
            "The ramps fold up, the balloon swells, and the giant taxi lifts you and your car off the Island of the Francos, bound for Celebration Island.",
            "Les rampes se replient, le ballon se gonfle, et le taxi géant t'emporte, toi et ta voiture, loin de l'île des knartas, en route pour l'île de la Célébration.",
            "Die Rampen klappen hoch, der Ballon bläht sich auf, und das Riesentaxi hebt dich samt Auto von der Insel der Bifiden -- Kurs auf die Insel der Feierlichkeiten.",
            "Las rampas se pliegan, el globo se hincha, y el taxi gigante os eleva a ti y a tu coche lejos de la isla de los purlones, rumbo a la isla de la Celebración.",
            "Le rampe si ripiegano, il pallone si gonfia, e il taxi gigante solleva te e la tua macchina dall'isola dei Knartas, diretto all'isola della Celebrazione.",
            "As rampas recolhem-se, o balão enche-se, e o táxi gigante leva-te a ti e ao teu carro da ilha dos knartas, rumo à Ilha da Celebração.",
        },
        // (the pilot, to Twinsen on foot)
        new[]
        {
            "Celebration Island, a hundred zlitos for you and your car. Drive her aboard whenever you like, champ. On foot, the little cabs in the village are five.",
            "L'île de la Célébration, cent zlitos pour toi et ta voiture. Monte à bord avec elle quand tu veux, champion. À pied, les petits taxis du village, c'est cinq.",
            "Zur Insel der Feierlichkeiten, hundert Zlitos für dich und dein Auto. Fahr an Bord, wann du willst, Champion. Zu Fuß kosten die kleinen Taxis im Dorf fünf.",
            "A la isla de la Celebración, cien zlitos por ti y tu coche. Sube a bordo con él cuando quieras, campeón. A pie, los taxis pequeños del pueblo cuestan cinco.",
            "All'isola della Celebrazione, cento zlitos per te e la tua macchina. Sali a bordo quando vuoi, campione. A piedi, i taxi piccoli del villaggio costano cinque.",
            "Para a Ilha da Celebração, cem zlitos por ti e pelo teu carro. Entra a bordo com ele quando quiseres, campeão. A pé, os táxis pequenos da aldeia custam cinco.",
        },
    };

    // An island's taxi lines: put at the end of its texts the first time, found by their words after that (Celebration Island's are
    // asked for twice: by the dock's driver, put in first, and by the giant taxi); the first's id, -1: none
    internal static int TaxiLinesAt(string gameDirectory, int island, string[][] lines, List<string> log, string name)
    {
        var first = AddIslandTexts(gameDirectory, island, lines, log, name);
        return first >= 0 ? first : TextIdOf(gameDirectory, 3 + island, lines[0][0]);
    }
    internal static int CelebrationTaxiLinesAt(string gameDirectory, List<string> log) =>
        TaxiLinesAt(gameDirectory, CelebrationTexts - 3, CelebrationTaxiLines, log, "Celebration Island's taxis");
    internal static int FrancosTaxiLinesAt(string gameDirectory, List<string> log) =>
        TaxiLinesAt(gameDirectory, RaceTrackIsland.Knartas.IslandByte, FrancosTaxiLines, log, "the Francos' giant taxi");

    // The pilot at the mooring, once the car is aboard and still (its helper's comportement_2, `index` the taxi): from chapter 7 on, the
    // fare asked once each time the car is on the deck (`fare`: the first of the island's TaxiFareLines; -1: no fare, no paid crossing) --
    // paid, or free where `free` holds (set then by `freed`), the ramps up and the lift-off told (`liftLine`), comportement_3 next
    private static string TaxiDeparture(int index, int liftLine, int fare, string free = "", string freed = "")
    {
        if (liftLine < 0 || (fare < 0 && free.Length == 0)) return "";
        var lift = $"set_var_game({TaxiHold}, 1);\ncinema_mode(1);\nmessage({liftLine});\nset_var_cube({TaxiWait}, 0);\nset_comportement(comportement_3);\n";
        // (the car held while he's asked: in his car Twinsen is racing, and a line said to him then is left out unless a car ferry holds
        // the car -- RACEMOD.CPP RaceMod_Hush; let go again if he doesn't pay)
        var paid = fare < 0 ? "" : $@"set_var_game({TaxiHold}, 1);
add_choice({fare + (int)TaxiFareLine.Pay});
add_choice({fare + (int)TaxiFareLine.NotNow});
ask_choice_obj({index}, {fare + (int)TaxiFareLine.Ask});
if ({fare + (int)TaxiFareLine.Pay} == choice())
{{
if ({TaxiFare} > nb_gold_pieces())
{{
message_obj({index}, {fare + (int)TaxiFareLine.Short});
set_var_game({TaxiHold}, 0);
}}
else
{{
give_gold_pieces({TaxiFare});
{lift}}}
}}
else
{{
set_var_game({TaxiHold}, 0);
}}
";
        var ask = free.Length == 0 ? paid : $"if ({free})\n{{\n{freed}\n{lift}}}\n" + (paid.Length == 0 ? "" : $"else\n{{\n{paid}}}\n");
        return $@"
if (0 == var_game({TaxiAboard}))
{{
set_var_cube({TaxiAsked}, 0);
}}
else if (0 == var_cube({TaxiAsked}) && 7 <= chapter())
{{
set_var_cube({TaxiAsked}, 1);
{ask}}}
";
    }

    private static SceneActorModel GiantTaxiActor((int X, int Y, int Z, int Beta) at)
    {
        var a = FerryActor(Citadel.CitadelProps.GiantTaxi, at.X, at.Y, at.Z, at.Beta);
        // (a carrier, its track's goto_point_3d its glide: GERETRAK.CPP)
        a.Flags |= RaceTrackScenes.CarrierFlag;
        return a;
    }

    // Otringal's harbour: the taxi at its mooring till chapter 5 is over, and the lift-off once the Cup's winner's car is aboard (`liftLine`:
    // the narration). Returns the scene's edit.
    // `pilot` at its helm (TaxiPilot), saying `waits` until the Cup is won and `board` to its winner.
    private static Func<SceneModel, Action<SceneScripts>> OtringalGiantTaxi(int liftLine, SceneActorModel? pilot, int waits, int board) => model =>
    {
        var m = OtringalMooring;
        var taxi = GiantTaxiActor(m);
        var up = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y + TaxiLiftUp, m.Z));
        var away = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X - TaxiAwayWest, m.Y + TaxiLiftUp + TaxiAwayUp, m.Z - TaxiAwayNorth));
        var index = model.Actors.Count;
        var addTaxi = IslandBeatsA.Add(model, taxi, @"void comportement_0()
{
    if (6 > chapter())
    {
        set_comportement(comportement_1);
    }
    else
    {
        suicide();
    }
}

void comportement_1()
{
}
");
        var (_, addPilot) = PutPilot(model, pilot, m, index, "6 > chapter()", $@"            if (5 == chapter() && {FeeWon} <= var_game({QFee}))
            {{
                {Says(board)}
            }}
            else
            {{
                {Says(waits)}
            }}");
        var helper = RaceTrackScenes.InvisibleHelper(m.X, m.Y, m.Z);
        var addHelper = IslandBeatsA.Add(model, helper, $@"void comportement_0()
{{
    if (5 == chapter() && {FeeTold} <= var_game({QFee}) && {FeeDone} > var_game({QFee}))
    {{
        set_comportement(comportement_1);
    }}
}}

// (the Cup's winner: his car aboard and still -- the ramps up, the lift-off)
void comportement_1()
{{
    if (1 == var_game({TaxiAboard}))
    {{
        set_var_game({TaxiHold}, 1);
        cinema_mode(1);
        message({liftLine});
        set_var_cube({TaxiWait}, 0);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    add_var_cube({TaxiWait}, 1);
    if ({TaxiRampFrames} < var_cube({TaxiWait}))
    {{
        set_track_obj({index}, label_1);
        set_comportement(comportement_3);
    }}
}}

// (up and away: the fare the Cup's, and on to Celebration Island in his car on its deck)
void comportement_3()
{{
    camera_center(0);
    if (2 == l_track_obj({index}))
    {{
        set_var_game({QFee}, {FeeDone});
        inc_chapter();
        set_var_game({TaxiInCar}, 1);
        change_cube({CelebrationTaxiScene});
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
}}
");
        return scripts =>
        {
            addTaxi(scripts);
            addPilot(scripts);
            scripts.SetText(index, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(1);\nspeed({TaxiLiftSpeed});\ngoto_point_3d({up});\nspeed({TaxiAwaySpeed});\ngoto_point_3d({away});\nlabel(2);\nstop();\n");
            addHelper(scripts);
        };
    };

    // Celebration Island: the taxi at its mooring from chapter 6 on; coming in with the car on its deck (the in-car variable 1, as the
    // scene starts), down from over the island onto it, the car let go once it's there. From chapter 7, with `liftLine` (the narration; -1:
    // none, no Francos in the folder), the lift-off: the car aboard and still -- the first time in chapter 7 Lyra's paid (TaxiLyraPaid),
    // after that the fare asked (`fare`: TaxiFareLines' first; -1: none) -- the ramps up, up and back east the way it came in, and the door
    // into the Francos' start switched on there (CelebrationTaxiDoor) -- in his car on its deck.
    // `pilot` at its helm: Lyra's booked him (`waits`, chapter 6), she's paid (`board`, chapter 7), then what the crossing costs.
    private static Func<SceneModel, Action<SceneScripts>> CelebrationGiantTaxi(int liftLine, int fare, SceneActorModel? pilot, int waits, int board) => model =>
    {
        var m = CelebrationMooring;
        var taxi = GiantTaxiActor(m);
        var high = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X + TaxiArriveFrom, m.Y + TaxiArriveHigh, m.Z));
        var over = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y + TaxiArriveHigh, m.Z));
        var berth = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y, m.Z));
        var index = model.Actors.Count;
        // (the taxi's actor, then the pilot's: his number the next)
        var says = pilot is null ? index : index + 1;
        var departure = TaxiDeparture(says, liftLine, fare, $"7 == chapter() && 0 == var_game({TaxiLyraPaid})", $"set_var_game({TaxiLyraPaid}, 1);");
        var addTaxi = IslandBeatsA.Add(model, taxi, @"void comportement_0()
{
    if (6 <= chapter())
    {
        set_comportement(comportement_1);
    }
    else
    {
        suicide();
    }
}

void comportement_1()
{
}
");
        var (_, addPilot) = PutPilot(model, pilot, m, index, "6 <= chapter()", $@"            if (6 == chapter())
            {{
                {Says(waits)}
            }}
            else if (7 == chapter() && 0 == var_game({TaxiLyraPaid}))
            {{
                {Says(board)}
            }}
            else
            {{
                {Says(fare < 0 ? -1 : fare + CelebrationPilotFare)}
            }}");
        var helper = RaceTrackScenes.InvisibleHelper(m.X, 0, m.Z + 2500);
        var addHelper = IslandBeatsA.Add(model, helper, $@"void comportement_0()
{{
    if (1 == var_game({TaxiInCar}) && 6 <= chapter())
    {{
        cinema_mode(1);
        set_var_cube({TaxiAsked}, 1);
        set_track_obj({index}, label_1);
        set_comportement(comportement_1);
    }}
    else
    {{
        set_comportement(comportement_2);
    }}
}}

// (moored: the car let go, the ramp let down -- the engine's, docked)
void comportement_1()
{{
    camera_center(0);
    if (2 == l_track_obj({index}))
    {{
        set_var_game({TaxiHold}, 0);
        cinema_mode(0);
        set_comportement(comportement_2);
    }}
}}

// (from chapter 7: the car aboard and still -- the fare, or Lyra's the first time; the ramps up, the lift-off)
void comportement_2()
{{{departure}}}

void comportement_3()
{{
    add_var_cube({TaxiWait}, 1);
    if ({TaxiRampFrames} < var_cube({TaxiWait}))
    {{
        set_track_obj({index}, label_3);
        set_comportement(comportement_4);
    }}
}}

// (up and away east: on to the Francos in his car on its deck, through the door round it there)
void comportement_4()
{{
    camera_center(0);
    if (4 == l_track_obj({index}))
    {{
        set_var_game({TaxiInCar}, 1);
        set_change_cube({ShipSwitch}, 1);
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
}}
");
        return scripts =>
        {
            addTaxi(scripts);
            addPilot(scripts);
            scripts.SetText(index, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(1);\npos_point({high});\nspeed({TaxiAwaySpeed});\ngoto_point_3d({over});\nspeed({TaxiDescendSpeed});\ngoto_point_3d({berth});\nlabel(2);\nstop();\n\n" +
                $"label(3);\nspeed({TaxiLiftSpeed});\ngoto_point_3d({over});\nspeed({TaxiAwaySpeed});\ngoto_point_3d({high});\nlabel(4);\nstop();\n");
            addHelper(scripts);
        };
    };

    // The Island of the Francos' start (scene 257): the taxi at its mooring from chapter 7 on; coming in with the car on its deck (the
    // in-car variable 1, as the scene starts: through Celebration Island's door), from the east down onto it, the car let go once there.
    // With `fare` (the island's TaxiFareLines' first, FrancosTaxiLift after them; -1: none) the way back: the car aboard and still, the
    // fare paid, the ramps up, up and back east the way it came in, and on to Celebration Island in his car on its deck.
    // `pilot` at its helm: what the crossing costs.
    private static Func<SceneModel, Action<SceneScripts>> FrancosGiantTaxi(int fare, SceneActorModel? pilot) => model =>
    {
        var m = FrancosMooring;
        var taxi = GiantTaxiActor(m);
        var high = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X + TaxiArriveFrom, m.Y + TaxiArriveHigh, m.Z));
        var over = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y + TaxiArriveHigh, m.Z));
        var berth = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y, m.Z));
        var index = model.Actors.Count;
        var says = pilot is null ? index : index + 1;
        var departure = fare < 0 ? "" : TaxiDeparture(says, fare + FrancosTaxiLift, fare);
        var addTaxi = IslandBeatsA.Add(model, taxi, @"void comportement_0()
{
    if (7 <= chapter())
    {
        set_comportement(comportement_1);
    }
    else
    {
        suicide();
    }
}

void comportement_1()
{
}
");
        var (_, addPilot) = PutPilot(model, pilot, m, index, "7 <= chapter()", $"            {Says(fare < 0 ? -1 : fare + FrancosPilotFare)}");
        var helper = RaceTrackScenes.InvisibleHelper(m.X, 0, m.Z);
        var addHelper = IslandBeatsA.Add(model, helper, $@"void comportement_0()
{{
    if (1 == var_game({TaxiInCar}) && 7 <= chapter())
    {{
        cinema_mode(1);
        set_var_cube({TaxiAsked}, 1);
        set_track_obj({index}, label_1);
        set_comportement(comportement_1);
    }}
    else
    {{
        set_comportement(comportement_2);
    }}
}}

// (moored: the car let go, the ramp let down -- the engine's, docked)
void comportement_1()
{{
    camera_center(0);
    if (2 == l_track_obj({index}))
    {{
        set_var_game({TaxiHold}, 0);
        cinema_mode(0);
        set_comportement(comportement_2);
    }}
}}

// (the car aboard and still: the fare; the ramps up, the lift-off)
void comportement_2()
{{{departure}}}

void comportement_3()
{{
    add_var_cube({TaxiWait}, 1);
    if ({TaxiRampFrames} < var_cube({TaxiWait}))
    {{
        set_track_obj({index}, label_3);
        set_comportement(comportement_4);
    }}
}}

// (up and away east: on to Celebration Island in his car on its deck)
void comportement_4()
{{
    camera_center(0);
    if (4 == l_track_obj({index}))
    {{
        set_var_game({TaxiInCar}, 1);
        change_cube({CelebrationTaxiScene});
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
}}
");
        return scripts =>
        {
            addTaxi(scripts);
            addPilot(scripts);
            scripts.SetText(index, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(1);\npos_point({high});\nspeed({TaxiAwaySpeed});\ngoto_point_3d({over});\nspeed({TaxiDescendSpeed});\ngoto_point_3d({berth});\nlabel(2);\nstop();\n\n" +
                $"label(3);\nspeed({TaxiLiftSpeed});\ngoto_point_3d({over});\nspeed({TaxiAwaySpeed});\ngoto_point_3d({high});\nlabel(4);\nstop();\n");
            addHelper(scripts);
        };
    };
}
