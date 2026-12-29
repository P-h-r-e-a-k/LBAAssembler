using System.IO;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The race mod's new story on Citadel Island (the user, 2026-11-03: "Let's take one island at a time and implement our new game story.
// Let's do both Citadel island files together"), as docs/LBRA_WALKTHROUGH.md tells chapters 1 and 2 (the build notes:
// docs/LBRA_STORY_SCRIPT.md). It goes on from the storm plot RaceTrackStory.Apply builds -- Zoe's opening, the Wizard, Raph and Mr. Paul at
// the storm track, Raph's time, the lighthouse, the town circuit -- and adds:
//   Chapter 1, the storm (CITADEL.ILE; chapter() 1 all chapter long):
//     - the driving gloves stolen from Twinsen's car, left on its seat under the carport (Zoe's opening; Q_THIEF 1). Tim the waiter on the Tavern's old doorstep (the
//       Tavern is gone from the storm's island file) saw the thief run to the harbour with them and a customer's umbrella (Q_THIEF 2);
//       Flick the marshal by her plinth says so too. The thief, the game's umbrella thief copied (scene 48's actor 6), waits on the
//       harbour's quay, below its warehouses (scene 43): "Can't catch me!", and he runs to a sewer hatch on the quay and down (Q_THIEF 3). The hatch is a
//       door of its own into the game's sewers (scene 17), which Twinsen comes into at the foot of the lift from the storm track's start
//       line, as from that lift. The sewers' painter has seen him go through to the far tunnel; the far tunnel's door (into scene 18, a
//       key's in the game) is open for the chase, and in that last room the thief is trapped (Q_THIEF 4). Action beside him: the gloves
//       (item 7), and he drops the umbrella (item 20) as he climbs out, up a ladder that brings Twinsen out on the quay (Q_THIEF 5). The
//       umbrella back to Tim: ten kashes (Q_THIEF 6). (The sewers are the 1996 demo's where the build put
//       them in, Demo96Rooms.Sewers: the hatch lands where the demo starts Twinsen, the thief cornered beside its far halls' lift.)
//     - the museum's blueprints (Q_BLUEPRINT 1, in a display case in scene 15) and the neighbour's design sheet (Q_SHEET 1, scene 9): seen now,
//       copied in chapter 2.
//     - the mayor has banned drink while the island has a race track, and the Tavern's regulars drink in secret in the Back Room, the
//       Tralu's caves' second hall (scene 19, made bigger: Citadel/TraluBarRoom): Tim and the mushroom man by the Wizard's tent say only
//       that nobody has seen Luc; Luc keeps the bar, Pat and Fab drum, the drunk rabbibunny and the visitor from the Tavern sit at the
//       massive table, and Tim serves there once his umbrella is back; Luc tells of the back gate's hidden key, and the Tralu grumbles in
//       his own hall next door (Citadel/RaceTrackStory.TraluTavern.cs, RaceTrackStory.TraluCaves.cs).
//     - the spell at the lighthouse no longer moves the game on to chapter 2 (the game's own script set chapter() there): the Wizard says
//       the sun comes in the morning, Raph goes to bed, Zoe saw lights over the clouds, and Twinsen is tired (DayVar Tired, everyone's
//       tired line; Tim's line of the lights). His bed -- in the house at night, since 2026-11-07 (RaceTrackStory.Evening.cs) -- the night
//       (DayVar Night, scene 0 started again in the dark).
//   Chapter 2, the town circuit (CITABAU.ILE: chapter() 2 from the morning on):
//     - the morning: Twinsen asleep in his bed, Zoe wakes him, the aliens have landed; inc_chapter, var 70 (the landing done: the game's
//       landing cutscene never runs), DayVar Rested. Out of the door is the fine weather's island.
//     - the Esmers' landing speech (RaceTrackStory.Apply step 5), three islanders round them, Tim in the Tavern (the
//       umbrella on its hook, or not). If Twinsen goes home first, Zoe's word at the door (Q_LUCCAR 1).
//     - Luc in the yard by the carport, his barrel car's back wheel lost (Q_LUCCAR 2); Bob at the harbour scrap, the wheel in it (3); Zoe
//       fits it and gives the portable radio (item 26; Q_LUCCAR 4, which the town circuit's gate waits for: gate=214 4, RaceCarEngineFile).
//     - at the town circuit's start line the Esmer herald gives the magic slate (item 28), Flick and Mr. Paul want six cars on the grid.
//       Mr. Paul takes the entry, 20 kashes (ENTRY_PAID 259 1, the start line's other gate: gate=259 1).
//     - the slate's hidden pages: the blueprints copied onto it (Q_BLUEPRINT 2), the pharmacy's gallic acid for 50 kashes (item 17), the
//       neighbour's sheet brought out with it (Q_SHEET 2). The pages themselves -- their pictures, memo_ardoise -- are for later.
//     - Mr. Paul's prize (Apply step 6) is the Cup's purse and the island winner's trophy (the Desert race's entry; the racing licence is
//       the Desert race's prize since 2026-11-17); the ferry office sells the ticket once the race is won
//       (2026-11-16: bought, not won), and Mrs. Brune there lets Zoe aboard as crew.
// The game's own lines that the story's people still say are IslandRetell's (it runs after this and repoints every one of the game's text
// ids); the lines here are the story's new ones, texts after RaceTrackStory's own at the end of Citadel's file.
internal static partial class RaceTrackStory
{
    // The story's quest variables (docs/LBRA_STORY_PLAN.md 3.1: 212-229 and 231-239 are no script's and not the engine's).
    // Q_THIEF: 1 Zoe has told, 2 Tim has told, 3 the thief down the hatch, 4 cornered in the sewers, 5 the gloves back (and the umbrella
    // found), 6 the umbrella given back to Tim
    public const int QThief = 213, ThiefTold = 1, TimTold = 2, ThiefDown = 3, ThiefCornered = 4, GlovesBack = 5, UmbrellaBack = 6;
    // Q_GLOVES (chapter 1, the user, 2026-11-30: "remove the references to Twinsen's driving gloves until he realises he needs them"):
    // 1 told he needs driving gloves to drive a lap -- Raph's deal, Mr. Paul, Flick, the start line's gate driven up to without them; 2 he
    // knows they're gone -- Zoe's "you probably left them in your car again", the empty car at the carport, Tim's fellow with the gloves
    // (Q_THIEF 1 at least: the thief on the quay); 3 the gloves back. The game's people's questions and answers of the thief -- the game's
    // own about Raph the lighthouse keeper, on var 51 1 -- are on 2 (ThiefHunt); nothing of the gloves before 1
    public const int QGloves = 334, GlovesNeeded = 1, GlovesGone = 2, GlovesFound = 3;
    // STORM_STEP: the storm's one line of steps, each a single value (the user, 2026-12-11: "The story line is Twinsen needs to stop the
    // rain, so Twinsen needs to find the weather wizard, twinsen speaks to the weather wizard who needs Raph to unlock the light house for
    // the weather wizard to stop the rain, Twinsen speaks to Raph, Raph tells Twinsen he'll only come if Twinsen beats his time. Twinsen gets
    // told he needs racing gloves, then Twinsen tries to find his racing gloves"; and "why not have a single byte that we increment 0 =
    // looking for weather wizard, 1 = talk to raph, 2 = need gloves...."): 0 find the Weather Wizard, 1 find Raph (the Wizard's word), 2
    // find his gloves (Raph's deal: beat his time, gloves on), 3 beat Raph's time (the gloves back), 4 to the lighthouse (Raph beaten and
    // off there), 5 to bed (the spell cast). Twinsen's opening lines go by it (RaceTrackStory.Openers), the game's people's round of
    // questions of the thief (ThiefHunt: the game's unstructured IF's take a single comparison), the thief on the quay. Set only forward
    // (StormStepTo), beside the variables of each step's own.
    public const int StormStep = 347, StepWizard = 0, StepRaph = 1, StepGloves = 2, StepBeat = 3, StepLighthouse = 4, StepBed = 5;
    internal static string StormStepTo(int step) => $"if ({step} > var_game({StormStep}))\n{{\nset_var_game({StormStep}, {step});\n}}\n";
    // Q_LUCCAR: 1 Zoe's word at the door read (no longer said, 2026-11-09), 2 Luc has told, 3 the tyre traded for after he told, 4 the wheel fitted (the town circuit's
    // gate)
    public const int QLucCar = 214, LucWord = 1, LucTold = 2, WheelFound = 3, WheelFitted = 4;
    // ENTRY_PAID (chapter 2): 1 once Twinsen has paid Mr. Paul the town circuit's entry, EntryFee kashes -- the start line's gate
    // (RaceCarEngineFile) till then. The user, 2026-11-16: "Let's force Twinsen to have to have paid Mr. Paul the entry fee before he may
    // enter the race". A wide variable (the game's 0-255 are all taken: RaceTrackStory.Eggs.cs).
    public const int EntryPaid = 259, EntryFee = 20;
    // QBait (chapter 2): 1 a tin of fishing bait bought at Mr. Bazoo's, 2 traded to Bob at the harbour for his old tyre (whenever: before
    // Luc has told too). A game variable no script of the game's uses and the engine doesn't (RaceTrackStory.Eggs.cs: kept spare), as the
    // inventory has no slot to spare for the bait (its forty are the game's own, the story's items the game's retexted).
    public const int QBait = 118, BaitHeld = 1, BaitTraded = 2;
    // DREAM_CAUGHT (1: Twinsen caught FunFrock in the dream -- Polar Island's to set), Q_BLUEPRINT (1 seen, 2 copied onto the slate),
    // Q_SHEET (1 the neighbour has told, 2 brought out with the gallic acid), and the Esmers' landing speech heard (1)
    public const int DreamCaught = 229, QBlueprint = 231, QSheet = 232, EsmersSpoke = 233;
    // DayVar's night: Twinsen asleep in his bed, the morning to come (Tired before it, Rested after)
    public const int Night = 3;
    // the items: the customer's umbrella, the gallic acid, the portable radio, the magic slate; the purse (kashes) and Tim's reward
    private const int Umbrella = 20, GallicAcid = 17, Radio = 26, Slate = 28, Purse = 50, TimReward = 10, GallicPrice = 50;
    // the holomap's places: the harbour's (scene 43's record: the thief, the scrap's wheel)
    private const int HarbourPos = 43;
    // the scenes: Twinsen's house, the Tavern, the ferry office, the neighbour, the museum, the sewers and their far room, the pharmacy, the
    // harbour, the lighthouse, the umbrella thief's (scene 48)
    private const int TavernScene = 3, FerryOffice = 8, Neighbour = 9, Museum = 15, Sewers = 17, FarSewer = 18, Pharmacy = 22, Harbour = 43,
                      UmbrellaScene = 48;
    // the game's people copied: the Tavern's drunk rabbibunny, Luc and Tim (scene 3's actors 4, 5, 6), the umbrella thief (48's 6); the
    // landing crowd's quetch, grobo and Bob (scene 42's by their entities)
    private const int TavernRabbibunny = 4, TavernLuc = 5, TavernTim = 6, UmbrellaThief = 6, CrowdQuetch = 39, CrowdGrobo = 33, Felix = 2;
    // their animations: the thief's run (scene 48's own track)
    private const int ThiefRun = 129;
    // the people of the lighthouse's spell (scene 46): the Weather Wizard and Raph (6 is his fiancee: she said his line until 2026-11-07)
    private const int LighthouseWizard = 4, LighthouseKeeper = 5, LighthouseFiancee = 6;
    // Twinsen's bed in scene 0 (PolarDream's places: on the mattress, out of it, Zoe's step aside) and his animations there (asleep,
    // sitting up, getting out of bed: scene 101's)
    private static readonly (int X, int Y, int Z) BedSpot = (5900, 3072, 2000), OutOfBed = Citadel.HouseDuvet.OutOfBed, ZoeAside = (2894, 2048, 1902);
    private const int Asleep = 56, SitUp = 57, GetUp = 58;
    // the sewers: where the lift from the storm track's start line (scene 42's door into scene 17) brings Twinsen in -- the lift's top,
    // whose zone the scene's own script lowers him from; the far room's dead end (scene 18), the thief there; a scene's change-cube zones
    // switched on and off by number (their Info4: set_change_cube)
    private static readonly (int X, int Y, int Z) SewerLiftTop = (24576, 3072, 8192), DeadEnd = (1350, 512, 2300);
    // (the 1996 demo's sewers, Demo96Rooms.Sewers: the painter's place and actor, where the demo starts Twinsen in them (the hatch lands
    // there: on the cellar lift's platform the demo's lift ride started, and he fell and drowned), the
    // corner by the barrels beside the far halls' lift)
    // (the hatch a cell in front of the quay's railing: behind it, by the water, Twinsen couldn't come to it -- 2026-11-04)
    private static readonly (int X, int Z) DemoPainter = (17664, 15664);
    // (DemoSewerArrival: the sewers' lift's plate's top, where the quay's lift lands Twinsen -- the plate ON the walkway's floor (1,536), its
    // thickness over it: in the floor, the floor taken out under it, it left a hole as it rose -- the user, 2026-11-17)
    private static readonly (int X, int Y, int Z) DemoSewerArrival = (20480, 1536 + Citadel.CitadelProps.LiftTop, 15360), DemoDeadEnd = (12800, 3072, 2300);
    private const int DemoPainterActor = 7;
    private const int HatchSwitch = 213, LadderSwitch = 214;
    // the sewers' lift back up to the quay (the user, 2026-11-16: "There's currently no elevator in the sewers for Twinsen to go back up
    // again"): its door's switch, how far it rises -- under 1,500, distance()'s height for its helper's off-the-plate test -- its zone
    private const int SewerLiftSwitch = 219, SewerLiftRise = 1200, SewerLiftZone = 70;
    // (the quay's lift into the sewers: its plate's half width, how far it sinks, its scenario zone, the helper's settling count (a cell
    // variable of scene 43's), its sounds and speed -- the Stella Entities lift's)
    // (OffQuayLift: from the plate's middle, Twinsen not on it -- its corner is 724 off -- the controls his again: the user, 2026-11-16, ran
    // onto it, the lift's NO_MOVE left him running on in his run's animation off it into the sea, and the clover put him back frozen;
    // now anim_obj(0, 0) stops him on it as it takes him)
    private const int OffQuayLift = 900;
    // (the quay lift's scene, for the race file's follow_decor=: its plate's grate, RaceCarEngineFile)
    internal const int QuayLiftScene = Harbour;
    // (LiftDip: down its shaft -- RaceTrackBuilder.ShaftDepth, 1500 -- till Twinsen's head is under the quay, the plate's underside 100
    // over the shaft's floor: 400 left him standing on the ground as the plate sank through it, the user, 2026-11-16, "it sort of just fades
    // through the ground then Twinsen drops afterwards"; ShaftClear: the roads that far from its middle, its walls 2 cells out)
    private const int LiftHalf = 512, LiftDip = 1400, QuayLiftZone = 70, QuaySettle = 40, QuayLiftStart = 506, QuayLiftStop = 510, QuayLiftSpeed = 900;
    private const double ShaftClear = 3;
    // (the hero's track's labels in the harbour's scene putting him on the lift's middle -- the scene's own are 0-5)
    private const int OnLiftMiddle = 40;
    // (QuayLiftSpeed: the game's own lifts' -- every lift track in the game goes at speed(900), Citadel's scenes 12 and 15 too; ours went
    // at 300 -- the user, 2026-11-16, "The elevator speed also seems a little slow. Can we make it the same speed as the retail elevators")
    // the thief seen from afar, once a visit: this near on foot, the camera cuts to him from its zone (ThiefCamera: alpha, beta, distance --
    // from Twinsen's side, the lift behind him) and he turns and calls (the user, 2026-12-21: "improve the thief on Citadel island to make
    // him easier to find" -- small and still at the pier's end, a friend walked about the harbour without seeing him)
    // -- and runs for the lift and rides it down before the view and the controls come back: he waited there for Twinsen to come within five
    // cells, and the shot was from 4200, his head and shoulders (the user, 2026-12-25: "the game zoomed in a lot more than normal, the thief
    // said his line, then the cut scene ended before he ran off, he only ran off once Twinsen moved closer to him"). Aimed between him and
    // the lift, ThiefShotAlong of the way to it, both in it from first to last.
    private const int ThiefSeen = 10000, ThiefCamera = 73;
    private static readonly int[] ThiefShot = { 330, 3300, 8000 };
    private const double ThiefShotAlong = 0.4;
    // (the lift's track's labels that time his run: not on the plate ThiefRunFor seconds after he set off -- someone in his way, the woman
    // who walks the pier -- he is gone all the same, and Twinsen isn't held for good)
    private const int ThiefLate = 6, ThiefRunFor = 12;
    // the thief's run aimed this far past the plate's middle, on along his way: a track's goto_point ends within 500 of its point -- he
    // stops on the plate, not at its edge or short of it
    private const int ThiefOvershoot = 350;
    // the museum's blueprints: under the glass of a display case of the hall's own (the user, 2026-11-04, "in a display case instead of
    // just on the floor"; 2026-11-06, the standard cases, not the tunic's: Citadel/CitadelMuseum, the case and the blueprints in it are
    // the museum's bricks) -- read with Action by it: an unseen helper on the case's top, as the game's own book's case has one (actor 13)
    // (Y: the case's top, layer 7)
    private static readonly (int X, int Y, int Z) BlueprintFile = (Citadel.CitadelMuseum.BlueprintCase.X * 512, 1792, Citadel.CitadelMuseum.BlueprintCase.Z * 512 + 768);
    // ... and the picture of Twinsen with a cup: its plate's helper at the wall's foot under the picture's middle, on the hall's floor (768), behind the
    // sideboard under it: Action within 1300, from in front of the sideboard (Twinsen stops at z 41.1, 936 away) and not from the cases along the
    // west wall (the blueprints' case, 3000 away)
    private static readonly (int X, int Y, int Z) TrophyPlate = ((Citadel.CitadelMuseum.TrophyPicture.X + 1) * 512, 768, (Citadel.CitadelMuseum.TrophyPicture.Z + 1) * 512 + 160);
    // the island's places (cells): the harbour's quay below the warehouses (the thief, the hatch further along it -- a straight run on its
    // paving: from behind the warehouses he ran into their walls), the scrap on the quay, the Tavern's doorstep (outside scene 42's door
    // zone into scene 3; the Tavern's front either side of it is a search zone, see Givers), the yard by the carport (RaceTrackIsland's CarHome)
    // (the lift into the sewers further along it: RaceTrackIsland.Citadel's LiftShafts, its shaft cut by the build)
    private static readonly (double X, double Z) ThiefSpot = (478.0, 605.5), Scrap = (472.0, 604.0), TavernDoor = (546.9, 591.6),
                                                   YardSpot = (547.5, 652.5);
    // the umbrella's hook in the Tavern (scene 3): on the left side of the front door's arch (the door's zone x 6656-7680 through the wall
    // at z 15360-15872), the side the camera sees, at a hand's height; the tin of bait on Mr. Bazoo's counter (scene 14: its front, the
    // grid's cell (6, 8), its top 1792, as the holomap for sale's on its end, actor 8 at (4352, 1792, 3664); stood on it -- dropped onto it
    // from 1950, it fell there a few frames into the scene (the user, 2026-12-20: "The tin of bait in the citadel shop moves when Twinsen
    // enters the shop, it starts in one position and a few frames later it jumps"))
    private static readonly (int X, int Y, int Z) UmbrellaHook = (6656, 1950, 15616), BaitTin = (3328, 1792, 4352);
    private const int Shop = 14, Bazoo = 2, BaitPrice = 2, QuayPaving = 1074;
    // the game's own: Mr. Bazoo scared off by a meca-penguin set loose in his shop (his comportement_5 sets it 1 as he flees, and is gone
    // from then on) -- then the shop's things are free, the game's (its life_point_obj / var_game(45) tests), and the story's bait too (the
    // user, 2026-11-16: "it's possible to scare the shop owner away and steal a meca penguin, however the bait tin still charges us money
    // when the shop owner isn't there, we should be able to steal this for free too")
    private const int ShopkeeperGone = 45;
    // a per-visit flag of a scene's own (var_cube): no script of the game's uses these (42 is Once3, the LBA1 rooms')
    private const int Once1 = 40, Once2 = 41, Once4 = 43;
    // the text file the pharmacist's price is the game's own in (the Desert's: file 5, text 996, "A flask of gallic costs 50 kashes.")
    private const int DesertTexts = 5, DesertGallicPrice = 996;

    // The story's new lines (Citadel Island's texts, after Lines), in TEXT.HQR's languages: English, French, German, Spanish, Italian,
    // Portuguese. GallicPrice's words are the game's own (the Desert's pharmacist's line, copied in every language).
    private enum ChapterLine
    {
        ZoeSmiling, ZoeShouting, ZoeGloves, FlickStorm, TimCarPark, TimThief, ThiefRuns, ThiefCaught, TimUmbrella, TimLights,
        BlueprintFile, BlueprintDream, BloopOldThing, WizardSpell, RaphBed, ZoeLights,
        ZoeMorning, TwinsenComing, EsmerCup, Quetch, Grobo, Rabbibunny, RaphParked, RaphPolish, TimTavern, TimHook, TimNoHook, ZoeDoor,
        LucWheel, ZoeFitIt, BobWheel, WheelSeen, ZoeGoodAsOld, LucRound, ZoeRadio, ZoePitBox, LucToast, HeraldWelcome, HeraldSlate,
        HeraldLeads, FlickTown, PaulSix, ZoeSlate, CopyOnto, BloopCopied, GallicPrice, GallicThere, GallicComeBack, ZoeTwoTracks, ZoeCrew,
        Brune, PharmacyFerry, MushroomWon, DinoFlySun,
        // (the Tavern regulars' secret bar of chapter 1, in the Tralu's caves' second hall: Citadel/RaceTrackStory.TraluTavern.cs)
        TimBan, MushroomLuc, LucBar, RabbibunnyBar, PatBar, FabBar, StrangerBar, TraluNoisy, TraluQuiet, LucKey, TimBar,
        // (the museum's picture of Twinsen with a cup, Action in front of it: Citadel/CitadelMuseum)
        TrophyPicture,
        // (chapter 2's tyre for bait, the bait at Mr. Bazoo's, Luc behind his bar, the umbrella off its hook -- 2026-11-07)
        TyreBait, TyreDeal, BobAfter, BaitPrice, BaitBought, BaitPlenty, LucTyre, TimLucAway, UmbrellaTaken,
        // (Raph's fiancée at the foot of the lighthouse, his time beaten and the storm still on -- 2026-11-08)
        FianceeStorm,
        // (the town circuit's prize: the island winner's trophy, the way into the Desert's race -- since 2026-11-17 the licence is the
        // Desert race's prize, RaceTrackStory.Licence.cs)
        PaulTrophy,
        // (Mr. Paul at the town circuit's start line: the entry, the prize, the main event -- the user, 2026-11-16)
        PaulEntry,
        // (and the entry paid to him before the race: his question, Twinsen's two answers, then on the grid or short -- 2026-11-16)
        PaulAsk, PaulPay, PaulNotNow, PaulPaid, PaulShort, PaulOnGrid,
        // (Zoe in the bedroom the morning the aliens land, talked to once she has woken him: still in his pyjamas, or dressed and his answer
        // -- the user, 2026-11-18, "tried to talk to Zoe neither Twinsen nor Zoe say anything. Characters should always have dialogue")
        ZoeGetDressed, ZoeGoLook, TwinsenOnMyWay,
        // (the museum's door grobo asks for the password; any answer lets Twinsen in, free -- the user, 2026-11-20)
        MuseumPassword, PasswordAntennas, PasswordSanta, PasswordSpoon, MuseumGoAhead, MuseumFunny,
        // (and his own answer to two of them -- the user, 2026-11-24)
        MuseumSantaReply, MuseumFailFunFrock,
        // (the cycle shop in the baggage claim's first room -- RaceTrackStory.CycleShop.cs; its Hoverboard's sale and lines gone 2026-11-28:
        // Baldino has the board now, RaceTrackStory.HairDryer)
        ShopWelcome,
        // (Miss Bloop's word on the security room's door, as long as it is shut: the user, 2026-11-26, "it's not that clear that Twinsen
        // needs to throw his ball through it to unlock the door, let's give Miss. Bloop a line about the door is stuck as some hoodlum
        // threw a ball through it")
        BloopStuckDoor,
        // (Twinsen asks Zoe for his driving gloves once he's been told he needs them -- the user, 2026-11-30)
        TwinsenGlovesZoe,
        // (the town circuit's marshal in every state after the wheel, and its pit lane's drivers in their cars before the race -- the user,
        // 2026-12-01: "the race marshal and the drivers waiting in the pit lane have no dialogue": PitTalk)
        FlickTownEntry, FlickTownReady, FlickTownWon,
        PitRaph, PitPaul, PitTralu, PitThief, PitLuc,
        // (the Cup's rules: no racing outfit, no race -- Flick and the herald; the user, 2026-12-14, "Twinsen was supposed to require his
        // racing outfit to take part in the Citadel 2 race ... this needs adding back in with relevant quest lines and dialogue")
        FlickTownOutfit, HeraldOutfit,
    }
    private static readonly string[][] ChapterLines =
    {
        new[]
        {
            "You were smiling in your sleep. And steering.",
            "Tu souriais en dormant. Et tu tenais un volant.",
            "Du hast im Schlaf gelächelt. Und gelenkt.",
            "Sonreías mientras dormías. Y conducías.",
            "Sorridevi nel sonno. E sterzavi.",
            "Estavas a sorrir a dormir. E a conduzir.",
        },
        new[]
        {
            "You were shouting in your sleep. Something about a big man in a big car.",
            "Tu criais en dormant. Quelque chose à propos d'un grand homme dans une grosse voiture.",
            "Du hast im Schlaf geschrien. Irgendwas von einem großen Mann in einem großen Auto.",
            "Gritabas mientras dormías. Algo sobre un hombre grande en un coche grande.",
            "Gridavi nel sonno. Qualcosa su un uomo grosso in una macchina grossa.",
            "Estavas a gritar a dormir. Qualquer coisa sobre um homem grande num carro grande.",
        },
        // (her answer once he asks for his gloves, told he needs them -- no longer in her opening: the user, 2026-11-30, "If Twinsen asks Zoe
        // about his driving gloves once he realises he needs them then Zoe should tell him that he probably left them in his car again and if
        // they weren't in there then they've been stolen and she warned him that would happen")
        new[]
        {
            "You probably left them in your car again, under the carport. And if they're not in there, then they've been stolen! I warned you that would happen.",
            "Tu les as sûrement encore laissés dans ta voiture, sous l'abri. Et s'ils n'y sont pas, c'est qu'on te les a volés ! Je t'avais prévenu que ça arriverait.",
            "Die hast du bestimmt wieder im Wagen liegen lassen, unterm Carport. Und wenn sie da nicht sind, dann hat sie jemand gestohlen! Ich hab dich ja gewarnt, dass das passiert.",
            "Seguro que te los has vuelto a dejar en el coche, bajo el cobertizo. ¡Y si no están ahí, es que te los han robado! Ya te avisé de que pasaría.",
            "Li avrai di nuovo lasciati in macchina, sotto la tettoia. E se non sono lì, vuol dire che te li hanno rubati! Te l'avevo detto che sarebbe successo.",
            "Deves tê-las deixado outra vez no carro, debaixo do telheiro. E se não estiverem lá, é porque tas roubaram! Eu avisei-te que isso ia acontecer.",
        },
        new[]
        {
            "I'm the School of Magic's assistant, but on race days I'm the marshal. No gloves, no flag, I'm afraid. I saw a fellow with a pair stuffed in his pocket go past where the Tavern used to be.",
            "Je suis l'assistante de l'École de Magie, mais les jours de course, je suis commissaire. Pas de gants, pas de drapeau, désolée. J'ai vu un type passer avec une paire dans la poche, là où était la Taverne.",
            "Ich bin die Assistentin der Zauberschule, aber an Renntagen bin ich die Streckenposten. Keine Handschuhe, keine Flagge, leider. Ich habe einen Kerl mit einem Paar in der Tasche dort vorbeigehen sehen, wo früher die Taverne stand.",
            "Soy la ayudante de la Escuela de Magia, pero los días de carrera soy la comisaria. Sin guantes, no hay bandera, lo siento. Vi pasar a un tipo con un par metido en el bolsillo por donde antes estaba la Taberna.",
            "Sono l'assistente della Scuola di Magia, ma nei giorni di gara faccio da commissaria. Niente guanti, niente bandiera, mi spiace. Ho visto un tizio con un paio in tasca passare dove c'era la Taverna.",
            "Sou a assistente da Escola de Magia, mas nos dias de corrida sou a comissária. Sem luvas, não há bandeira, lamento. Vi um tipo com um par enfiado no bolso passar onde antes ficava a Taberna.",
        },
        new[]
        {
            "Twenty years I served drinks here, Twinsen, and now look: a car park. They needed the room for the track, they said.",
            "Vingt ans que je sers à boire ici, Twinsen, et regarde maintenant : un parking. Il leur fallait la place pour le circuit, qu'ils ont dit.",
            "Zwanzig Jahre habe ich hier Getränke serviert, Twinsen, und jetzt sieh dir das an: ein Parkplatz. Sie brauchten den Platz für die Strecke, haben sie gesagt.",
            "Veinte años sirviendo copas aquí, Twinsen, y mira ahora: un aparcamiento. Necesitaban el sitio para el circuito, dijeron.",
            "Vent'anni ho servito da bere qui, Twinsen, e ora guarda: un parcheggio. Serviva spazio per la pista, hanno detto.",
            "Vinte anos a servir bebidas aqui, Twinsen, e agora olha: um parque de estacionamento. Precisavam do espaço para a pista, disseram.",
        },
        new[]
        {
            "A fellow ran past with gloves in one hand and an umbrella in the other -- the one he snatched at the pharmacy, from one of my regulars. Towards the harbour! If you catch him, take that umbrella back to her: she's waiting in the pharmacy, out of the rain.",
            "Un type est passé en courant, des gants dans une main et un parapluie dans l'autre -- celui qu'il a chipé à la pharmacie, à une de mes habituées. Vers le port ! Si tu l'attrapes, rapporte-lui ce parapluie : elle attend à la pharmacie, à l'abri de la pluie.",
            "Ein Kerl ist vorbeigerannt, Handschuhe in der einen Hand und einen Regenschirm in der anderen -- den er in der Apotheke einer meiner Stammgäste weggeschnappt hat. Zum Hafen! Wenn du ihn erwischst, bring ihr den Schirm zurück: Sie wartet in der Apotheke, im Trockenen.",
            "Un tipo pasó corriendo con unos guantes en una mano y un paraguas en la otra -- el que le quitó en la farmacia a una de mis clientas de siempre. ¡Hacia el puerto! Si lo pillas, devuélvele ese paraguas: te espera en la farmacia, a resguardo de la lluvia.",
            "Un tizio è passato di corsa con dei guanti in una mano e un ombrello nell'altra -- quello che ha soffiato in farmacia a una mia cliente abituale. Verso il porto! Se lo prendi, riportale quell'ombrello: ti aspetta in farmacia, al riparo dalla pioggia.",
            "Um tipo passou a correr com umas luvas numa mão e um guarda-chuva na outra -- o que ele surripiou na farmácia a uma das minhas clientes. Para o porto! Se o apanhares, devolve-lhe esse guarda-chuva: ela espera na farmácia, ao abrigo da chuva.",
        },
        new[]
        {
            "Can't catch me!",
            "Tu ne m'attraperas pas !",
            "Mich kriegst du nicht!",
            "¡No me pillarás!",
            "Non mi prendi!",
            "Não me apanhas!",
        },
        new[]
        {
            "Fine, fine! Here are your gloves. Nice gloves, too. See you on the town circuit, if they ever build one.",
            "Bon, bon ! Les voilà, tes gants. De beaux gants, d'ailleurs. On se reverra sur le circuit de la ville, si jamais ils en construisent un.",
            "Schon gut, schon gut! Hier sind deine Handschuhe. Schöne Handschuhe übrigens. Wir sehen uns auf dem Stadtkurs, falls sie je einen bauen.",
            "¡Vale, vale! Aquí tienes tus guantes. Bonitos guantes, por cierto. Nos vemos en el circuito de la ciudad, si es que alguna vez construyen uno.",
            "Va bene, va bene! Ecco i tuoi guanti. Bei guanti, tra l'altro. Ci vediamo sul circuito cittadino, se mai ne costruiranno uno.",
            "Pronto, pronto! Aqui tens as tuas luvas. Belas luvas, por sinal. Vemo-nos no circuito da cidade, se algum dia construírem um.",
        },
        new[]
        {
            "My regular's umbrella, from the pharmacy! I'll keep it for her. I'd stand you a drink on the house, if I still had a house. Here.",
            "Le parapluie de mon habituée, celui de la pharmacie ! Je le lui garderai. Je t'offrirais bien un verre aux frais de la maison, si j'avais encore une maison. Tiens.",
            "Der Schirm meines Stammgastes, aus der Apotheke! Ich bewahre ihn für sie auf. Ich würde dir ja einen auf Kosten des Hauses ausgeben, wenn ich noch ein Haus hätte. Hier.",
            "¡El paraguas de mi clienta, el de la farmacia! Se lo guardaré. Te invitaría a una copa a cuenta de la casa, si aún tuviera casa. Toma.",
            "L'ombrello della mia cliente, quello della farmacia! Glielo terrò da parte. Ti offrirei da bere a spese della casa, se avessi ancora una casa. Tieni.",
            "O guarda-chuva da minha cliente, o da farmácia! Eu guardo-lho. Pagava-te uma bebida por conta da casa, se ainda tivesse casa. Toma.",
        },
        new[]
        {
            "Lights over the sea, at this hour? First a race track, now this. I'm going home.",
            "Des lumières au-dessus de la mer, à cette heure-ci ? D'abord un circuit, et maintenant ça. Je rentre chez moi.",
            "Lichter über dem Meer, um diese Zeit? Erst eine Rennstrecke, und jetzt das. Ich gehe nach Hause.",
            "¿Luces sobre el mar, a estas horas? Primero un circuito, y ahora esto. Me voy a casa.",
            "Luci sul mare, a quest'ora? Prima una pista, ora questo. Me ne vado a casa.",
            "Luzes sobre o mar, a esta hora? Primeiro uma pista, agora isto. Vou para casa.",
        },
        new[]
        {
            "A file of blueprints: \"POLAR ISLAND CIRCUIT. Construction plans. Not to be built.\" @ A road from the dock round the island's rocky head, a jump, a zigzag climb up the terraces, a high road along the cliffs, and a ramp leaping onto the peak.",
            "Un dossier de plans : \"CIRCUIT DE L'ÎLE POLAIRE. Plans de construction. À ne pas construire.\" @ Une route qui part du quai et fait le tour de la pointe rocheuse de l'île, un saut, une montée en lacets sur les terrasses, une route en corniche le long des falaises, et un tremplin qui s'élance sur le pic.",
            "Eine Mappe mit Bauplänen: \"POLARINSEL-KURS. Baupläne. Nicht bauen.\" @ Eine Straße vom Steg um die felsige Spitze der Insel, ein Sprung, ein Zickzack-Anstieg über die Terrassen, eine Höhenstraße an den Klippen entlang und eine Rampe, die auf den Gipfel springt.",
            "Una carpeta de planos: \"CIRCUITO DE LA ISLA POLAR. Planos de construcción. No construir.\" @ Una carretera que sale del muelle y rodea el cabo rocoso de la isla, un salto, una subida en zigzag por las terrazas, una carretera alta junto a los acantilados y una rampa que salta a la cima.",
            "Una cartella di progetti: \"CIRCUITO DELL'ISOLA POLARE. Progetti di costruzione. Da non costruire.\" @ Una strada che parte dal molo e gira attorno al promontorio roccioso dell'isola, un salto, una salita a zigzag sui terrazzi, una strada alta lungo le scogliere e una rampa che balza sulla vetta.",
            "Uma pasta de plantas: \"CIRCUITO DA ILHA POLAR. Planos de construção. Não construir.\" @ Uma estrada que sai do cais e contorna o promontório rochoso da ilha, um salto, uma subida em zigue-zague pelos terraços, uma estrada alta ao longo das falésias e uma rampa que salta para o pico.",
        },
        new[]
        {
            "That's the track from my dream! Every bend of it. If only I had something to copy it onto.",
            "C'est le circuit de mon rêve ! Chaque virage. Si seulement j'avais de quoi le recopier.",
            "Das ist die Strecke aus meinem Traum! Jede einzelne Kurve. Wenn ich nur etwas hätte, worauf ich sie abzeichnen könnte.",
            "¡Es el circuito de mi sueño! Cada curva. Si al menos tuviera algo donde copiarlo.",
            "È la pista del mio sogno! Ogni curva. Se solo avessi qualcosa su cui ricopiarla.",
            "É a pista do meu sonho! Cada curva. Se ao menos tivesse onde a copiar.",
        },
        new[]
        {
            "That old thing? A man with glasses and a very big car left it here years ago. He said it was worth a fortune one day. It's never been worth anything to me, but I keep it, because I keep everything.",
            "Ce vieux machin ? Un homme à lunettes avec une très grosse voiture l'a laissé ici il y a des années. Il disait que ça vaudrait une fortune un jour. Ça ne m'a jamais rien valu, mais je le garde, parce que je garde tout.",
            "Das alte Ding? Ein Mann mit Brille und einem sehr großen Auto hat es vor Jahren hier gelassen. Er sagte, es sei eines Tages ein Vermögen wert. Mir war es nie etwas wert, aber ich hebe es auf, weil ich alles aufhebe.",
            "¿Esa cosa vieja? Un hombre con gafas y un coche muy grande la dejó aquí hace años. Dijo que algún día valdría una fortuna. Para mí nunca ha valido nada, pero la guardo, porque lo guardo todo.",
            "Quella vecchia roba? Un uomo con gli occhiali e una macchina enorme l'ha lasciata qui anni fa. Diceva che un giorno sarebbe valsa una fortuna. Per me non è mai valsa niente, ma la tengo, perché tengo tutto.",
            "Essa coisa velha? Um homem de óculos com um carro muito grande deixou-a aqui há anos. Disse que um dia valeria uma fortuna. Para mim nunca valeu nada, mas guardo-a, porque guardo tudo.",
        },
        new[]
        {
            "There. A storm this old doesn't clear in an evening, mind you: give it the night. By morning you'll see the sun.",
            "Voilà. Une tempête aussi vieille ne se dissipe pas en une soirée, remarque : laisse-lui la nuit. Demain matin, tu verras le soleil.",
            "So. Ein so alter Sturm verzieht sich nicht an einem Abend, wohlgemerkt: Gib ihm die Nacht. Morgen früh siehst du die Sonne.",
            "Ya está. Una tormenta tan vieja no se despeja en una tarde, ojo: dale la noche. Por la mañana verás el sol.",
            "Ecco. Una tempesta così vecchia non si dissolve in una sera, bada: dalle la notte. Domattina vedrai il sole.",
            "Pronto. Uma tempestade tão velha não se desfaz numa noite, repara: dá-lhe a noite. De manhã verás o sol.",
        },
        new[]
        {
            // (he never raced Twinsen: it was his best time that was beaten -- the user, 2026-12-01)
            "Well, I'm going back to the track. I need to try to beat Twinsen's time.",
            "Bon, je retourne sur le circuit. Il faut que j'essaie de battre le temps de Twinsen.",
            "Na, ich gehe zurück auf die Strecke. Ich muss versuchen, Twinsens Zeit zu schlagen.",
            "Bueno, vuelvo a la pista. Tengo que intentar batir el tiempo de Twinsen.",
            "Be', torno in pista. Devo provare a battere il tempo di Twinsen.",
            "Bem, vou voltar para a pista. Tenho de tentar bater o tempo do Twinsen.",
        },
        new[]
        {
            "Something's up there, Twinsen. Above the clouds. Lights. Did you see them?",
            "Il y a quelque chose là-haut, Twinsen. Au-dessus des nuages. Des lumières. Tu les as vues ?",
            "Da oben ist etwas, Twinsen. Über den Wolken. Lichter. Hast du sie gesehen?",
            "Hay algo ahí arriba, Twinsen. Encima de las nubes. Luces. ¿Las has visto?",
            "C'è qualcosa lassù, Twinsen. Sopra le nuvole. Delle luci. Le hai viste?",
            "Há alguma coisa lá em cima, Twinsen. Por cima das nuvens. Luzes. Viste-as?",
        },
        new[]
        {
            "Twinsen! Wake up! The aliens have landed! A big ship, right by the harbour road, and the whole island's out to look!",
            "Twinsen ! Réveille-toi ! Les extraterrestres ont atterri ! Un grand vaisseau, juste à côté de la route du port, et toute l'île est sortie le voir !",
            "Twinsen! Wach auf! Die Außerirdischen sind gelandet! Ein großes Schiff, direkt an der Hafenstraße, und die ganze Insel ist draußen und schaut!",
            "¡Twinsen! ¡Despierta! ¡Los extraterrestres han aterrizado! ¡Una nave enorme, justo al lado de la carretera del puerto, y toda la isla ha salido a verla!",
            "Twinsen! Svegliati! Gli alieni sono atterrati! Una grande nave, proprio vicino alla strada del porto, e tutta l'isola è uscita a guardare!",
            "Twinsen! Acorda! Os extraterrestres aterraram! Uma nave enorme, mesmo ao pé da estrada do porto, e a ilha inteira saiu para ver!",
        },
        new[]
        {
            "Aliens? I was dreaming about... no. Never mind. I'm coming!",
            "Des extraterrestres ? Je rêvais de... non. Laisse tomber. J'arrive !",
            "Außerirdische? Ich habe geträumt von... nein. Egal. Ich komme!",
            "¿Extraterrestres? Estaba soñando con... no. Da igual. ¡Ya voy!",
            "Alieni? Stavo sognando... no. Lascia stare. Arrivo!",
            "Extraterrestres? Estava a sonhar com... não. Esquece. Já vou!",
        },
        new[]
        {
            "And today we open a Cup for both of our worlds, Twinsun's and Zeelich's. The first race is here, on your new circuit.",
            "Et aujourd'hui, nous ouvrons une Coupe pour nos deux mondes, celui de Twinsun et celui de Zeelich. La première course a lieu ici, sur votre nouveau circuit.",
            "Und heute eröffnen wir einen Pokal für unsere beiden Welten, Twinsun und Zeelich. Das erste Rennen findet hier statt, auf Eurem neuen Kurs.",
            "Y hoy inauguramos una Copa para nuestros dos mundos, Twinsun y Zeelich. La primera carrera es aquí, en vuestro nuevo circuito.",
            "E oggi apriamo una Coppa per entrambi i nostri mondi, Twinsun e Zeelich. La prima gara è qui, sul vostro nuovo circuito.",
            "E hoje abrimos uma Taça para os nossos dois mundos, Twinsun e Zeelich. A primeira corrida é aqui, no vosso novo circuito.",
        },
        new[]
        {
            "A whole circuit in one night! I went to bed with a puddle outside my door and woke up with a grandstand.",
            "Un circuit entier en une nuit ! Je me suis couché avec une flaque devant ma porte et je me suis réveillé avec une tribune.",
            "Eine ganze Rennstrecke in einer Nacht! Ich bin mit einer Pfütze vor der Tür ins Bett gegangen und mit einer Tribüne aufgewacht.",
            "¡Un circuito entero en una noche! Me acosté con un charco delante de la puerta y me desperté con una tribuna.",
            "Un circuito intero in una notte! Sono andato a letto con una pozzanghera davanti alla porta e mi sono svegliato con una tribuna.",
            "Um circuito inteiro numa noite! Fui deitar-me com uma poça à porta e acordei com uma bancada.",
        },
        new[]
        {
            "Did you see the Tavern? Back like it never left. Even the sign's been repainted.",
            "Tu as vu la Taverne ? Revenue comme si elle n'était jamais partie. Même l'enseigne a été repeinte.",
            "Hast du die Taverne gesehen? Wieder da, als wäre sie nie weg gewesen. Sogar das Schild ist frisch gestrichen.",
            "¿Has visto la Taberna? Ha vuelto como si nunca se hubiera ido. Hasta han repintado el letrero.",
            "Hai visto la Taverna? Tornata come se non se ne fosse mai andata. Hanno perfino ridipinto l'insegna.",
            "Viste a Taberna? Voltou como se nunca tivesse saído. Até a tabuleta foi pintada de novo.",
        },
        new[]
        {
            "They asked me where the bins went. Polite, these aliens.",
            "Ils m'ont demandé où allaient les poubelles. Polis, ces extraterrestres.",
            "Sie haben mich gefragt, wo die Mülltonnen hinkommen. Höflich, diese Außerirdischen.",
            "Me preguntaron dónde iban los cubos de basura. Educados, estos extraterrestres.",
            "Mi hanno chiesto dove andavano i bidoni. Educati, questi alieni.",
            "Perguntaram-me onde ficavam os caixotes do lixo. Bem-educados, estes extraterrestres.",
        },
        new[]
        {
            "I parked on this spot last night. Now there's a Tavern on it. Where's my car?",
            "Je me suis garé ici hier soir. Maintenant il y a une Taverne dessus. Où est ma voiture ?",
            "Ich habe gestern Abend genau hier geparkt. Jetzt steht eine Taverne drauf. Wo ist mein Auto?",
            "Anoche aparqué justo aquí. Ahora hay una Taberna encima. ¿Dónde está mi coche?",
            "Ieri sera ho parcheggiato proprio qui. Adesso c'è una Taverna sopra. Dov'è la mia macchina?",
            "Ontem à noite estacionei aqui mesmo. Agora está aqui uma Taberna. Onde está o meu carro?",
        },
        new[]
        {
            "...in the Esmers' car park, they say. With a wash and a polish. I could get used to aliens.",
            "...dans le parking des Esmers, paraît-il. Lavée et lustrée. Je pourrais m'habituer aux extraterrestres.",
            "...auf dem Parkplatz der Esmer, sagt man. Gewaschen und poliert. An Außerirdische könnte ich mich gewöhnen.",
            "...en el aparcamiento de los Esmers, dicen. Lavado y abrillantado. Podría acostumbrarme a los extraterrestres.",
            "...nel parcheggio degli Esmer, dicono. Lavata e lucidata. Agli alieni potrei abituarmi.",
            "...no parque dos Esmers, dizem. Lavado e encerado. Podia habituar-me aos extraterrestres.",
        },
        new[]
        {
            "Twinsen! Look at it! The same bar, the same stools, the same stain on the ceiling... I asked them to leave that out, but they said 'exactly as it was'. Come in, come in: the first drink in the new old Tavern is on the house.",
            "Twinsen ! Regarde-moi ça ! Le même comptoir, les mêmes tabourets, la même tache au plafond... Je leur ai demandé de l'oublier, mais ils ont dit 'exactement comme avant'. Entre, entre : le premier verre de la nouvelle vieille Taverne est offert par la maison.",
            "Twinsen! Sieh dir das an! Dieselbe Theke, dieselben Hocker, derselbe Fleck an der Decke... Ich habe sie gebeten, den wegzulassen, aber sie sagten 'genau wie vorher'. Komm rein, komm rein: Der erste Drink in der neuen alten Taverne geht aufs Haus.",
            "¡Twinsen! ¡Mira esto! La misma barra, los mismos taburetes, la misma mancha en el techo... Les pedí que la quitaran, pero dijeron 'exactamente como estaba'. Pasa, pasa: la primera copa en la nueva vieja Taberna invita la casa.",
            "Twinsen! Guarda qui! Lo stesso bancone, gli stessi sgabelli, la stessa macchia sul soffitto... Ho chiesto di toglierla, ma hanno detto 'esattamente com'era'. Entra, entra: il primo bicchiere nella nuova vecchia Taverna lo offre la casa.",
            "Twinsen! Olha para isto! O mesmo balcão, os mesmos bancos, a mesma mancha no teto... Pedi-lhes que a deixassem de fora, mas disseram 'exatamente como estava'. Entra, entra: a primeira bebida na nova velha Taberna é por conta da casa.",
        },
        new[]
        {
            "And that umbrella you brought back is on its hook by the door. She never came for it. Take it, if you like: you've earned it, and she'd only lose it again.",
            "Et ce parapluie que tu as rapporté est à son crochet près de la porte. Elle n'est jamais venue le chercher. Prends-le, si tu veux : tu l'as bien mérité, et elle le perdrait encore.",
            "Und der Schirm, den du zurückgebracht hast, hängt an seinem Haken neben der Tür. Sie hat ihn nie abgeholt. Nimm ihn, wenn du willst: Du hast ihn dir verdient, und sie würde ihn ja doch wieder verlieren.",
            "Y ese paraguas que trajiste está en su gancho junto a la puerta. Ella nunca vino a buscarlo. Llévatelo, si quieres: te lo has ganado, y ella lo volvería a perder.",
            "E quell'ombrello che hai riportato è al suo gancio vicino alla porta. Lei non è mai venuta a prenderlo. Prendilo, se vuoi: te lo sei meritato, e lei lo perderebbe di nuovo.",
            "E aquele guarda-chuva que trouxeste está no gancho ao pé da porta. Ela nunca o veio buscar. Leva-o, se quiseres: mereceste-o, e ela só o voltaria a perder.",
        },
        new[]
        {
            "And if you ever find my regular's umbrella, there's a hook by the door waiting for it.",
            "Et si jamais tu retrouves le parapluie de mon habituée, il y a un crochet près de la porte qui l'attend.",
            "Und falls du je den Schirm meines Stammgastes findest: Neben der Tür wartet ein Haken auf ihn.",
            "Y si alguna vez encuentras el paraguas de mi clienta, hay un gancho junto a la puerta esperándolo.",
            "E se mai trovi l'ombrello della mia cliente, c'è un gancio vicino alla porta che lo aspetta.",
            "E se alguma vez encontrares o guarda-chuva da minha cliente, há um gancho ao pé da porta à espera dele.",
        },
        new[]
        {
            "There's a crowd at the new track already! Come on, I want a look... and bring your toolbox. Somebody's going to need a mechanic today.",
            "Il y a déjà foule au nouveau circuit ! Viens, je veux voir ça... et apporte ta boîte à outils. Quelqu'un va avoir besoin d'un mécanicien aujourd'hui.",
            "An der neuen Strecke ist schon eine Menge los! Komm, ich will mir das ansehen... und bring deinen Werkzeugkasten mit. Heute wird jemand einen Mechaniker brauchen.",
            "¡Ya hay una multitud en el nuevo circuito! Vamos, quiero verlo... y trae tu caja de herramientas. Hoy alguien va a necesitar un mecánico.",
            "C'è già una folla alla nuova pista! Dai, voglio dare un'occhiata... e porta la cassetta degli attrezzi. Oggi qualcuno avrà bisogno di un meccanico.",
            "Já há uma multidão na pista nova! Anda, quero ver... e traz a caixa de ferramentas. Hoje alguém vai precisar de um mecânico.",
        },
        new[]
        {
            "They gave me my Tavern back, Twinsen, so I'm racing for the Tavern! Only... my back wheel came off on the way here.",
            "Ils m'ont rendu ma Taverne, Twinsen, alors je cours pour la Taverne ! Seulement... ma roue arrière s'est détachée en venant.",
            "Sie haben mir meine Taverne zurückgegeben, Twinsen, also fahre ich für die Taverne! Nur... mein Hinterrad ist auf dem Weg hierher abgefallen.",
            "Me han devuelto mi Taberna, Twinsen, ¡así que corro por la Taberna! Solo que... se me ha soltado la rueda trasera viniendo hacia aquí.",
            "Mi hanno ridato la mia Taverna, Twinsen, quindi corro per la Taverna! Solo che... la ruota posteriore mi si è staccata venendo qui.",
            "Devolveram-me a minha Taberna, Twinsen, por isso corro pela Taberna! Só que... a roda de trás soltou-se a caminho daqui.",
        },
        new[]
        {
            "I can fit one, if someone finds a wheel. Felix at the harbour fished an old tyre out of the sea this morning.",
            "Je peux en monter une, si quelqu'un trouve une roue. Felix, au port, a repêché un vieux pneu dans la mer ce matin.",
            "Ich kann eins anbauen, wenn jemand ein Rad findet. Felix am Hafen hat heute Morgen einen alten Reifen aus dem Meer gefischt.",
            "Yo puedo ponerle una, si alguien encuentra una rueda. Felix, el del puerto, ha pescado un neumático viejo en el mar esta mañana.",
            "Posso montarne una, se qualcuno trova una ruota. Felix, al porto, stamattina ha ripescato un vecchio pneumatico dal mare.",
            "Eu consigo montar uma, se alguém encontrar uma roda. O Felix, no porto, pescou um pneu velho no mar esta manhã.",
        },
        new[]
        {
            "See this? An old tyre I fished out of the harbour this morning, rim and all. Luc's been asking everyone for a wheel. It's yours for a tin of bait: the fish won't bite on rust. Mr. Bazoo sells it in his shop.",
            "Tu vois ça ? Un vieux pneu que j'ai repêché dans le port ce matin, jante comprise. Luc demande une roue à tout le monde. Il est à toi pour une boîte d'appâts : les poissons ne mordent pas à la rouille. M. Bazoo en vend dans sa boutique.",
            "Siehst du das? Ein alter Reifen, den ich heute Morgen aus dem Hafen gefischt habe, samt Felge. Luc fragt alle nach einem Rad. Er gehört dir für eine Dose Köder: Auf Rost beißen die Fische nicht an. Herr Bazoo verkauft welche in seinem Laden.",
            "¿Ves esto? Un neumático viejo que he pescado en el puerto esta mañana, con llanta y todo. Luc anda pidiendo una rueda a todo el mundo. Es tuyo por una lata de cebo: los peces no pican con óxido. El señor Bazoo lo vende en su tienda.",
            "Vedi questo? Un vecchio pneumatico che ho ripescato dal porto stamattina, cerchione compreso. Luc chiede una ruota a tutti. È tuo per una scatola di esche: i pesci non abboccano alla ruggine. Il signor Bazoo le vende nel suo negozio.",
            "Vês isto? Um pneu velho que pesquei no porto esta manhã, com jante e tudo. O Luc anda a pedir uma roda a toda a gente. É teu por uma lata de isco: os peixes não mordem ferrugem. O senhor Bazoo vende-o na loja dele.",
        },
        new[]
        {
            "A tyre. A bit rusty, but round.",
            "Un pneu. Un peu rouillé, mais rond.",
            "Ein Reifen. Etwas rostig, aber rund.",
            "Un neumático. Un poco oxidado, pero redondo.",
            "Un pneumatico. Un po' arrugginito, ma rotondo.",
            "Um pneu. Um pouco ferrugento, mas redondo.",
        },
        new[]
        {
            "There. Good as new. Well, good as old.",
            "Voilà. Comme neuve. Enfin, comme vieille.",
            "So. Wie neu. Na ja, wie alt.",
            "Ya está. Como nueva. Bueno, como vieja.",
            "Ecco. Come nuova. Be', come vecchia.",
            "Pronto. Como nova. Bem, como velha.",
        },
        new[]
        {
            "Ha! First round's on me, both of you. After the race.",
            "Ha ! La première tournée est pour moi, tous les deux. Après la course.",
            "Ha! Die erste Runde geht auf mich, für euch beide. Nach dem Rennen.",
            "¡Ja! La primera ronda la pago yo, para los dos. Después de la carrera.",
            "Ah! Il primo giro lo offro io, a tutti e due. Dopo la gara.",
            "Ah! A primeira rodada é por minha conta, para os dois. Depois da corrida.",
        },
        new[]
        {
            "And Twinsen, a parcel came for you on the morning ferry, from Baldino on the Desert. A portable radio! He says he wants to hear how the Cup goes.",
            "Et Twinsen, un colis est arrivé pour toi par le ferry de ce matin, de la part de Baldino, sur le Désert. Une radio portable ! Il dit qu'il veut savoir comment se passe la Coupe.",
            "Und Twinsen, mit der Morgenfähre ist ein Paket für dich gekommen, von Baldino aus der Wüste. Ein tragbares Funkgerät! Er sagt, er will hören, wie der Pokal läuft.",
            "Y Twinsen, ha llegado un paquete para ti en el ferry de la mañana, de Baldino, desde el Desierto. ¡Una radio portátil! Dice que quiere enterarse de cómo va la Copa.",
            "E Twinsen, col traghetto di stamattina è arrivato un pacco per te, da Baldino, dal Deserto. Una radio portatile! Dice che vuole sapere come va la Coppa.",
            "E Twinsen, chegou uma encomenda para ti no ferry da manhã, do Baldino, no Deserto. Um rádio portátil! Diz que quer saber como corre a Taça.",
        },
        new[]
        {
            "You drive, I'll keep the car in one piece. If anything breaks, bring it straight to me.",
            "Toi, tu conduis, moi je garde la voiture en un seul morceau. Si quelque chose casse, apporte-la-moi tout de suite.",
            "Du fährst, ich halte das Auto in einem Stück. Wenn etwas kaputtgeht, bring es gleich zu mir.",
            "Tú conduces, yo mantengo el coche de una pieza. Si algo se rompe, tráemelo enseguida.",
            "Tu guidi, io tengo la macchina tutta intera. Se si rompe qualcosa, portamela subito.",
            "Tu conduzes, eu mantenho o carro inteiro. Se alguma coisa partir, traz-mo logo.",
        },
        new[]
        {
            "First round's on me, as promised! To the Cup!",
            "La première tournée est pour moi, comme promis ! À la Coupe !",
            "Die erste Runde geht auf mich, wie versprochen! Auf den Pokal!",
            "¡La primera ronda la pago yo, como prometí! ¡Por la Copa!",
            "Il primo giro lo offro io, come promesso! Alla Coppa!",
            "A primeira rodada é por minha conta, como prometido! À Taça!",
        },
        // (the Cup's way, the user, 2026-11-16: "there are islands in the first game, that don't feature in this one and thus don't have races
        // in them ... Beating Raph's time unlocks the second track on Citadel. Winning the Citadel 2 track allows Twinsen to enter the Desert
        // island track with entrants from all around Twinsun, the winner of which gets to enter the racing cup on Zeelich and the Emerald Moon")
        new[]
        {
            "Welcome to the Two Worlds Cup! Win here and you race on Desert Island against the best drivers from all over Twinsun. The winner there goes on to the Cup's races on Zeelich and the Emerald Moon, and to whoever wins those, a wish. Any wish.",
            "Bienvenue à la Coupe des Deux Mondes ! Gagne ici et tu courras sur l'île du Désert contre les meilleurs pilotes de tout Twinsun. Le vainqueur là-bas ira disputer les courses de la Coupe sur Zeelich et la Lune d'Emeraude, et pour qui les gagnera, un voeu. N'importe quel voeu.",
            "Willkommen zum Pokal der Zwei Welten! Gewinnst du hier, fährst du auf der Wüsteninsel gegen die besten Fahrer aus ganz Twinsun. Der Sieger dort fährt die Rennen des Pokals auf Zeelich und dem Smaragdmond, und wer sie gewinnt, hat einen Wunsch frei. Jeden Wunsch.",
            "¡Bienvenido a la Copa de los Dos Mundos! Gana aquí y correrás en la isla del Desierto contra los mejores pilotos de todo Twinsun. El ganador de allí pasa a las carreras de la Copa en Zeelich y la Luna Esmeralda, y quien las gane tendrá un deseo. Cualquier deseo.",
            "Benvenuto alla Coppa dei Due Mondi! Vinci qui e correrai sull'isola del Deserto contro i migliori piloti di tutto Twinsun. Il vincitore là passa alle gare della Coppa su Zeelich e sulla Luna di Smeraldo, e a chi le vince, un desiderio. Qualunque desiderio.",
            "Bem-vindo à Taça dos Dois Mundos! Ganha aqui e vais correr na ilha do Deserto contra os melhores pilotos de todo o Twinsun. O vencedor de lá segue para as corridas da Taça em Zeelich e na Lua Esmeralda, e a quem as ganhar, um desejo. Qualquer desejo.",
        },
        new[]
        {
            "Every racer gets one of these. It shows the circuits of the Cup: a new one appears each time you reach its island.",
            "Chaque pilote en reçoit une. Elle montre les circuits de la Coupe : un nouveau apparaît chaque fois que tu arrives sur son île.",
            "Jeder Fahrer bekommt eine davon. Sie zeigt die Strecken des Pokals: Jedes Mal, wenn du ihre Insel erreichst, erscheint eine neue.",
            "Cada piloto recibe una. Muestra los circuitos de la Copa: aparece uno nuevo cada vez que llegas a su isla.",
            "Ogni pilota ne riceve una. Mostra i circuiti della Coppa: ne compare uno nuovo ogni volta che arrivi sulla sua isola.",
            "Cada piloto recebe uma. Mostra os circuitos da Taça: aparece um novo de cada vez que chegas à sua ilha.",
        },
        new[]
        {
            // (no Cup to lead yet on Citadel: the island's race won, the way into the Cup -- the user, 2026-11-18)
            "Twinsen of Citadel Island wins the island's race! Next: the Desert, the White Leaf Desert.",
            "Twinsen de l'île de la Citadelle remporte la course de l'île ! Prochaine étape : le Désert, le Désert de la Feuille Blanche.",
            "Twinsen von der Zitadelleninsel gewinnt das Rennen der Insel! Als Nächstes: die Wüste, die Weißblattwüste.",
            "¡Twinsen, de la isla de la Ciudadela, gana la carrera de la isla! Próxima parada: el Desierto, el Desierto de la Hoja Blanca.",
            "Twinsen dell'isola della Cittadella vince la corsa dell'isola! Prossima tappa: il Deserto, il Deserto della Foglia Bianca.",
            "Twinsen, da ilha da Cidadela, ganha a corrida da ilha! A seguir: o Deserto, o Deserto da Folha Branca.",
        },
        new[]
        {
            "Six cars on the grid or the Esmers won't start it. That's you, Raph, Mr. Paul, the Tralu, that thief again... and Luc, if he ever gets his barrel back on four wheels.",
            "Six voitures sur la grille, ou les Esmers ne donneront pas le départ. Ça fait toi, Raph, M. Paul, le Tralu, encore ce voleur... et Luc, s'il remet un jour son tonneau sur quatre roues.",
            "Sechs Autos in der Startaufstellung, sonst starten die Esmer das Rennen nicht. Das sind du, Raph, Herr Paul, der Tral, schon wieder dieser Dieb... und Luc, falls er sein Fass je wieder auf vier Räder bekommt.",
            "Seis coches en la parrilla o los Esmers no dan la salida. Eso sois tú, Raph, el señor Paul, el Tralú, ese ladrón otra vez... y Luc, si alguna vez vuelve a poner su barril sobre cuatro ruedas.",
            "Sei macchine sulla griglia o gli Esmer non danno il via. Cioè tu, Raph, il signor Paul, il Tralù, di nuovo quel ladro... e Luc, se mai rimette la sua botte su quattro ruote.",
            "Seis carros na grelha ou os Esmers não dão a partida. Isso és tu, o Raph, o senhor Paul, o Tralu, outra vez aquele ladrão... e o Luc, se algum dia voltar a pôr o barril em quatro rodas.",
        },
        new[]
        {
            "Rules are rules, Twinsen. Six cars.",
            "Le règlement, c'est le règlement, Twinsen. Six voitures.",
            "Regeln sind Regeln, Twinsen. Sechs Autos.",
            "Las normas son las normas, Twinsen. Seis coches.",
            "Le regole sono regole, Twinsen. Sei macchine.",
            "Regras são regras, Twinsen. Seis carros.",
        },
        new[]
        {
            "A book of race tracks... Twinsen, didn't you see a track in the museum? And our neighbour's been squinting at some drawings all week.",
            "Un livre de circuits... Twinsen, tu n'as pas vu un circuit au musée ? Et notre voisin plisse les yeux sur des dessins depuis une semaine.",
            "Ein Buch voller Rennstrecken... Twinsen, hast du nicht im Museum eine Strecke gesehen? Und unser Nachbar starrt seit einer Woche auf irgendwelche Zeichnungen.",
            "Un libro de circuitos... Twinsen, ¿no viste un circuito en el museo? Y nuestro vecino lleva toda la semana forzando la vista con unos dibujos.",
            "Un libro di piste... Twinsen, non avevi visto una pista al museo? E il nostro vicino è tutta la settimana che strizza gli occhi su certi disegni.",
            "Um livro de pistas... Twinsen, não viste uma pista no museu? E o nosso vizinho anda a semana toda a franzir os olhos para uns desenhos.",
        },
        new[]
        {
            "Now I've got something to copy it onto.",
            "Maintenant, j'ai de quoi le recopier.",
            "Jetzt habe ich etwas, worauf ich sie abzeichnen kann.",
            "Ahora tengo algo donde copiarlo.",
            "Adesso ho qualcosa su cui ricopiarla.",
            "Agora tenho onde a copiar.",
        },
        new[]
        {
            "Did that slate just copy my file? The Esmers have very clever toys.",
            "Cette ardoise vient de copier mon dossier ? Les Esmers ont des jouets très malins.",
            "Hat diese Tafel gerade meine Mappe abgezeichnet? Die Esmer haben sehr schlaues Spielzeug.",
            "¿Esa pizarra acaba de copiar mi carpeta? Los Esmers tienen juguetes muy listos.",
            "Quella lavagnetta ha appena copiato la mia cartella? Gli Esmer hanno giocattoli molto furbi.",
            "Aquela ardósia acabou de copiar a minha pasta? Os Esmers têm brinquedos muito espertos.",
        },
        // (the game's own words: the Desert's text 996, put in every language from that file -- AddChapterTexts)
        new[]
        {
            "A flask of gallic costs 50 kashes.",
            "Un flacon d'acide gallique coûte 50 kashes.",
            "Eine Flasche Gallussäure kostet 50 Kashes.",
            "Un frasco de ácido gálico cuesta 50 kashes.",
            "Una boccetta di acido gallico costa 50 kashes.",
            "Um frasco de ácido gálico custa 50 kashes.",
        },
        new[]
        {
            "There. Mind, it's for old documents, not for engines, whatever the Desert racers tell you.",
            "Voilà. Attention, c'est pour les vieux documents, pas pour les moteurs, quoi qu'en disent les pilotes du Désert.",
            "Bitte. Aber Achtung, das ist für alte Dokumente, nicht für Motoren, egal was die Rennfahrer aus der Wüste erzählen.",
            "Aquí tienes. Ojo, es para documentos antiguos, no para motores, digan lo que digan los pilotos del Desierto.",
            "Ecco. Bada, è per i documenti antichi, non per i motori, qualunque cosa dicano i piloti del Deserto.",
            "Aqui tens. Atenção, é para documentos antigos, não para motores, digam o que disserem os pilotos do Deserto.",
        },
        new[]
        {
            "Come back when you've won something.",
            "Reviens quand tu auras gagné quelque chose.",
            "Komm wieder, wenn du etwas gewonnen hast.",
            "Vuelve cuando hayas ganado algo.",
            "Torna quando avrai vinto qualcosa.",
            "Volta quando tiveres ganho alguma coisa.",
        },
        new[]
        {
            "Two tracks we've already raced, and the whole Cup still to come. Your slate's filling up.",
            "Deux circuits qu'on a déjà courus, et toute la Coupe encore à venir. Ton ardoise se remplit.",
            "Zwei Strecken, die wir schon gefahren sind, und der ganze Pokal kommt erst noch. Deine Tafel füllt sich.",
            "Dos circuitos que ya hemos corrido, y toda la Copa por delante. Tu pizarra se va llenando.",
            "Due piste che abbiamo già corso, e tutta la Coppa ancora da correre. La tua lavagnetta si riempie.",
            "Duas pistas que já corremos, e a Taça inteira ainda por vir. A tua ardósia está a encher-se.",
        },
        new[]
        {
            "Every racer needs a mechanic. That's me. You drive, I'll fix.",
            "Chaque pilote a besoin d'une mécano. C'est moi. Toi, tu conduis, moi, je répare.",
            "Jeder Fahrer braucht eine Mechanikerin. Das bin ich. Du fährst, ich schraube.",
            "Todo piloto necesita una mecánica. Esa soy yo. Tú conduces, yo arreglo.",
            "Ogni pilota ha bisogno di una meccanica. Sono io. Tu guidi, io aggiusto.",
            "Todo o piloto precisa de uma mecânica. Sou eu. Tu conduzes, eu arranjo.",
        },
        new[]
        {
            "One ticket for the Desert... and the young lady goes free, she says she's crew.",
            "Un billet pour le Désert... et la demoiselle voyage gratuitement, elle dit qu'elle fait partie de l'équipe.",
            "Eine Fahrkarte in die Wüste... und die junge Dame fährt umsonst, sie sagt, sie gehört zur Crew.",
            "Un billete para el Desierto... y la señorita viaja gratis, dice que es del equipo.",
            "Un biglietto per il Deserto... e la signorina viaggia gratis, dice che fa parte della squadra.",
            "Um bilhete para o Deserto... e a menina viaja de graça, diz que é da equipa.",
        },
        // (the game's people's lines put right for the story's days -- RetoldGates: the pharmacist in chapter 2, the mushroom man the
        // evening of the race won, the Dino-Fly in the fine weather)
        new[]
        {
            "The morning ferry brought my deliveries at last. Half the drivers on the island have been in for hand cream.",
            "Le ferry du matin m'a enfin apporté mes livraisons. La moitié des pilotes de l'île sont passés acheter de la crème pour les mains.",
            "Die Morgenfähre hat endlich meine Lieferung gebracht. Die Hälfte der Fahrer auf der Insel war schon hier, wegen Handcreme.",
            "El ferry de la mañana me ha traído por fin los pedidos. La mitad de los pilotos de la isla ha venido a por crema de manos.",
            "Il traghetto del mattino mi ha finalmente portato le consegne. Metà dei piloti dell'isola è passata a prendere crema per le mani.",
            "O ferry da manhã trouxe-me finalmente as encomendas. Metade dos pilotos da ilha já cá veio buscar creme para as mãos.",
        },
        new[]
        {
            "You beat Raph's time? In this rain? The mushrooms and I watched the whole thing from here.",
            "Tu as battu le temps de Raph ? Sous cette pluie ? Mes champignons et moi, on a tout vu d'ici.",
            "Du hast Raphs Zeit geschlagen? Bei diesem Regen? Meine Pilze und ich haben alles von hier aus gesehen.",
            "¿Has batido el tiempo de Raph? ¿Con esta lluvia? Mis setas y yo lo hemos visto todo desde aquí.",
            "Hai battuto il tempo di Raph? Con questa pioggia? Io e i miei funghi abbiamo visto tutto da qui.",
            "Bateste o tempo do Raph? Com esta chuva? Eu e os meus cogumelos vimos tudo daqui.",
        },
        new[]
        {
            "Sunshine at last! But I'm saving my wings for the Desert race.",
            "Enfin du soleil ! Mais je garde mes ailes pour la course du Désert.",
            "Endlich Sonne! Aber meine Flügel spare ich mir für das Rennen in der Wüste auf.",
            "¡Por fin sol! Pero me guardo las alas para la carrera del Desierto.",
            "Finalmente il sole! Ma tengo le ali per la gara del Deserto.",
            "Finalmente sol! Mas guardo as asas para a corrida do Deserto.",
        },
        new[]
        {
            "And don't ask me for a drink, Twinsen: the mayor's banned the stuff while there's a race track on the island. No drinking and driving, he says. Funny, though... nobody's seen Luc all day. Nor the Tavern's bottles. Not my business. I'm only the waiter.",
            "Et ne me demande pas à boire, Twinsen : le maire a interdit l'alcool tant qu'il y a un circuit sur l'île. Pas d'alcool au volant, qu'il dit. C'est drôle, quand même... personne n'a vu Luc de la journée. Ni les bouteilles de la Taverne. Ça ne me regarde pas. Je ne suis que le serveur.",
            "Und frag mich nicht nach einem Drink, Twinsen: Der Bürgermeister hat den Alkohol verboten, solange es auf der Insel eine Rennstrecke gibt. Kein Alkohol am Steuer, sagt er. Komisch ist nur... Luc hat heute den ganzen Tag niemand gesehen. Die Flaschen der Taverne auch nicht. Geht mich nichts an. Ich bin nur der Kellner.",
            "Y no me pidas una copa, Twinsen: el alcalde ha prohibido el alcohol mientras haya un circuito en la isla. Si bebes, no conduzcas, dice. Aunque es curioso... nadie ha visto a Luc en todo el día. Ni las botellas de la Taberna. No es asunto mío. Yo solo soy el camarero.",
            "E non chiedermi da bere, Twinsen: il sindaco ha vietato l'alcol finché c'è una pista sull'isola. Niente alcol al volante, dice. Strano, però... nessuno ha visto Luc per tutto il giorno. Né le bottiglie della Taverna. Non sono affari miei. Io sono solo il cameriere.",
            "E não me peças uma bebida, Twinsen: o presidente da câmara proibiu o álcool enquanto houver uma pista na ilha. Se beber, não conduza, diz ele. Mas é curioso... ninguém viu o Luc o dia todo. Nem as garrafas da Taberna. Não é da minha conta. Sou só o empregado de mesa.",
        },
        new[]
        {
            "Have you seen Luc, from the Tavern? Nor has anyone, since the mayor banned drink. And half his regulars go missing of an evening, and come home singing. Funny, that. The mushrooms hear everything.",
            "Tu as vu Luc, de la Taverne ? Personne ne l'a vu depuis que le maire a interdit l'alcool. Et la moitié de ses habitués disparaissent le soir, et rentrent en chantant. Curieux, non ? Les champignons entendent tout.",
            "Hast du Luc von der Taverne gesehen? Keiner hat ihn gesehen, seit der Bürgermeister den Alkohol verboten hat. Und die Hälfte seiner Stammgäste verschwindet abends und kommt singend nach Hause. Komisch, was? Die Pilze hören alles.",
            "¿Has visto a Luc, el de la Taberna? Nadie lo ha visto desde que el alcalde prohibió el alcohol. Y la mitad de sus clientes desaparecen por las noches y vuelven a casa cantando. Curioso, ¿eh? Las setas lo oyen todo.",
            "Hai visto Luc, quello della Taverna? Nessuno l'ha visto da quando il sindaco ha vietato l'alcol. E metà dei suoi clienti la sera sparisce, e torna a casa cantando. Strano, no? I funghi sentono tutto.",
            "Viste o Luc, da Taberna? Ninguém o viu desde que o presidente da câmara proibiu o álcool. E metade dos clientes dele desaparece à noite e volta para casa a cantar. Curioso, não? Os cogumelos ouvem tudo.",
        },
        new[]
        {
            "Shh! Come in, Twinsen, and keep it down. Welcome to the Back Room: the only bar on Citadel the mayor doesn't know about. A proper table, and the Tavern's last bottles... And if you're racing today, it's lemonade for you.",
            "Chut ! Entre, Twinsen, et pas trop fort. Bienvenue à l'Arrière-Salle : le seul bar de la Citadelle dont le maire n'a jamais entendu parler. Une vraie table, et les dernières bouteilles de la Taverne... Et si tu cours aujourd'hui, ce sera de la limonade pour toi.",
            "Pst! Komm rein, Twinsen, und sei leise. Willkommen im Hinterzimmer: die einzige Bar auf der Zitadelle, von der der Bürgermeister nichts weiß. Ein ordentlicher Tisch und die letzten Flaschen der Taverne... Und wenn du heute fährst, gibt's für dich Limonade.",
            "¡Chis! Pasa, Twinsen, y no hagas ruido. Bienvenido a la Trastienda: el único bar de la Ciudadela del que el alcalde no sabe nada. Una mesa como Dios manda y las últimas botellas de la Taberna... Y si hoy corres, para ti, limonada.",
            "Sst! Entra, Twinsen, e fai piano. Benvenuto nel Retrobottega: l'unico bar della Cittadella di cui il sindaco non sa niente. Un tavolo come si deve e le ultime bottiglie della Taverna... E se oggi corri, per te c'è la limonata.",
            "Chiu! Entra, Twinsen, e fala baixo. Bem-vindo à Sala das Traseiras: o único bar da Cidadela de que o presidente da câmara não sabe nada. Uma mesa a sério e as últimas garrafas da Taberna... E se hoje vais correr, para ti é limonada.",
        },
        new[]
        {
            "The mayor shays no drinking while there'sh a race track. [hic!] Sho I'm not drinking. I'm... sitting. At a table. With a mug. [hic!] Don't tell the mayor.",
            "Le maire dit pas d'alcool tant qu'y a un shircuit. [hips !] Alors je bois pas. Je suis... assis. À une table. Avec une chope. [hips !] Le dites pas au maire.",
            "Der Bürgermeishter shagt, kein Alkohol, sholange esh eine Rennshtrecke gibt. [hick!] Alsho trink ich nich'. Ich... shitze. An 'nem Tish. Mit 'nem Krug. [hick!] Nich' dem Bürgermeishter shagen.",
            "El alcalde dishe que nada de alcohol mientrash haya un circuito. [¡hip!] Ashí que no bebo. Eshtoy... shentado. En una mesa. Con una jarra. [¡hip!] No se lo digash al alcalde.",
            "Il shindaco dice niente alcol finché c'è una pishta. [hic!] Quindi non bevo. Shono... sheduto. A un tavolo. Con un boccale. [hic!] Non ditelo al shindaco.",
            "O presidente da câmara diz que nada de álcool enquanto houver uma pishta. [hic!] Por isho não bebo. Eshtou... shentado. A uma mesa. Com uma caneca. [hic!] Não digam ao presidente.",
        },
        new[]
        {
            "No Tavern, no stage... so we brought the band down here. Listen to that echo! Every beat comes back three times. Raph's meant to be playing with us, but he won't come off that track.",
            "Plus de Taverne, plus de scène... alors on a emmené le groupe ici. Écoute-moi cet écho ! Chaque coup revient trois fois. Raph devait jouer avec nous, mais il ne veut pas lâcher son circuit.",
            "Keine Taverne, keine Bühne... also haben wir die Band hierher verlegt. Hör dir dieses Echo an! Jeder Schlag kommt dreimal zurück. Raph sollte eigentlich mit uns spielen, aber er kommt nicht von seiner Strecke runter.",
            "Sin Taberna no hay escenario... así que nos hemos traído la banda aquí abajo. ¡Escucha qué eco! Cada golpe vuelve tres veces. Raph tenía que tocar con nosotros, pero no hay quien lo saque de ese circuito.",
            "Niente Taverna, niente palco... così abbiamo portato la band quaggiù. Senti che eco! Ogni colpo torna indietro tre volte. Raph doveva suonare con noi, ma non si stacca da quella pista.",
            "Sem Taberna não há palco... por isso trouxemos a banda cá para baixo. Ouve só este eco! Cada batida volta três vezes. O Raph devia estar a tocar connosco, mas não sai daquela pista.",
        },
        new[]
        {
            "And the big fellow from next door came round to complain. He's still here. Third tankard.",
            "Et le gros d'à côté est venu se plaindre. Il est toujours là. Troisième chope.",
            "Und der große Kerl von nebenan kam, um sich zu beschweren. Er ist immer noch da. Dritter Krug.",
            "Y el grandullón de al lado vino a quejarse. Sigue aquí. Tercera jarra.",
            "E il bestione qui accanto è venuto a lamentarsi. È ancora qui. Terzo boccale.",
            "E o grandalhão aqui ao lado veio queixar-se. Ainda cá está. Terceira caneca.",
        },
        new[]
        {
            "Sorry, I'm not from here. Back home we drink in bars. Here you drink in a cave, in secret, in a storm, at a table fit for a giant. I love this island.",
            "Désolé, je ne suis pas d'ici. Chez moi, on boit dans des bars. Ici, on boit dans une grotte, en cachette, pendant une tempête, à une table de géant. J'adore cette île.",
            "Tut mir leid, ich bin nicht von hier. Bei uns trinkt man in Bars. Hier trinkt man in einer Höhle, heimlich, im Sturm, an einem Tisch für Riesen. Ich liebe diese Insel.",
            "Lo siento, no soy de aquí. En mi tierra bebemos en bares. Aquí se bebe en una cueva, a escondidas, en plena tormenta y en una mesa de gigantes. Me encanta esta isla.",
            "Mi scusi, non sono di qui. Da noi si beve nei bar. Qui si beve in una grotta, di nascosto, durante una tempesta, a un tavolo da giganti. Adoro quest'isola.",
            "Desculpe, não sou daqui. Na minha terra bebe-se em bares. Aqui bebe-se numa gruta, às escondidas, numa tempestade, a uma mesa de gigantes. Adoro esta ilha.",
        },
        new[]
        {
            "Grrrr... A hundred years in these caves, with nothing but the drips for company. Then the rain, then that race track, and now the whole Tavern's moved into my back room, with drums! A Tralu can't hear himself growl. ...So I may as well have a tankard. And stop offering me peanuts.",
            "Grrrr... Cent ans dans ces grottes, avec les gouttes pour seule compagnie. Puis la pluie, puis ce circuit, et maintenant toute la Taverne s'installe dans mon arrière-salle, avec des tambours ! Un Tralu ne s'entend même plus grogner. ...Alors autant prendre une chope. Et arrêtez de m'offrir des cacahuètes.",
            "Grrrr... Hundert Jahre in diesen Höhlen, nur die Tropfen als Gesellschaft. Dann der Regen, dann diese Rennstrecke, und jetzt ist die ganze Taverne in mein Hinterzimmer eingezogen, mit Trommeln! Ein Tralu hört sich nicht mal mehr selbst knurren. ...Da trinke ich eben einen Krug. Und hört auf, mir Erdnüsse anzubieten.",
            "Grrrr... Cien años en estas cuevas, sin más compañía que las goteras. Luego la lluvia, luego ese circuito, ¡y ahora toda la Taberna se ha mudado a mi trastienda, con tambores! Un Tralu ya no se oye ni gruñir. ...Así que me tomo una jarra. Y dejad de ofrecerme cacahuetes.",
            "Grrrr... Cent'anni in queste grotte, con le gocce come unica compagnia. Poi la pioggia, poi quella pista, e adesso tutta la Taverna si è trasferita nel mio retrobottega, con i tamburi! Un Tralu non si sente più nemmeno ringhiare. ...Tanto vale farsi un boccale. E smettetela di offrirmi noccioline.",
            "Grrrr... Cem anos nestas grutas, só com as gotas por companhia. Depois a chuva, depois aquela pista, e agora a Taberna inteira mudou-se para a minha sala dos fundos, com tambores! Um Tralu já nem se ouve rosnar. ...Mais vale beber uma caneca. E parem de me oferecer amendoins.",
        },
        new[]
        {
            "Ahhh... quiet at last. The aliens put the Tavern back, and the drums went home with it. The whole bar to myself, and my tankard. Mind you, now they want me in their race. A Tralu in a car! Whatever next?",
            "Ahhh... enfin le calme. Les extraterrestres ont remis la Taverne en place, et les tambours sont rentrés avec elle. Tout le bar pour moi, et ma chope. Remarque, maintenant ils veulent que je fasse leur course. Un Tralu en voiture ! Et puis quoi encore ?",
            "Ahhh... endlich Ruhe. Die Außerirdischen haben die Taverne zurückgebracht, und die Trommeln sind mit ihr heimgegangen. Die ganze Bar für mich allein, und mein Krug. Allerdings wollen sie mich jetzt in ihrem Rennen haben. Ein Tralu im Auto! Was kommt als Nächstes?",
            "Ahhh... por fin, silencio. Los extraterrestres han devuelto la Taberna, y los tambores se han ido con ella. Todo el bar para mí solo, y mi jarra. Eso sí, ahora quieren que corra en su carrera. ¡Un Tralu en coche! ¿Qué será lo próximo?",
            "Ahhh... finalmente un po' di pace. Gli alieni hanno rimesso a posto la Taverna, e i tamburi se ne sono tornati con lei. Tutto il bar per me, e il mio boccale. Però adesso vogliono che faccia la loro gara. Un Tralu in macchina! E poi che altro?",
            "Ahhh... finalmente, sossego. Os extraterrestres puseram a Taberna no lugar, e os tambores foram com ela. O bar todo para mim, e a minha caneca. Mas agora querem-me na corrida deles. Um Tralu de carro! O que virá a seguir?",
        },
        new[]
        {
            "And between us: regulars don't come the long way round. There's a back gate, up from the old hall next door, and a key to it hidden where Sendell keeps an eye on it. You didn't hear that from me.",
            "Et entre nous : les habitués ne font pas tout le tour. Il y a une porte de derrière, en haut de la vieille salle d'à côté, et sa clé est cachée là où Sendell veille sur elle. Tu ne tiens pas ça de moi.",
            "Und unter uns: Stammgäste nehmen nicht den langen Weg. Es gibt ein Hintertor, oben über der alten Halle nebenan, und der Schlüssel dazu ist versteckt, wo Sendell ein Auge darauf hat. Von mir hast du das nicht.",
            "Y entre nosotros: los clientes de la casa no dan toda la vuelta. Hay una puerta trasera, arriba, en la vieja sala de al lado, y su llave está escondida donde Sendell la vigila. No te lo he dicho yo.",
            "E detto tra noi: i clienti abituali non fanno tutto il giro. C'è un cancello sul retro, in cima alla vecchia sala qui accanto, e la sua chiave è nascosta dove Sendell la tiene d'occhio. Non te l'ho detto io.",
            "E cá entre nós: os clientes da casa não dão a volta toda. Há um portão das traseiras, lá em cima, na velha sala aqui ao lado, e a chave dele está escondida onde Sendell a vigia. Não ouviste isto de mim.",
        },
        new[]
        {
            "There you are, Twinsen! My shift on the doorstep's over, so I'm on duty down here. Old habits: I can't sit in a bar without carrying a tray. Lemonade?",
            "Te voilà, Twinsen ! J'ai fini mon service sur le pas de la porte, alors je suis de service ici. Les vieilles habitudes : je ne sais pas m'asseoir dans un bar sans porter un plateau. Une limonade ?",
            "Da bist du ja, Twinsen! Mein Dienst an der Tür ist vorbei, also bin ich hier unten im Dienst. Alte Gewohnheit: Ich kann in keiner Bar sitzen, ohne ein Tablett zu tragen. Limonade?",
            "¡Ahí estás, Twinsen! Se acabó mi turno en la puerta, así que estoy de servicio aquí abajo. La costumbre: no sé sentarme en un bar sin llevar una bandeja. ¿Una limonada?",
            "Eccoti, Twinsen! Il mio turno sulla soglia è finito, così sono di servizio quaggiù. Vecchie abitudini: non riesco a stare in un bar senza portare un vassoio. Una limonata?",
            "Aí estás tu, Twinsen! Acabou o meu turno à porta, por isso estou de serviço aqui em baixo. Velhos hábitos: não consigo estar num bar sem levar um tabuleiro. Uma limonada?",
        },
        new[]
        {
            "A portrait in a gold frame. Its plate reads: TWINSEN, HERO OF TWINSUN. The painter has put a winner's cup in his hands... a cup he has never won. Not yet.",
            "Un portrait dans un cadre doré. Sa plaque indique : TWINSEN, HÉROS DE TWINSUN. Le peintre lui a mis une coupe de vainqueur dans les mains... une coupe qu'il n'a jamais gagnée. Pas encore.",
            "Ein Porträt in einem Goldrahmen. Auf dem Schild steht: TWINSEN, HELD VON TWINSUN. Der Maler hat ihm einen Siegerpokal in die Hände gegeben... einen Pokal, den er nie gewonnen hat. Noch nicht.",
            "Un retrato con marco dorado. Su placa dice: TWINSEN, HÉROE DE TWINSUN. El pintor le ha puesto en las manos una copa de campeón... una copa que nunca ha ganado. Todavía no.",
            "Un ritratto in una cornice dorata. La targhetta dice: TWINSEN, EROE DI TWINSUN. Il pittore gli ha messo in mano una coppa da vincitore... una coppa che non ha mai vinto. Non ancora.",
            "Um retrato numa moldura dourada. A placa diz: TWINSEN, HERÓI DE TWINSUN. O pintor pôs-lhe nas mãos uma taça de vencedor... uma taça que ele nunca ganhou. Ainda não.",
        },
        new[]
        {
            "Here: a tin of bait, fresh from Mr. Bazoo's.",
            "Tiens : une boîte d'appâts, tout droit de chez M. Bazoo.",
            "Hier: eine Dose Köder, frisch von Herrn Bazoo.",
            "Toma: una lata de cebo, recién comprada donde el señor Bazoo.",
            "Ecco: una scatola di esche, fresca dal negozio del signor Bazoo.",
            "Toma: uma lata de isco, acabada de comprar ao senhor Bazoo.",
        },
        new[]
        {
            "Deal! The tyre's yours. Mind, there might still be a crab in it.",
            "Marché conclu ! Le pneu est à toi. Attention, il y a peut-être encore un crabe dedans.",
            "Abgemacht! Der Reifen gehört dir. Pass auf, vielleicht sitzt noch ein Krebs drin.",
            "¡Trato hecho! El neumático es tuyo. Ojo, puede que aún quede un cangrejo dentro.",
            "Affare fatto! Il pneumatico è tuo. Attento, potrebbe esserci ancora un granchio dentro.",
            "Negócio fechado! O pneu é teu. Cuidado, ainda pode ter um caranguejo lá dentro.",
        },
        new[]
        {
            "The fish are biting already. Good luck in the race, Twinsen!",
            "Les poissons mordent déjà. Bonne chance pour la course, Twinsen !",
            "Die Fische beißen schon. Viel Glück beim Rennen, Twinsen!",
            "Los peces ya están picando. ¡Suerte en la carrera, Twinsen!",
            "I pesci abboccano già. Buona fortuna per la gara, Twinsen!",
            "Os peixes já estão a morder. Boa sorte na corrida, Twinsen!",
        },
        new[]
        {
            "A tin of fishing bait costs 2 kashes.",
            "Une boîte d'appâts coûte 2 kashes.",
            "Eine Dose Angelköder kostet 2 Kashes.",
            "Una lata de cebo cuesta 2 kashes.",
            "Una scatola di esche costa 2 kashes.",
            "Uma lata de isco custa 2 kashes.",
        },
        new[]
        {
            "Fishing bait. Somebody at the harbour will be glad of this.",
            "Des appâts. Quelqu'un au port sera content de les avoir.",
            "Angelköder. Am Hafen wird sich jemand darüber freuen.",
            "Cebo de pesca. Alguien en el puerto se alegrará de tenerlo.",
            "Esche da pesca. Qualcuno al porto ne sarà contento.",
            "Isco de pesca. Alguém no porto vai ficar contente com isto.",
        },
        new[]
        {
            "One tin's plenty, Twinsen: the fish round here aren't that hungry.",
            "Une boîte suffit, Twinsen : les poissons d'ici n'ont pas si faim.",
            "Eine Dose reicht, Twinsen: So hungrig sind die Fische hier nicht.",
            "Con una lata basta, Twinsen: los peces de aquí no tienen tanta hambre.",
            "Una scatola basta, Twinsen: i pesci da queste parti non hanno così fame.",
            "Uma lata chega, Twinsen: os peixes por aqui não têm tanta fome.",
        },
        new[]
        {
            "A tyre! Twinsen, you read my mind: my back wheel came off on the way here, and I'm racing for the Tavern!",
            "Un pneu ! Twinsen, tu lis dans mes pensées : ma roue arrière s'est détachée en venant, et je cours pour la Taverne !",
            "Ein Reifen! Twinsen, du kannst Gedanken lesen: Mein Hinterrad ist auf dem Weg hierher abgefallen, und ich fahre für die Taverne!",
            "¡Un neumático! Twinsen, me has leído el pensamiento: se me soltó la rueda trasera viniendo hacia aquí, ¡y corro por la Taberna!",
            "Un pneumatico! Twinsen, mi hai letto nel pensiero: la ruota posteriore mi si è staccata venendo qui, e corro per la Taverna!",
            "Um pneu! Twinsen, leste-me o pensamento: a roda de trás soltou-se a caminho daqui, e eu corro pela Taberna!",
        },
        new[]
        {
            "Luc's not in yet: he's out in the yard by your house with that barrel car of his, a wheel short.",
            "Luc n'est pas encore là : il est dans la cour près de chez toi, avec son tonneau sur roues à qui il manque une roue.",
            "Luc ist noch nicht da: Er ist draußen im Hof bei deinem Haus, bei seinem Fass auf Rädern, dem ein Rad fehlt.",
            "Luc aún no ha llegado: está en el patio junto a tu casa con ese barril con ruedas suyo, al que le falta una rueda.",
            "Luc non c'è ancora: è nel cortile vicino a casa tua con quella sua botte su ruote, che ha una ruota in meno.",
            "O Luc ainda não chegou: está no pátio ao pé da tua casa com aquele barril com rodas dele, a que falta uma roda.",
        },
        new[]
        {
            "Her umbrella. After yesterday, I'm not going anywhere without one.",
            "Son parapluie. Après hier, je ne sors plus sans.",
            "Ihr Schirm. Nach gestern gehe ich nirgends mehr ohne einen hin.",
            "Su paraguas. Después de lo de ayer, no voy a ninguna parte sin uno.",
            "Il suo ombrello. Dopo ieri, non vado da nessuna parte senza.",
            "O guarda-chuva dela. Depois de ontem, não vou a lado nenhum sem um.",
        },
        new[]
        {
            "My Raph's back at his lighthouse at last! Now if only the Weather Wizard could chase this storm away...",
            "Mon Raph est enfin revenu à son phare ! Si seulement le Mage Météo pouvait chasser cet orage...",
            "Mein Raph ist endlich wieder bei seinem Leuchtturm! Wenn der Wettermagier jetzt nur noch diesen Sturm vertreiben könnte...",
            "¡Mi Raph por fin ha vuelto a su faro! Si el Mago Meteo pudiera ahuyentar esta tormenta...",
            "Il mio Raph è finalmente tornato al suo faro! Se solo il Mago Metereologo potesse scacciare questa tempesta...",
            "O meu Raph voltou finalmente para o farol dele! Se ao menos o Mago do Tempo pudesse afastar esta tempestade...",
        },
        new[]
        {
            "And your island winner's trophy, Twinsen! Show it to Flick at the start line on Desert Island and you're in the race there. Win that one and the Cup's racing licence is yours -- the races on the Emerald Moon and Zeelich.",
            "Et ton trophée de vainqueur de l'île, Twinsen ! Montre-le à Flick sur la ligne de départ de l'île du Désert et tu es de la course là-bas. Gagne-la et la licence de course de la Coupe est à toi -- les courses de la Lune d'Émeraude et de Zeelich.",
            "Und dein Inselsieger-Pokal, Twinsen! Zeig ihn Flick an der Startlinie auf der Wüsteninsel, dann bist du dort beim Rennen dabei. Gewinn es, und die Rennlizenz des Pokals gehört dir -- die Rennen auf dem Smaragdmond und auf Zeelich.",
            "¡Y tu trofeo de ganador de la isla, Twinsen! Enséñaselo a Flick en la línea de salida de la isla del Desierto y estarás en la carrera de allí. Gánala y la licencia de carreras de la Copa será tuya: las carreras de la Luna Esmeralda y de Zeelich.",
            "E il tuo trofeo di vincitore dell'isola, Twinsen! Mostralo a Flick sulla linea di partenza dell'isola del Deserto e sarai nella corsa di laggiù. Vincila e la licenza di corsa della Coppa sarà tua: le corse sulla Luna di Smeraldo e su Zeelich.",
            "E o teu troféu de vencedor da ilha, Twinsen! Mostra-o à Flick na linha de partida da ilha do Deserto e estás na corrida de lá. Ganha-a e a licença de corrida da Taça é tua -- as corridas da Lua Esmeralda e de Zeelich.",
        },
        // (the user, 2026-11-16: "Entry to the race costs 20 kashes, the winner of the race wins 50 kashes, and a racing licence to access the
        // main event. The main event is first a race on Desert island, then a race across the alien's moon and planet. Only one space left
        // for race entrants. It doesn't have to be those exact words, but words to that effect")
        new[]
        {
            "Entry is twenty kashes, Twinsen. The winner takes fifty kashes and the island winner's trophy -- a place in the Desert Island race. Win that one too, and the Cup's racing licence is yours: the races on the Emerald Moon and Zeelich. One place left on the grid!",
            "L'inscription coûte vingt kashes, Twinsen. Le vainqueur gagne cinquante kashes et le trophée du vainqueur de l'île -- une place dans la course de l'île du Désert. Gagne celle-là aussi, et la licence de course de la Coupe est à toi : les courses de la Lune d'Émeraude et de Zeelich. Il reste une place sur la grille !",
            "Die Startgebühr beträgt zwanzig Kashes, Twinsen. Der Sieger bekommt fünfzig Kashes und den Inselsieger-Pokal -- einen Startplatz im Rennen auf der Wüsteninsel. Gewinn auch das, und die Rennlizenz des Pokals gehört dir: die Rennen auf dem Smaragdmond und auf Zeelich. Ein Startplatz ist noch frei!",
            "La inscripción cuesta veinte kashes, Twinsen. El ganador se lleva cincuenta kashes y el trofeo de ganador de la isla: una plaza en la carrera de la isla del Desierto. Gana esa también y la licencia de carreras de la Copa será tuya: las carreras de la Luna Esmeralda y de Zeelich. ¡Queda una plaza en la parrilla!",
            "L'iscrizione costa venti kashes, Twinsen. Il vincitore si prende cinquanta kashes e il trofeo di vincitore dell'isola: un posto nella corsa dell'isola del Deserto. Vinci anche quella e la licenza di corsa della Coppa sarà tua: le corse sulla Luna di Smeraldo e su Zeelich. Resta un posto sulla griglia!",
            "A inscrição custa vinte kashes, Twinsen. O vencedor leva cinquenta kashes e o troféu de vencedor da ilha -- um lugar na corrida da ilha do Deserto. Ganha essa também e a licença de corrida da Taça é tua: as corridas da Lua Esmeralda e de Zeelich. Resta um lugar na grelha!",
        },
        // (the entry paid before the race -- the user, 2026-11-16: "Let's force Twinsen to have to have paid Mr. Paul the entry fee before he
        // may enter the race")
        new[]
        {
            "So, twenty kashes for the last place on the grid?",
            "Alors, vingt kashes pour la dernière place sur la grille ?",
            "Also, zwanzig Kashes für den letzten Startplatz?",
            "Entonces, ¿veinte kashes por la última plaza en la parrilla?",
            "Allora, venti kashes per l'ultimo posto sulla griglia?",
            "Então, vinte kashes pelo último lugar na grelha?",
        },
        new[]
        {
            "Here are my twenty kashes.",
            "Voici mes vingt kashes.",
            "Hier sind meine zwanzig Kashes.",
            "Aquí tienes mis veinte kashes.",
            "Ecco i miei venti kashes.",
            "Aqui estão os meus vinte kashes.",
        },
        new[]
        {
            "Not just now.",
            "Pas tout de suite.",
            "Jetzt gerade nicht.",
            "Ahora mismo no.",
            "Non adesso.",
            "Agora não.",
        },
        new[]
        {
            "Thank you kindly, Twinsen. The last place is yours: bring your car to the start line!",
            "Merci bien, Twinsen. La dernière place est à toi : amène ta voiture sur la ligne de départ !",
            "Vielen Dank, Twinsen. Der letzte Startplatz gehört dir: Bring dein Auto an die Startlinie!",
            "Muchas gracias, Twinsen. La última plaza es tuya: ¡trae tu coche a la línea de salida!",
            "Grazie mille, Twinsen. L'ultimo posto è tuo: porta la tua macchina sulla linea di partenza!",
            "Muito obrigado, Twinsen. O último lugar é teu: traz o teu carro para a linha de partida!",
        },
        new[]
        {
            "No kashes, no race, Twinsen. Come back with twenty and the place is yours.",
            "Pas de kashes, pas de course, Twinsen. Reviens avec vingt kashes et la place est à toi.",
            "Keine Kashes, kein Rennen, Twinsen. Komm mit zwanzig wieder, dann gehört der Platz dir.",
            "Sin kashes no hay carrera, Twinsen. Vuelve con veinte y la plaza es tuya.",
            "Niente kashes, niente corsa, Twinsen. Torna con venti e il posto è tuo.",
            "Sem kashes não há corrida, Twinsen. Volta com vinte e o lugar é teu.",
        },
        new[]
        {
            "You're on the grid, Twinsen. Bring your car to the start line!",
            "Tu es sur la grille, Twinsen. Amène ta voiture sur la ligne de départ !",
            "Du stehst in der Startaufstellung, Twinsen. Bring dein Auto an die Startlinie!",
            "Estás en la parrilla, Twinsen. ¡Trae tu coche a la línea de salida!",
            "Sei sulla griglia, Twinsen. Porta la tua macchina sulla linea di partenza!",
            "Estás na grelha, Twinsen. Traz o teu carro para a linha de partida!",
        },
        new[]
        {
            "Not in your pyjamas, Twinsen! Your clothes are on the chair.",
            "Pas en pyjama, Twinsen ! Tes vêtements sont sur la chaise.",
            "Nicht im Schlafanzug, Twinsen! Deine Sachen liegen auf dem Stuhl.",
            "¡En pijama no, Twinsen! Tu ropa está en la silla.",
            "Non in pigiama, Twinsen! I tuoi vestiti sono sulla sedia.",
            "De pijama não, Twinsen! A tua roupa está na cadeira.",
        },
        new[]
        {
            "Go on, go and see them! The whole island's down on the harbour road. I'll catch you up.",
            "Allez, va les voir ! Toute l'île est sur la route du port. Je te rejoins.",
            "Los, geh sie dir ansehen! Die ganze Insel ist unten an der Hafenstraße. Ich komme nach.",
            "¡Venga, ve a verlos! Toda la isla está en la carretera del puerto. Ya te alcanzo.",
            "Dai, vai a vederli! Tutta l'isola è giù sulla strada del porto. Ti raggiungo.",
            "Vá, vai vê-los! A ilha inteira está na estrada do porto. Eu já te apanho.",
        },
        new[]
        {
            "On my way!",
            "J'y vais !",
            "Bin schon unterwegs!",
            "¡Voy para allá!",
            "Sto andando!",
            "Vou já!",
        },
        // (the museum's door grobo: the password, Twinsen's three answers, and his two replies -- the user, 2026-11-20)
        new[]
        {
            "What's the password?",
            "Quel est le mot de passe ?",
            "Wie lautet das Passwort?",
            "¿Cuál es la contraseña?",
            "Qual è la parola d'ordine?",
            "Qual é a palavra-passe?",
        },
        new[]
        {
            // (the user, 2026-11-22: the first two too long -- "Fail FunFrock", "It's me Santa Claus")
            "Fail FunFrock",
            "À bas FunFrock",
            "Nieder mit FunFrock",
            "Abajo FunFrock",
            "Abbasso FunFrock",
            "Abaixo o FunFrock",
        },
        new[]
        {
            "It's me, Santa Claus",
            "C'est moi, le Père Noël",
            "Ich bin's, der Weihnachtsmann",
            "Soy yo, Papá Noel",
            "Sono io, Babbo Natale",
            "Sou eu, o Pai Natal",
        },
        new[]
        {
            "Code Operation: Green Spoon",
            "Code Opération : Cuillère Verte",
            "Code Operation: Grüner Löffel",
            "Código Operación: Cuchara Verde",
            "Codice Operazione: Cucchiaio Verde",
            "Código Operação: Colher Verde",
        },
        new[]
        {
            "Go ahead, Miss Bloop is in the next room.",
            "Allez-y, Mlle Bloop est dans la salle suivante.",
            "Nur zu, Fräulein Bloop ist im nächsten Raum.",
            "Adelante, la señorita Bloop está en la sala de al lado.",
            "Prego, la signorina Bloop è nella sala accanto.",
            "Pode entrar, a menina Bloop está na sala ao lado.",
        },
        new[]
        {
            "Ha ha ha! That's funny. Welcome to the free museum dedicated to the world famous Twinsen!",
            "Ha ha ha ! Elle est bonne. Bienvenue au musée gratuit consacré au célèbre Twinsen !",
            "Ha ha ha! Der ist gut. Willkommen im kostenlosen Museum für den weltberühmten Twinsen!",
            "¡Ja, ja, ja! Qué gracioso. ¡Bienvenido al museo gratuito dedicado al famosísimo Twinsen!",
            "Ah ah ah! Questa è buona. Benvenuto al museo gratuito dedicato al famosissimo Twinsen!",
            "Ah ah ah! Essa é boa. Bem-vindo ao museu gratuito dedicado ao famosíssimo Twinsen!",
        },
        // (his answer to "It's me, Santa Claus", and to "Fail FunFrock" -- his arm in the air: the user, 2026-11-24)
        new[]
        {
            "That explains the big bulge in your sack.",
            "Voilà qui explique la grosse bosse dans votre hotte.",
            "Das erklärt die dicke Beule in Ihrem Sack.",
            "Eso explica el gran bulto de su saco.",
            "Questo spiega il grosso rigonfiamento nel suo sacco.",
            "Isso explica o grande volume no seu saco.",
        },
        new[]
        {
            "Fail FunFrock!",
            "À bas FunFrock !",
            "Nieder mit FunFrock!",
            "¡Abajo FunFrock!",
            "Abbasso FunFrock!",
            "Abaixo o FunFrock!",
        },
        // (the cycle shop's owner: his welcome -- the user, 2026-11-20; his price list and its answers gone 2026-11-21 evening, each bike its
        // own tag: CitadelLater)
        new[]
        {
            // (since 2026-11-21 evening the shop's name, and no price list: each bike for sale has its tag -- RaceTrackStory.CycleShop)
            "Welcome to Citadel Cycles, sales and repairs! Business is good since the racers started training at the Dome of the Slate. Have a look around: every bike for sale has its price on it.",
            "Bienvenue chez Citadel Cycles, vente et réparation ! Les affaires marchent bien depuis que les coureurs s'entraînent au Dôme de l'Ardoise. Fais le tour : chaque vélo à vendre porte son prix.",
            "Willkommen bei Citadel Cycles, Verkauf und Reparatur! Das Geschäft läuft gut, seit die Rennfahrer am Dom des Schiefers trainieren. Sieh dich ruhig um: An jedem Rad, das zu verkaufen ist, hängt sein Preis.",
            "¡Bienvenido a Citadel Cycles, venta y reparación! El negocio va bien desde que los corredores entrenan en la Cúpula de la Pizarra. Echa un vistazo: cada bici en venta lleva su precio.",
            "Benvenuto da Citadel Cycles, vendita e riparazioni! Gli affari vanno bene da quando i corridori si allenano alla Cupola dell'Ardesia. Dai un'occhiata: ogni bici in vendita ha il suo prezzo.",
            "Bem-vindo à Citadel Cycles, venda e reparação! O negócio vai bem desde que os ciclistas começaram a treinar na Cúpula da Ardósia. Dá uma vista de olhos: cada bicicleta à venda tem o preço.",
        },
        // (Miss Bloop on the security room's door, while it is shut)
        new[]
        {
            "Mind you, the security room upstairs is shut. Its door has been stuck ever since some hoodlum threw a ball through the glass!",
            "Remarquez, la salle de sécurité à l'étage est fermée. Sa porte est coincée depuis qu'un voyou a lancé une balle à travers la vitre !",
            "Allerdings ist der Sicherheitsraum oben zu. Seine Tür klemmt, seit irgendein Rowdy einen Ball durch die Scheibe geworfen hat!",
            "Eso sí, la sala de seguridad de arriba está cerrada. Su puerta está atascada desde que un gamberro lanzó una pelota a través del cristal.",
            "Badate però, la sala di sicurezza di sopra è chiusa. La porta è bloccata da quando un teppista ha tirato una palla attraverso il vetro!",
            "Mas atenção, a sala de segurança lá em cima está fechada. A porta está encravada desde que um vândalo atirou uma bola pelo vidro!",
        },
        // (Twinsen to Zoe, once he's been told he needs his driving gloves to drive a lap -- her answer is ZoeGloves)
        new[]
        {
            "Zoe, have you seen my driving gloves? I need them to drive a lap.",
            "Zoé, tu n'as pas vu mes gants de pilote ? Il me les faut pour faire un tour de circuit.",
            "Zoe, hast du meine Fahrhandschuhe gesehen? Ich brauche sie, um eine Runde zu fahren.",
            "Zoe, ¿has visto mis guantes de conducir? Los necesito para dar una vuelta al circuito.",
            "Zoe, hai visto i miei guanti da guida? Mi servono per fare un giro di pista.",
            "Zoe, viste as minhas luvas de condução? Preciso delas para dar uma volta à pista.",
        },
        // (Flick on the town circuit: the car's ready, the entry not paid)
        new[]
        {
            "Your car's ready? Then see the Esmer herald by the start line -- he takes the entries. Twenty kashes and you're on the grid.",
            "Ta voiture est prête ? Alors va voir le héraut esmer près de la ligne de départ -- c'est lui qui prend les inscriptions. Vingt kashes et tu es sur la grille.",
            "Dein Auto ist bereit? Dann geh zum Esmer-Herold an der Startlinie -- er nimmt die Anmeldungen an. Zwanzig Kashes, und du stehst in der Startaufstellung.",
            "¿Tu coche está listo? Entonces ve a ver al heraldo esmer junto a la línea de salida, él se encarga de las inscripciones. Veinte kashes y estás en la parrilla.",
            "La tua macchina è pronta? Allora vai dall'araldo esmer vicino alla linea di partenza, è lui che raccoglie le iscrizioni. Venti kashes e sei sulla griglia.",
            "O teu carro está pronto? Então fala com o arauto esmer junto à linha de partida -- é ele que recebe as inscrições. Vinte kashes e estás na grelha.",
        },
        // (Flick: the entry paid, the race to come)
        new[]
        {
            "Entry paid, car ready: line up on the grid and I'll start you off. Good luck, Twinsen!",
            "Inscription payée, voiture prête : mets-toi sur la grille et je donnerai le départ. Bonne chance, Twinsen !",
            "Startgeld bezahlt, Auto bereit: Stell dich in die Startaufstellung, dann gebe ich das Startsignal. Viel Glück, Twinsen!",
            "Inscripción pagada, coche listo: colócate en la parrilla y daré la salida. ¡Buena suerte, Twinsen!",
            "Iscrizione pagata, macchina pronta: mettiti sulla griglia e darò il via. Buona fortuna, Twinsen!",
            "Inscrição paga, carro pronto: põe-te na grelha e eu dou a partida. Boa sorte, Twinsen!",
        },
        // (Flick: the race won)
        new[]
        {
            "What a race! The island's winner -- you've earned that trophy, Twinsen.",
            "Quelle course ! Le vainqueur de l'île -- tu l'as bien mérité, ce trophée, Twinsen.",
            "Was für ein Rennen! Der Sieger der Insel -- diese Trophäe hast du dir verdient, Twinsen.",
            "¡Menuda carrera! El ganador de la isla... te has ganado ese trofeo, Twinsen.",
            "Che gara! Il vincitore dell'isola... quel trofeo te lo sei meritato, Twinsen.",
            "Que corrida! O vencedor da ilha -- mereceste esse troféu, Twinsen.",
        },
        // (the pit lane before the race: Raph)
        new[]
        {
            "Rain or shine, I know every bump on this circuit. Don't expect me to wave you past, Twinsen!",
            "Pluie ou soleil, je connais chaque bosse de ce circuit. Ne compte pas sur moi pour te laisser passer, Twinsen !",
            "Ob Regen oder Sonne, ich kenne jede Bodenwelle auf dieser Strecke. Erwarte nicht, dass ich dich vorbeiwinke, Twinsen!",
            "Llueva o haga sol, conozco cada bache de este circuito. ¡No esperes que te deje pasar, Twinsen!",
            "Pioggia o sole, conosco ogni dosso di questo circuito. Non aspettarti che ti lasci passare, Twinsen!",
            "Com chuva ou com sol, conheço cada lomba deste circuito. Não esperes que te deixe passar, Twinsen!",
        },
        // (Mr. Paul in his car)
        new[]
        {
            "My car's been tuned all morning. First place is mine, Twinsen -- I've raced this circuit since before you could walk!",
            "Ma voiture a été réglée toute la matinée. La première place est à moi, Twinsen -- je cours sur ce circuit depuis avant que tu saches marcher !",
            "Mein Auto wurde den ganzen Morgen eingestellt. Der erste Platz gehört mir, Twinsen -- ich bin auf dieser Strecke schon gefahren, bevor du laufen konntest!",
            "Han puesto a punto mi coche toda la mañana. El primer puesto es mío, Twinsen... ¡corro en este circuito desde antes de que supieras andar!",
            "La mia macchina è stata messa a punto tutta la mattina. Il primo posto è mio, Twinsen... corro su questo circuito da prima che tu sapessi camminare!",
            "O meu carro esteve a ser afinado a manhã toda. O primeiro lugar é meu, Twinsen -- corro neste circuito desde antes de saberes andar!",
        },
        // (the Tralu in its car)
        new[]
        {
            "Grrr... Tralu fast. Tralu very fast. You see.",
            "Grrr... Tralu rapide. Tralu très rapide. Toi voir.",
            "Grrr... Tralu schnell. Tralu sehr schnell. Du sehen.",
            "Grrr... Tralu rápido. Tralu muy rápido. Tú ver.",
            "Grrr... Tralu veloce. Tralu molto veloce. Tu vedere.",
            "Grrr... Tralu rápido. Tralu muito rápido. Tu ver.",
        },
        // (the thief in his car)
        new[]
        {
            "No hard feelings about the gloves, eh? Out here we're just two drivers. May the best one win.",
            "Sans rancune pour les gants, hein ? Ici, on n'est que deux pilotes. Que le meilleur gagne.",
            "Nichts für ungut wegen der Handschuhe, ja? Hier draußen sind wir nur zwei Fahrer. Möge der Bessere gewinnen.",
            "Sin rencores por lo de los guantes, ¿eh? Aquí solo somos dos pilotos. Que gane el mejor.",
            "Nessun rancore per i guanti, eh? Qui siamo solo due piloti. Che vinca il migliore.",
            "Sem ressentimentos por causa das luvas, hã? Aqui somos só dois pilotos. Que ganhe o melhor.",
        },
        // (Luc in his car)
        new[]
        {
            "The Tavern's back in business, and I'm racing for it! Every lap I lead is a round on the house.",
            "La Taverne a rouvert, et je cours pour elle ! Chaque tour en tête, c'est une tournée offerte.",
            "Die Taverne hat wieder geöffnet, und ich fahre für sie! Jede Runde in Führung ist eine Runde aufs Haus.",
            "¡La Taberna vuelve a abrir y corro por ella! Cada vuelta que lidere es una ronda gratis.",
            "La Taverna ha riaperto e corro per lei! Ogni giro in testa è un giro offerto dalla casa.",
            "A Taberna voltou a abrir e corro por ela! Cada volta na frente é uma rodada por conta da casa.",
        },
        // (Flick: the entry paid, the car ready, and no racing outfit)
        new[]
        {
            "Hold on, Twinsen: no racing outfit, no race! The Cup's rules. Zoe lent your overalls to Miss Bloop's museum -- go and get them back.",
            "Attends, Twinsen : pas de combinaison, pas de course ! C'est le règlement de la Coupe. Zoé a prêté ta combinaison au musée de Mlle Bloop -- va la récupérer.",
            "Moment, Twinsen: kein Rennoverall, kein Rennen! So lauten die Regeln des Pokals. Zoe hat deinen Overall dem Museum von Fräulein Bloop geliehen -- hol ihn dir zurück.",
            "Espera, Twinsen: ¡sin mono de carreras no hay carrera! Son las reglas de la Copa. Zoe le prestó tu mono al museo de la señorita Bloop... ve a recuperarlo.",
            "Aspetta, Twinsen: niente tuta da corsa, niente gara! È il regolamento della Coppa. Zoe ha prestato la tua tuta al museo della signorina Bloop... vai a riprenderla.",
            "Espera, Twinsen: sem macacão de corrida, não há corrida! São as regras da Taça. A Zoe emprestou o teu macacão ao museu da menina Bloop -- vai buscá-lo.",
        },
        // (the herald: the Cup's rule, said till he has his racing outfit)
        new[]
        {
            "And one more rule of the Cup, Twinsen: every driver races in his racing outfit. I hear yours is on show in Miss Bloop's museum.",
            "Et encore une règle de la Coupe, Twinsen : chaque pilote court dans sa combinaison de course. Il paraît que la tienne est exposée au musée de Mlle Bloop.",
            "Und noch eine Regel des Pokals, Twinsen: Jeder Fahrer fährt in seinem Rennoverall. Wie ich höre, ist deiner im Museum von Fräulein Bloop ausgestellt.",
            "Y una regla más de la Copa, Twinsen: cada piloto corre con su mono de carreras. Tengo entendido que el tuyo está expuesto en el museo de la señorita Bloop.",
            "E un'altra regola della Coppa, Twinsen: ogni pilota corre con la sua tuta da corsa. Ho sentito che la tua è esposta nel museo della signorina Bloop.",
            "E mais uma regra da Taça, Twinsen: cada piloto corre com o seu macacão de corrida. Ouvi dizer que o teu está exposto no museu da menina Bloop.",
        },
    };

    // Citadel Island's lines added later (after the darts players': CitadelLaterId), so that none before them move
    internal enum CitadelLater
    {
        PaulBackToPort, FerryTicketOk, FerryNoTicket,
        // (Citadel Cycles, 2026-11-21 evening -- RaceTrackStory.CycleShop: Action before a bike for sale, its tag and Twinsen's question,
        // his two answers, his sigh; before the others, their plaques -- in quotes, read, not spoken)
        ShopTagTown, ShopTagRacing, ShopTagChampion, TwinsenBuyAsk, ShopBuyIt, ShopNotToday, TwinsenNeverAfford,
        ShopPennyFarthing, ShopTandem, ShopRepair, ShopFitting, ShopJerseys, ShopWheels,
        // (the darts players: a stake Twinsen hasn't the kashes for, when he has them for a smaller one -- 2026-11-22, Citadel/RaceTrackStory.Darts)
        RaphDartsShort, BennyDartsShort,
        // (Citadel Cycles' tags when Twinsen came in with 1,000 kashes or more: ten times the price -- the user, 2026-11-22, with kashes now
        // up to 9,999: "if Twinsen enters and he has 1000 kashes or more, then let's make the bikes all 10 times more expensive")
        ShopTagTownRich, ShopTagRacingRich, ShopTagChampionRich,
        // (the Dome of the Slate's velodrome's people, 2026-11-24 -- RaceTrackStory.Velodrome: the four riders as they pass, the teams'
        // coaches, mechanic and soigneur in the infield, the people round the hall)
        VeloRiderComets, VeloRiderComets2, VeloRiderExpress, VeloRiderExpress2,
        VeloCometsCoach, VeloExpressCoach, VeloMechanic, VeloSoigneur,
        VeloFanFlag, VeloFanGrobo, VeloFanGirl, VeloFanChild, VeloFanTeacher, VeloFanSphero,
        // (the Comets' coach lends Twinsen their spare bike, 2026-11-25 -- RaceTrackStory.Velodrome, Citadel/TwinsenBike: his question, Twinsen's
        // two answers, his word as he lends it; his question when Twinsen comes back on it, the two answers, his word as he takes it back)
        VeloCoachAsk, VeloRideYes, VeloRideNo, VeloCoachLent, VeloCoachBackAsk, VeloGiveBack, VeloOneMoreLap, VeloCoachThanks,
        // (the Desert's spanner, 2026-12-01 -- RaceTrackStory.SpannerChain, in place of the bike's part of 2026-11-30: Citadel Cycles' price,
        // Twinsen's two answers, the errand instead, its reminder, the payment and the spanner; the Comets' owner, his race and his pay; the
        // coach before the race)
        ShopSpannerPrice, TwinsenSpannerBuy, TwinsenSpannerDear, ShopErrandInstead, ShopChangedMind, ShopErrand, ShopErrandRemind,
        TwinsenPayment, ShopSpannerSold, ShopSpannerShort,
        OwnerHello, TwinsenParts, OwnerAsk, TwinsenRide, TwinsenNotNow, OwnerGo, OwnerWait, OwnerLost, OwnerWon, OwnerAfter,
        CoachBikeParts, CoachBoss,
        // (Citadel Cycles' coffee bar, 2026-12-11 -- RaceTrackStory.CycleShop: the owner's offer, short of kashes, a second cup the same
        // visit; Twinsen's word on his stool, the cup drunk)
        CoffeeOffer, CoffeeShort, CoffeeHadOne, TwinsenCoffee,
        // (the storm track's start line before Raph's deal -- STORM_STEP under 2: Raph's, Zoe's, Mr. Paul's, Flick's word then; Raph's
        // after it, no gloves yet. The user, 2026-12-11: the chain, the Wizard first, then Raph, then the gloves)
        RaphBusy, RaphNoGloves, ZoeSeekWizard, PaulEarly, FlickEarly,
        // (Mr. Paul's lesson, the first time Twinsen drives up to the storm track's start line in chapter 1 -- the user, 2026-12-14: "We've
        // added in the ability to do tricks on jumps, but I've no idea how to. When Twinsen is on Citadel 1 and is driving on the track for
        // the first time, let's have Mr. Paul explain racing to him, tell him about hand braking for faster cornering and mini-turbos, about
        // tricks, how to perform them etc." -- the car stopped for it, then the tips on the screen: RACEMOD.CPP drive_tips=)
        PaulLessonHello, PaulLessonHandbrake, PaulLessonTurbo, PaulLessonTrick, PaulLessonStart, TwinsenLessonThanks,
        // (Zoe in bed on the candle's side, her goodnight: she puts it out herself -- the user, 2026-12-19, "let's have Zoe sleep on the
        // side of the bed with the candle and extinguish it herself"; RaceTrackStory.Evening's night house. In bed with her the evening's
        // own "Don't forget the candle" is no longer said)
        ZoeCandleMine,
        // (2026-12-27, RaceTrackStory.Hints: Twinsen to Miss Bloop, his own ball locked up at home; his asking Zoe for it in chapter 2's yard,
        // and her answer; the Weather Wizard at the town circuit, never up in the meadow; Zoe going home ahead of Twinsen from the lighthouse,
        // the singing in the Tralu's caves)
        TwinsenBallHome, TwinsenBallZoe, ZoeBallWhere, WizardNoCow, ZoeStraightHome,
    }
    private static int CitadelLaterId(Func<ChapterLine, int> say, CitadelLater line) => DartsTalkId(say, 0) + DartsTalkLines.Length + (int)line;
    internal static readonly string[][] CitadelLaterLines =
    {
        new[]
        {
            "Well driven, Twinsen! Now I'm off back to the port -- the ferries won't load themselves.",
            "Bien conduit, Twinsen ! Je retourne au port -- les ferries ne se chargeront pas tout seuls.",
            "Gut gefahren, Twinsen! Jetzt geht's zurück zum Hafen -- die Fähren beladen sich nicht von selbst.",
            "¡Bien conducido, Twinsen! Ahora me vuelvo al puerto: los transbordadores no se cargan solos.",
            "Ben guidato, Twinsen! Ora torno al porto: i traghetti non si caricano da soli.",
            "Bem conduzido, Twinsen! Agora volto para o porto -- os ferries não se carregam sozinhos.",
        },
        // (Mr. Paul at the car ferry's gangway: the ticket shown from the car, or none -- RaceTrackStory.Ferry)
        new[]
        {
            "Ticket? ... Right you are, Twinsen. Drive her aboard, nice and slow, and stop in the middle of the deck.",
            "Ton billet ? ... Parfait, Twinsen. Monte à bord en voiture, tout doucement, et arrête-toi au milieu du pont.",
            "Fahrkarte? ... In Ordnung, Twinsen. Fahr ihn an Bord, ganz langsam, und halt mitten auf dem Deck.",
            "¿El billete? ... Perfecto, Twinsen. Sube el coche a bordo, despacito, y para en medio de la cubierta.",
            "Il biglietto? ... Perfetto, Twinsen. Porta l'auto a bordo, piano piano, e fermati in mezzo al ponte.",
            "O bilhete? ... Muito bem, Twinsen. Entra a bordo com o carro, devagarinho, e para no meio do convés.",
        },
        new[]
        {
            "No ticket, no crossing, Twinsen. The ferry office by the harbour sells them.",
            "Pas de billet, pas de traversée, Twinsen. Le bureau du ferry, près du port, en vend.",
            "Ohne Fahrkarte keine Überfahrt, Twinsen. Das Fährbüro am Hafen verkauft welche.",
            "Sin billete no hay travesía, Twinsen. La oficina del ferry, junto al puerto, los vende.",
            "Niente biglietto, niente traversata, Twinsen. L'ufficio del traghetto, vicino al porto, li vende.",
            "Sem bilhete, sem travessia, Twinsen. O escritório do ferry, junto ao porto, vende-os.",
        },
        // (Citadel Cycles: the bikes' price tags)
        new[]
        {
            "\"The town bike, with a basket for the shopping. 1,000 kashes.\"",
            "\"Le vélo de ville, avec un panier pour les courses. 1 000 kashes.\"",
            "\"Das Stadtrad, mit Korb für die Einkäufe. 1.000 Kashes.\"",
            "\"La bici de paseo, con cesta para la compra. 1.000 kashes.\"",
            "\"La bici da città, con il cestino per la spesa. 1.000 kashes.\"",
            "\"A bicicleta de cidade, com cesto para as compras. 1000 kashes.\"",
        },
        new[]
        {
            "\"The racing bike. Light as a feather. 2,000 kashes.\"",
            "\"Le vélo de course. Léger comme une plume. 2 000 kashes.\"",
            "\"Das Rennrad. Leicht wie eine Feder. 2.000 Kashes.\"",
            "\"La bici de carreras. Ligera como una pluma. 2.000 kashes.\"",
            "\"La bici da corsa. Leggera come una piuma. 2.000 kashes.\"",
            "\"A bicicleta de corrida. Leve como uma pena. 2000 kashes.\"",
        },
        new[]
        {
            "\"The champion's bike, as raced at the Dome of the Slate. 5,000 kashes.\"",
            "\"Le vélo du champion, celui des courses du Dôme de l'Ardoise. 5 000 kashes.\"",
            "\"Das Meisterrad, wie es am Dom des Schiefers gefahren wird. 5.000 Kashes.\"",
            "\"La bici del campeón, la de las carreras de la Cúpula de la Pizarra. 5.000 kashes.\"",
            "\"La bici del campione, quella delle corse alla Cupola dell'Ardesia. 5.000 kashes.\"",
            "\"A bicicleta do campeão, a das corridas da Cúpula da Ardósia. 5000 kashes.\"",
        },
        // (Twinsen's question, his two answers, his sigh at the price -- kashes stop at 999)
        new[]
        {
            "Shall I buy it?",
            "Je l'achète ?",
            "Soll ich es kaufen?",
            "¿La compro?",
            "La compro?",
            "Compro-a?",
        },
        new[]
        {
            "Buy it",
            "L'acheter",
            "Kaufen",
            "Comprarla",
            "Comprarla",
            "Comprá-la",
        },
        new[]
        {
            "Not today",
            "Pas aujourd'hui",
            "Heute nicht",
            "Hoy no",
            "Non oggi",
            "Hoje não",
        },
        new[]
        {
            "That many kashes? I'll never save up that much.",
            "Autant de kashes ? Je n'économiserai jamais autant.",
            "So viele Kashes? So viel spare ich nie zusammen.",
            "¿Tantos kashes? Nunca ahorraré tanto.",
            "Tutti quei kashes? Non risparmierò mai tanto.",
            "Tantos kashes? Nunca vou conseguir poupar tanto.",
        },
        // (the plaques, read out by Twinsen, his own bubble: the penny-farthing, the tandem, the bike on the repair stand, the fitting bike, the
        // jerseys, the wheels -- signs in quotes until 2026-12-26, shown and said by nobody)
        new[]
        {
            "The penny-farthing: the oldest bicycle on Twinsun, they say. One turn of the pedals goes a long way on a wheel that big. Getting off is the hard part.",
            "Le grand-bi : le plus vieux vélo de Twinsun, dit-on. Un tour de pédales mène loin sur une roue pareille. Le plus dur, c'est d'en descendre.",
            "Das Hochrad: das älteste Fahrrad auf Twinsun, sagt man. Eine Pedalumdrehung bringt einen auf so einem Rad weit. Schwierig ist nur das Absteigen.",
            "El velocípedo: la bicicleta más antigua de Twinsun, dicen. Una vuelta de pedales llega lejos con una rueda tan grande. Lo difícil es bajarse.",
            "Il biciclo: la bicicletta più antica di Twinsun, si dice. Un giro di pedali porta lontano con una ruota così grande. Il difficile è scendere.",
            "O biciclo: a bicicleta mais antiga de Twinsun, dizem. Uma volta aos pedais leva longe numa roda tão grande. O difícil é descer.",
        },
        new[]
        {
            "A tandem, built for a couple from the Desert Island who wanted to ride everywhere together. A week later they came back for two bikes.",
            "Un tandem, construit pour un couple de l'île du Désert qui voulait aller partout ensemble. Une semaine plus tard, ils sont revenus chercher deux vélos.",
            "Ein Tandem, gebaut für ein Paar von der Wüsteninsel, das überall zusammen hinfahren wollte. Eine Woche später kamen sie wegen zwei Rädern wieder.",
            "Un tándem, hecho para una pareja de la isla del Desierto que quería ir junta a todas partes. Una semana después volvieron a por dos bicis.",
            "Un tandem, costruito per una coppia dell'isola del Deserto che voleva andare ovunque insieme. Una settimana dopo sono tornati per due bici.",
            "Um tandem, feito para um casal da ilha do Deserto que queria ir a todo o lado junto. Uma semana depois voltaram para levar duas bicicletas.",
        },
        new[]
        {
            "In for repair: a new chain and a puncture. Not for sale.",
            "En réparation : une chaîne neuve et une crevaison. Pas à vendre.",
            "In Reparatur: neue Kette und ein Platten. Unverkäuflich.",
            "En reparación: cadena nueva y un pinchazo. No está a la venta.",
            "In riparazione: catena nuova e una foratura. Non in vendita.",
            "Em reparação: corrente nova e um furo. Não está à venda.",
        },
        new[]
        {
            "The fitting bike. Before a racer's bike is built, the saddle and the bars are set to the rider here.",
            "Le vélo d'ajustement. Avant de construire le vélo d'un coureur, on règle ici la selle et le guidon à sa taille.",
            "Das Anpassungsrad. Bevor ein Rennrad gebaut wird, werden hier Sattel und Lenker auf den Fahrer eingestellt.",
            "La bici de ajuste. Antes de montar la bici de un corredor, aquí se ajustan el sillín y el manillar a su medida.",
            "La bici per la misura. Prima di costruire la bici di un corridore, qui si regolano sella e manubrio su di lui.",
            "A bicicleta de ajuste. Antes de montar a bicicleta de um corredor, aqui ajustam-se o selim e o guiador ao ciclista.",
        },
        new[]
        {
            "Signed jerseys from the racers of the Dome of the Slate. They come in for parts and leave their old shirts behind.",
            "Maillots signés des coureurs du Dôme de l'Ardoise. Ils viennent chercher des pièces et laissent leurs vieux maillots.",
            "Signierte Trikots der Rennfahrer vom Dom des Schiefers. Sie holen Ersatzteile und lassen ihre alten Trikots hier.",
            "Maillots firmados por los corredores de la Cúpula de la Pizarra. Vienen a por piezas y dejan sus maillots viejos.",
            "Maglie firmate dai corridori della Cupola dell'Ardesia. Vengono per i pezzi e lasciano le loro vecchie maglie.",
            "Camisolas assinadas pelos ciclistas da Cúpula da Ardósia. Vêm buscar peças e deixam as camisolas velhas.",
        },
        new[]
        {
            "Wheels of every size. Fitted while you wait.",
            "Des roues de toutes les tailles. Montées pendant que vous attendez.",
            "Räder in jeder Größe. Montage, während Sie warten.",
            "Ruedas de todos los tamaños. Montadas en el momento.",
            "Ruote di ogni misura. Montate mentre aspetti.",
            "Rodas de todos os tamanhos. Montadas na hora.",
        },
        // (the darts players: that stake's more than his purse -- pick a smaller one)
        new[]
        {
            "That's more kashes than you've got, Twinsen. Pick a smaller stake.",
            "C'est plus de kashes que tu n'en as, Twinsen. Choisis une mise plus petite.",
            "Das sind mehr Kashes, als du hast, Twinsen. Such dir einen kleineren Einsatz aus.",
            "Eso son más kashes de los que tienes, Twinsen. Elige una apuesta más pequeña.",
            "Sono più kash di quanti ne hai, Twinsen. Scegli una posta più bassa.",
            "Isso são mais kashes do que tens, Twinsen. Escolhe uma aposta mais pequena.",
        },
        new[]
        {
            "Your purse won't stretch to that one, friend. Pick a smaller stake.",
            "Ta bourse n'ira pas jusque-là, l'ami. Choisis une mise plus petite.",
            "So weit reicht dein Geldbeutel nicht, Freund. Such dir einen kleineren Einsatz aus.",
            "Tu bolsa no da para tanto, amigo. Elige una apuesta más pequeña.",
            "Il tuo borsellino non arriva fin lì, amico. Scegli una posta più bassa.",
            "A tua bolsa não chega para essa, amigo. Escolhe uma aposta mais pequena.",
        },
        // (Citadel Cycles' tags, ten times the price: Twinsen came in with 1,000 kashes or more)
        new[]
        {
            "\"The town bike, with a basket for the shopping. 10,000 kashes.\"",
            "\"Le vélo de ville, avec un panier pour les courses. 10 000 kashes.\"",
            "\"Das Stadtrad, mit Korb für die Einkäufe. 10.000 Kashes.\"",
            "\"La bici de paseo, con cesta para la compra. 10.000 kashes.\"",
            "\"La bici da città, con il cestino per la spesa. 10.000 kashes.\"",
            "\"A bicicleta de cidade, com cesto para as compras. 10000 kashes.\"",
        },
        new[]
        {
            "\"The racing bike. Light as a feather. 20,000 kashes.\"",
            "\"Le vélo de course. Léger comme une plume. 20 000 kashes.\"",
            "\"Das Rennrad. Leicht wie eine Feder. 20.000 Kashes.\"",
            "\"La bici de carreras. Ligera como una pluma. 20.000 kashes.\"",
            "\"La bici da corsa. Leggera come una piuma. 20.000 kashes.\"",
            "\"A bicicleta de corrida. Leve como uma pena. 20000 kashes.\"",
        },
        new[]
        {
            "\"The champion's bike, as raced at the Dome of the Slate. 50,000 kashes.\"",
            "\"Le vélo du champion, celui des courses du Dôme de l'Ardoise. 50 000 kashes.\"",
            "\"Das Meisterrad, wie es am Dom des Schiefers gefahren wird. 50.000 Kashes.\"",
            "\"La bici del campeón, la de las carreras de la Cúpula de la Pizarra. 50.000 kashes.\"",
            "\"La bici del campione, quella delle corse alla Cupola dell'Ardesia. 50.000 kashes.\"",
            "\"A bicicleta do campeão, a das corridas da Cúpula da Ardósia. 50000 kashes.\"",
        },
        // (the velodrome's riders, as they pass: the Comets' pair in red on the inside lane, the Express's in blue on the outside)
        new[]
        {
            "On your left, Twinsen! Can't stop -- Coach is timing every lap!",
            "Attention à gauche, Twinsen ! Je ne peux pas m'arrêter, l'entraîneur chronomètre chaque tour !",
            "Links vorbei, Twinsen! Kann nicht anhalten -- der Trainer stoppt jede Runde!",
            "¡Por la izquierda, Twinsen! No puedo parar: ¡el entrenador cronometra cada vuelta!",
            "Passo a sinistra, Twinsen! Non posso fermarmi: l'allenatore cronometra ogni giro!",
            "Pela esquerda, Twinsen! Não posso parar -- o treinador cronometra cada volta!",
        },
        new[]
        {
            "Mind the boards, Twinsen! I'm on my teammate's wheel -- if I lose it now, I'll never get back on.",
            "Attention à la piste, Twinsen ! Je suis dans la roue de mon coéquipier : si je la perds maintenant, je ne la reprendrai jamais.",
            "Pass auf der Bahn auf, Twinsen! Ich hänge am Hinterrad meines Teamkollegen -- verliere ich es jetzt, komme ich nie wieder ran.",
            "¡Cuidado con la pista, Twinsen! Voy a rueda de mi compañero: si la pierdo ahora, no vuelvo a pillarla.",
            "Attento alla pista, Twinsen! Sono a ruota del mio compagno: se la perdo adesso, non la riprendo più.",
            "Cuidado com a pista, Twinsen! Vou na roda do meu colega de equipa: se a perder agora, nunca mais a apanho.",
        },
        new[]
        {
            "Can't talk -- chasing the Dome's lap record! The Comets held it for three whole days.",
            "Pas le temps de parler, je chasse le record du tour du Dôme ! Les Comets l'ont gardé trois jours entiers.",
            "Keine Zeit zum Reden -- ich jage den Rundenrekord des Doms! Die Comets hatten ihn drei ganze Tage.",
            "¡No puedo hablar, voy a por el récord de vuelta de la Cúpula! Los Comets lo tuvieron tres días enteros.",
            "Non posso parlare, sto inseguendo il record sul giro della Cupola! I Comets l'hanno tenuto per tre giorni interi.",
            "Não posso falar, ando atrás do recorde da volta da Cúpula! Os Comets ficaram com ele três dias inteiros.",
        },
        new[]
        {
            "Fancy a go, Twinsen? Citadel Cycles will fit you a bike. Bring plenty of kashes!",
            "Ça te tente, Twinsen ? Citadel Cycles te trouvera un vélo. Prévois beaucoup de kashes !",
            "Lust auf eine Runde, Twinsen? Citadel Cycles passt dir ein Rad an. Bring jede Menge Kashes mit!",
            "¿Te animas, Twinsen? En Citadel Cycles te ajustarán una bici. ¡Trae muchos kashes!",
            "Ti va di provare, Twinsen? Da Citadel Cycles ti sistemano una bici. Porta un bel po' di kashes!",
            "Queres experimentar, Twinsen? Na Citadel Cycles arranjam-te uma bicicleta. Traz muitos kashes!",
        },
        // (the teams in the infield: the Comets' coach by the finish line with his stopwatch, the Express's, the mechanic at the repair
        // stand, the soigneur with the bag)
        new[]
        {
            "Seven point six a lap. Hold that and the Comets take the Slate Cup this year. Don't tell them I said so.",
            "Sept secondes six au tour. S'ils tiennent ce rythme, les Comets remportent la Coupe de l'Ardoise cette année. Ne leur dis pas que je l'ai dit.",
            "Sieben Komma sechs pro Runde. Halten sie das, holen sich die Comets dieses Jahr den Schiefer-Pokal. Sag ihnen nicht, dass ich das gesagt habe.",
            "Siete segundos y seis décimas por vuelta. Si lo mantienen, los Comets se llevan la Copa de la Pizarra este año. No les digas que lo he dicho.",
            "Sette e sei al giro. Se tengono questo ritmo, quest'anno i Comets vincono la Coppa dell'Ardesia. Non dirgli che l'ho detto.",
            "Sete vírgula seis por volta. Se aguentarem isso, os Comets levam a Taça da Ardósia este ano. Não lhes digas que eu disse isto.",
        },
        new[]
        {
            "The outside line is longer, but that's where legs are made. My Express riders will thank me at the finish.",
            "La ligne extérieure est plus longue, mais c'est là qu'on se fait des jambes. Mes coureurs de l'Express me remercieront à l'arrivée.",
            "Die Außenbahn ist länger, aber dort werden die Beine gemacht. Meine Express-Fahrer werden mir im Ziel danken.",
            "La línea de fuera es más larga, pero ahí es donde se hacen las piernas. Mis corredores del Express me lo agradecerán en la meta.",
            "La linea esterna è più lunga, ma è lì che si fanno le gambe. I miei corridori dell'Express mi ringrazieranno al traguardo.",
            "A linha de fora é mais comprida, mas é lá que se fazem as pernas. Os meus ciclistas do Express vão agradecer-me na meta.",
        },
        new[]
        {
            "Fixed gear, no brakes. You stop when your legs say so -- or when the wall does.",
            "Pignon fixe, pas de freins. On s'arrête quand les jambes le décident... ou quand le mur le décide.",
            "Starrer Gang, keine Bremsen. Man hält an, wenn die Beine es sagen -- oder die Wand.",
            "Piñón fijo, sin frenos. Paras cuando lo dicen tus piernas... o cuando lo dice la pared.",
            "Scatto fisso, niente freni. Ti fermi quando lo dicono le gambe... o quando lo dice il muro.",
            "Carreto fixo, sem travões. Paras quando as pernas mandam... ou quando a parede manda.",
        },
        new[]
        {
            "Water, bananas, liniment, spare socks. Half of every race is in this bag, Twinsen.",
            "De l'eau, des bananes, du liniment, des chaussettes de rechange. La moitié de chaque course est dans ce sac, Twinsen.",
            "Wasser, Bananen, Einreibemittel, Ersatzsocken. Die Hälfte jedes Rennens steckt in dieser Tasche, Twinsen.",
            "Agua, plátanos, linimento, calcetines de repuesto. La mitad de cada carrera está en esta bolsa, Twinsen.",
            "Acqua, banane, linimento, calzini di ricambio. Metà di ogni corsa sta in questa borsa, Twinsen.",
            "Água, bananas, linimento, meias de reserva. Metade de cada corrida está neste saco, Twinsen.",
        },
        // (the people round the hall: along the walkway behind the far straight, on the near floor)
        new[]
        {
            "Go on, Comets! Pedal, pedal, PEDAL!",
            "Allez les Comets ! Pédalez, pédalez, PÉDALEZ !",
            "Los, Comets! Treten, treten, TRETEN!",
            "¡Vamos, Comets! ¡Pedalead, pedalead, PEDALEAD!",
            "Forza Comets! Pedalate, pedalate, PEDALATE!",
            "Força, Comets! Pedalem, pedalem, PEDALEM!",
        },
        new[]
        {
            "I trumpet every time they pass. The riders say it helps. The people beside me say it doesn't.",
            "Je barris à chaque passage. Les coureurs disent que ça les aide. Mes voisins disent que non.",
            "Ich trompete jedes Mal, wenn sie vorbeifahren. Die Fahrer sagen, es hilft. Meine Nachbarn sagen, es hilft nicht.",
            "Barrito cada vez que pasan. Los corredores dicen que les ayuda. Los de al lado dicen que no.",
            "Barrisco ogni volta che passano. I corridori dicono che aiuta. Quelli accanto a me dicono di no.",
            "Barrito sempre que eles passam. Os ciclistas dizem que ajuda. Os meus vizinhos dizem que não.",
        },
        new[]
        {
            "Who'd have thought the old Dome would make such a good velodrome? Best seat on the island.",
            "Qui aurait cru que le vieux Dôme ferait un si beau vélodrome ? La meilleure place de l'île.",
            "Wer hätte gedacht, dass der alte Dom so ein gutes Velodrom abgibt? Der beste Platz auf der Insel.",
            "¿Quién iba a decir que la vieja Cúpula sería tan buen velódromo? El mejor sitio de la isla.",
            "Chi l'avrebbe detto che la vecchia Cupola sarebbe diventata un velodromo così bello? Il posto migliore dell'isola.",
            "Quem diria que a velha Cúpula dava um velódromo tão bom? O melhor lugar da ilha.",
        },
        new[]
        {
            "When I grow up I'm going to ride right at the top of the banking. Higher than everyone!",
            "Quand je serai grand, je roulerai tout en haut du virage. Plus haut que tout le monde !",
            "Wenn ich groß bin, fahre ich ganz oben in der Steilkurve. Höher als alle anderen!",
            "¡De mayor voy a rodar arriba del todo del peralte! ¡Más alto que nadie!",
            "Da grande correrò in cima alla curva sopraelevata. Più in alto di tutti!",
            "Quando for grande, vou andar mesmo lá em cima da curva. Mais alto do que toda a gente!",
        },
        new[]
        {
            "I bring my class here every week. Today's lesson: lean into the turn, children, or you end up in the infield!",
            "J'amène ma classe ici chaque semaine. Leçon du jour : on se penche dans le virage, les enfants, sinon on finit sur la pelouse !",
            "Ich bringe meine Klasse jede Woche hierher. Die Lektion heute: in die Kurve legen, Kinder, sonst landet ihr im Innenraum!",
            "Traigo a mi clase aquí cada semana. Lección de hoy: inclinaos en la curva, niños, ¡o acabaréis en el centro de la pista!",
            "Porto qui la mia classe ogni settimana. Lezione di oggi: in curva ci si piega, bambini, o si finisce nel prato!",
            "Trago a minha turma cá todas as semanas. Lição de hoje: inclinem-se na curva, meninos, senão acabam no meio da pista!",
        },
        new[]
        {
            "Spheros don't ride bikes. We'd just roll off. But we love to watch.",
            "Les Spheros ne font pas de vélo. On roulerait par terre. Mais on adore regarder.",
            "Spheros fahren nicht Rad. Wir würden einfach runterrollen. Aber wir schauen so gern zu.",
            "Los Spheros no montan en bici. Nos caeríamos rodando. Pero nos encanta mirar.",
            "Gli Sphero non vanno in bici. Rotoleremmo giù. Però ci piace un sacco guardare.",
            "Os Spheros não andam de bicicleta. Íamos rolar por ali abaixo. Mas adoramos ver.",
        },
        new[]
        {
            "Fancy a few laps yourself? Our spare bike's just your size.",
            "Ça te dirait de faire quelques tours ? Notre vélo de rechange est pile à ta taille.",
            "Lust auf ein paar Runden? Unser Ersatzrad hat genau deine Größe.",
            "¿Te apetece dar unas vueltas? Nuestra bici de repuesto es justo de tu talla.",
            "Ti va di fare qualche giro? La nostra bici di riserva è proprio della tua misura.",
            "Apetece-te dar umas voltas? A nossa bicicleta de reserva é mesmo do teu tamanho.",
        },
        new[] { "Yes, please!", "Oui, avec plaisir !", "Ja, gern!", "¡Sí, por favor!", "Sì, grazie!", "Sim, por favor!" },
        new[] { "Not today.", "Pas aujourd'hui.", "Heute nicht.", "Hoy no.", "Oggi no.", "Hoje não." },
        new[]
        {
            "There you go, the Comets' red. Lean into the banking and keep pedalling -- bring it back to me when you're done.",
            "Et voilà, le rouge des Comets. Penche-toi dans le virage relevé et pédale -- ramène-le-moi quand tu as fini.",
            "Bitte schön, das Rot der Comets. Leg dich in die Steilkurve und tritt in die Pedale -- bring es mir zurück, wenn du fertig bist.",
            "Aquí la tienes, el rojo de los Comets. Inclínate en el peralte y no dejes de pedalear; devuélvemela cuando acabes.",
            "Ecco qua, il rosso dei Comets. Piegati nella curva sopraelevata e pedala: riportamela quando hai finito.",
            "Aqui tens, o vermelho dos Comets. Inclina-te na curva e continua a pedalar -- devolve-ma quando acabares.",
        },
        new[]
        {
            "Had enough? Shall I take the bike back?",
            "Ça suffit pour aujourd'hui ? Je reprends le vélo ?",
            "Genug für heute? Soll ich das Rad zurücknehmen?",
            "¿Ya has tenido bastante? ¿Te recojo la bici?",
            "Basta così? Riprendo la bici?",
            "Já chega? Fico com a bicicleta?",
        },
        new[] { "Here you go.", "Tenez, la voilà.", "Hier, bitte.", "Aquí tiene.", "Ecco a lei.", "Aqui tem." },
        new[] { "One more lap!", "Encore un tour !", "Noch eine Runde!", "¡Una vuelta más!", "Ancora un giro!", "Mais uma volta!" },
        new[]
        {
            "Not bad for a first go! The Comets could use a rider like you.",
            "Pas mal pour une première fois ! Les Comets auraient bien besoin d'un coureur comme toi.",
            "Nicht schlecht fürs erste Mal! Die Comets könnten einen Fahrer wie dich gebrauchen.",
            "¡Nada mal para ser la primera vez! A los Comets les vendría bien un ciclista como tú.",
            "Niente male per la prima volta! Ai Comets servirebbe un corridore come te.",
            "Nada mal para primeira vez! Os Comets precisavam de um ciclista como tu.",
        },
        // (the Desert's spanner -- RaceTrackStory.SpannerChain: Citadel Cycles' owner and Twinsen)
        new[]
        {
            "A special spanner? I hear those are in high demand. Normally they're 80 kashes, but right now I'm asking 1,000.",
            "Une clé spéciale ? Il paraît qu'on se les arrache. D'habitude, c'est 80 kashes, mais en ce moment j'en demande 1 000.",
            "Ein Spezialschlüssel? Die sind gerade heiß begehrt, habe ich gehört. Normalerweise kosten sie 80 Kashes, aber im Moment verlange ich 1.000.",
            "¿Una llave especial? Dicen que se las quitan de las manos. Normalmente valen 80 kashes, pero ahora mismo pido 1.000.",
            "Una chiave speciale? Ho sentito che vanno a ruba. Di solito costano 80 kashes, ma in questo momento ne chiedo 1.000.",
            "Uma chave especial? Dizem que andam muito procuradas. Normalmente custam 80 kashes, mas agora estou a pedir 1000.",
        },
        new[] { "I'll take it!", "Je la prends !", "Ich nehme ihn!", "¡Me la llevo!", "La prendo!", "Fico com ela!" },
        new[] { "That's far too much.", "C'est beaucoup trop cher.", "Das ist viel zu teuer.", "Es demasiado caro.", "È troppo caro.", "É caro demais." },
        new[]
        {
            "Tell you what: you could run an errand for me instead.",
            "Je te propose autre chose : tu pourrais me rendre un service à la place.",
            "Weißt du was? Du könntest stattdessen etwas für mich erledigen.",
            "Te propongo una cosa: podrías hacerme un recado a cambio.",
            "Facciamo così: potresti invece farmi una commissione.",
            "Façamos assim: podias fazer-me um recado em vez disso.",
        },
        new[]
        {
            "Hmm... On second thoughts, I've changed my mind. Run an errand for me instead.",
            "Hum... À la réflexion, j'ai changé d'avis. Rends-moi plutôt un service.",
            "Hm... Ich hab's mir anders überlegt. Erledige lieber etwas für mich.",
            "Mmm... Pensándolo mejor, he cambiado de idea. Mejor hazme un recado.",
            "Mmm... Ripensandoci, ho cambiato idea. Fammi piuttosto una commissione.",
            "Hum... Pensando melhor, mudei de ideias. Faz-me antes um recado.",
        },
        new[]
        {
            "One of my customers at the velodrome needs some parts for one of their riders' bikes. Take them over there for me, and I'll let you have the spanner for its original price of 80 kashes instead. Don't forget to collect payment!",
            "Un de mes clients au vélodrome a besoin de pièces pour le vélo d'un de ses coureurs. Apporte-les-lui, et je te laisse la clé à son prix normal de 80 kashes. N'oublie pas de te faire payer !",
            "Einer meiner Kunden im Velodrom braucht Teile für das Rad eines seiner Fahrer. Bring sie ihm, und ich lasse dir den Schlüssel zum alten Preis von 80 Kashes. Vergiss nicht, das Geld zu kassieren!",
            "Uno de mis clientes del velódromo necesita unas piezas para la bici de uno de sus corredores. Llévaselas y te dejaré la llave a su precio de siempre, 80 kashes. ¡No olvides cobrarle!",
            "Un mio cliente al velodromo ha bisogno di alcuni pezzi per la bici di uno dei suoi corridori. Portaglieli e ti lascerò la chiave al suo prezzo normale di 80 kashes. Non dimenticare di farti pagare!",
            "Um dos meus clientes do velódromo precisa de umas peças para a bicicleta de um dos ciclistas dele. Leva-lhas e deixo-te a chave pelo preço normal de 80 kashes. Não te esqueças de cobrar!",
        },
        new[]
        {
            "The parts are for the Comets' owner, at the Dome of the Slate. And don't come back without the payment!",
            "Les pièces sont pour le propriétaire des Comets, au Dôme de l'Ardoise. Et ne reviens pas sans l'argent !",
            "Die Teile sind für den Besitzer der Comets, im Dom des Schiefers. Und komm nicht ohne das Geld zurück!",
            "Las piezas son para el dueño de los Comets, en la Cúpula de la Pizarra. ¡Y no vuelvas sin el dinero!",
            "I pezzi sono per il proprietario dei Comets, alla Cupola dell'Ardesia. E non tornare senza i soldi!",
            "As peças são para o dono dos Comets, na Cúpula da Ardósia. E não voltes sem o dinheiro!",
        },
        new[]
        {
            "Here's the Comets' payment for the parts.",
            "Voici le paiement des Comets pour les pièces.",
            "Hier ist das Geld der Comets für die Teile.",
            "Aquí tiene el pago de los Comets por las piezas.",
            "Ecco il pagamento dei Comets per i pezzi.",
            "Aqui está o pagamento dos Comets pelas peças.",
        },
        new[]
        {
            "Good work, Twinsen! As promised: the spanner, for its original 80 kashes. Here you are.",
            "Beau travail, Twinsen ! Comme promis : la clé, à son prix normal de 80 kashes. Voilà pour toi.",
            "Gute Arbeit, Twinsen! Wie versprochen: der Schlüssel, zum alten Preis von 80 Kashes. Bitte schön.",
            "¡Buen trabajo, Twinsen! Como te prometí: la llave, a su precio de siempre, 80 kashes. Aquí tienes.",
            "Ottimo lavoro, Twinsen! Come promesso: la chiave, al suo prezzo normale di 80 kashes. Eccola.",
            "Bom trabalho, Twinsen! Como prometido: a chave, pelo preço normal de 80 kashes. Aqui tens.",
        },
        new[]
        {
            "The spanner's 80 kashes, Twinsen. Come back when you have them: I'll keep it for you.",
            "La clé coûte 80 kashes, Twinsen. Reviens quand tu les auras : je te la garde.",
            "Der Schlüssel kostet 80 Kashes, Twinsen. Komm wieder, wenn du sie hast: Ich lege ihn dir zurück.",
            "La llave cuesta 80 kashes, Twinsen. Vuelve cuando los tengas: te la guardo.",
            "La chiave costa 80 kashes, Twinsen. Torna quando li avrai: te la tengo da parte.",
            "A chave custa 80 kashes, Twinsen. Volta quando os tiveres: guardo-ta.",
        },
        // (the Comets' owner in the velodrome, by his team's tent)
        new[]
        {
            "I own the Comets: the best team on the boards. On a good day.",
            "Je suis le propriétaire des Comets : la meilleure équipe de la piste. Les bons jours.",
            "Mir gehören die Comets: das beste Team auf den Planken. An einem guten Tag.",
            "Soy el dueño de los Comets: el mejor equipo de la pista. En un buen día.",
            "Sono il proprietario dei Comets: la squadra migliore della pista. Nei giorni buoni.",
            "Sou o dono dos Comets: a melhor equipa da pista. Nos dias bons.",
        },
        new[]
        {
            "Parts from Citadel Cycles, for one of your riders' bikes.",
            "Des pièces de chez Citadel Cycles, pour le vélo d'un de vos coureurs.",
            "Teile von Citadel Cycles, für das Rad eines Ihrer Fahrer.",
            "Piezas de Citadel Cycles, para la bici de uno de sus corredores.",
            "Pezzi da Citadel Cycles, per la bici di uno dei suoi corridori.",
            "Peças da Citadel Cycles, para a bicicleta de um dos seus ciclistas.",
        },
        new[]
        {
            "The parts! Good, good. But I can't pay you, Twinsen: I bet all my money on this race, and now one of my riders is injured. Would you step in for me?",
            "Les pièces ! Bien, bien. Mais je ne peux pas te payer, Twinsen : j'ai parié tout mon argent sur cette course, et voilà qu'un de mes coureurs est blessé. Tu voudrais le remplacer ?",
            "Die Teile! Gut, gut. Aber ich kann dich nicht bezahlen, Twinsen: Ich habe mein ganzes Geld auf dieses Rennen gesetzt, und jetzt ist einer meiner Fahrer verletzt. Würdest du für ihn einspringen?",
            "¡Las piezas! Bien, bien. Pero no puedo pagarte, Twinsen: aposté todo mi dinero en esta carrera, y ahora uno de mis corredores se ha lesionado. ¿Correrías en su lugar?",
            "I pezzi! Bene, bene. Ma non posso pagarti, Twinsen: ho scommesso tutti i miei soldi su questa gara, e ora uno dei miei corridori si è infortunato. Correresti al suo posto?",
            "As peças! Ótimo, ótimo. Mas não te posso pagar, Twinsen: apostei todo o meu dinheiro nesta corrida, e agora um dos meus ciclistas está lesionado. Corrias no lugar dele?",
        },
        new[] { "I'll ride!", "Je cours !", "Ich fahre!", "¡Correré!", "Corro io!", "Eu corro!" },
        new[] { "Not now.", "Pas maintenant.", "Jetzt nicht.", "Ahora no.", "Non adesso.", "Agora não." },
        new[]
        {
            "Splendid! The spare bike's yours: three laps, first over the line wins. On your marks!",
            "Formidable ! Le vélo de rechange est à toi : trois tours, le premier sur la ligne gagne. À vos marques !",
            "Großartig! Das Ersatzrad gehört dir: drei Runden, wer zuerst über die Linie fährt, gewinnt. Auf die Plätze!",
            "¡Estupendo! La bici de repuesto es tuya: tres vueltas, gana el primero en cruzar la línea. ¡Preparados!",
            "Splendido! La bici di scorta è tua: tre giri, vince il primo che taglia il traguardo. Ai vostri posti!",
            "Esplêndido! A bicicleta de reserva é tua: três voltas, ganha o primeiro a cortar a meta. Aos vossos lugares!",
        },
        new[]
        {
            "The race can't start without a rider, Twinsen. Say the word when you're ready.",
            "La course ne peut pas commencer sans coureur, Twinsen. Dis-moi quand tu es prêt.",
            "Ohne Fahrer kann das Rennen nicht starten, Twinsen. Sag Bescheid, wenn du so weit bist.",
            "La carrera no puede empezar sin corredor, Twinsen. Avísame cuando estés listo.",
            "La gara non può cominciare senza un corridore, Twinsen. Dimmelo quando sei pronto.",
            "A corrida não pode começar sem ciclista, Twinsen. Diz-me quando estiveres pronto.",
        },
        new[]
        {
            "Ha! I bet on them to lose -- they always lose. Easy money! Here you go, Twinsen: the payment for the parts, and a little extra for yourself.",
            "Ha ! J'avais parié qu'ils perdraient -- ils perdent toujours. De l'argent facile ! Tiens, Twinsen : le paiement des pièces, et un petit supplément pour toi.",
            "Ha! Ich habe auf ihre Niederlage gesetzt -- sie verlieren immer. Leicht verdientes Geld! Hier, Twinsen: das Geld für die Teile, und ein kleines Extra für dich.",
            "¡Ja! Aposté a que perderían: siempre pierden. ¡Dinero fácil! Toma, Twinsen: el pago por las piezas, y un poco más para ti.",
            "Ah! Avevo scommesso che avrebbero perso: perdono sempre. Soldi facili! Ecco, Twinsen: il pagamento per i pezzi, e un piccolo extra per te.",
            "Ah! Apostei que perdiam: perdem sempre. Dinheiro fácil! Toma, Twinsen: o pagamento das peças, e um pequeno extra para ti.",
        },
        new[]
        {
            "We're rich! Filthy, stinking rich! Here's the money for the parts, Twinsen, and a hundred kashes for yourself.",
            "On est riches ! Riches à en crever ! Voici l'argent des pièces, Twinsen, et cent kashes pour toi.",
            "Wir sind reich! Stinkreich! Hier ist das Geld für die Teile, Twinsen, und hundert Kashes für dich.",
            "¡Somos ricos! ¡Asquerosamente ricos! Aquí tienes el dinero de las piezas, Twinsen, y cien kashes para ti.",
            "Siamo ricchi! Ricchi sfondati! Ecco i soldi per i pezzi, Twinsen, e cento kashes per te.",
            "Estamos ricos! Podres de ricos! Aqui tens o dinheiro das peças, Twinsen, e cem kashes para ti.",
        },
        new[]
        {
            "Best bet I ever made. Come and ride for the Comets again some time.",
            "Le meilleur pari de ma vie. Reviens courir pour les Comets un de ces jours.",
            "Die beste Wette meines Lebens. Fahr mal wieder für die Comets.",
            "La mejor apuesta de mi vida. Vuelve a correr con los Comets algún día.",
            "La scommessa migliore della mia vita. Torna a correre per i Comets qualche volta.",
            "A melhor aposta da minha vida. Volta a correr pelos Comets um dia destes.",
        },
        // (the Comets' coach before the race: the spare bike waits on its parts; then the boss's business)
        new[]
        {
            "I'd lend you our spare bike, Twinsen, but it's in bits: we're waiting on parts from Citadel Cycles.",
            "Je te prêterais bien notre vélo de rechange, Twinsen, mais il est en pièces : on attend des pièces de chez Citadel Cycles.",
            "Ich würde dir unser Ersatzrad leihen, Twinsen, aber es ist zerlegt: Wir warten auf Teile von Citadel Cycles.",
            "Te prestaría nuestra bici de repuesto, Twinsen, pero está desmontada: esperamos unas piezas de Citadel Cycles.",
            "Ti presterei la nostra bici di scorta, Twinsen, ma è smontata: aspettiamo dei pezzi da Citadel Cycles.",
            "Emprestava-te a nossa bicicleta de reserva, Twinsen, mas está desmontada: estamos à espera de peças da Citadel Cycles.",
        },
        new[]
        {
            "Parts from Citadel Cycles? That's the boss's business -- he's in the middle, inside the track.",
            "Des pièces de chez Citadel Cycles ? Ça, c'est l'affaire du patron -- il est au milieu, à l'intérieur de la piste.",
            "Teile von Citadel Cycles? Das ist Sache vom Chef -- er steht in der Mitte, innerhalb der Bahn.",
            "¿Piezas de Citadel Cycles? Eso es cosa del jefe: está en el centro, dentro de la pista.",
            "Pezzi da Citadel Cycles? Sono affari del capo: è al centro, dentro la pista.",
            "Peças da Citadel Cycles? Isso é com o patrão: está ao centro, dentro da pista.",
        },
        // (the coffee bar: the owner's offer -- its price CoffeePrice -- short of kashes, a second cup; Twinsen's word, the cup drunk)
        new[]
        {
            "A coffee, Twinsen? Three kashes, and it's the best on the island. Take a stool.",
            "Un café, Twinsen ? Trois kashes, et c'est le meilleur de l'île. Installe-toi sur un tabouret.",
            "Einen Kaffee, Twinsen? Drei Kashes, und es ist der beste der Insel. Setz dich auf einen Hocker.",
            "¿Un café, Twinsen? Tres kashes, y es el mejor de la isla. Siéntate en un taburete.",
            "Un caffè, Twinsen? Tre kashes, ed è il migliore dell'isola. Accomodati su uno sgabello.",
            "Um café, Twinsen? Três kashes, e é o melhor da ilha. Senta-te num banco.",
        },
        new[]
        {
            "Three kashes for a coffee, Twinsen. Come back when your pockets jingle.",
            "Trois kashes le café, Twinsen. Reviens quand tes poches feront du bruit.",
            "Drei Kashes für einen Kaffee, Twinsen. Komm wieder, wenn deine Taschen klimpern.",
            "Tres kashes el café, Twinsen. Vuelve cuando te suenen los bolsillos.",
            "Tre kashes per un caffè, Twinsen. Torna quando ti tintinnano le tasche.",
            "Três kashes o café, Twinsen. Volta quando os teus bolsos tilintarem.",
        },
        new[]
        {
            "One cup's plenty, Twinsen. Any more and you'll be vibrating off that stool!",
            "Une tasse, ça suffit, Twinsen. Une de plus et tu vas vibrer jusqu'à tomber du tabouret !",
            "Eine Tasse reicht, Twinsen. Noch eine, und du vibrierst vom Hocker!",
            "Con una taza basta, Twinsen. ¡Una más y vas a salir vibrando del taburete!",
            "Una tazza basta, Twinsen. Ancora una e schizzerai giù dallo sgabello a forza di tremare!",
            "Uma chávena chega, Twinsen. Mais uma e sais a vibrar desse banco!",
        },
        new[]
        {
            "Mmm, now that's coffee! I feel like I could run right round the island.",
            "Mmm, ça, c'est du café ! J'ai l'impression que je pourrais faire le tour de l'île en courant.",
            "Mmm, das ist mal ein Kaffee! Ich fühle mich, als könnte ich einmal um die ganze Insel laufen.",
            "Mmm, ¡esto sí que es café! Me siento capaz de dar la vuelta a la isla corriendo.",
            "Mmm, questo sì che è caffè! Mi sento capace di fare il giro dell'isola di corsa.",
            "Mmm, isto é que é café! Sinto que era capaz de dar a volta à ilha a correr.",
        },
        // (Raph, before the Wizard has sent Twinsen to him)
        new[]
        {
            "The Weather Wizard? He's been after me all week about my lighthouse. Tell him it can wait -- I'm setting a lap record nobody will ever beat!",
            "Le Mage Météo ? Il me harcèle toute la semaine avec mon phare. Dis-lui que ça peut attendre : je suis en train de battre un record du tour que personne ne battra jamais !",
            "Der Wettermagier? Der liegt mir schon die ganze Woche wegen meines Leuchtturms in den Ohren. Sag ihm, das kann warten -- ich fahre gerade einen Rundenrekord, den keiner je schlagen wird!",
            "¿El Mago Meteo? Lleva toda la semana dándome la lata con mi faro. Dile que puede esperar: ¡estoy marcando un récord de vuelta que nadie batirá jamás!",
            "Il Mago Metereologo? È tutta la settimana che mi assilla per il mio faro. Digli che può aspettare: sto facendo un record sul giro che nessuno batterà mai!",
            "O Mago do Tempo? Passou a semana a chatear-me por causa do meu farol. Diz-lhe que pode esperar: estou a fazer um recorde de volta que ninguém vai bater!",
        },
        // (Raph, his deal told, the gloves not found yet)
        new[]
        {
            "Still no gloves? Then the lighthouse stays locked. Find them, and come and beat my time!",
            "Toujours pas de gants ? Alors le phare reste fermé. Retrouve-les, et viens battre mon temps !",
            "Immer noch keine Handschuhe? Dann bleibt der Leuchtturm zu. Find sie, und dann komm und schlag meine Zeit!",
            "¿Todavía sin guantes? Entonces el faro sigue cerrado. ¡Encuéntralos y ven a batir mi tiempo!",
            "Ancora niente guanti? Allora il faro resta chiuso. Trovali, e vieni a battere il mio tempo!",
            "Ainda sem luvas? Então o farol fica fechado. Encontra-as e vem bater o meu tempo!",
        },
        // (Zoe by the start line, the Wizard not found yet)
        new[]
        {
            "Have you found the Weather Wizard yet, Twinsen? This rain isn't going to stop by itself!",
            "Tu as trouvé le Mage Météo, Twinsen ? Cette pluie ne va pas s'arrêter toute seule !",
            "Hast du den Wettermagier schon gefunden, Twinsen? Dieser Regen hört nicht von allein auf!",
            "¿Ya has encontrado al Mago Meteo, Twinsen? ¡Esta lluvia no va a parar sola!",
            "Hai già trovato il Mago Metereologo, Twinsen? Questa pioggia non smetterà da sola!",
            "Já encontraste o Mago do Tempo, Twinsen? Esta chuva não vai parar sozinha!",
        },
        // (Mr. Paul at the start line, before Raph's deal)
        new[]
        {
            "Only Raph's mad enough to lap my track in this weather. He's been at it since breakfast.",
            "Il n'y a que Raph d'assez fou pour tourner sur mon circuit par ce temps. Il y est depuis le petit-déjeuner.",
            "Nur Raph ist verrückt genug, bei diesem Wetter auf meiner Strecke zu fahren. Er dreht seit dem Frühstück seine Runden.",
            "Solo Raph está lo bastante loco para dar vueltas a mi circuito con este tiempo. Lleva en ello desde el desayuno.",
            "Solo Raph è abbastanza matto da girare sulla mia pista con questo tempo. È lì dalla colazione.",
            "Só o Raph é maluco o bastante para dar voltas à minha pista com este tempo. Anda nisto desde o pequeno-almoço.",
        },
        // (Flick, the marshal, before Raph's deal)
        new[]
        {
            "I'm the School of Magic's assistant, but on race days I'm the marshal. Not that anyone's racing in this rain -- except Raph, of course.",
            "Je suis l'assistante de l'École de Magie, mais les jours de course, je suis commissaire. Enfin, personne ne court sous cette pluie... sauf Raph, bien sûr.",
            "Ich bin die Assistentin der Zauberschule, aber an Renntagen bin ich Rennkommissarin. Nicht, dass bei diesem Regen jemand fährt ... außer Raph natürlich.",
            "Soy la ayudante de la Escuela de Magia, pero los días de carrera soy la comisaria. Aunque con esta lluvia nadie corre... salvo Raph, claro.",
            "Sono l'assistente della Scuola di Magia, ma nei giorni di gara faccio la commissaria. Non che qualcuno corra con questa pioggia... a parte Raph, s'intende.",
            "Sou a assistente da Escola de Magia, mas em dias de corrida sou a comissária. Não que alguém corra com esta chuva... a não ser o Raph, claro.",
        },
        // (Mr. Paul's lesson: the car stopped by the start line, chapter 1)
        new[]
        {
            "Whoa there, Twinsen! First time on my circuit in that car? Let an old racer give you a few tips before you wrap it round a tree.",
            "Holà, Twinsen ! C'est ta première fois sur mon circuit avec cette voiture ? Laisse un vieux pilote te donner quelques conseils avant que tu l'enroules autour d'un arbre.",
            "Langsam, Twinsen! Zum ersten Mal mit dem Wagen auf meiner Strecke? Lass dir von einem alten Rennfahrer ein paar Tipps geben, bevor du ihn um einen Baum wickelst.",
            "¡Para, Twinsen! ¿Es tu primera vez en mi circuito con ese coche? Deja que un viejo piloto te dé unos consejos antes de que lo estampes contra un árbol.",
            "Piano, Twinsen! È la prima volta sulla mia pista con quella macchina? Lascia che un vecchio pilota ti dia qualche consiglio prima che tu la avvolga attorno a un albero.",
            "Calma aí, Twinsen! É a primeira vez na minha pista com esse carro? Deixa um velho piloto dar-te umas dicas antes que o enroles numa árvore.",
        },
        new[]
        {
            "Corners first. Don't brake for a bend: hold the handbrake and let the back end slide round. Once you have the knack it's much quicker.",
            "D'abord les virages. Ne freine pas dans une courbe : garde le frein à main et laisse l'arrière glisser. Une fois le coup pris, c'est bien plus rapide.",
            "Zuerst die Kurven. Bremse nicht vor einer Kurve: Halte die Handbremse und lass das Heck herumrutschen. Wenn du den Dreh raushast, ist das viel schneller.",
            "Primero, las curvas. No frenes en una curva: mantén el freno de mano y deja que la parte trasera derrape. Cuando le cojas el truco, es mucho más rápido.",
            "Prima le curve. Non frenare in curva: tieni il freno a mano e lascia scivolare il retro. Quando ci prendi la mano, è molto più veloce.",
            "Primeiro, as curvas. Não travas numa curva: seguras o travão de mão e deixas a traseira deslizar. Quando apanhares o jeito, é muito mais rápido.",
        },
        new[]
        {
            "Keep the slide going and sparks fly from the back wheels: yellow, then green, then fire. Let go as the road straightens out and you get a mini-turbo. The longer the slide, the bigger the turbo.",
            "Tiens la glissade et des étincelles jaillissent des roues arrière : jaunes, puis vertes, puis du feu. Lâche quand la route se redresse et tu as un mini-turbo. Plus la glissade est longue, plus le turbo est fort.",
            "Halte den Drift, und aus den Hinterrädern sprühen Funken: erst gelb, dann grün, dann Feuer. Lass los, wenn die Straße wieder gerade wird, und du bekommst einen Mini-Turbo. Je länger der Drift, desto stärker der Turbo.",
            "Mantén el derrape y saltarán chispas de las ruedas traseras: amarillas, luego verdes, luego fuego. Suelta cuando la carretera se enderece y tendrás un mini-turbo. Cuanto más largo el derrape, mayor el turbo.",
            "Tieni la derapata e dalle ruote posteriori volano scintille: gialle, poi verdi, poi fuoco. Lascia quando la strada si raddrizza e avrai un mini-turbo. Più lunga la derapata, più forte il turbo.",
            "Mantém a derrapagem e saltam faíscas das rodas de trás: amarelas, depois verdes, depois fogo. Larga quando a estrada endireitar e ganhas um mini-turbo. Quanto mais longa a derrapagem, maior o turbo.",
        },
        new[]
        {
            "And over a jump, tap the handbrake while you're in the air. That's a trick, and the car lands with a boost. One trick a jump, mind!",
            "Et sur un tremplin, appuie sur le frein à main pendant que tu es en l'air. C'est une figure, et la voiture atterrit avec un boost. Une seule figure par saut, attention !",
            "Und bei einem Sprung tippst du in der Luft kurz die Handbremse an. Das ist ein Trick, und der Wagen landet mit einem Schub. Aber nur ein Trick pro Sprung!",
            "Y en un salto, pulsa el freno de mano mientras estás en el aire. Eso es un truco, y el coche aterriza con un impulso. ¡Ojo, un truco por salto!",
            "E su un salto, premi il freno a mano mentre sei in aria. È un'acrobazia, e la macchina atterra con una spinta. Un'acrobazia per salto, però!",
            "E num salto, toca no travão de mão enquanto estás no ar. É uma manobra, e o carro aterra com um impulso. Só uma manobra por salto, atenção!",
        },
        new[]
        {
            "One more for race day: on the grid, put your foot down just before GO and you'll leave with a boost. Too early and you get nothing. Off you go, then -- show me what you've learnt!",
            "Un dernier pour les jours de course : sur la grille, accélère juste avant le départ et tu partiras avec un boost. Trop tôt, et tu n'as rien. Allez, file -- montre-moi ce que tu as appris !",
            "Noch einer für den Renntag: Gib in der Startaufstellung kurz vor dem LOS Gas, dann startest du mit einem Schub. Zu früh, und du bekommst nichts. Und jetzt los -- zeig mir, was du gelernt hast!",
            "Uno más para el día de carrera: en la parrilla, acelera justo antes de la salida y saldrás con un impulso. Demasiado pronto y no consigues nada. ¡Venga, adelante -- enséñame lo que has aprendido!",
            "Un'ultima cosa per il giorno di gara: sulla griglia, accelera appena prima del via e partirai con una spinta. Troppo presto e non ottieni niente. Su, vai -- fammi vedere cosa hai imparato!",
            "Mais uma para o dia da corrida: na grelha, acelera mesmo antes da partida e sais com um impulso. Cedo demais e não ganhas nada. Vai lá, então -- mostra-me o que aprendeste!",
        },
        new[]
        {
            "Thanks, Mr. Paul! Slide, sparks, let go -- and a tap in the air. I'll give it a try.",
            "Merci, M. Paul ! Glisser, les étincelles, lâcher -- et un petit coup en l'air. Je vais essayer.",
            "Danke, Herr Paul! Driften, Funken, loslassen -- und in der Luft kurz antippen. Ich probier's aus.",
            "¡Gracias, señor Paul! Derrapar, chispas, soltar... y un toque en el aire. Voy a probarlo.",
            "Grazie, signor Paul! Derapare, scintille, lasciare -- e un colpetto in aria. Ci provo.",
            "Obrigado, Sr. Paul! Derrapar, faíscas, largar -- e um toque no ar. Vou experimentar.",
        },
        new[]
        {
            "Goodnight, Twinsen. I'll put the candle out.",
            "Bonne nuit, Twinsen. J'éteins la bougie.",
            "Gute Nacht, Twinsen. Ich mache die Kerze aus.",
            "Buenas noches, Twinsen. Ya apago yo la vela.",
            "Buonanotte, Twinsen. Spengo io la candela.",
            "Boa noite, Twinsen. Eu apago a vela.",
        },
        new[]
        {
            "A ball, you say? Mine's been locked up at home ever since the last window.",
            "Une balle, vous dites ? La mienne est sous clé à la maison depuis la dernière fenêtre.",
            "Ein Ball, sagen Sie? Meiner liegt zu Hause unter Verschluss, seit der letzten Fensterscheibe.",
            "¿Una pelota, dice? La mía está bajo llave en casa desde la última ventana.",
            "Una palla, dice? La mia è sotto chiave a casa dall'ultima finestra.",
            "Uma bola, diz a senhora? A minha está fechada à chave em casa desde a última janela.",
        },
        new[]
        {
            "Zoe, have you seen my magic ball?",
            "Zoé, tu n'as pas vu ma balle magique ?",
            "Zoe, hast du meinen magischen Ball gesehen?",
            "Zoe, ¿has visto mi bola mágica?",
            "Zoe, hai visto la mia sfera magica?",
            "Zoe, viste a minha bola mágica?",
        },
        new[]
        {
            "In the little room behind the bedroom, where I locked it after the last window. The key's never far from the door. And mind the glass this time!",
            "Dans la petite pièce derrière la chambre : je l'y ai enfermée après la dernière fenêtre. La clé n'est jamais loin de la porte. Et attention aux vitres, cette fois !",
            "In der kleinen Kammer hinter dem Schlafzimmer, da habe ich ihn nach der letzten Fensterscheibe eingeschlossen. Der Schlüssel ist nie weit von der Tür. Und pass diesmal auf die Scheiben auf!",
            "En el cuartito de detrás del dormitorio: la encerré allí después de la última ventana. La llave nunca está lejos de la puerta. ¡Y esta vez, cuidado con los cristales!",
            "Nella stanzetta dietro la camera da letto: l'ho chiusa lì dopo l'ultima finestra. La chiave non è mai lontana dalla porta. E stavolta attento ai vetri!",
            "No quartinho atrás do quarto: fechei-a lá depois da última janela. A chave nunca está longe da porta. E desta vez, cuidado com os vidros!",
        },
        new[]
        {
            "And if anybody asks, I'm never up in the meadow with that cow. You could only see it from the top of the lighthouse anyway, through a good telescope. And who'd do that?",
            "Et si on te demande, je ne vais jamais dans le pré avec cette vache. De toute façon, ça ne se verrait que du haut du phare, avec un bon télescope. Et qui ferait ça ?",
            "Und falls jemand fragt: Ich bin nie mit dieser Kuh auf der Wiese. Das könnte man sowieso nur oben vom Leuchtturm aus sehen, mit einem guten Fernrohr. Und wer macht so was schon?",
            "Y si alguien pregunta, yo nunca voy al prado con esa vaca. De todos modos, solo se vería desde lo alto del faro, con un buen telescopio. ¿Y quién haría eso?",
            "E se qualcuno lo chiede, io non vado mai nel prato con quella mucca. Tanto si vedrebbe solo dalla cima del faro, con un buon telescopio. E chi lo farebbe mai?",
            "E se alguém perguntar, eu nunca vou ao prado com aquela vaca. De qualquer forma, só se veria do alto do farol, com um bom telescópio. E quem é que faria isso?",
        },
        new[]
        {
            "And straight home, Twinsen. They say there's singing in the Tralu's caves of an evening. With drink banned on the whole island!",
            "Et tout droit à la maison, Twinsen. On dit que le soir, ça chante dans les grottes du Tralu. Alors que l'alcool est interdit sur toute l'île !",
            "Und geradewegs nach Hause, Twinsen. Abends soll in den Höhlen des Tralu gesungen werden. Wo doch auf der ganzen Insel Alkohol verboten ist!",
            "Y derechito a casa, Twinsen. Dicen que por la noche se canta en las cuevas del Tralu. ¡Con la bebida prohibida en toda la isla!",
            "E dritto a casa, Twinsen. Dicono che la sera si canta nelle grotte del Tralu. Con l'alcol vietato su tutta l'isola!",
            "E direitinho para casa, Twinsen. Dizem que à noite se canta nas grutas do Tralu. Com a bebida proibida na ilha inteira!",
        },
    };

    // The new lines into a language's bank from `first` on (`words`: their column), the pharmacist's price in the game's own words there.
    private static void AddChapterTexts(HqrArchive text, int lang, Lba2TextBank bank, int first, byte attribute, int words)
    {
        AddTexts(bank, first, attribute, ChapterLines, words);
        // (chapter 1's evening's after them: RaceTrackStory.Evening.cs)
        AddTexts(bank, first + ChapterLines.Length, attribute, EveningLines, words);
        // (the darts players' after those: Citadel/RaceTrackStory.Darts.cs; then CitadelLaterLines)
        AddTexts(bank, first + ChapterLines.Length + EveningLines.Length, attribute, DartsTalkLines, words);
        AddTexts(bank, first + ChapterLines.Length + EveningLines.Length + DartsTalkLines.Length, attribute, CitadelLaterLines, words);
        if (Lba2TextBank.Load(text, lang, DesertTexts).Find(DesertGallicPrice) is { } own && bank.Find(first + (int)ChapterLine.GallicPrice) is { } price)
            price.Bytes = own.Bytes;
    }

    // What the steps share: the folder's scenes (as built, and before any build), the two tracks and what their scenes were given, the
    // log, RaceTrackStory.Apply's Edit and Add, and the lines' text ids.
    private sealed record StoryParts(SceneStore Store, SceneStore Originals, RaceTrackReport Storm, RaceTrackReport Town,
        RaceTrackScenes.Result Scenes, RaceTrackScenes.Result TownScenes, List<string> Log,
        Action<int, string, Func<SceneModel, Action<SceneScripts>>> Edit, Func<SceneModel, SceneActorModel, string, Action<SceneScripts>> Add,
        Func<ChapterLine, int> Say, Func<Line, int> Said);

    // `what` found in a script, whatever the spaces and line breaks between its words, and replaced once
    // the museum security room's door and red button (the game's actors 5 and 6 of scene 15, the button's state its cell variable 2, its
    // click), the mop's bucket on the floor between the door and the button (as far from the button as the handle reaches), its fall's
    // first track label
    private const int MuseumDoor = 5, MuseumButton = 6, MuseumButtonState = 2, MuseumButtonSample = 362, MopLabel = 10;
    // (the museum's door grobo, entity 59: his animation with an arm straight up -- its third keyframe -- for "Fail FunFrock!")
    private const int GuardArmUp = 178;
    private static readonly (int X, int Y, int Z) MopFoot = (10728 - (int)Citadel.CitadelProps.MopButton.X, 2560, 14815 - (int)Citadel.CitadelProps.MopButton.Z);

    private static string Loose(string text, string what, string with)
    {
        var pattern = string.Join(@"\s*", what.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape));
        var m = Regex.Match(text, pattern);
        if (!m.Success) throw new NotTheGames($"no \"{what.Split('\n')[0].Trim()}\"");
        return text[..m.Index] + with + text[(m.Index + m.Length)..];
    }

    // The nearest place to an island cell clear of every road of a track by `clear` cells, on its ground (the sea's out), and out of the
    // island's search zones (Givers): searched outward ring by ring, half a cell at a time, up to `reach` cells. Null when there's none.
    private static (double X, double Z, double Y)? OffRoad(RaceTrackReport report, double x, double z, double clear, double reach = 10, Func<double, double, bool>? ok = null)
    {
        if (report.GroundAfter is not { } ground) return null;
        for (var r = 0.0; r <= reach; r += 0.5)
        {
            var steps = r == 0 ? 1 : (int)Math.Ceiling(2 * Math.PI * r / 0.5);
            for (var k = 0; k < steps; k++)
            {
                double a = 2 * Math.PI * k / steps, px = x + r * Math.Sin(a), pz = z + r * Math.Cos(a);
                if (OffRoads(report, px, pz) < clear) continue;
                if (givers.Any(b => px > b.X0 - GiverGap && px < b.X1 + GiverGap && pz > b.Z0 - GiverGap && pz < b.Z1 + GiverGap)) continue;
                if (ok is not null && !ok(px, pz)) continue;
                var g = ground(px, pz);
                if (g < 200) continue;
                return (px, pz, g);
            }
        }
        return null;
    }

    // The island's search zones (its outside scenes' zones of type 4: a bin, a barrel, a vase -- Action there is Twinsen searching it, and
    // no one standing in one can be talked to: the Tavern's front is one), in island cells; and how far a person stands from them
    private static List<(double X0, double Z0, double X1, double Z1)> givers = new();
    private const double GiverGap = 0.75;
    private static List<(double X0, double Z0, double X1, double Z1)> Givers(SceneStore store)
    {
        var boxes = new List<(double, double, double, double)>();
        for (var s = RaceTrackIsland.Citadel.FirstScene; s <= RaceTrackIsland.Citadel.LastScene; s++)
        {
            if (!store.SceneExists(s)) continue;
            var m = store.Load(s);
            if (m.CubeMode != 1) continue;
            foreach (var zn in m.Zones.Where(zn => zn.Type == 4))
                boxes.Add((m.CubeX * 64 + zn.X0 / 512.0, m.CubeY * 64 + zn.Z0 / 512.0, m.CubeX * 64 + zn.X1 / 512.0, m.CubeY * 64 + zn.Z1 / 512.0));
        }
        return boxes;
    }

    // ... facing another place
    private static (double X, double Z, double Y, int Beta) Facing((double X, double Z, double Y) at, double x, double z) =>
        (at.X, at.Z, at.Y, RaceTrackMath.Turn(Math.Atan2(x - at.X, z - at.Z)));

    // The island's outside scene whose cube holds an island cell (-1: none)
    private static int OutsideScene(SceneStore store, double x, double z)
    {
        for (var s = RaceTrackIsland.Citadel.FirstScene; s <= RaceTrackIsland.Citadel.LastScene; s++)
        {
            if (!store.SceneExists(s)) continue;
            var m = store.Load(s);
            if (m.CubeMode == 1 && m.CubeX == (int)Math.Floor(x / 64) && m.CubeY == (int)Math.Floor(z / 64)) return s;
        }
        return -1;
    }

    // A talker: someone who says what `talk` says when Twinsen, on foot, presses Action within `reach` of them -- while `when` holds when
    // the scene starts (and gone otherwise). `extra`: more of the life script, each frame.
    private static string Talker(string when, string talk, int reach = 1500, string extra = "") => $@"void comportement_0()
{{
    if ({when})
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
{extra}    swif (1 == action())
    {{
        if ({reach} > distance(0) && {Driving} != comportement_hero())
        {{
{talk}
        }}
    }}
}}
";

    // An actor of the game's, copied (null when the scene or actor isn't there)
    private static SceneActorModel? Copy(SceneStore originals, int scene, int actor) =>
        originals.SceneExists(scene) ? originals.Load(scene).Actors.ElementAtOrDefault(actor)?.Clone() : null;
    private static SceneActorModel? CopyOf(SceneStore originals, int scene, int entity) =>
        originals.SceneExists(scene) ? originals.Load(scene).Actors.Skip(1).FirstOrDefault(a => a.Entity == entity)?.Clone() : null;

    // The pharmacy (scene 22) once the thief is caught: the game's exchange -- Twinsen asking for something for his hands, the customer's
    // "bring back my umbrella", and the thief walking in and taking it -- plays while var 57 (the game's umbrella) is under 3; the story's
    // thief gives the umbrella back in the sewers (Q_THIEF 5) and never moves var 57, so caught first, the theft played after it. The
    // user, 2026-11-07: "it's possible to find the customer's umbrella before it's stolen" (in the sewers). Now the exchange and the
    // theft are for while the thief is still out there (Q_THIEF under GlovesBack): Tim has already told of the umbrella he snatched there.
    // (and since 2026-11-30 only once he knows his gloves are gone, Q_GLOVES 2: "Somebody stole my driving gloves" was his first word to the
    // pharmacist before anyone had told him he needed them -- the user, "remove the references to Twinsen's driving gloves until he realises
    // he needs them". Before, his hello and her own line; the theft waits for then)
    private static void PharmacyAfterThief(StoryParts p) => p.Edit(Pharmacy, "the pharmacy: the gloves and the umbrella's exchange, and the theft, only while the thief is still out there", _ => scripts =>
    {
        var hero = scripts.GetText(0, ScriptKind.Life);
        var still = $"{GlovesBack} > var_game({QThief})";
        var hunting = $"{GlovesGone} == var_game({QGloves})";
        var n = Regex.Matches(hero, @"if \(3 > var_game\(57\)\)").Count;
        if (n < 2) throw new NotTheGames("the pharmacy's exchange");
        hero = Regex.Replace(hero, @"if \(3 > var_game\(57\)\)", $"if (3 > var_game(57) && {hunting})");
        hero = Loose(hero, "if (20 == l_track_obj(6) || 102 == l_track_obj(6))", $"if ((20 == l_track_obj(6) || 102 == l_track_obj(6)) && {hunting})");
        scripts.SetText(0, ScriptKind.Life, hero);
        scripts.SetText(Pharmacist, ScriptKind.Life, Loose(scripts.GetText(Pharmacist, ScriptKind.Life),
            "if (0 == var_game(57))\n{\nmessage(246);\nset_var_cube(3, 1);\nclr_holo_pos(22);\nset_dir_obj(6, MOVE_FOLLOW, 0);\nset_comportement_obj(6, comportement_3);\nset_track_obj(6, label_30);\nset_comportement(comportement_3);\n}",
            $"if (0 == var_game(57))\n{{\nif ({hunting})\n{{\nmessage(246);\nset_var_cube(3, 1);\nclr_holo_pos(22);\nset_dir_obj(6, MOVE_FOLLOW, 0);\nset_comportement_obj(6, comportement_3);\nset_track_obj(6, label_30);\nset_comportement(comportement_3);\n}}\n}}"));
        // (and the thief caught before the theft has played here -- var 57 still 0 -- the story's theft has happened all the same, Tim told
        // of it: the umbrella gone from its stand by the door (the sprite, actor 2), the game's customer and the thief not here -- her copy,
        // PharmacyCustomer, in her place to take it back. The user, 2026-11-20: "if twinsen gets the umbrella from the thief and returns to
        // the sphero in the pharmacy and attempts to give her the umbrella she has no reaction. The umbrella also shows in the stand")
        var caught = $"{GlovesBack} <= var_game({QThief})";
        scripts.SetText(UmbrellaStand, ScriptKind.Life, Loose(scripts.GetText(UmbrellaStand, ScriptKind.Life),
            "if (0 != var_game(57))", $"if (0 != var_game(57) || {caught})"));
        scripts.SetText(PharmacyCustomerActor, ScriptKind.Life, Loose(scripts.GetText(PharmacyCustomerActor, ScriptKind.Life),
            "if (3 > var_game(51) && 0 == var_game(57))", $"if (3 > var_game(51) && 0 == var_game(57) && {still})"));
        scripts.SetText(PharmacyThief, ScriptKind.Life, Loose(scripts.GetText(PharmacyThief, ScriptKind.Life),
            "if (3 < var_game(51) || 0 < var_game(57))", $"if (3 < var_game(51) || 0 < var_game(57) || {caught})"));
    });
    private const int UmbrellaStand = 2, PharmacyThief = 7;

    // The pharmacy's customer back in out of the rain after chasing the thief (the user, 2026-11-10: "Let's have her coming back into the
    // pharmacy after chasing the thief so she can stay dry"; "The umbrella can go back to the pharmacy customer. Let's have her offer this
    // as a tip to Twinsen 'If you add two vials of gallic acid to your vehicle it'll help it go at rocket speed' -- we're not actually
    // changing the car, it's a reference to a community joke"). The game's (actor 6) follows the thief out and is gone for good once the
    // umbrella is taken (var 57); a copy of her stands where she stood, from the next visit on: the umbrella given back -- the thief's,
    // found in the sewers (item 20) -- her thanks and her tip (Q_THIEF UmbrellaBack: Tim off to the secret bar, as before); before it,
    // her deal again (the game's 254).
    private const int PharmacyCustomerActor = 6;
    private static void PharmacyCustomer(StoryParts p)
    {
        var customer = Copy(p.Originals, Pharmacy, PharmacyCustomerActor);
        if (customer is null) { p.Log.Add("the pharmacy's customer back in left out: no customer (scene 22's actor 6)"); return; }
        // (here once the umbrella's taken: the theft played here, or the thief caught before it did -- PharmacyAfterThief; the umbrella
        // given back by Action or by using it from the inventory on her, the user, 2026-11-20: "attempts to give her the umbrella she has
        // no reaction")
        var thanks = $@"                message({EveningId(p.Say, EveningLine.CustomerThanks)});
                message({EveningId(p.Say, EveningLine.CustomerTip)});
                set_var_game({Umbrella}, 0);
                set_var_game({QThief}, {UmbrellaBack});";
        p.Edit(Pharmacy, "the pharmacy's customer back in out of the rain once the umbrella's taken: it given back, her thanks and her tip", model =>
            p.Add(model, customer, Talker($"(0 != var_game(57) || {GlovesBack} <= var_game({QThief})) && 3 > chapter()", $@"            if (0 < var_game({Umbrella}) && {UmbrellaBack} > var_game({QThief}))
            {{
{thanks}
            }}
            else if ({UmbrellaBack} == var_game({QThief}))
            {{
                message({EveningId(p.Say, EveningLine.CustomerTip)});
            }}
            else
            {{
                message(254);
            }}", 1500, $@"    swif (1 == use_inventory({Umbrella}))
    {{
        if (1500 > distance(0) && 0 < var_game({Umbrella}) && {UmbrellaBack} > var_game({QThief}))
        {{
{thanks}
        }}
    }}
")));
    }

    // The thief's footprints in the painter's wet paint (the user, 2026-11-10: "the story outline mentions Twinsen following the thief's paint
    // footsteps through the sewers, but these don't exist, nor does the painter's line about them" -- the line, "...trod on my wet paint.
    // Follow the footprints.", is the painter's second): a trail of painted prints (CitadelProps.Footprints, a pair a stride) from the
    // painter's walkway the way the thief went -- through the doorway down onto the big walkway, across it, over the water on the floating logs (no
    // prints on the water) to the far tunnel's door (scene 17, Demo96Rooms' way), then on through the far halls to the dead end where he's cornered (scene 18) -- each
    // pair on the floor there (the scene's grid), turned the way he ran, walked over (no collisions). From his going down the hatch (Q_THIEF
    // ThiefDown), in chapter 1.
    // (not one long trail -- the user, 2026-11-12: "We don't need one long continuous path of steps, just enough in each scene for the user to be
    // able to follow a trail of bread crumbs" -- a few prints at a time where the way goes on: on the painter's walkway, the way he went to
    // the water's edge; up the far tunnel's stairs from their bottom step and through its door ("instead let's have them leading up from the
    // bottom step and through the door"); and in the far halls at their turns, to the dead end)
    private static readonly (int Scene, (int X, int Y, int Z)[][] Crumbs)[] ThiefCrumbs =
    {
        (Sewers, new[]
        {
            new[] { (20224, 1536, 16128), (18432, 1536, 19200), (17664, 1536, 20992) },
            new[] { (1536, 512, 13824), (1536, 512, 12800), (1536, 768, 11904), (1536, 1024, 11392), (1536, 1280, 10496), (768, 1280, 9984), (256, 1280, 9984) },
        }),
        (FarSewer, new[]
        {
            new[] { (31860, 1280, 2632), (29696, 1280, 2700) },
            new[] { (27392, 1280, 2400), (27392, 1280, 1280), (25600, 1280, 1280) },
            new[] { (17408, 1280, 1280), (16128, 1280, 1280), (16128, 1280, 1792), (14848, 1280, 1792) },
            new[] { (13568, 1280, 2048), (13056, 1280, 2300) },
        }),
    };
    // (the long way once laid end to end -- kept for its places)
    private static readonly (int Scene, (int X, int Y, int Z)[] Way)[] ThiefWay =
    {
        (Sewers, new[] { (17664, 1536, 15616), (17152, 1536, 15616), (17152, 1536, 18688), (16640, 1280, 18688), (16128, 1024, 18688), (13568, 1024, 18688),
                         (13568, 1024, 15616), (9472, 1024, 15616), (9472, 1024, 15104), (8448, 1024, 15104), (8448, 1024, 9984), (768, 1024, 9984) }),
        (FarSewer, new[] { (31860, 1280, 2632), (27392, 1280, 2816), (27392, 1280, 1280), (16128, 1280, 1280), (16128, 1280, 1792), (13568, 1280, 1792),
                           (13568, 1280, 2304), (13056, 1280, 2300) }),
    };
    private const int TrailStride = 768;
    internal const int WalkOverArmour = 118;
    private static void ThiefTrail(StoryParts p)
    {
        foreach (var (scene, crumbs) in ThiefCrumbs)
            p.Edit(scene, $"the thief's painted footprints, {crumbs.Length} short trails of breadcrumbs", model =>
            {
                var backend = new LBAAssembler.Grids.Lba2GridBackend(p.Store.Directory);
                var shape = backend.GridOfScene(scene) is { } g ? LBAAssembler.Grids.Lba2GridBackend.ToLba1Shape(backend.RawGrid(g)) : null;
                // (the floor under a place: of the column's floors he could stand on -- a brick, three free layers over it -- the one nearest
                // the height the way says he walks at: not the top of the wall beside it)
                // (none -- no print -- where no floor is within two layers of it: the sewer's water, which he crossed on the floating logs)
                int? Floor(int x, int y, int z)
                {
                    if (shape is null) return y;
                    int cx = Math.Clamp(x / 512, 0, 63), cz = Math.Clamp(z / 512, 0, 63);
                    bool Solid(int layer) => layer is >= 0 and < 25 && LBAAssembler.Lba1.Lba1GridEdit.Get(shape, cx, layer, cz).Block != 0;
                    int? best = null;
                    for (var t = 1; t < 23; t++)
                        if (Solid(t - 1) && !Solid(t) && !Solid(t + 1) && !Solid(t + 2) && (best is null || Math.Abs(t * 256 - y) < Math.Abs(best.Value - y))) best = t * 256;
                    return best is { } f && Math.Abs(f - y) <= 512 ? f : null;
                }
                var edits = new List<Action<SceneScripts>>();
                foreach (var way in crumbs)
                {
                var carry = TrailStride / 2.0;
                for (var i = 0; i + 1 < way.Length; i++)
                {
                    var (a, c) = (way[i], way[i + 1]);
                    double dx = c.X - a.X, dz = c.Z - a.Z, len = Math.Sqrt(dx * dx + dz * dz);
                    if (len < 1) continue;
                    var beta = RaceTrackMath.Turn(Math.Atan2(dx, dz));
                    for (var t = carry; t < len; t += TrailStride)
                    {
                        int x = (int)Math.Round(a.X + dx * t / len), z = (int)Math.Round(a.Z + dz * t / len);
                        if (Floor(x, a.Y, z) is not { } floor) continue;
                        var print = Citadel.CitadelProps.Actor(Citadel.CitadelProps.Footprints, x, floor, z, beta);
                        print.Armor = WalkOverArmour;   // (walked over: RACEMOD.CPP RaceMod_NoCollide -- as boxes they stopped him dead)
                        edits.Add(p.Add(model, print, $@"void comportement_0()
{{
    if (2 > chapter() && {ThiefDown} <= var_game({QThief}))
    {{
        obj_col(0);
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
}}
"));
                        carry = t + TrailStride - len;
                    }
                    if (carry < 0) carry = 0;
                }
                }
                return scripts => { foreach (var e in edits) e(scripts); };
            });
    }

    // The Weather Wizard's tent (scene 21): the game's trade of the Incandescent Pearl for the Ring of Lightning (item 19) -- its slot is
    // the story's errands' now (RaceTrackStory.Errands.cs). The trade is never started: the pearl stays Twinsen's and nothing gives 19.
    private static void WizardNoRing(StoryParts p) => p.Edit(WizardTent, "the Weather Wizard's tent: no Ring of Lightning for the pearl (item 19 is the errands' slot)", _ => scripts =>
    {
        var hero = scripts.GetText(0, ScriptKind.Life);
        hero = Loose(hero, "if (1 == var_game(169) && 1 == use_inventory(5))", "if (0 > var_game(169) && 1 == use_inventory(5))");
        scripts.SetText(0, ScriptKind.Life, hero);
    });

    private static void Chapters(StoryParts p)
    {
        givers = Givers(p.Store);
        Morning(p);
        Thief(p);
        PharmacyAfterThief(p);
        PharmacyCustomer(p);
        ThiefTrail(p);
        // (Zoe as companion's hints on Citadel Island, chapter 2: the wheel, the race, the ferry -- RaceTrackStory.Companion.cs)
        CompanionTalks[RaceTrackIsland.Citadel.IleFile] = $@"            if ({WheelFitted} > var_game({QLucCar}))
            {{
                message({EveningId(p.Say, EveningLine.ZoeHintWheel)});
            }}
            else if (0 == var_game({WonVar}))
            {{
                message({EveningId(p.Say, EveningLine.ZoeHintRace)});
            }}
            else
            {{
                message({EveningId(p.Say, EveningLine.ZoeHintFerry)});
            }}";
        p.Log.AddRange(ErrandsInstall(p.Store.Directory));
        // (the Desert's spanner's items, carried on Citadel too: RaceTrackStory.SpannerChain)
        p.Log.AddRange(SpannerInstall(p.Store.Directory));
        // (the black car's case file: its model, texts and pages -- RaceTrackStory.CaseFile.cs)
        p.Log.AddRange(CaseFileInstall(p.Store.Directory));
        // (Dottie's coffee flask hunt: its props, the book's and the flask's models and texts, its Citadel lines -- RaceTrackStory.CoffeeHunt.cs)
        CoffeeHuntCitadelLines(p);
        WizardNoRing(p);
        StormPeople(p);
        // (the Tralu's cave as the regulars' secret tavern in the storm -- Citadel/RaceTrackStory.TraluTavern.cs)
        TraluTavern(p);
        // (the cave's mouth: in from anywhere in front of it -- Citadel/RaceTrackStory.TraluCaves.cs)
        TraluCaveMouth(p);
        // (the spider cave's lower mouth, south of the sign of Sendell: in from anywhere in front of it -- Citadel/RaceTrackStory.TraluCaves.cs)
        SpiderCaveMouth(p);
        // (the back gate from the Tralu's hall up to the bar: its stairs, its key -- Citadel/RaceTrackStory.TraluCaves.cs)
        TraluBarOpensGate(p);
        TraluBackGate(p);
        SecretChamber(p);
        Pyjamas(p);
        CycleShop(p);
        // (LBA1's hair dryer salesman in the village, selling nothing on Citadel -- RaceTrackStory.HairDryer)
        HairDryerCitadel(p);
        VelodromeTalk(p);
        Lighthouse(p);
        LighthouseClimb(p);
        HiddenPages(p);
        TownPeople(p);
        BaitShop(p);
        TaxiStand(p);
        Yard(p);
        YardZoeLeaves(p);
        StartLine(p);
        PackageLevers(p);
        RetoldGates(p);
        PharmacyHold(p);
        // (the easter eggs' LBA1 rooms: the sewers' secret room, the Tavern's cellar -- Citadel/RaceTrackStory.Lba1Rooms.cs)
        Lba1Rooms(p);
        // (the Tralu caves' carved darts sums: Citadel/RaceTrackStory.TraluEtching.cs)
        TraluEtching(p);
        // (chapter 1's evening, the race won to bed: RaceTrackStory.Evening.cs)
        Evening(p);
        // (Dottie's coffee flask hunt's Citadel stops in the game's people's scripts as the story has them now -- RaceTrackStory.CoffeeHunt.cs)
        CoffeeHuntCitadel(p);
    }

    // ---- the game's own lines put right for the story's days (the sweep of 2026-11-05) -------------------------------------------------
    // IslandRetell gives the game's people the story's words, text by text; where a line is right one day and wrong the next, or comes
    // with a holomap arrow or a variable of the game's own quests, it is put right here, in the scripts (each its own edit: one the game's
    // script doesn't have is logged and left out, the others stand):
    //   - the pharmacy (scene 22) in chapter 2: Twinsen no longer asks for something for his hands (the gloves were found in the storm),
    //     and the pharmacist's chapter 2 is the morning ferry's delivery -- not "try again after the storm" and her customer's healing
    //     wizard on the Desert, with the Desert's arrow and the game's variable 62, which sets Ker'aooc's people talking of the Dino-Fly;
    //   - Mr. Paul on the quay (43): no more word from his missus about Ker'aooc curing the Dino-Fly (the same arrow, the same variable);
    //   - the attic's transmitter (1): Baldino's call in chapter 2 only, the morning the radio comes on the ferry (IslandRetell's text 31),
    //     and no arrow to his house on the Desert (the game's said it the evening of the race won too, the island still in the storm);
    //   - Zoe at home, the morning of the storm (0): no arrow to the pharmacy after "found your gloves yet?" -- the Wizard's, from her
    //     opening, stays;
    //   - the mushroom man by the Wizard's tent (45), the race won: the race, not the Esmers, who land the next morning;
    //   - the Dino-Fly in the yard (49): the storm in chapter 1, the sunshine in chapter 2.
    // (the attic is RaceTrackStory.cs's Attic, the yard by the carport its CarScene)
    private const int Transmitter = 5, Pharmacist = 3, QuayPaul = 4, WizardTentOutside = 45, MushroomMan = 4, DinoFlyActor = 3;
    private static void RetoldGates(StoryParts p)
    {
        void Gate(int scene, int actor, string what, string from, string to) => p.Edit(scene, what, _ => scripts =>
            scripts.SetText(actor, ScriptKind.Life, Loose(scripts.GetText(actor, ScriptKind.Life), from, to)));

        Gate(Pharmacy, 0, "the pharmacy in chapter 2: Twinsen no longer asks for something for his hands",
            "if (0 == var_game(42))\n{\nmessage(252);\n}", "");
        Gate(Pharmacy, Pharmacist, "the pharmacist in chapter 2: the morning ferry's delivery (no healing wizard, no arrow to the Desert)",
            "if (0 == var_game(42))\n{\nmessage(246);\nclr_holo_pos(22);\nif (0 == var_game(62))\n{\nmessage(18);\nset_holo_pos(35);\nset_var_game(62, 1);\n}\n}",
            $"message({p.Say(ChapterLine.PharmacyFerry)});\nclr_holo_pos(22);");
        Gate(Harbour, QuayPaul, "Mr. Paul on the quay: no word of Ker'aooc and the Dino-Fly (no arrow to the Desert)",
            "if (0 == var_game(62))\n{\nmessage(950);\nset_holo_pos(35);\nset_var_game(62, 1);\n}", "");
        Gate(Attic, 0, "Twinsen at the attic's transmitter: his gloves' question while he looks for them (STORM_STEP 2), not while he looks for Raph",
            "if (1 != var_game(51))\n{\nmessage(30);", $"if ({StepGloves} != var_game({StormStep}))\n{{\nmessage(30);");
        Gate(Attic, Transmitter, "the attic's transmitter: Baldino's call in chapter 2 only, no arrow to his house",
            "if (3 > chapter() && 0 == var_game(26) && 2 < var_game(51))\n{\nmessage(31);\nset_holo_pos(38);",
            "if (2 == chapter() && 0 == var_game(26) && 2 < var_game(51))\n{\nmessage(31);");
        // (Zoe, talked to at home or in the yard: the gloves only once he's been told he needs them -- his question, and where they'll be: in
        // his car, or stolen; then "found your gloves yet?" -- the user, 2026-11-30, "If Twinsen asks Zoe about his driving gloves once he
        // realises he needs them then Zoe should tell him that he probably left them in his car again and if they weren't in there then
        // they've been stolen and she warned him that would happen". Before, her word to see the Wizard; in the yard, off to watch the
        // practice, the game's own 212)
        var asked = $@"if ({GlovesNeeded} == var_game({QGloves}) && 0 == var_game({GlovesSlot}))
{{
message_obj(0, {p.Say(ChapterLine.TwinsenGlovesZoe)});
message({p.Say(ChapterLine.ZoeGloves)});
set_var_game({QGloves}, {GlovesGone});
if (0 == var_game({QThief}))
{{
set_var_game({QThief}, {ThiefTold});
}}
set_holo_pos({HarbourPos});
}}
else if ({GlovesGone} == var_game({QGloves}))
{{
message(916);
message_obj(0, 303);";
        Gate(OpeningScene, Zoe, "Zoe at home: his gloves asked for once he's been told he needs them (no arrow to the pharmacy); else the Wizard",
            "message(916);\nmessage_obj(0, 303);\nset_holo_pos(22);", $"{asked}\n}}\nelse\n{{\nmessage({p.Said(Line.Zoe)});\n}}");
        Gate(CarScene, YardZoe, "the yard's Zoe in chapter 1: his gloves asked for once he's been told he needs them; else off to watch the practice",
            "if (1 == var_game(51))\n{\nmessage(702);\n}\nif (3 == var_game(57))\n{\nmessage(916);\nmessage_obj(0, 540);\n}\nif (1 != var_game(51) && 3 != var_game(57))\n{\nmessage(916);\nmessage_obj(0, 303);\n}",
            $"{asked}\nmessage(702);\n}}\nelse\n{{\nmessage(212);\n}}");
        Gate(WizardTentOutside, MushroomMan, "the mushroom man, the race won: the race, not the Esmers",
            "default:\nmessage(343);", $"default:\nmessage({p.Say(ChapterLine.MushroomWon)});");
        Gate(CarScene, DinoFlyActor, "the Dino-Fly: the storm in chapter 1, the sunshine in chapter 2",
            "else if (0 == var_game(42))\n{\nset_anim_dial(337);\nmessage(216);\n}", $@"else if (0 == var_game(42))
        {{
            set_anim_dial(337);
            if (2 > chapter())
            {{
                message(216);
            }}
            else
            {{
                message({p.Say(ChapterLine.DinoFlySun)});
            }}
        }}");
        DinoFlyFlights(p);
        ThiefHunt(p);
        SewerQuestion(p);
    }

    // Twinsen to the sewers' painter: the game's chapter-1 case of his greeting is the gloves' question -- said at every step, the sewers
    // reached by the quay's lift before anyone had told him of gloves (the audit of 2026-12-11). Asked only while he looks for them,
    // STORM_STEP 2; before and after, the later chapters' hello. The decompiler's unstructured switch on chapter(): its case 1 jumps to the
    // hellos' block (the cases 2-6) off the step.
    private static void SewerQuestion(StoryParts p) => p.Edit(Sewers, "Twinsen's question to the sewers' painter only while he looks for his gloves (STORM_STEP 2), a hello before", _ => scripts =>
    {
        var hero = scripts.GetText(0, ScriptKind.Life);
        var ask = Regex.Match(hero, @"CASE\(1, L\d+\);(?=\s*SWITCH\(rnd\(2\)\);\s*CASE\(0, L\d+\);\s*message\(520\);)");
        if (!ask.Success) throw new NotTheGames("Twinsen's chapter-1 question in the sewers");
        var hello = Regex.Match(hero[ask.Index..], @"OR_CASE\(2, (L\d+)\);");
        if (!hello.Success) throw new NotTheGames("the sewers' hellos of later chapters");
        hero = hero[..(ask.Index + ask.Length)] + $"\nIF({StepGloves} == var_game({StormStep}), {hello.Groups[1].Value});" + hero[(ask.Index + ask.Length)..];
        scripts.SetText(0, ScriptKind.Life, hero);
    });

    // The game's own round of questions in the storm -- Twinsen's "Do you know where I can find Raph the lighthouse keeper?" to everyone,
    // and their answers, while var 51 is 1 (from the Wizard's word till Raph is found) -- is the thief's in the story: IslandRetell.Citadel
    // retells his question "Have you seen a thief with a pair of driving gloves?" and their answers "A thief? ...". Since 2026-11-30 it is
    // asked only once he's looking for his gloves -- STORM_STEP 2: told he needs them (Q_GLOVES 1) or knows they're gone (2) -- not from the
    // Wizard's word on, before anyone had told him he needed them (the user, 2026-11-30: "remove the references to Twinsen's driving gloves
    // until he realises he needs them"; 2026-12-11, from the first word of them: "Twinsen gets told he needs racing gloves, then Twinsen
    // tries to find his racing gloves"). Every one of the island's scripts that says one of those lines on var 51 1 says it on STORM_STEP 2
    // instead: an if's (`if (1 == var_game(51))` whose block first says one), the decompiler's unstructured IF's, and a switch on var 51
    // whose case 1 says one (that line said before the switch on STORM_STEP 2, case 1 joined to case 0's). With var 51 1 now the Wizard's
    // word only, they say their own lines of the day then.
    private static void ThiefHunt(StoryParts p)
    {
        var thief = IslandRetell.Citadel.Where(l => Regex.IsMatch(l.Words[0], @"\b(thief|gloves?)\b", RegexOptions.IgnoreCase)).Select(l => l.Retail).ToHashSet();
        var hunt = $"{StepGloves} == var_game({StormStep})";
        var said = @"(?:message|message_obj|add_message)\((?:\d+,\s*)?(\d+)\);";
        var asks = new Regex(@"if \(1 == var_game\(51\)\)(?=\s*\{(?:\s*[a-z_]+\([^;{}]*\);)*?\s*" + said + ")");
        var low = new Regex(@"IF\(1 == var_game\(51\), (L\d+)\);(?=\s*" + said + ")");
        string Hunted(string life, out int n)
        {
            var count = 0;
            life = asks.Replace(life, m => thief.Contains(int.Parse(m.Groups[1].Value)) ? $"if ({hunt})" : m.Value);
            count += Regex.Matches(life, Regex.Escape($"if ({hunt})")).Count;
            life = low.Replace(life, m => thief.Contains(int.Parse(m.Groups[2].Value)) ? $"IF({hunt}, {m.Groups[1].Value});" : m.Value);
            // (a switch on var 51: its case 1's line before it, on Q_GLOVES 2; case 1 with case 0's lines, the day's)
            for (var at = life.IndexOf("switch (var_game(51))", StringComparison.Ordinal); at >= 0; at = life.IndexOf("switch (var_game(51))", at + 1, StringComparison.Ordinal))
            {
                var open = life.IndexOf('{', at);
                int depth = 0, close = -1;
                for (var i = open; i < life.Length && close < 0; i++)
                    if (life[i] == '{') depth++;
                    else if (life[i] == '}' && --depth == 0) close = i;
                if (close < 0) break;
                var body = life[(open + 1)..close];
                var one = Regex.Match(body, @"case 1:\s*" + said + @"\s*break;");
                if (!one.Success || !thief.Contains(int.Parse(one.Groups[1].Value))) continue;
                body = body.Remove(one.Index, one.Length);
                var zero = Regex.Match(body, @"case 0:");
                if (zero.Success) body = body.Insert(zero.Index, "case 1:\n");
                var before = $"if ({hunt})\n{{\nmessage({one.Groups[1].Value});\n}}\n";
                life = life[..at] + before + life[at..(open + 1)] + body + life[close..];
                at += before.Length;
                count++;
            }
            n = count + Regex.Matches(life, Regex.Escape($"IF({hunt},")).Count;
            // (and the same person's other tests of that time, "not then" -- the hello said again, Miss Bloop's "Still here?" -- with it)
            if (n > 0) life = life.Replace("1 != var_game(51)", $"{StepGloves} != var_game({StormStep})");
            return life;
        }
        for (var scene = 0; scene < p.Originals.SceneCount; scene++)
        {
            if (!p.Originals.SceneExists(scene)) continue;
            SceneModel original;
            try { original = p.Originals.Load(scene); } catch (Exception e) when (e is InvalidDataException or IOException) { continue; }
            if (original.Island != 0) continue;
            var lives = SceneScripts.Load(SceneSerializer.Write(original), scene);
            var actors = Enumerable.Range(0, lives.ActorCount).Where(a =>
            {
                try { var life = lives.GetText(a, ScriptKind.Life); return life.Contains("var_game(51)") && Regex.Matches(life, said).Any(m => thief.Contains(int.Parse(m.Groups[1].Value))); }
                catch (InvalidOperationException) { return false; }
            }).ToList();
            if (actors.Count == 0) continue;
            p.Edit(scene, $"the thief's questions and answers (the game's of Raph on var 51 1) while he looks for his gloves (STORM_STEP {StormStep} {StepGloves})", _ => scripts =>
            {
                var done = new List<string>();
                for (var a = 0; a < scripts.ActorCount; a++)
                {
                    string life;
                    try { life = scripts.GetText(a, ScriptKind.Life); } catch (InvalidOperationException) { continue; }
                    if (!life.Contains("var_game(51)")) continue;
                    var now = Hunted(life, out var n);
                    if (now == life) continue;
                    scripts.SetText(a, ScriptKind.Life, now);
                    done.Add($"{a} ({n})");
                }
                p.Log.Add($"scene {scene}: the thief's round on STORM_STEP {StepGloves} -- actors {string.Join(", ", done)}");
            });
        }
        // (the harbour's man by the quay, a switch the decompiler leaves unstructured: his case 1, "A thief? He ran along the quay", said
        // before it on Q_GLOVES 2 and case 1 his race track line -- its own edit, so the scene's others stand if this doesn't compile)
        foreach (var (scene, actor) in new[] { (Harbour, HarbourMan), (DemoHarbour, HarbourMan) })
            p.Edit(scene, $"the harbour's man: \"A thief? He ran along the quay\" while he looks for his gloves, his race track line on var 51 1", _ => scripts =>
            {
                var life = scripts.GetText(actor, ScriptKind.Life);
                if (life.Contains($"IF({hunt}, L90);")) return;
                var sw = Regex.Match(life, @"SWITCH\(var_game\(51\)\);");
                var one = Regex.Match(life, @"CASE\(1, (L\d+)\);\s*message\(300\);");
                if (!sw.Success || !one.Success) throw new NotTheGames("the harbour man's switch");
                life = life[..one.Index] + $"CASE(1, {one.Groups[1].Value});\nmessage(299);" + life[(one.Index + one.Length)..];
                life = life[..sw.Index] + $"IF({hunt}, L90);\nmessage(300);\nL90:\n" + life[sw.Index..];
                scripts.SetText(actor, ScriptKind.Life, life);
            });
    }
    private const int HarbourMan = 2, DemoHarbour = 197;

    // The Dino-Fly flies once the rain has cleared and the town circuit is won (the user, 2026-11-20: "After the rain has cleared and Twinsen
    // has won the citabau.ile race let's have him be able to fly on dinofly"): its own flights, the game's, from the yard (49) to the Desert's
    // landing (350 -> scene 55) and the island across from the hacienda (354 -> scene 73), and from them back or on. The game has it fly once
    // it's cured (variable 42, Ker'aooc's remedy, which the story never gives): the yard's Dino-Fly reads DinoFlies instead, set as the
    // scene starts once chapter 2 (the rain over) and the town circuit won (WonVar) -- its place home (variable 94, 1) if it has none yet.
    // The island across from the hacienda offered without the game's variable 121 (its discovery), from everywhere the Dino-Fly lands.
    // The Dome of the Slate (the yard's 351, the Desert's and the hacienda island's 296) offered as the game has it since its inside is a
    // velodrome (DomeVelodrome) -- the user, 2026-11-20, "Let's wait until we turn the dome of the slate into a velodrome before we give
    // dinofly the option of flying him there"; 2026-11-24, the velodrome built, "Yes add dinofly to the dome of the slate". (The Dome's
    // landing, scene 44, is the game's: the velodrome's door its way in; its back door, to the slate keeper's garden, is shut -- the
    // story's slate is the herald's, at the town circuit's line.)
    internal const int DinoFlies = 274;
    private const int DesertDinoLanding = 55, DomeDinoLanding = 44, DinoFlyMenuActor = 3, DomeDinoFly = 4;
    private static void DinoFlyFlights(StoryParts p)
    {
        p.Edit(CarScene, "the Dino-Fly flies once the rain is over and the town circuit won: to the Desert, the island across from the hacienda and the Dome of the Slate", _ => scripts =>
        {
            var text = scripts.GetText(DinoFlyActor, ScriptKind.Life);
            text = text.Replace("var_game(42)", $"var_game({DinoFlies})");
            text = Loose(text, "void comportement_0()\n{", $@"void comportement_0()
{{
    if (0 == var_game({DinoFlies}))
    {{
        if (0 != var_game(42))
        {{
            set_var_game({DinoFlies}, 1);
        }}
        else if (2 <= chapter() && 0 < var_game({RaceTrackStory.WonVar}) && 0 == var_game({DemoVar}))
        {{
            set_var_game({DinoFlies}, 1);
        }}
        if (1 == var_game({DinoFlies}) && 0 == var_game(94))
        {{
            set_var_game(94, 1);
        }}
    }}");
            text = Loose(text, "if (1 == var_game(121))\n{\nadd_choice(354);\n}", "add_choice(354);");
            // (the town circuit is won in this very scene -- its start line is the yard's -- so the gate above, read once as the scene
            // starts, stayed shut till Twinsen left and came back: right after the race the Dino-Fly still said he was saving his wings for
            // the Desert race (the user, 2026-11-26, "Immediately after the Citadel 2 race, Dinofly still tells Twinsen he's saving himself
            // for the desert race, he should offer Twinsen a lift at this point as Twinsen can also take the ferry"). Read every frame in
            // his waiting comportement too: the moment the race is won he gets up -- the game's own getting up once cured, his track's
            // label 28 (anim 338, facing Twinsen, then standing, 334) -- and his next talk is the flights)
            text = Loose(text, "void comportement_1()\n{", $@"void comportement_1()
{{
    if (0 == var_game({DinoFlies}) && 2 <= chapter() && 0 < var_game({RaceTrackStory.WonVar}) && 0 == var_game({DemoVar}))
    {{
        set_var_game({DinoFlies}, 1);
        if (0 == var_game(94))
        {{
            set_var_game(94, 1);
        }}
        no_choc(0);
        set_track(label_28);
    }}");
            // (lying sick, not yet flying, he talks where he lies: no lifting his head first, his track's label 0 (anim 337), nor during his
            // line -- the lying body with that anim showed two heads, the user, 2026-11-24: "Dinofly lifting his head to talk to us leaves
            // his static model still so he has two heads". Standing, his own talking anim, 334, as before)
            text = Loose(text, $"if (0 == var_game({DinoFlies}))\n{{\nset_track(label_0);\n}}", $"if (0 == var_game({DinoFlies}))\n{{\nset_track(label_10);\n}}");
            text = text.Replace("set_anim_dial(337);", "set_anim_dial(335);");
            scripts.SetText(DinoFlyActor, ScriptKind.Life, text);
            // (Twinsen's side of it, his own script: the Dino-Fly well, his Action by it starts its question -- the game's 100/101, not "it's
            // sick", 333)
            scripts.SetText(0, ScriptKind.Life, scripts.GetText(0, ScriptKind.Life).Replace("var_game(42)", $"var_game({DinoFlies})"));
        });
        p.Edit(DesertDinoLanding, "the Desert's Dino-Fly: back to Citadel, on to the Dome of the Slate or the island across from the hacienda", _ => scripts =>
        {
            var text = scripts.GetText(DinoFlyMenuActor, ScriptKind.Life);
            text = Loose(text, "if (1 == var_game(121))\n{\nadd_choice(298);\n}", "add_choice(298);");
            scripts.SetText(DinoFlyMenuActor, ScriptKind.Life, text);
        });
        p.Edit(DomeDinoLanding, "the Dino-Fly at the Dome of the Slate: home, the Desert or the island across from the hacienda", _ => scripts =>
        {
            var text = scripts.GetText(DomeDinoFly, ScriptKind.Life);
            text = Loose(text, "IF(0 < var_game(121), L1);\nadd_choice(354);\nL1:", "add_choice(354);");
            scripts.SetText(DomeDinoFly, ScriptKind.Life, text);
        });
    }

    // ---- the pharmacy's umbrella snatch (scene 22): Twinsen held till the customer is out -------------------------------------------
    // The user, 2026-11-05: in the retail game "Twinsen can't move while the thief comes in, steals the umbrella, leaves and the customer
    // follows him outside"; in the story he could. The game's scripts are the story's (only the texts retold), and headless, holding a
    // movement key all through, the story build and the retail game move him the same, frame for frame: the game's hold (Twinsen's
    // comportement_1, `oneif (40 == l_track_obj(6))`: MOVE_FOLLOW on the customer, cinema mode, until her label 52) starts only at
    // the customer's "if you do me a favour" (her label 40) -- the thief is already walking in from the door then, since her label 30
    // (the pharmacist's answer) -- and ends on her way to the door, before she is out. So he walked about while the thief came in and
    // while the customer followed him out. Now the hold starts with her label 30, the moment the thief comes in, and ends once she is
    // out of the door (her label 105: var_cube 3 back to 0 as she goes) -- or if she stops on the way to ask him for the umbrella
    // (her label 20, then 102: the game's, when he stands within 1350 of her path; held, he could never answer her or walk off).
    private static void PharmacyHold(StoryParts p) => p.Edit(Pharmacy, "the pharmacy's umbrella snatch: Twinsen held from the thief coming in till the customer has followed him out", _ => scripts =>
    {
        var hero = scripts.GetText(0, ScriptKind.Life);
        hero = Loose(hero, "oneif (40 == l_track_obj(6))\n{\nset_dir(MOVE_FOLLOW, 6);", "oneif (30 == l_track_obj(6))\n    {\n        set_dir(MOVE_FOLLOW, 6);");
        hero = Loose(hero, "if (52 == l_track_obj(6))\n{\nrestore_hero();", "if (0 == var_cube(3) || 105 == l_track_obj(6) || 102 == l_track_obj(6))\n    {\n        restore_hero();");
        scripts.SetText(0, ScriptKind.Life, hero);
    });

    // ---- the package centre's hidden room (scene 16): its three levers ------------------------------------------------------------
    // The user, 2026-11-03: "Inside the package centre on Citadel Island there's a hidden room with three levers. Currently if Twinsen
    // pulls the third lever he gets rewarded with a box containing 102 kashes. Let's change the levers he has to pull so in order to get a
    // reward he has to pull the middle lever, followed by the right lever - this is a call back to the first game." The game's levers
    // (actors 4, 5, 6 -- the right, the middle, the left as the picture shows them) each send the pusher (actor 3) to its place, and the
    // box (actor 2) down that way: the right's (the third from the left) to the floor and Twinsen, the others up onto the racks and round
    // back to the start, to be tried again. Now the middle lever is pulled down and remembered (var_cube LeversSet), the box left where
    // it is; the right lever after it sends the box the rewarding way, and without it the left's way, round and back; the left lever
    // forgets the middle.
    private const int LeversScene = 16, LeversSet = 5;
    private static void PackageLevers(StoryParts p) => p.Edit(LeversScene, "the package centre's levers: the middle, then the right (LBA1's call back)", _ => scripts =>
    {
        var hero = scripts.GetText(0, ScriptKind.Life);
        hero = Loose(hero, "set_track_obj(3, label_3);", $@"if (1 == var_cube({LeversSet}))
        {{
            set_track_obj(3, label_3);
        }}
        else
        {{
            set_track_obj(3, label_1);
        }}
        set_var_cube({LeversSet}, 0);");
        hero = Loose(hero, "set_var_cube(0, 1); set_track_obj(5, label_0); set_track_obj(3, label_2);", $@"set_track_obj(5, label_0);
        set_var_cube({LeversSet}, 1);");
        hero = Loose(hero, "set_track_obj(3, label_1); set_comportement(comportement_0);", $@"set_track_obj(3, label_1);
        set_var_cube({LeversSet}, 0);
        set_comportement(comportement_0);");
        scripts.SetText(0, ScriptKind.Life, hero);
    });

    // ---- the night and the morning (scene 0) -------------------------------------------------------------------------------------
    // The bed's Action (Apply step 1) made it the night and started the scene again: Twinsen lies asleep in his bed (Polar's places and
    // scene 101's animations, as the dream's waking), Zoe beside it waits a moment and wakes him with the news of the landing, he answers,
    // sits up and gets out of bed -- then it is chapter 2 (inc_chapter: the fine weather's island from the door on), the landing is done
    // (var 70: the game's landing cutscene never runs) and the day has begun (DayVar Rested: the town circuit's gate open). Later in the
    // day she's out in the yard with Luc for the rest of chapter 2, not in the house as well. The hero's labels 170-172 and Zoe's 180-183
    // are new (PolarDream's are 150, 151 and 160-164); its scene-start branch goes before the game's own, which PolarDream's own then
    // finds as it always did.
    // (the night's opening black till its scripts have laid Twinsen in his bed: he showed standing at the scene's start a moment first --
    // the user, 2026-11-14; RACEMOD.CPP late_fade=)
    // (and the night's house, Zoe put in bed as it opens: RaceTrackStory.Evening's ZoeLying)
    internal static string LateFadeLines => $"late_fade={OpeningScene} {DayVar} {Night}\nlate_fade={NightHouse} {DayVar} {Tired}\n";
    // (how near Zoe Twinsen talks to her in the bedroom that morning)
    private const int MorningTalkReach = 1500;
    private static void Morning(StoryParts p) => p.Edit(OpeningScene, "the night: Twinsen asleep in his bed, Zoe wakes him to the morning the aliens land (chapter 2); later Zoe's word at the door", model =>
    {
        var first = model.TrackPoints.Count;
        model.TrackPoints.Add(new SceneTrackPoint(BedSpot.X, BedSpot.Y, BedSpot.Z));
        model.TrackPoints.Add(new SceneTrackPoint(OutOfBed.X, OutOfBed.Y, OutOfBed.Z));
        model.TrackPoints.Add(new SceneTrackPoint(ZoeAside.X, ZoeAside.Y, ZoeAside.Z));
        int bed = first, up = first + 1, aside = first + 2;
        // (the duvet over him on the bed -- thrown back as he sits up: Citadel/HouseDuvet, RACEMOD.CPP pull= and cover=. The morning after
        // the night with Zoe, the couple's, her half thrown back -- she is up: Citadel/HouseDuvet.Couple.cs, RaceTrackStory.Evening)
        var duvetEntity = Citadel.HouseDuvet.Entity(p.Store.Directory);
        var couple = duvetEntity >= 0 && Citadel.HouseDuvet.CoupleReady(p.Store.Directory);
        var duvetLife = duvetEntity < 0 ? null : p.Add(model, Citadel.HouseDuvet.Actor(duvetEntity), couple ? CoupleGone(false, Night) : "void comportement_0()\n{\n}\n");
        var halvesLife = !couple ? new List<Action<SceneScripts>>() : new[] { Citadel.HouseDuvet.HerEntity(p.Store.Directory), Citadel.HouseDuvet.HisEntity(p.Store.Directory) }
            .Select(entity => p.Add(model, Citadel.HouseDuvet.Actor(entity), CoupleGone(true, Night))).ToList();
        return scripts =>
        {
            duvetLife?.Invoke(scripts);
            halvesLife.ForEach(life => life(scripts));
            var hero = scripts.GetText(0, ScriptKind.Life);
            hero = Loose(hero, "void comportement_0()\n{", $@"void comportement_0()
{{
    if ({Night} == var_game({DayVar}))
    {{{(couple ? $@"
        set_var_game({Citadel.HouseDuvet.ZoeDuvetVar}, 1);" : "")}
        cinema_mode(1);
        comportement_hero(0);
        pos_point({bed});
        beta(0);
        shadow_obj(0, 0);
        // (out of it over the bed's side: its bricks no wall to him, nor the floor's pull, till he stands by it)
        brick_col(0);
        fallable(0);
        set_dir(NO_MOVE);
        anim({Asleep});
        set_track(label_170);
        set_comportement(comportement_70);
    }}
    else");
            // (no word from Zoe at the door later in the day: she is out in the yard with Luc, and they tell of his wheel there -- the
            // user, 2026-11-08, "Two Zoes ... let's just have her waiting outside for him"; ChapterLine.ZoeDoor left unsaid)
            hero = hero.TrimEnd() + $@"

void comportement_70()
{{
    if (1 == var_cube({Once1}))
    {{
        brick_col(1);
        fallable(1);
        shadow_obj(0, 1);
        set_dir(MOVE_MANUAL);
        comportement_hero(0);
        cinema_mode(0);
        set_comportement(comportement_1);
    }}
}}
";
            scripts.SetText(0, ScriptKind.Life, hero);
            scripts.SetText(0, ScriptKind.Track, scripts.GetText(0, ScriptKind.Track).TrimEnd() + $@"

label(170);
anim({Asleep});
stop();

label(171);
anim({Citadel.HouseDuvet.BedSitUp});
wait_anim();
anim({GetUp});
wait_anim();
anim({Citadel.HouseDuvet.LandByBed});
wait_anim();
pos_point({up});
anim(0);
angle(0);

label(172);
stop();

label(173);
anim({Citadel.HouseDuvet.CornerSitUp});
wait_anim();
anim({GetUp});
wait_anim();
anim({Citadel.HouseDuvet.LandByBed});
wait_anim();
pos_point({up});
anim(0);
angle(0);
goto(label_172);
");
            var zoe = scripts.GetText(Zoe, ScriptKind.Life);
            zoe = Loose(zoe, "void comportement_0()\n{", $@"void comportement_0()
{{
    if ({Night} == var_game({DayVar}))
    {{
        set_track(label_180);
        set_comportement(comportement_70);
    }}
    else if (2 == chapter() && {Rested} == var_game({DayVar}))
    {{
        suicide();
    }}
    else");
            zoe = zoe.TrimEnd() + $@"

void comportement_70()
{{
    if (181 == l_track())
    {{
        message({p.Say(ChapterLine.ZoeMorning)});
        message_obj(0, {p.Say(ChapterLine.TwinsenComing)});
        set_track(label_182);{(couple ? @"
        // (the morning after the night with her, the couple's duvet: his corner of it turned back -- Citadel/HouseDuvet.Corner.cs)
        if (2 > chapter())
        {
            set_track_obj(0, label_173);
        }
        else
        {
            set_track_obj(0, label_171);
        }" : @"
        set_track_obj(0, label_171);")}
        set_comportement(comportement_71);
    }}
}}

void comportement_71()
{{
    if (172 == l_track_obj(0))
    {{
        set_var_game({DayVar}, {Rested});
        if (2 > chapter())
        {{
            inc_chapter();
        }}
        set_var_game({AliensLanded}, 1);
        set_holo_pos({TownArrow});
        set_var_cube({Once1}, 1);
        set_comportement(comportement_72);
    }}
}}

void comportement_72()
{{
    if (0 == var_cube({Once1}))
    {{
        set_var_cube({Once1}, 1);
    }}
    swif (1 == action())
    {{
        if ({MorningTalkReach} > distance(0) && {Driving} != comportement_hero())
        {{
            if ({PyjamasOn} == var_game({PyjamaVar}))
            {{
                message({p.Say(ChapterLine.ZoeGetDressed)});
            }}
            else
            {{
                message({p.Say(ChapterLine.ZoeGoLook)});
                message_obj(0, {p.Say(ChapterLine.TwinsenOnMyWay)});
            }}
        }}
    }}
}}
";
            scripts.SetText(Zoe, ScriptKind.Life, zoe);
            scripts.SetText(Zoe, ScriptKind.Track, scripts.GetText(Zoe, ScriptKind.Track).TrimEnd() + $@"

label(180);
anim(0);
face_twinsen(-1);
wait_nb_second(2);

label(181);
stop();

label(182);
anim(1);
goto_point({aside});
anim(0);
face_twinsen(-1);

label(183);
stop();
");
        };
    });

    // ---- the thief (scenes 43, 17, 18) -----------------------------------------------------------------------------------------------
    private static void Thief(StoryParts p)
    {
        // (the sewers the 1996 demo's when the build put them in -- Demo96Rooms.Sewers: the painter at his place in the demo's -- the hatch
        // landing on its cellar lift's platform, the thief cornered by the barrels beside the far halls' lift, no locked door between)
        var demoSewers = p.Store.SceneExists(Sewers) && p.Store.Load(Sewers).Actors.Any(a => a.X == DemoPainter.X && a.Z == DemoPainter.Z);
        var liftTop = demoSewers ? DemoSewerArrival : SewerLiftTop;
        var deadEnd = demoSewers ? DemoDeadEnd : DeadEnd;
        // the harbour: the game's umbrella thief on the quay below the warehouses (with the umbrella: his body 100, as scene 48 shows him before he
        // gives it back), from Zoe's word on, until he is down the hatch; he calls to Twinsen on foot from afar, and within five cells of him runs to the
        // hatch on the quay and down it. The hatch is a door of its own into the sewers (scene 17) at the lift from the storm track's start
        // line -- as if from that lift -- switched on in the storm once he is down (HatchSwitch); the far room's ladder comes out beside it.
        var thief = Copy(p.Originals, UmbrellaScene, UmbrellaThief);
        var behind = OffRoad(p.Storm, ThiefSpot.X, ThiefSpot.Z, 1);
        // (the lift on its shaft, the build's in both files' ground -- RaceTrackIsland.LiftShafts: its plate's middle, its top the quay's
        // height round it; clear of both roads by more than the shaft's 2 cells)
        (double X, double Z, double Y)? hatch = RaceTrackIsland.Citadel.LiftShafts is [var shaft, ..]
            && OffRoads(p.Storm, shaft.X, shaft.Z) >= ShaftClear && OffRoads(p.Town, shaft.X, shaft.Z) >= ShaftClear ? (shaft.X, shaft.Z, shaft.Rim + RaceTrackBuilder.GrateTop) : null;
        // (beside it on the quay, where the far room's ladder comes out: past the shaft's walls, 2 cells from its middle, along the pier --
        // east or west, the sea north of it and its railing south)
        (double X, double Z, double Y)? quay = null;
        if (hatch is { } h)
            for (var d = 2.5; d <= 5 && quay is null; d += 0.5)
                foreach (var dx in new[] { 1.0, -1.0 })
                    if (OffRoad(p.Storm, h.X + dx * d, h.Z, 1, 0) is { } q) { quay = q; break; }
        if (thief is null || behind is not { } b || hatch is not { } ht || quay is not { } qy)
        {
            p.Log.Add($"the thief left out: {(thief is null ? $"no umbrella thief in scene {UmbrellaScene}" : behind is null ? "no room off the storm track's roads at the harbour" : hatch is null ? "no lift shaft on the quay clear of the roads" : "no room on the quay beside the lift's shaft")}");
            return;
        }
        p.Edit(Harbour, $"the thief on the harbour's quay at cell ({b.X:0.#}, {b.Z:0.#}) runs from Twinsen onto the sewers' lift at ({ht.X:0.#}, {ht.Z:0.#}) and down it, Twinsen held till it is back up (variable {QThief} {ThiefDown})", model =>
        {
            if (model.CubeX != (int)Math.Floor(b.X / 64) || model.CubeY != (int)Math.Floor(b.Z / 64) || model.CubeX != (int)Math.Floor(ht.X / 64) || model.CubeY != (int)Math.Floor(ht.Z / 64))
                throw new NotTheGames("the thief's place and the hatch aren't in the harbour's cube");
            Place(thief, model, Facing(b, ht.X, ht.Z));
            int hx = RaceTrackScenes.CubeLocal(ht.X, model.CubeX), hz = RaceTrackScenes.CubeLocal(ht.Z, model.CubeY), hy = (int)Math.Round(ht.Y);
            // (his camera's zone: his place, the lift, the way between them and down its shaft)
            model.Zones.Add(new SceneZoneModel
            {
                Type = 1, Num = ThiefCamera, X0 = Math.Min(thief.X, hx) - 1000, X1 = Math.Max(thief.X, hx) + 1000, Y0 = hy - LiftDip - 600, Y1 = thief.Y + 1500,
                Z0 = Math.Min(thief.Z, hz) - 1000, Z1 = Math.Max(thief.Z, hz) + 1000,
                Info = new[] { (int)(thief.X + (hx - thief.X) * ThiefShotAlong) / 512, (thief.Y + 500) / 256, (int)(thief.Z + (hz - thief.Z) * ThiefShotAlong) / 512, ThiefShot[0], ThiefShot[1], 0, ThiefShot[2], 8 },
            });
            // (his run's end: past the plate's middle on his way from his place -- he stops within 500 of it, on the plate)
            double fromX = RaceTrackScenes.CubeLocal(b.X, model.CubeX) - hx, fromZ = RaceTrackScenes.CubeLocal(b.Z, model.CubeY) - hz, along = Math.Max(1, Math.Sqrt(fromX * fromX + fromZ * fromZ));
            var run = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(hx - (int)Math.Round(fromX / along * ThiefOvershoot), hy, hz - (int)Math.Round(fromZ / along * ThiefOvershoot)));
            // (a lift, not a hatch Twinsen was taken through as he stepped on it -- the user, 2026-11-15: "replace the teleport block that
            // accesses the sewers with one of the games elevators": the game's kind of lift plate, dark planks in an iron frame, on the quay;
            // walked onto, or Action on it, it sinks under him and the door into the sewers, under the plate, opens -- switched on by the
            // lift alone, HatchSwitch -- where he stands on it being where he comes out on the sewers' lift)
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = Sewers, X0 = hx - LiftHalf, X1 = hx + LiftHalf - 1, Z0 = hz - LiftHalf, Z1 = hz + LiftHalf - 1, Y0 = hy - LiftDip - 300, Y1 = hy + 1500,
                Info = new[] { liftTop.X - LiftHalf, liftTop.Y - 300, liftTop.Z - LiftHalf, 0, HatchSwitch, 0, 1, 0 },
            });
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = QuayLiftZone, X0 = hx - LiftHalf + 64, X1 = hx + LiftHalf - 65, Z0 = hz - LiftHalf + 64, Z1 = hz + LiftHalf - 65, Y0 = hy - 300, Y1 = hy + 900, Info = new int[8] });
            var low = SceneOps.AddTrackPoint(model, new SceneTrackPoint(hx, hy - LiftDip, hz));
            var high = SceneOps.AddTrackPoint(model, new SceneTrackPoint(hx, hy - Citadel.CitadelProps.LiftTop, hz));
            // (Twinsen put on the plate's middle as it starts -- his own track's OnLiftMiddle: anywhere else on it his box reached over the
            // shaft's walls, whose tops held him at the quay's height as the plate went down without him; the game's own lifts put him so,
            // scene 12's pos_point, and the sewer lift's ride by the start line, RACEMOD.CPP GrateRide)
            var middle = SceneOps.AddTrackPoint(model, new SceneTrackPoint(hx, hy, hz));
            // (the plate and the lift's helper -- before the thief, who must stay the scene's last actor)
            // (the retail lifts' look -- the harbour's own lift down to the sewers, scene 48's entity 104, a dark teal grating: the user,
            // 2026-11-16, "needs to be the same colour as the retail elevators" -- on the chamber's plate's ride: CitadelProps.QuayLift.
            // Entity 104 itself, tried that day, left Twinsen beside it in the water as it sank: its box isn't the plate's)
            var plate = Citadel.CitadelProps.Actor(Citadel.CitadelProps.QuayLift, hx, hy - Citadel.CitadelProps.LiftTop, hz);
            // (not drawn: the game's own grate, the shaft's decor, goes down and up with it and is what is seen -- RACEMOD.CPP follow_decor=,
            // the user, 2026-11-17, "Are we able to swap in the retail elevator grid for our blue elevator pad please")
            plate.Flags |= RaceTrackScenes.CarrierFlag | RaceTrackScenes.InvisibleFlag;
            plate.Move = 3;
            var plateIndex = SceneOps.AddActor(model, plate);
            var helper = RaceTrackScenes.InvisibleHelper(hx, hy, hz);
            // (Action on it only -- the user, 2026-11-16: "The port elevator to the sewers should only work when Twinsen uses action on it,
            // not when he walks on it": walked over it, it took him; and the thief rides it, below. Every time, whatever the chapter -- until
            // 2026-12-11 not in chapter 1 before the thief had gone down it, and Action on it did nothing: the user, "The thief hasn't gone
            // down it, it should always respond")
            var helperLife = p.Add(model, helper, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({QuayLiftZone} == zone_obj(0) && {Driving} != comportement_hero())
        {{
            set_dir_obj(0, NO_MOVE);
            anim_obj(0, 0);
            set_track_obj(0, label_{OnLiftMiddle});
            set_track_obj({plateIndex}, label_1);
            set_comportement(comportement_3);
        }}
    }}
}}

void comportement_3()
{{
    if ({OffQuayLift} < distance(0))
    {{
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_6);
    }}
    if (2 == l_track_obj({plateIndex}))
    {{
        set_change_cube({HatchSwitch}, 1);
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
}}

// (gone down without him -- he stepped off as it started: back up to the quay once it's at the bottom, and Action on it again; it stayed
// down, the shaft open -- the user, 2026-11-17)
void comportement_6()
{{
    if (2 == l_track_obj({plateIndex}))
    {{
        set_track_obj({plateIndex}, label_3);
        set_comportement(comportement_7);
    }}
}}

void comportement_7()
{{
    if (4 == l_track_obj({plateIndex}))
    {{
        set_comportement(comportement_1);
    }}
}}
");
            // (there once Twinsen has been told he needs his gloves, by anyone -- not only once Zoe or Tim had told him they're gone: the user,
            // 2026-12-11, "the thief doesn't spawn currently unless Twinsen has spoken to Zoe about his gloves, but he could have spoken to
            // somebody else and had a hint about his gloves")
            // (seen first from ThiefSeen away: Twinsen held, the camera on him as he turns, calls, runs for the lift and rides it down)
            var thiefIndex = model.Actors.Count;
            var life = p.Add(model, thief, $@"void comportement_0()
{{
    if (2 > chapter() && {StepGloves} == var_game({StormStep}) && {ThiefDown} > var_game({QThief}))
    {{
        body(100);
        set_track(label_0);
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if ({ThiefSeen} > distance(0) && {Driving} != comportement_hero())
    {{
        set_dir_obj(0, NO_MOVE);
        anim_obj(0, 0);
        cinema_mode(1);
        cam_follow({thiefIndex});
        set_camera({ThiefCamera}, 1);
        set_track(label_12);
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
    if (13 == l_track())
    {{
        message({p.Say(ChapterLine.ThiefRuns)});
        set_var_game({QThief}, {ThiefDown});
        set_track(label_10);
        set_track_obj({plateIndex}, label_{ThiefLate});
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (11 == l_track())
    {{
        set_dir(NO_MOVE);
        set_track_obj({plateIndex}, label_1);
        set_comportement(comportement_3);
    }}
    else if ({ThiefLate + 1} == l_track_obj({plateIndex}))
    {{
        invisible(1);
        set_track_obj({plateIndex}, label_4);
        set_comportement(comportement_4);
    }}
}}

void comportement_3()
{{
    if (2 == l_track_obj({plateIndex}))
    {{
        invisible(1);
        set_track_obj({plateIndex}, label_3);
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    if (4 == l_track_obj({plateIndex}))
    {{
        set_camera({ThiefCamera}, 0);
        cam_follow(0);
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        suicide();
    }}
}}
");
            return scripts =>
            {
                helperLife(scripts);
                scripts.SetText(0, ScriptKind.Track, scripts.GetText(0, ScriptKind.Track).TrimEnd() + $@"

label({OnLiftMiddle});
pos_point({middle});

label({OnLiftMiddle + 1});
stop();
");
                scripts.SetText(plateIndex, ScriptKind.Life, @"void comportement_0()
{
}
");
                scripts.SetText(plateIndex, ScriptKind.Track, $@"label(0);
stop();

label(1);
sample({QuayLiftStart});
speed({QuayLiftSpeed});
goto_point_3d({low});
sample({QuayLiftStop});

label(2);
stop();

label(3);
sample({QuayLiftStart});
speed({QuayLiftSpeed});
goto_point_3d({high});
sample({QuayLiftStop});

label(4);
stop();

label({ThiefLate});
wait_nb_second({ThiefRunFor});

label({ThiefLate + 1});
stop();
");
                life(scripts);
                var index = model.Actors.Count - 1;
                scripts.SetText(index, ScriptKind.Track, $@"label(0);
anim(0);
stop();

// (round to the lift on the spot first: he faces Twinsen, and run from there he swung wide, off the quay's edge)
label(10);
angle({thief.Beta});
anim({ThiefRun});
goto_point({run});
anim(0);

label(11);
stop();

label(12);
wait_nb_second(1);
face_twinsen(-1);
wait_nb_second(1);

label(13);
stop();
");
            };
        });

        // the sewers' lift back up to the quay: a plate as the quay's, its top the walkway's floor where the quay's lift lands him (DemoSewerArrival);
        // Action on it -- on foot -- it rises SewerLiftRise and its door (SewerLiftSwitch) takes him onto the quay's plate, at its top
        if (demoSewers)
        {
            int qx = RaceTrackScenes.CubeLocal(ht.X, (int)Math.Floor(ht.X / 64)), qz = RaceTrackScenes.CubeLocal(ht.Z, (int)Math.Floor(ht.Z / 64)), qyTop = (int)Math.Round(ht.Y);
            p.Edit(Sewers, $"the sewers' lift back up to the harbour's quay, at ({DemoSewerArrival.X}, {DemoSewerArrival.Z}): Action on it", model =>
            {
                var (sx, sy, sz) = DemoSewerArrival;
                var plate = Citadel.CitadelProps.Actor(Citadel.CitadelProps.QuayLift, sx, sy - Citadel.CitadelProps.LiftTop, sz);
                plate.Flags |= RaceTrackScenes.CarrierFlag;
                plate.Move = 3;
                var plateIndex = SceneOps.AddActor(model, plate);
                var up = SceneOps.AddTrackPoint(model, new SceneTrackPoint(sx, sy - Citadel.CitadelProps.LiftTop + SewerLiftRise, sz));
                model.Zones.Add(new SceneZoneModel { Type = 2, Num = SewerLiftZone, X0 = sx - LiftHalf + 64, X1 = sx + LiftHalf - 65, Z0 = sz - LiftHalf + 64, Z1 = sz + LiftHalf - 65, Y0 = sy - 300, Y1 = sy + 900, Info = new int[8] });
                // (its door: over the plate risen, onto the quay's plate -- where he stood on this one, there; DontReadjust, as the quay's)
                model.Zones.Add(new SceneZoneModel
                {
                    Type = 0, Num = Harbour, X0 = sx - LiftHalf, X1 = sx + LiftHalf - 1, Z0 = sz - LiftHalf, Z1 = sz + LiftHalf - 1, Y0 = sy + SewerLiftRise - 300, Y1 = sy + SewerLiftRise + 1500,
                    Info = new[] { qx - LiftHalf, qyTop - 300, qz - LiftHalf, 0, SewerLiftSwitch, 0, 1, 0 },
                });
                var helperLife = p.Add(model, RaceTrackScenes.InvisibleHelper(sx, sy, sz), $@"void comportement_0()
{{
    set_change_cube({SewerLiftSwitch}, 0);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({SewerLiftZone} == zone_obj(0) && {Driving} != comportement_hero())
        {{
            set_dir_obj(0, NO_MOVE);
            anim_obj(0, 0);
            set_track_obj({plateIndex}, label_1);
            set_comportement(comportement_3);
        }}
    }}
}}

void comportement_3()
{{
    if ({OffQuayLift} < distance(0))
    {{
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
    if (2 == l_track_obj({plateIndex}))
    {{
        set_change_cube({SewerLiftSwitch}, 1);
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
}}
");
                return scripts =>
                {
                    helperLife(scripts);
                    scripts.SetText(plateIndex, ScriptKind.Life, "void comportement_0()\n{\n}\n");
                    scripts.SetText(plateIndex, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(1);\nsample({QuayLiftStart});\nspeed({QuayLiftSpeed});\ngoto_point_3d({up});\nsample({QuayLiftStop});\n\nlabel(2);\nstop();\n");
                };
            });
        }

        // the sewers: the painter (scene 17's actor 12, the game's sewer worker), asked by Twinsen after the thief with his gloves while the
        // thief is somewhere ahead, answers it -- he went through to the far tunnel and trod on the wet paint: follow the footprints (the
        // game's 237, retold so); else his own line. (Till 2026-11-20 his own line first and the hint only asked again -- the user: "When
        // Twinsen asks the NPC about his gloves in the sewers the painter should give a hint about the footprints".) And the far tunnel's
        // door (actor 17, a key's in the game) opens for the chase
        if (demoSewers)
            p.Edit(Sewers, "the demo's sewers' painter: asked after the gloves while the thief is ahead, the thief gone through to the far halls -- follow the footprints; else his own line", _ => scripts =>
            {
                // the demo's: `if (1 == chapter()) { message(thief); } message(own);` -- both at once, the thief's first. Now one or the other
                var painter = scripts.GetText(DemoPainterActor, ScriptKind.Life);
                var m = Regex.Match(painter, @"if\s*\(1 == chapter\(\)\)\s*\{\s*(message\(\d+\);)\s*\}\s*(message\(\d+\);)");
                if (!m.Success) throw new NotTheGames("the demo painter's two lines");
                painter = painter[..m.Index] + $@"if ({ThiefDown} == var_game({QThief}))
            {{
                {m.Groups[1].Value}
            }}
            else
            {{
                {m.Groups[2].Value}
            }}" + painter[(m.Index + m.Length)..];
                scripts.SetText(DemoPainterActor, ScriptKind.Life, painter);
            });
        else
        p.Edit(Sewers, "the sewers' painter: asked after the gloves while the thief is ahead, the thief gone through to the far tunnel; the far tunnel's door opens once the thief is down", _ => scripts =>
        {
            var painter = scripts.GetText(12, ScriptKind.Life);
            painter = Loose(painter, "if (1 == var_game(51))", $"if ({ThiefDown} == var_game({QThief}))");
            scripts.SetText(12, ScriptKind.Life, painter);
            var door = scripts.GetText(17, ScriptKind.Life);
            if (!door.Contains("use_one_little_key();")) throw new NotTheGames("the far tunnel's door");
            scripts.SetText(17, ScriptKind.Life, Loose(door, "void comportement_1()\n{", $@"void comportement_1()
{{
    if ({ThiefDown} <= var_game({QThief}) && 17 == col_obj(0))
    {{
        set_track(label_0);
        end_life();
    }}"));
        });

        // the far room (scene 18), a dead end: the thief there from the hatch on (cornered: Q_THIEF 4); Action beside him -- the gloves,
        // and he is off up the ladder, the umbrella left behind (Q_THIEF 5). The ladder: a door of its own up onto the quay beside the
        // hatch, open from then on (LadderSwitch).
        var cornered = Copy(p.Originals, UmbrellaScene, UmbrellaThief);
        if (cornered is null) return;
        p.Edit(FarSewer, $"the thief cornered in the sewers' far room gives back the driving gloves (item {GlovesSlot}) and leaves the umbrella (item {Umbrella}); a ladder up to the quay", model =>
        {
            cornered.X = deadEnd.X; cornered.Y = deadEnd.Y; cornered.Z = deadEnd.Z; cornered.Beta = 1024;
            int qx = RaceTrackScenes.CubeLocal(qy.X, (int)Math.Floor(qy.X / 64)), qz = RaceTrackScenes.CubeLocal(qy.Z, (int)Math.Floor(qy.Z / 64));
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = Harbour, X0 = deadEnd.X - 256, X1 = deadEnd.X + 255, Z0 = deadEnd.Z - 256, Z1 = deadEnd.Z + 255, Y0 = deadEnd.Y, Y1 = deadEnd.Y + 1536,
                // (out on the quay beside the hatch, at its ground, readjusted onto it; switched off until the thief has gone up)
                Info = new[] { qx, (int)Math.Round(qy.Y) + 100, qz, 0, LadderSwitch, 0, 0, 0 },
            });
            return p.Add(model, cornered, $@"void comportement_0()
{{
    if ({GlovesBack} <= var_game({QThief}))
    {{
        set_change_cube({LadderSwitch}, 1);
    }}
    if (2 > chapter() && {ThiefDown} <= var_game({QThief}) && {GlovesBack} > var_game({QThief}))
    {{
        set_var_game({QThief}, {ThiefCornered});
        body(100);
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if (1500 > distance(0))
        {{
            message({p.Say(ChapterLine.ThiefCaught)});
            found_object({GlovesSlot});
            set_var_game({GlovesSlot}, 1);
            body(0);
            invisible(1);
            found_object({Umbrella});
            set_var_game({Umbrella}, 1);
            set_var_game({QThief}, {GlovesBack});
            set_var_game({QGloves}, {GlovesFound});
            {StormStepTo(StepBeat)}
            set_change_cube({LadderSwitch}, 1);
            clr_holo_pos({HarbourPos});
            suicide();
        }}
    }}
}}
");
        });
    }

    // ---- chapter 1's people by the storm track (scene 42 in the storm) -------------------------------------------------------------
    // Tim the waiter on the Tavern's old doorstep: the car park, the thief (Q_THIEF 2, the harbour's arrow), the umbrella back for ten
    // kashes (6); tired, the lights over the sea -- said as himself, not as the tired line everyone else says (DayVar is the tired line's
    // variable, RACEMOD.CPP tired=: away from Tired just while he says it -- the message is said there and then). Asked again while the
    // thief is still out there, the mayor's ban on drink and nobody having seen Luc all day (once a visit, Once4; then the thief again),
    // and that is his word once the umbrella is back: the secret bar's hint (Citadel/RaceTrackStory.TraluTavern.cs). He is there while
    // the umbrella isn't back, and again once Twinsen is tired (the lights); from the umbrella back till then he is off duty, serving in
    // the secret bar (TimInBar) -- never both (the 2026-11-06 report: "Tim the waiter could be in the new bar area too"). And Flick the
    // marshal, at her plinth by the start line (the marshal herself is the race-track mode's, marshal=): no gloves, no flag; with them, the
    // flag's hers to drop; Raph's time beaten, his record gone in the rain (the user, 2026-11-06: "she still stands by the track but has no
    // lines"). Tim's lights over the sea end "I'm going home", and he goes: along the road away from the lighthouse and out of sight, and
    // he's not on the doorstep again that night (Q_EVENING: the user, 2026-11-06, "he should walk off afterwards").
    private static string TimOnDoorstep => $"2 > chapter() && {TimGoneHome} > var_game({QEvening}) && ({UmbrellaBack} != var_game({QThief}) || {Tired} == var_game({DayVar}))";
    private const int TimHome = 30, TimHomeDone = 31;
    private static string TimInBar => $"2 > chapter() && {UmbrellaBack} == var_game({QThief}) && {Tired} != var_game({DayVar})";
    private static void StormPeople(StoryParts p)
    {
        var tim = Copy(p.Originals, TavernScene, TavernTim);
        if (tim is not null && OffRoad(p.Storm, TavernDoor.X, TavernDoor.Z, 1) is { } step && OutsideScene(p.Store, step.X, step.Z) is var scene and >= 0)
            p.Edit(scene, $"Tim on the Tavern's old doorstep at cell ({step.X:0.#}, {step.Z:0.#}) in the storm: the thief, the umbrella; tired, the lights over the sea and home", model =>
            {
                Place(tim, model, Facing(step, p.Storm.StartLine[0].X, p.Storm.StartLine[0].Z));
                // (his way home: along the road from his doorstep, the way that goes off away from the lighthouse)
                var home = AlongRoad(p.Storm, model, step.X, step.Z, 2 * step.X - LighthouseCells.X, 2 * step.Z - LighthouseCells.Z, 3, 6);
                var firstPoint = model.TrackPoints.Count;
                model.TrackPoints.AddRange(home);
                var timIndex = model.Actors.Count;
                var goesHome = $@"set_var_game({QEvening}, {TimGoneHome});
                set_track(label_{TimHome});
                set_comportement(comportement_2);";
                var life = p.Add(model, tim, Talker(TimOnDoorstep, $@"            if ({Tired} == var_game({DayVar}))
            {{
                set_var_game({DayVar}, 4);
                message({p.Say(ChapterLine.TimLights)});
                set_var_game({DayVar}, {Tired});
                {goesHome}
            }}
            else if ({GlovesNeeded} > var_game({QGloves}))
            {{
                if (0 == var_cube({Once4}))
                {{
                    set_var_cube({Once4}, 1);
                    message({p.Say(ChapterLine.TimCarPark)});
                }}
                else
                {{
                    message({p.Say(ChapterLine.TimBan)});
                }}
            }}
            else if ({TimTold} > var_game({QThief}))
            {{
                message({p.Say(ChapterLine.TimCarPark)});
                message({p.Say(ChapterLine.TimThief)});
                set_var_game({QThief}, {TimTold});
                if ({GlovesGone} > var_game({QGloves}))
                {{
                    set_var_game({QGloves}, {GlovesGone});
                }}
                set_holo_pos({HarbourPos});
            }}
            // (the thief's way said first each visit, the drinks' ban after -- asked about the gloves, the ban first read as no answer:
            // the audit of 2026-12-11)
            else if ({GlovesBack} > var_game({QThief}))
            {{
                if (0 == var_cube({Once4}))
                {{
                    set_var_cube({Once4}, 1);
                    message({p.Say(ChapterLine.TimThief)});
                }}
                else
                {{
                    message({p.Say(ChapterLine.TimBan)});
                }}
            }}
            else
            {{
                message({p.Say(ChapterLine.TimBan)});
            }}", extra:$@"    if ({Tired} == var_game({DayVar}) && 0 == var_cube({Once2}) && 2000 > distance(0) && {Driving} != comportement_hero())
    {{
        set_var_cube({Once2}, 1);
        set_var_game({DayVar}, 4);
        message({p.Say(ChapterLine.TimLights)});
        set_var_game({DayVar}, {Tired});
        {goesHome}
    }}
") + $@"
void comportement_2()
{{
    if ({TimHomeDone} == l_track() || 7000 < distance(0))
    {{
        invisible(1);
        suicide();
    }}
}}
");
                var walk = home.Count > 0 ? string.Join("\n", Enumerable.Range(firstPoint, home.Count).Select(k => $"goto_point({k});")) : "wait_nb_second(3);";
                return scripts =>
                {
                    life(scripts);
                    scripts.SetText(timIndex, ScriptKind.Track, $"label(0);\nstop();\n\nlabel({TimHome});\nanim(1);\n{walk}\n\nlabel({TimHomeDone});\nstop();\n");
                };
            });
        else p.Log.Add("Tim on the Tavern's doorstep left out: no room off the storm track there, or no Tim in scene 3");
        // (before Raph's deal -- STORM_STEP under 2 -- no word of gloves nor of a fellow with a pair: the user, 2026-12-11. Her fellow with
        // the pair puts the harbour's arrow on, as Zoe's word, the empty car and Tim's do: not only Tim's -- the user, 2026-12-21)
        Marshal(p, p.Storm, "2 > chapter()", $@"            if ({StepGloves} > var_game({StormStep}))
            {{
                message({CitadelLaterId(p.Say, CitadelLater.FlickEarly)});
            }}
            else if (0 == var_game({GlovesSlot}))
            {{
                message({p.Say(ChapterLine.FlickStorm)});
                if ({GlovesNeeded} > var_game({QGloves}))
                {{
                    set_var_game({QGloves}, {GlovesNeeded});
                }}
                set_holo_pos({HarbourPos});
            }}
            else if (0 == var_game({BeatVar}))
            {{
                message({EveningId(p.Say, EveningLine.FlickReady)});
            }}
            else if ({KeeperSpell} > var_game({KeeperPlot}))
            {{
                message({EveningId(p.Say, EveningLine.FlickWon)});
            }}
            else if (0 == var_game({LapSession}))
            {{
                message({EveningId(p.Say, EveningLine.FlickSessionOn)});
                set_var_game({LapSession}, 1);
            }}
            else
            {{
                message({EveningId(p.Say, EveningLine.FlickSessionOff)});
                set_var_game({LapSession}, 0);
            }}", "the storm track's");
    }

    // The town circuit's pit lane: its drivers wait in their cars (the race-track mode's parked opponents, the town circuit's start scene)
    // -- each says a word of its own when Twinsen walks up. Only before the race: once it's won the race-track mode puts the cars away
    // (headless, 2026-12-02: every one at y -20000). The cars' own scripts, not Talker's: out of their chapter they must stay, not suicide
    // (the race needs them).
    private static readonly (string Name, ChapterLine Line)[] PitDrivers =
    {
        ("Raph", ChapterLine.PitRaph), ("Mr. Paul", ChapterLine.PitPaul), ("The Tralu", ChapterLine.PitTralu), ("The thief", ChapterLine.PitThief),
        ("Luc", ChapterLine.PitLuc),
    };
    private static void PitTalk(StoryParts p)
    {
        var scene = p.TownScenes.StartScene;
        if (scene < 0) { p.Log.Add("the town circuit's pit lane drivers' words left out: no start scene"); return; }
        var cars = PitDrivers.Select(d => (d, Actor: p.TownScenes.Drivers.FirstOrDefault(x => x.Driver.Name == d.Name).Actors is { } a && a.TryGetValue(scene, out var i) ? i : -1))
            .Where(c => c.Actor > 0).ToList();
        if (cars.Count == 0) { p.Log.Add("the town circuit's pit lane drivers' words left out: no drivers' cars in its start scene"); return; }
        p.Edit(scene, $"the town circuit's pit lane: {string.Join(", ", cars.Select(c => c.d.Name))} each a word from their cars before the race", _ => scripts =>
        {
            foreach (var (d, actor) in cars)
            {
                var life = scripts.GetText(actor, ScriptKind.Life);
                if (life.Contains("comportement_1", StringComparison.Ordinal)) { p.Log.Add($"{d.Name}'s car (actor {actor}) has a script of its own already: no word given"); continue; }
                scripts.SetText(actor, ScriptKind.Life, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if (1300 > distance(0) && {Driving} != comportement_hero() && 1 < chapter())
        {{
            message({p.Say(d.Line)});
        }}
    }}
}}
");
            }
        });
    }

    // A talker at the flag marshal's place by a track's start line (the race-track mode draws her there: RACEMOD.CPP marshal=)
    private static void Marshal(StoryParts p, RaceTrackReport track, string when, string talk, string which)
    {
        if (track.Marshal is not { Length: >= 10 } m) { p.Log.Add($"Flick at {which} start line left out: no flag marshal there"); return; }
        double x = m[6] / 512.0, z = m[7] / 512.0;
        var scene = OutsideScene(p.Store, x, z);
        if (scene < 0) { p.Log.Add($"Flick at {which} start line left out: no scene at cell ({x:0.#}, {z:0.#})"); return; }
        var y = track.GroundAfter?.Invoke(x, z) ?? m[8];
        p.Edit(scene, $"Flick, the marshal, talks at {which} start line (cell {x:0.#}, {z:0.#})", model =>
        {
            var flick = RaceTrackScenes.InvisibleHelper(RaceTrackScenes.CubeLocal(x, model.CubeX), (int)Math.Round(Math.Max(y, m[8])), RaceTrackScenes.CubeLocal(z, model.CubeY), 9);
            return p.Add(model, flick, Talker(when, talk, 1800));
        });
    }

    // ---- the lighthouse (scene 46) -----------------------------------------------------------------------------------------------------
    // The spell is cast as the game casts it, but it doesn't move the game on (its script set chapter() to 2, the fine weather): the storm
    // stays the night. The Wizard (actor 4) says the sun comes in the morning, Raph (actor 5) that he's back to his car and off to bed,
    // Zoe -- with Twinsen, walking together -- that she saw lights over the clouds; then Twinsen is tired, and he and Zoe are left on the
    // top together (the user, 2026-11-06: no more change of scene to the storm track's, scene 42 -- RaceTrackStory.Evening.cs: Zoe, Raph
    // and the Wizard after the spell, and the way down).
    private static void Lighthouse(StoryParts p) => p.Edit(LighthouseScene, "the spell no longer moves the game on to chapter 2: the Wizard's, Raph's and Zoe's lines, and Twinsen is tired", _ => scripts =>
    {
        // (Raph's fiancée at its foot, actor 6: the game's "The storm's gone, and my Raph's off racing the aliens' cars!" once var 56 is 3
        // -- the lamp lit, in the game; in the story it is 3 from Raph's time beaten, the evening before the storm clears. Till chapter 2
        // she says the storm's still on -- the user, 2026-11-07: "contains the line 'The storm's gone' - but it's still there")
        var fiancee = scripts.GetText(LighthouseFiancee, ScriptKind.Life);
        var lampLit = Regex.Match(fiancee, @"if \(3 > var_game\(56\)\)\s*\{\s*message\((\d+)\);\s*\}\s*else\s*\{\s*message\((\d+)\);\s*\}");
        if (!lampLit.Success) throw new NotTheGames("the lighthouse's fiancée");
        scripts.SetText(LighthouseFiancee, ScriptKind.Life, fiancee[..lampLit.Index] + $@"if (3 > var_game(56))
                    {{
                        message({lampLit.Groups[1].Value});
                    }}
                    else if (2 > chapter())
                    {{
                        message({p.Say(ChapterLine.FianceeStorm)});
                    }}
                    else
                    {{
                        message({lampLit.Groups[2].Value});
                    }}" + fiancee[(lampLit.Index + lampLit.Length)..]);
        var hero = scripts.GetText(0, ScriptKind.Life);
        // (the spell's film the story's own, SPELL1 -- night on the lighthouse's top, the storm poured back up out of its pot, the thunder,
        // the rain easing and three lights glimpsed over a gap in the clouds, Zoe pointing: the lines after it say the rest. The game's SORT
        // cleared the sky by day and landed the Esmers in town, Twinsen in his tunic, which the story hasn't come to: the user, 2026-12-21,
        // from a friend's play, "We need a new film for the lighthouse cut scene". films\SPELL1.MPG, made with tools/FerryFilm film2.py; the
        // build writes it into VIDEO\, FerryFilms.)
        // (and the film in the clothes he stands there in: the museum's overalls are his to fetch or to leave in chapter 1, and without
        // them he has climbed the lighthouse in his jumper and jeans -- the hero's body 0, which ChoiceHeroBody gives him while item 4
        // is not his. SPELL2 is SPELL1 with him so, the frames he is not in the same pictures: film2.py --outfit everyday. The user,
        // 2026-12-28, of "a second version with Twinsen's everyday clothes": yes.)
        hero = Loose(hero, "play_acf(\"SORT\");", $@"if (0 == var_game({Citadel.CitadelOveralls.OverallsSlot}))
        {{
            play_acf(""SPELL2"");
        }}
        else
        {{
            play_acf(""SPELL1"");
        }}");
        // (and the two of them arm in arm up there, actor 12, in the same clothes: CitadelOveralls.EverydayOnTop. The suit's line stays
        // as it is, before: the evening hangs Raph's way up on it)
        hero = Loose(hero, "body_obj(12, 0);", $@"body_obj(12, 0);
        if (0 == var_game({Citadel.CitadelOveralls.OverallsSlot}))
        {{
            body_obj(12, {Citadel.CitadelOveralls.EverydayOnTop});
        }}");
        hero = Loose(hero, "set_var_game(253, 2);", "");
        hero = Loose(hero, $"set_var_game({KeeperPlot}, 5);", $@"set_var_game({KeeperPlot}, 5);
        message_obj({LighthouseWizard}, {p.Say(ChapterLine.WizardSpell)});
        message_obj({LighthouseKeeper}, {p.Say(ChapterLine.RaphBed)});
        message_zoe({p.Say(ChapterLine.ZoeLights)});
        set_var_game({DayVar}, {Tired});
        {StormStepTo(StepBed)}");
        // (his body back: the spell's cutscene took it -- no_body, comportement_4 -- and the game gave it back in scene 42's landing
        // cutscene, restore_hero, which chapter 2 starts; the chapter stays 1 now, so he stood bodiless, no walking, no one answering him:
        // the scripted playthrough, chapter 1, 2026-11-05. The game's body after a cutscene, body(1): his tunic once he has it, his
        // everyday clothes otherwise (OBJECT.CPP ChoiceHeroBody) -- body(0) took his tunic off him for the rest of the story: the user,
        // 2026-11-06, "Waking up in chapter 2 resets Twinsen's outfit".) And the cutscene's cinema mode off: his "We are ready, Master"
        // turned it on (comportement_1) and the game turned it off in that same landing cutscene, so it stayed on the rest of the chapter --
        // the black bars, and Enter no longer recentring the camera on him (PERSO.CPP: not in cinema mode), nor the holomap opening (the
        // user, 2026-11-05: "After the lighthouse scene the camera seems to be broken, enter no longer centres the camera"). The scene's
        // ways out open again (its start shut them while the spell was to come: set_change_cube(1, 0), the game's own walk there); the two
        // of them in one body on the top (actor 12) each their own again, Zoe beside him; Raph off down the hill, the Wizard home
        // (RaceTrackStory.Evening.cs, LighthouseEvening). And his controls back: the Wizard's "Follow me!" held him (set_dir_obj NO_MOVE),
        // and the change of scene let him go -- left on the top, he stood there frozen.
        hero = Loose(hero, "comportement_hero(0);\nchange_cube(42);", "body(1);\n        comportement_hero(0);\n        set_dir(NO_MOVE);\n        cinema_mode(0);\n        cam_follow(0);\n        set_change_cube(1, 1);");
        scripts.SetText(0, ScriptKind.Life, hero);
    });

    // ---- the lighthouse's door, its top and the telescope there; the Wizard and the cow (scenes 46, 47) --------------------------------
    // The user, 2026-11-03: "let's allow Twinsen to enter the door and get to the top ... add in some binoculars like the ones already on
    // Citadel island to the top of the lighthouse - the same area Twinsen stands in the scripted segment. If Twinsen uses the telescope let's
    // have a small scripted cut scene of the weather wizard standing behind the cow and using Twinsen's hop forward with the 'x' key
    // animation and the cow producing clovers the same as it does when Twinsen does this"; "this should only be after Raph has already
    // unlocked it and not before". Once the spell is cast (KeeperPlot 5: Raph unlocked the door and they went up), Action at the door (its
    // zone, sceneric 0, facing it: the game's "It's locked." until then) takes Twinsen up to where the spell's scene has him (track point
    // 5), and Action there facing the lamp room back down to the door (point 6). The island's telescope stands beside him there
    // (CitadelLighthouse, CitadelProps.RailScope); Action facing it: the game's "For 3 Kashes, do you want to use the telescope?" -- paid, the cow's
    // field (scene 47): Twinsen out of sight, the camera on the Wizard behind Rosa (her zone 11, facing her) hopping as Twinsen does
    // (CitadelLighthouse.Hop) -- the fourth hop and she gives her clover (her own script, var_cube 11 past 3) -- and back up the lighthouse.
    // (ScopeVar: 1 at the cow's, 2 on the way back -- the cow's cinema mode off again there, and the camera on Twinsen, not on the
    // Wizard's number in the cow's scene: neither goes with a change of scene, so Enter never recentred the camera on him again.
    // Twinsen's track labels 160-163 in scene 46 are new.) In chapter 1 -- the night after the
    // spell -- the telescope shows the Esmers' ship coming down over the sea instead (an easter egg: RaceTrackStory.Eggs.Citadel.cs, StormLook).
    // (and the door at the foot taken by walking into it too, in any behaviour -- Action is a jump in Sporty, a blow in Aggressive: the
    // user, 2026-11-08, "The lighthouse's ground-floor door doesn't work in CITABAU.ILE ... teleport Twinsen to the top and back down again
    // when he uses the doors". Only once he's been out of its zone since he last came through it: DoorAway.)
    public const int ScopeVar = 227;
    // (both seen through the telescope's lens: the race file's lens= and lens_cube= -- RaceCarEngineFile)
    // (the cow's view: the lens's round in the screen's middle, whole, and the camera aimed CowLookUp layers above Rosa's feet so the
    // Wizard and Rosa come down into its middle -- the user, 2026-11-14: "can we get the full circle on the screen please with the scene in
    // the centre"; the round raised 14 hundredths instead ran off the top)
    private const int CowLookUp = 3;
    internal static string LensLines => $"lens={ScopeVar} 1\nlens_cube={LighthouseScene} {StormLook} 2\n";
    // (ScopeSide: the balcony by the telescope, west of the spell's place, LighthouseTop)
    private const int CowScene = 47, LighthouseTop = 60, ScopeSide = 61, ScopeAsk = 396, ScopeNo = 17, ScopeYes = 397, NoKashes = 115;
    private const int TopPoint = 5, DoorPoint = 6, Up = 160, UpDone = 161, Down = 162, DownDone = 163;
    private const int Hops = 40, HopLabel = 10, Hopped = 11, Watch = 12, Watched = 13, HeroWatching = 20;
    private static readonly (int X, int Y, int Z) DoorStep = (16600, 3300, 11152);
    private const int TopClear = 80, CowCamera = 70, RosaEntity = 119;
    // (walked into the door at the foot only once he has been out of its zone since he last came through it: come down, he stands in it,
    // and turning round there -- or the way on west, round the tower -- took him straight back up)
    private const int DoorAway = 48;
    // (the lamp room's door at the top, LampDoor (pressed against it) and DoorFront (in front of it): walked into -- once he's been out of it since he came up, TopAway -- it takes him down,
    // as the door at the foot takes him up; and Action anywhere in it goes down whichever way he faces. Only the balcony beside the telescope,
    // ScopeSide, or facing the telescope elsewhere on the top asks about the telescope. The way down was Action in the spell's place facing
    // the door alone -- a box round where the spell left him, the door due north of it on the line between "facing the door" and "facing
    // the telescope": the user, 2026-11-13, a third time, "The door to go down at the top of the lighthouse still doesn't work")
    // (none of it till the spell's evening on the top is over -- Zoe's question asked: the spell leaves Twinsen standing in DoorFront, and
    // an Action pressed through the scene took him down in the middle of it, for good; RaceTrackStory.Evening.cs ZoeWaits)
    private const int LampDoor = 62, DoorFront = 63, TopAway = 49;
    // (the storm night's telescope: the Esmers' ship the first time this visit, the Wizard and the cow after it -- the user, 2026-11-13: "if
    // Twinsen uses it once let's have the spaceship come down, if Twinsen uses it a second time let's show the wizard/cow scene")
    // (a game variable since 2026-11-14 -- the user: "we should only see the alien ship once, any subsequent usage should show us the
    // wizard/cow scene"; a scene variable, the ship came back each visit. 255: no script of the build nor the engine uses it)
    private const int ShipSeen = 255;
    // (the Wizard behind Rosa: the two one actor, one body -- Citadel/CitadelLighthouse's pair -- his place from hers as its body has it)
    // (the shot of them: a camera zone round the Wizard, off until his scene -- on the two of them, nearer than the island's 10500; 3100,
    // not 3800, and aimed a little nearer him than her: the user, 2026-11-18, "are we able to get [it] slightly closer to the wizard")
    private static readonly int[] CowShot = { 44, 34, 46, 300, 2048, 0, 3100, 8 };
    // (the telescope's shot from the lighthouse's side: turned this far off its true line, its pitch and its distance)
    private const int CowScopeTurn = 256, CowScopeAlpha = 350, CowScopeDistance = 4400;
    private static void LighthouseClimb(StoryParts p)
    {
        p.Edit(LighthouseScene, "the lighthouse's door once the spell is cast: up to its top and down, and the telescope there", model =>
        {
            if (model.TrackPoints.Count <= Math.Max(TopPoint, DoorPoint)) throw new NotTheGames("the lighthouse's track points");
            var top = model.TrackPoints[TopPoint];
            // (where he comes up and goes down to: the spell's places, each off the tower's collision -- point 5 on its top, 7628, and point 6
            // in the door's recess inside its box -- or the engine puts him back on whichever side he came from)
            var arrive = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(top.X, top.Y + TopClear, top.Z));
            model.TrackPoints.Add(new SceneTrackPoint(DoorStep.X, DoorStep.Y, DoorStep.Z));
            int upTo = arrive, downTo = arrive + 1;
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = LighthouseTop, X0 = top.X - 300, X1 = top.X + 400, Z0 = top.Z - 350, Z1 = top.Z + 400, Y0 = top.Y - 200, Y1 = top.Y + 1200, Info = new int[8] });
            // (and the balcony by the telescope itself, west of that: the telescope stands outside the spell's place -- walked up to it,
            // Action did nothing; the user, 2026-11-12, "The telescope doesn't appear to work immediately after the cut scene")
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = ScopeSide, X0 = top.X - 1100, X1 = top.X - 301, Z0 = top.Z - 1250, Z1 = top.Z + 400, Y0 = top.Y - 200, Y1 = top.Y + 1200, Info = new int[8] });
            // (the lamp room's door: on the walkway's east side, its face at the spell's place's x -- Twinsen walked up to it stands at
            // about (13482, 10622), against it; LampDoor the strip he stands in pressed against it, DoorFront the walkway in front of it, west
            // of that -- neither overlapping the other zones, as only one zone is his at a time)
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = LampDoor, X0 = 13440, X1 = 13900, Z0 = 10350, Z1 = 10771, Y0 = top.Y - 200, Y1 = top.Y + 1200, Info = new int[8] });
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = DoorFront, X0 = 13250, X1 = 13439, Z0 = 10350, Z1 = 10771, Y0 = top.Y - 200, Y1 = top.Y + 1200, Info = new int[8] });
            var scope = RaceTrackScenes.InvisibleHelper(Citadel.CitadelLighthouse.ScopeX, Citadel.CitadelLighthouse.ScopeY + 900, Citadel.CitadelLighthouse.ScopeZ, 9);
            var index = model.Actors.Count;
            // (no way out by Action at the top: only by walking into the lamp room's door, the LampDoor rule -- the user, 2026-11-17, "the exit
            // should only react if Twinsen walks into the door, and not with action. It's causing him to go through the door sometimes instead
            // of using the telescope": Action in front of the door, or at the top facing away from the telescope, took him out)
            var life = p.Add(model, scope, $@"void comportement_0()
{{
    if (2 == var_game({ScopeVar}))
    {{
        set_var_game({ScopeVar}, 0);
        cam_follow(0);
        set_dir_obj(0, NO_MOVE);
        cinema_mode(1); // (walked up the stairs: the cut-scene bars, the user, 2026-11-18)
        set_track_obj(0, label_{Up});
        set_comportement(comportement_2);
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if (0 != zone_obj(0))
    {{
        set_var_cube({DoorAway}, 1);
    }}
    if (1 == var_cube({DoorAway}) && 4 < var_game({KeeperPlot}) && {Driving} != comportement_hero() && 0 == zone_obj(0) && 2560 < beta_obj(0) && 3584 > beta_obj(0))
    {{
        set_dir_obj(0, NO_MOVE);
        cinema_mode(1);
        set_track_obj(0, label_{Up});
        set_comportement(comportement_2);
    }}
    if ({LampDoor} != zone_obj(0))
    {{
        set_var_cube({TopAway}, 1);
    }}
    if (1 == var_cube({TopAway}) && 4 < var_game({KeeperPlot}) && {Driving} != comportement_hero() && {LampDoor} == zone_obj(0) && (0 == var_cube({Once5}) || {ZoeAsksAfter} < var_cube({ZoeWaits})))
    {{
        set_comportement(comportement_3);
    }}
    swif (1 == action())
    {{
        if (4 < var_game({KeeperPlot}) && {Driving} != comportement_hero())
        {{
            if (0 == zone_obj(0) && 2560 < beta_obj(0) && 3584 > beta_obj(0))
            {{
                set_dir_obj(0, NO_MOVE);
                cinema_mode(1);
                set_track_obj(0, label_{Up});
                set_comportement(comportement_2);
            }}
            {HuntScope(DoorFront, ScopeSide, LighthouseTop)}else if ({DoorFront} == zone_obj(0))
            {{
                add_choice({ScopeNo});
                add_choice({ScopeYes});
                ask_choice_obj({index}, {ScopeAsk});
                if ({ScopeYes} == choice())
                {{
                    if (2 < nb_gold_pieces())
                    {{
                        give_gold_pieces(3);
                        if (1 == chapter() && 0 == var_game({ShipSeen}))
                        {{
                            set_var_game({ShipSeen}, 1);
                            set_var_cube({StormLook}, 1);
                        }}
                        else
                        {{
                            set_var_game({ScopeVar}, 1);
                            change_cube({CowScene});
                        }}
                    }}
                    else
                    {{
                        message_obj(0, {NoKashes});
                    }}
                }}
            }}
            else if ({ScopeSide} == zone_obj(0) || {LighthouseTop} == zone_obj(0))
            {{
                if ({ScopeSide} == zone_obj(0) || (2150 < beta_obj(0) && 3072 > beta_obj(0)))
                {{
                    add_choice({ScopeNo});
                    add_choice({ScopeYes});
                    ask_choice_obj({index}, {ScopeAsk});
                    if ({ScopeYes} == choice())
                    {{
                        if (2 < nb_gold_pieces())
                        {{
                            give_gold_pieces(3);
                            if (1 == chapter() && 0 == var_game({ShipSeen}))
                            {{
                                set_var_game({ShipSeen}, 1);
                                set_var_cube({StormLook}, 1);
                            }}
                            else
                            {{
                                set_var_game({ScopeVar}, 1);
                                change_cube({CowScene});
                            }}
                        }}
                        else
                        {{
                            message_obj(0, {NoKashes});
                        }}
                    }}
                }}
            }}
        }}
    }}
}}

void comportement_2()
{{
    if ({UpDone} == l_track_obj(0) || {DownDone} == l_track_obj(0))
    {{
        set_var_cube({DoorAway}, 0);
        set_var_cube({TopAway}, 0);
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}

void comportement_3()
{{
    set_dir_obj(0, NO_MOVE);
    cinema_mode(1);
    set_track_obj(0, label_{Down});
    set_comportement(comportement_2);
}}
");
            // (the telescope itself, on the balcony's west railing: CitadelLighthouse)
            var spyglass = p.Add(model, Citadel.CitadelProps.Actor(Citadel.CitadelProps.RailScope, Citadel.CitadelLighthouse.ScopeX, Citadel.CitadelLighthouse.ScopeY, Citadel.CitadelLighthouse.ScopeZ, Citadel.CitadelLighthouse.ScopeBeta), "void comportement_0()\n{\n}\n");
            return scripts =>
            {
                life(scripts);
                spyglass(scripts);
                scripts.SetText(0, ScriptKind.Track, scripts.GetText(0, ScriptKind.Track).TrimEnd() + $@"

label({Up});
pos_point({upTo});
beta(3072);

label({UpDone});
stop();

label({Down});
pos_point({downTo});
beta(1024);

label({DownDone});
stop();
");
            };
        });

        var wizard = Copy(p.Originals, LighthouseScene, LighthouseWizard);
        if (wizard is null || wizard.Entity != Citadel.CitadelLighthouse.Wizard) { p.Log.Add("the Wizard at the cow's left out: the lighthouse's Wizard (scene 46) not found"); return; }
        p.Edit(CowScene, "through the lighthouse's telescope: the Wizard hops behind Rosa, and she gives her clover", model =>
        {
            // (Rosa where the game has her -- and, in the weather whose road runs through her pasture, where the build put her aside
            // (RaceTrackScenes' ActorsAt, RACEMOD.CPP actor_at=: the town circuit's, CITABAU) -- the Wizard as far behind her in each)
            var cow = model.Actors.FindIndex(a => a.Entity == RosaEntity);
            if (cow < 1) throw new NotTheGames("Rosa the cow");
            var rosa = model.Actors[cow];
            // (the two of them one actor, its body his and hers -- Citadel/CitadelLighthouse's pair: as two actors pressed together the engine,
            // which sorts whole actors, not their pixels, drew his red-brown fur over her flank, a brown patch that moved as he hopped (the
            // user, 2026-11-16, "The brownness on the cow moves as the wizard moves"; 2026-11-20, "wouldn't it be easier to just create a
            // single actor for us to watch that's the combination of the wizard and rosa?"). It stands where he does, facing as she does;
            // she is hidden while it's watched. Her place in its body is from her heading in the game's scene.)
            if (rosa.Beta != Citadel.CitadelLighthouse.RosaBeta) throw new NotTheGames($"Rosa facing {rosa.Beta}, not {Citadel.CitadelLighthouse.RosaBeta}");
            var behind = Citadel.CitadelLighthouse.WizardFromRosa;
            (int X, int Y, int Z) here = (rosa.X + behind.X, rosa.Y + behind.Y, rosa.Z + behind.Z);
            var aside = (p.Scenes.ActorsAt ?? p.TownScenes.ActorsAt ?? new List<string>())
                .Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .FirstOrDefault(f => f.Length == 6 && f[1] == CowScene.ToString() && f[2] == cow.ToString());
            (int X, int Y, int Z)? there = aside is null ? null : (int.Parse(aside[3]) + behind.X, int.Parse(aside[4]) + behind.Y, int.Parse(aside[5]) + behind.Z);
            // (the weather the put-aside place is for: WeatherVar 1 while CITABAU is shown)
            var asideWeather = aside is not null && aside[0].Equals("citabau", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            // (the telescope's look: from the lighthouse's top, where it stands, towards the two -- a camera looking along heading h has
            // BetaCam 2048 - h (INTEXT.CPP CameraCenter). CowShot's fixed 2048 looked the other way, back at the lighthouse: the user,
            // 2026-11-30, "the view through the telescope is facing the telescope instead of coming from the telescope")
            (double X, double Y, double Z)? scope = null;
            if (p.Store.SceneExists(LighthouseScene) && p.Store.Load(LighthouseScene) is { } tower && tower.TrackPoints.Count > TopPoint)
                scope = (tower.CubeX * 32768.0 + tower.TrackPoints[TopPoint].X, tower.TrackPoints[TopPoint].Y, tower.CubeY * 32768.0 + tower.TrackPoints[TopPoint].Z);
            void Shot(int num, (int X, int Y, int Z) at, (int X, int Y, int Z) her)
            {
                var info = (int[])CowShot.Clone();
                (info[0], info[1], info[2]) = ((3 * at.X + 2 * her.X) / 5 / 512, her.Y / 256 + CowLookUp, (3 * at.Z + 2 * her.Z) / 5 / 512);
                if (scope is { } s)
                {
                    double dx = model.CubeX * 32768.0 + her.X - s.X, dz = model.CubeY * 32768.0 + her.Z - s.Z;
                    var heading = (int)Math.Round(Math.Atan2(dx, dz) * 2048 / Math.PI) & 4095;
                    // (CowScopeTurn off the true line, a little further back and flatter: on it, level with the tower's top, the pasture's rock
                    // and trees stood between the eye and the two -- the shot was all leaves; these from eight tries' pictures, nov30/scope)
                    info[4] = (2048 - (heading - CowScopeTurn)) & 4095;
                    info[3] = CowScopeAlpha;
                    info[6] = CowScopeDistance;
                    p.Log.Add($"the telescope's shot {num}: looking from the lighthouse's top ({s.X:0}, {s.Z:0}) along {heading}, turned {CowScopeTurn} -- camera beta {info[4]}, alpha {info[3]}, distance {info[6]} (was {CowShot[4]}, {CowShot[3]}, {CowShot[6]})");
                }
                model.Zones.Add(new SceneZoneModel { Type = 1, Num = num, X0 = at.X - 400, X1 = at.X + 400, Y0 = at.Y - 1500, Y1 = at.Y + 1500, Z0 = at.Z - 500, Z1 = at.Z + 500, Info = info });
            }
            Shot(CowCamera, here, (rosa.X, rosa.Y, rosa.Z));
            var therePoint = -1;
            if (there is { } t)
            {
                Shot(CowCamera + 1, t, (int.Parse(aside![3]), int.Parse(aside[4]), int.Parse(aside[5])));
                therePoint = model.TrackPoints.Count;
                model.TrackPoints.Add(new SceneTrackPoint(t.X, t.Y, t.Z));
            }
            // (Twinsen, unseen, a step behind the Wizard while the shot is on: the engine throws a living actor's bonus towards Twinsen
            // (EXTRA.CPP GiveExtraBonus, GetAngle2D to NUM_PERSO), and he was wherever he came into the pasture -- Rosa's clover flew off
            // away from the Wizard who had earned it. The user, 2026-12-15: "when the clover pops out, it should go towards the wizard, it
            // currently goes away from him")
            var heroBehind = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(here.X + behind.X, here.Y, here.Z + behind.Z));
            var heroBehindThere = -1;
            if (there is { } t2)
            {
                heroBehindThere = model.TrackPoints.Count;
                model.TrackPoints.Add(new SceneTrackPoint(t2.X + behind.X, t2.Y, t2.Z + behind.Z));
            }
            var heroTo = heroBehindThere < 0 ? $"pos_point({heroBehind});" : $@"if ({asideWeather} == var_game({WeatherVar}))
        {{
            pos_point({heroBehindThere});
        }}
        else
        {{
            pos_point({heroBehind});
        }}";
            wizard.X = here.X; wizard.Y = here.Y; wizard.Z = here.Z; wizard.Beta = rosa.Beta;
            wizard.Body = Citadel.CitadelLighthouse.CowPair;
            wizard.Anim = Citadel.CitadelLighthouse.PairStand;
            // (no shadow: the engine laid his on Rosa's back as he hopped behind her, a brown blot on the cow -- the user, 2026-11-14,
            // "the wizard casting a brown shadow onto the cow, let's remove this"; NO_SHADOW)
            wizard.Flags |= 1u << 12;
            // (and Rosa's own: with the Wizard's gone the brown blot stayed -- the user, 2026-11-16, "The wizard is still casting a brown
            // shadow onto the cow" -- her shadow, laid on the ground under her, drawn over her flank as the two stand pressed together)
            rosa.Flags |= 1u << 12;
            var moveThere = therePoint < 0 ? "" : $@"        if ({asideWeather} == var_game({WeatherVar}))
        {{
            pos_point({therePoint});
        }}
";
            var cameraOn = therePoint < 0 ? $"set_camera({CowCamera}, 1);" : $@"if ({asideWeather} == var_game({WeatherVar}))
        {{
            set_camera({CowCamera + 1}, 1);
        }}
        else
        {{
            set_camera({CowCamera}, 1);
        }}";
            var life = p.Add(model, wizard, $@"void comportement_0()
{{
    if (1 == var_game({ScopeVar}))
    {{
{moveThere}        set_var_cube({Hops}, 0);
        set_track(label_{HopLabel});
        set_comportement(comportement_1);
    }}
    else
    {{
        invisible(1);
        suicide();
    }}
}}

void comportement_1()
{{
    if ({Hopped} == l_track())
    {{
        add_var_cube(11, 1);
        add_var_cube({Hops}, 1);
        if (3 < var_cube({Hops}))
        {{
            set_track(label_{Watch});
            set_comportement(comportement_2);
        }}
        else
        {{
            set_track(label_{HopLabel});
        }}
    }}
}}

void comportement_2()
{{
    if ({Watched} == l_track())
    {{
        set_var_game({ScopeVar}, 2);
        change_cube({LighthouseScene});
    }}
}}
");
            var w = model.Actors.Count - 1;
            // (her clover in the weather she's put aside in: Twinsen's hop behind her is counted in the game's zone 11, behind her own place
            // -- in CITABAU the town circuit's road, where she isn't. A zone of its own as far behind her other place, counted in that
            // weather only, and zone 11 in the other only -- the user, 2026-11-17, "The cow's script to give a clover bonus seems to be broken
            // in citabau.ile")
            const int GameCowZone = 11;
            var asideZone = -1;
            if (aside is not null && model.Zones.FirstOrDefault(zn => zn.Type == 2 && zn.Num == GameCowZone) is { } cowZone)
            {
                asideZone = Enumerable.Range(GameCowZone + 20, 200).First(n => model.Zones.All(zn => zn.Type != 2 || zn.Num != n));
                int dx = int.Parse(aside[3]) - rosa.X, dy = int.Parse(aside[4]) - rosa.Y, dz = int.Parse(aside[5]) - rosa.Z;
                // (its height: her place's ground falls away behind her there -- Twinsen stood 200 under zone 11's height moved with her)
                model.Zones.Add(new SceneZoneModel { Type = 2, Num = asideZone, X0 = cowZone.X0 + dx, X1 = cowZone.X1 + dx, Y0 = cowZone.Y0 + dy - 1200, Y1 = cowZone.Y1 + dy, Z0 = cowZone.Z0 + dz, Z1 = cowZone.Z1 + dz, Info = new int[8] });
            }
            return scripts =>
            {
                life(scripts);
                scripts.SetText(w, ScriptKind.Track, $@"label(0);
anim({Citadel.CitadelLighthouse.PairStand});
stop();

label({HopLabel});
anim({Citadel.CitadelLighthouse.PairHop});
wait_anim();
anim({Citadel.CitadelLighthouse.PairStand});
wait_nb_dizieme(4);

label({Hopped});
stop();

label({Watch});
anim({Citadel.CitadelLighthouse.PairStand});
wait_nb_second(4);

label({Watched});
stop();
");
                // (Rosa herself hidden while the pair stands in her place: her own script still gives the clover, var_cube 11 past 3)
                scripts.SetText(cow, ScriptKind.Life, Loose(scripts.GetText(cow, ScriptKind.Life), "void comportement_0()\n{", $@"void comportement_0()
{{
    if (1 == var_game({ScopeVar}))
    {{
        invisible(1);
    }}"));
                var hero = scripts.GetText(0, ScriptKind.Life);
                if (asideZone >= 0)
                    hero = Loose(hero, $"{GameCowZone} == zone() && 2500 < beta()",
                        $"({GameCowZone} == zone() && {1 - asideWeather} == var_game({WeatherVar}) || {asideZone} == zone() && {asideWeather} == var_game({WeatherVar})) && 2500 < beta()");
                hero = Loose(hero, "if (6 == var_game(83))", $@"if (1 == var_game({ScopeVar}))
    {{
        invisible(1);
        set_dir(NO_MOVE);
        {heroTo}
        cinema_mode(1);
        {cameraOn}
        cam_follow({w});
        set_comportement(comportement_{HeroWatching});
    }}
    else if (6 == var_game(83))");
                scripts.SetText(0, ScriptKind.Life, hero.TrimEnd() + $@"

void comportement_{HeroWatching}()
{{
    if (0 == var_game({ScopeVar}))
    {{
        set_comportement(comportement_1);
    }}
}}
");
            };
        });
    }

    // ---- the slate's hidden pages (scenes 15, 9, 22) ---------------------------------------------------------------------------------
    private static void HiddenPages(StoryParts p)
    {
        // the museum: the blueprints in a display case (Action by it): seen (Q_BLUEPRINT 1) -- Miss Bloop (actor 9), asked, tells whose they
        // were -- and with the slate copied onto it (2), Miss Bloop's word on it
        p.Edit(Museum, "the blueprints of the dream's track in a display case: seen, and copied onto the slate; Miss Bloop tells whose they were", model =>
        {
            // (a sprite, unseen: a sprite that speaks has the picture held as it is while it speaks -- MESSAGE.CPP InitWhoSpeak, 5bae8ba --
            // where a helper of a 3D entity is "animated" and the dialogue redraws round it from the bare background)
            var file = RaceTrackScenes.SpriteProp(BlueprintFile.X, BlueprintFile.Y, BlueprintFile.Z, RaceTrackScenes.PaperSprite, 9);
            file.Flags |= RaceTrackScenes.InvisibleFlag;
            var life = p.Add(model, file, Talker("4 > chapter()", $@"            if (2 > var_game({QBlueprint}) && 0 < var_game({Slate}))
            {{
                if (0 == var_game({QBlueprint}))
                {{
                    message({p.Say(ChapterLine.BlueprintFile)});
                    message_obj(0, {p.Say(ChapterLine.BlueprintDream)});
                }}
                message_obj(0, {p.Say(ChapterLine.CopyOnto)});
                set_var_game({QBlueprint}, 2);
                message_obj(9, {p.Say(ChapterLine.BloopCopied)});
            }}
            else
            {{
                message({p.Say(ChapterLine.BlueprintFile)});
                if (2 > var_game({QBlueprint}))
                {{
                    message_obj(0, {p.Say(ChapterLine.BlueprintDream)});
                    set_var_game({QBlueprint}, 1);
                }}
            }}"));
            return scripts =>
            {
                life(scripts);
                var bloop = scripts.GetText(9, ScriptKind.Life);
                if (!bloop.Contains("message(8);") || !bloop.Contains("message(20);")) throw new NotTheGames("Miss Bloop's");
                // (whose they were, and her word on his racing overalls after it, 8 without them, 20 her thanks -- the blueprints seen first, she
                // spoke of nothing else till the slate had copied them, a chapter later, and the overalls are what chapter 2's race asks for)
                scripts.SetText(9, ScriptKind.Life, Loose(bloop, "else if (1 == var_cube(1))\n    {", $@"else if (1 == var_cube(1) && 1 == var_game({QBlueprint}))
    {{
        message({p.Say(ChapterLine.BloopOldThing)});
        if (0 == var_game(4))
        {{
            message(8);
        }}
        else if (0 == var_cube(13))
        {{
            message(20);
            set_var_cube(13, 1);
        }}
        set_var_cube(1, 0);
    }}
    else if (1 == var_cube(1))
    {{"));
            };
        });

        // the museum: in for nothing in the story -- the hall's door (actor 3) opens once its guard (actor 2) has sold a ticket, the game's
        // 15 kashes, and chapter 1's Twinsen has 10 (Tim's for the umbrella); in chapter 2 the Cup's purse pays the museum or the pharmacy's
        // gallic acid, not both (the scripted playthrough by inputs, 2026-11-07: he stood against the shut door). The Cup's winner, on the
        // museum's own wall, is let in free: "yes" to the ticket opens the door and takes nothing.
        // (since 2026-11-21 the grobo at the door asks for a password instead, and any answer does -- the museum always free, any chapter: the
        // user, 2026-11-20, "when Twinsen talks to him he says 'What's the password?' ... If Twinsen responds with one of the first two
        // answers the grobo should trigger the door and tell Twinsen 'Go ahead, Miss. Bloop is in the next room', if Twinsen answers 'Code
        // Operation: Green Spoon' let's have the grobo laugh, and say 'That's funny, welcome to the free museum dedicated to the world famous
        // Twinsen', and then trigger the door. The museum should always be free now". The game's talk -- its greeting, its ticket and
        // price, the yes/no -- replaced whole; the door opened as the ticket opened it, set_track(label_10). Let in already: the way on.)
        p.Edit(Museum, "the museum's door grobo: \"What's the password?\", any of Twinsen's three answers lets him in, free", _ => scripts =>
        {
            var guard = scripts.GetText(2, ScriptKind.Life);
            var talk = new System.Text.RegularExpressions.Regex(@"set_anim_dial\(166\);.*?set_var_cube\(1, 0\);", System.Text.RegularExpressions.RegexOptions.Singleline);
            if (!talk.IsMatch(guard)) throw new InvalidOperationException("the museum guard's talk isn't the game's");
            // the door's button pressed before he's let in (the hero's zone 0: the guard sent to his track's label 3): the game's "Know, sir,
            // that I alone have the right to press this button!! You must pay to enter!" (34) -- nothing to pay now; the guard asks the
            // password instead, the same talk as speaking to him (the user, 2026-11-22: "the grobo as we enter the museum, if we try to
            // press the button tells Twinsen that he has to pay, which he no longer does")
            var button = new System.Text.RegularExpressions.Regex(@"message\(34\);(\s*)set_track\(label_0\);");
            if (!button.IsMatch(guard)) throw new InvalidOperationException("the museum guard's button line isn't the game's");
            guard = button.Replace(guard, "set_var_cube(1, 1);$1set_track(label_1);", 1);
            int antennas = p.Say(ChapterLine.PasswordAntennas), santa = p.Say(ChapterLine.PasswordSanta), spoon = p.Say(ChapterLine.PasswordSpoon);
            scripts.SetText(2, ScriptKind.Life, talk.Replace(guard, $@"set_anim_dial(166);
        if (0 == var_cube(7) && 0 == var_cube(9))
        {{
            add_choice({antennas});
            add_choice({santa});
            add_choice({spoon});
            ask_choice({p.Say(ChapterLine.MuseumPassword)});
            if ({spoon} == choice())
            {{
                message({p.Say(ChapterLine.MuseumFunny)});
            }}
            else if ({santa} == choice())
            {{
                message({p.Say(ChapterLine.MuseumSantaReply)});
            }}
            else
            {{
                set_anim_dial({GuardArmUp});
                message({p.Say(ChapterLine.MuseumFailFunFrock)});
                set_anim_dial(166);
            }}
            set_var_cube(8, 1);
            set_var_cube(7, 1);
            save_comportement();
            set_dir(NO_MOVE);
            set_track(label_10);
            set_comportement(comportement_2);
        }}
        else
        {{
            message({p.Say(ChapterLine.MuseumGoAhead)});
            set_track(label_0);
        }}
        set_var_cube(1, 0);", 1));
        });

        // the museum's security room (upstairs, its door the game's actor 5 -- opened by the red button on its desk, actor 6, when that is hit):
        // the door's lower panes of glass out (Citadel/CitadelMuseumDoor; the race file's ball_through= lets Twinsen's ball through it) and a
        // mop in a bucket out on the floor, on the line from the door to the desk (Citadel/CitadelProps.Broom): hit, the two tip over and the
        // handle comes down on the button in a short cut scene, and the door opens as the button's own hit opens it (the user, 2026-11-17: "The
        // user needs to throw their magic ball through the missing glass in the door, to hit the broom, the broom then falls in a short cut
        // scene and activates the red button which causes the door to open"; 2026-11-19: "Let's replace the broom with a mop and bucket, and
        // position the mop and bucket in the middle of the room between the door and the button")
        p.Edit(Museum, "the security room: a mop and bucket before the desk, hit through the door's broken panes it falls on the red button and the door opens", model =>
        {
            if (Citadel.CitadelMuseumDoor.GapSprite >= 0 && model.Actors.Count > MuseumDoor) model.Actors[MuseumDoor].Sprite = Citadel.CitadelMuseumDoor.GapSprite;
            // (its fall's bodies its own entity's, generics 1 to MopFallFrames: CitadelProps.MopEntity; the props' five without it)
            var mopEntity = Citadel.CitadelProps.MopEntity(p.Store.Directory);
            var mop = Citadel.CitadelProps.Actor(mopEntity >= 0 ? 1 : Citadel.CitadelProps.MopUp, MopFoot.X, MopFoot.Y, MopFoot.Z);
            if (mopEntity >= 0) mop.Entity = mopEntity;
            mop.Flags |= 1u;               // (CHECK_OBJ_COL: in the way, and hit by a ball -- hit_by() tells)
            mop.Armor = 51; mop.LifePoints = 50;
            var frames = mopEntity >= 0 ? Enumerable.Range(1, Citadel.CitadelProps.MopFallFrames).ToArray() : Citadel.CitadelProps.MopFrames;
            var steps = string.Concat(Enumerable.Range(1, frames.Length - 1).Select(k => $"    if ({MopLabel + k} == l_track())\n    {{\n        body({frames[k]});\n    }}\n"));
            var mopIndex = model.Actors.Count;
            var addMop = p.Add(model, mop, $@"void comportement_0()
{{
    if (0 == hit_by())
    {{
        cinema_mode(1);
        set_dir_obj(0, NO_MOVE);
        set_track(label_{MopLabel});
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
{steps}    if ({MopLabel + frames.Length} == l_track())
    {{
        sample({MuseumButtonSample});
        set_track_obj({MuseumButton}, label_10);
        set_track_obj({MuseumDoor}, label_0);
        set_var_cube({MuseumButtonState}, 1);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (100 == l_track_obj({MuseumDoor}))
    {{
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
}}
");
            // (hit: standing a moment; each body of the fall a tenth of a second; on the button half a second, then it clicks)
            var track = $"label(0);\nstop();\n\nlabel({MopLabel});\nwait_nb_dizieme(2);\n" +
                        string.Concat(Enumerable.Range(1, frames.Length - 2).Select(k => $"label({MopLabel + k});\nwait_nb_dizieme(1);\n")) +
                        $"label({MopLabel + frames.Length - 1});\nwait_nb_dizieme(5);\nlabel({MopLabel + frames.Length});\nstop();\n";
            // (Miss Bloop, talked to while the door is shut -- the button's state, var_cube(2), 0 -- ends on the hint: whatever she has said
            // before it, in every branch of her talk, the blueprints' too (HiddenPages' edit before this one). Not once he has the overalls (4),
            // freed by that door: the button's state is the visit's, and she thanked him for the door and called it shut in one breath)
            // (and with no ball of his own yet, the first time: Twinsen says where his is, and the holomap points at his house till he has it --
            // 2026-12-27, RaceTrackStory.Hints)
            var stuck = p.Say(ChapterLine.BloopStuckDoor);
            var noBall = $@"
            if (0 == var_game(1) && 0 == var_game({BallWanted}))
            {{
                set_var_game({BallWanted}, 1);
                message_obj(0, {CitadelLaterId(p.Say, CitadelLater.TwinsenBallHome)});
                set_holo_pos({HomeArrow});
            }}";
            return scripts =>
            {
                addMop(scripts);
                scripts.SetText(mopIndex, ScriptKind.Track, track);
                var bloop = scripts.GetText(9, ScriptKind.Life);
                if (!bloop.Contains("set_var_cube(1, 0);")) throw new NotTheGames("Miss Bloop's talk");
                scripts.SetText(9, ScriptKind.Life, bloop.Replace("set_var_cube(1, 0);", $"if (0 == var_cube({MuseumButtonState}) && 0 == var_game(4))\n        {{\n            message({stuck});{noBall}\n        }}\n        set_var_cube(1, 0);"));
            };
        });

        // the museum: the picture of Twinsen with a cup on the hall's north wall (Citadel/CitadelMuseum), Action in front of it says what it
        // is (the user, 2026-11-06: "make it examinable") -- an unseen helper at the wall's foot under it, as the blueprints' is
        p.Edit(Museum, "the picture of Twinsen with a cup: Action in front of it reads its plate", model =>
        {
            var plate = RaceTrackScenes.SpriteProp(TrophyPlate.X, TrophyPlate.Y, TrophyPlate.Z, RaceTrackScenes.PaperSprite, 9);
            plate.Flags |= RaceTrackScenes.InvisibleFlag;
            return p.Add(model, plate, Talker("0 <= chapter()", $"            message({p.Say(ChapterLine.TrophyPicture)});", 1300));
        });

        // the neighbour: his sheet of drawings (the game's sewer map, retold the storm track's sheet: IslandRetell) -- told of, Q_SHEET 1;
        // brought out with the gallic acid, 2, with Zoe's word on the slate filling up -- and nothing of the game's after it: no pyramid
        // (item 6), the picture of the map and its slate page left out (the sheet's page is for later)
        p.Edit(Neighbour, "the neighbour's design sheet: told of (variable 232 1), brought out with the gallic acid (2); no pyramid, no sewer map", _ => scripts =>
        {
            var hero = scripts.GetText(0, ScriptKind.Life);
            hero = Loose(hero, "pcx(4, 0);", "");
            hero = Loose(hero, "oneif (1 == var_game(28))\n{\nmemo_ardoise(5);\n}", "");
            scripts.SetText(0, ScriptKind.Life, hero);
            var man = scripts.GetText(2, ScriptKind.Life);
            man = Loose(man, "set_var_game(54, 1);", $"set_var_game(54, 1);\n        if (0 == var_game({QSheet}))\n        {{\n            set_var_game({QSheet}, 1);\n        }}");
            man = man.Replace("message(406);", $"message(406);\n    set_var_game({QSheet}, 2);\n    message_zoe({p.Say(ChapterLine.ZoeTwoTracks)});");
            man = Loose(man, "found_object(6);\nset_var_game(6, 1);", "");
            man = Loose(man, "set_var_game(6, 1);\nfound_object(6);", "");
            scripts.SetText(2, ScriptKind.Life, man);
        });

        // the pharmacy: from chapter 2 (the morning ferry's delivery), the pharmacist (actor 3) sells the gallic acid for 50 kashes, until
        // the sheet is read -- "come back when you've won something" without them
        p.Edit(Pharmacy, $"the pharmacist sells the gallic acid (item {GallicAcid}) for {GallicPrice} kashes in chapter 2", _ => scripts =>
        {
            var hero = scripts.GetText(0, ScriptKind.Life);
            scripts.SetText(0, ScriptKind.Life, Loose(hero, "if (1250 > distance_message(3))\n{\nswitch (chapter())", $@"if (1250 > distance_message(3) && 2 == chapter() && 0 == var_game({GallicAcid}) && 2 > var_game({QSheet}))
            {{
                add_choice(16);
                add_choice(17);
                ask_choice_obj(3, {p.Say(ChapterLine.GallicPrice)});
                if (16 == choice())
                {{
                    if ({GallicPrice} <= nb_gold_pieces())
                    {{
                        give_gold_pieces({GallicPrice});
                        message_obj(3, {p.Say(ChapterLine.GallicThere)});
                        found_object({GallicAcid});
                        set_var_game({GallicAcid}, 1);
                    }}
                    else
                    {{
                        message_obj(3, {p.Say(ChapterLine.GallicComeBack)});
                    }}
                }}
                set_var_cube(0, 1);
            }}
            else if (1250 > distance_message(3))
            {{
                switch (chapter())"));
        });
    }

    // The landing's three islanders: one Action, one answer -- the nearest's (the user, 2026-11-10's leftovers: at the aliens' landing one
    // Action was answered by all three in reach, each in turn). A script can't compare distances to others, so it's done in rings over
    // the frames after the Action: any of them in reach (1500) asks (var_cube CrowdAsk); the first of them, the clock, widens the ring a
    // frame at a time -- 600, 1000, 1500 from Twinsen -- and the first inside it answers (CrowdSaid), the rest keep quiet; the clock clears
    // all three once one has answered or the ring is past 1500.
    private const int CrowdAsk = 61, CrowdRing = 62, CrowdSaid = 63;
    private static string CrowdTalker(bool clock, string talk) => $@"void comportement_0()
{{
    if (2 == chapter())
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
{(clock ? $@"    if (1 == var_cube({CrowdSaid}) || 3 < var_cube({CrowdRing}))
    {{
        set_var_cube({CrowdAsk}, 0);
        set_var_cube({CrowdRing}, 0);
        set_var_cube({CrowdSaid}, 0);
    }}
    if (1 == var_cube({CrowdAsk}))
    {{
        add_var_cube({CrowdRing}, 1);
    }}
" : "")}    swif (1 == action())
    {{
        if (1500 > distance(0) && {Driving} != comportement_hero())
        {{
            set_var_cube({CrowdAsk}, 1);
        }}
    }}
    if (1 == var_cube({CrowdAsk}) && 0 == var_cube({CrowdSaid}))
    {{
        if ((1 == var_cube({CrowdRing}) && 600 > distance(0)) || (2 == var_cube({CrowdRing}) && 1000 > distance(0)) || (3 == var_cube({CrowdRing}) && 1500 > distance(0)))
        {{
            set_var_cube({CrowdSaid}, 1);
{talk}
        }}
    }}
}}
";

    // ---- chapter 2's people in town (scenes 42, 3, 43, 8) ---------------------------------------------------------------------------
    private static void TownPeople(StoryParts p)
    {
        // round the Esmer of the landing: a quetch, a grobo and a rabbibunny of the game's (the landing crowd's, the Tavern's), each with
        // a word on the night's work
        // (each well apart from the next: walking up to one came nearer another, who answered -- one Action, the nearest)
        var crowd = new (SceneActorModel? Who, ChapterLine Line)[]
        {
            (CopyOf(p.Originals, AliensScene, CrowdQuetch), ChapterLine.Quetch),
            (CopyOf(p.Originals, AliensScene, CrowdGrobo), ChapterLine.Grobo),
            (Copy(p.Originals, TavernScene, TavernRabbibunny), ChapterLine.Rabbibunny),
        };
        p.Edit(Citadel.CitadelLanding.Scene, "three islanders round the Esmers' landing, each with a word on the night's work", model =>
        {
            var edits = new List<Action<SceneScripts>>();
            foreach (var ((who, line), spot) in crowd.Zip(Citadel.CitadelLanding.Onlookers))
            {
                if (who is null) continue;
                Place(who, model, LandingPlace(model, p.Town, spot, Citadel.CitadelLanding.Ship));
                edits.Add(p.Add(model, who, CrowdTalker(edits.Count == 0, $"            message({p.Say(line)});")));
            }
            if (edits.Count == 0) throw new NotTheGames("no room round the landing");
            return scripts => { foreach (var e in edits) e(scripts); };
        });
        // (no Raph outside the Tavern: his car -- he in it -- waits in the town circuit's pit lane the whole of chapter 2 (PitTalk), and the
        // two of him were seen at once -- the user, 2026-12-21, from a friend's play: "Raph appears to be both by the tavern and in his car in
        // the pitlane of the race track with the other racers causing him to be in two places at the same time, we should fix this, probably
        // by dropping him from outside the tavern unless he's needed there". He wasn't: his two lines there, RaphParked and RaphPolish, only
        // wondered where his car had gone.)

        // in the Tavern (scene 3), Tim (actor 6) the first time he's talked to in a visit: the Tavern exactly as it was, and the umbrella
        // on its hook by the door (Q_THIEF 6: take it if you like) or the hook waiting for it, and where Luc is while his barrel car is a
        // wheel short (in the yard: Yard); then his own lines (the game's, retold). Luc (actor 5) is back behind his bar once the wheel is
        // on (RaceTrackStory.Retired.cs), and after the race it's his round, as he promised in the yard.
        // (the user, 2026-11-06: "Tim says the umbrella is on a hook by the door, but there's no umbrella there". The hook is on the
        // door's left side (the one the camera sees, inside its arch), the umbrella hanging from it (CitadelProps) while it's back
        // (Q_THIEF 6) and Twinsen hasn't taken it: Action by it, his line and the umbrella his (item 20), gone from the hook.)
        // (the umbrella's hook by the Tavern's door, and Tim keeping it for her, gone: the umbrella goes back to its owner in the pharmacy --
        // PharmacyCustomer; the user, 2026-11-10: "The umbrella can go back to the pharmacy customer")
        p.Edit(TavernScene, "Luc behind his bar: his round after the race", _ => scripts =>
            scripts.SetText(TavernLuc, ScriptKind.Life, Loose(scripts.GetText(TavernLuc, ScriptKind.Life), "message(46);", $@"if (2 == chapter() && 0 < var_game({WonVar}))
            {{
                message({p.Say(ChapterLine.LucToast)});
            }}
            else
            {{
                message(46);
            }}")));
        p.Edit(TavernScene, "Tim in the Tavern put back: exactly as it was, the umbrella's hook, and where Luc is", _ => scripts =>
        {
            var tim = scripts.GetText(TavernTim, ScriptKind.Life);
            scripts.SetText(TavernTim, ScriptKind.Life, Loose(tim, "if (0 == var_cube(1))\n{\nif (1 == var_game(51))\n{\nmessage(43);", $@"if (0 == var_cube(1) && 2 == chapter() && 0 == var_cube({Once1}))
        {{
            set_var_cube({Once1}, 1);
            message({p.Say(ChapterLine.TimTavern)});
            if ({WheelFitted} > var_game({QLucCar}))
            {{
                message({p.Say(ChapterLine.TimLucAway)});
            }}
        }}
        else if (0 == var_cube(1))
        {{
            if (1 == var_game(51))
            {{
                message(43);"));
        });

        // the harbour in the fine weather: Felix the fisherman (the game's own, actor 2: a rabbibunny with his rod, put aside off the town
        // circuit's road by the scrap) and beside him by the scrap the old tyre he fished out of the harbour (a body of its own, CitadelProps).
        // The user, 2026-11-06: the wheel in the scrap answered only once Luc had told of it (Q_LUCCAR 2), so found first it couldn't be picked
        // up; "model a round rubber tyre"; he "found an old tyre and will give it to him for some more fishing bait", the bait from the shop
        // at any time, handed over at once if Twinsen has it; 2026-11-09: "The man by the scrap is Felix the fisherman which is why he wants
        // the bait". Spoken to in chapter 2 -- Twinsen's own script's talk to him, Action in front of him -- Felix asks for a tin of bait
        // (Mr. Bazoo's, QBait); with one, the tyre is Twinsen's (QBait BaitTraded; Q_LUCCAR 3 once Luc has told -- before, the yard tells and
        // fits it at once) and gone from beside him. His own lines the other chapters.
        // (Was a copy of the landing crowd's grobo -- Bob, BODY.HQR 152 -- by the scrap, unseen, saying it: the user took Felix beside it for
        // the talker; seen since 2026-11-21 -- "the tyre is talking instead of Felix" -- an extra character stood there: the user, 2026-11-22,
        // "We seem to have gained an extra character ... by the quay - the green grobo, I'm not sure the reason for this change". Gone.)
        if (OffRoad(p.Town, Scrap.X, Scrap.Z, 1) is { } scrapAt && OffRoad(p.Town, scrapAt.X + 1.5, scrapAt.Z, 1, 3) is { } tyreAt
            && OutsideScene(p.Store, tyreAt.X, tyreAt.Z) == Harbour)
            p.Edit(Harbour, $"Felix the fisherman: the old tyre he'll trade for a tin of bait by the harbour's scrap at cell ({tyreAt.X:0.#}, {tyreAt.Z:0.#})", model =>
            {
                // (on the quay's paving, a decor of the island's over its ground: 1074 high where Twinsen stands there, 156 over the ground -- the
                // game seats only Twinsen on it, a prop fell through to the ground under it)
                var tyre = Citadel.CitadelProps.Actor(Citadel.CitadelProps.Tyre, RaceTrackScenes.CubeLocal(tyreAt.X, model.CubeX), Math.Max((int)Math.Round(tyreAt.Y), QuayPaving), RaceTrackScenes.CubeLocal(tyreAt.Z, model.CubeY));
                // (beside him until it is traded)
                var tyreLife = p.Add(model, tyre, $@"void comportement_0()
{{
    if (2 == chapter() && {BaitTraded} != var_game({QBait}))
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if ({BaitTraded} == var_game({QBait}))
    {{
        suicide();
    }}
}}
");
                return scripts =>
                {
                    tyreLife(scripts);
                    // (Twinsen's script: Action in front of Felix -- his own talk, "Hello" and Felix's line of the moment, set going by the
                    // fisherman's var_cube 0 -- in chapter 2 the tyre's talk instead, Felix turned to him, his lines his)
                    var hero = scripts.GetText(0, ScriptKind.Life);
                    scripts.SetText(0, ScriptKind.Life, Loose(hero, $"if (0 != l_track_obj({Felix}) && 1250 > distance_message({Felix}))", $@"if (2 == chapter() && 1250 > distance_message({Felix}))
                {{
                    set_track_obj({Felix}, label_10);
                    if ({BaitTraded} == var_game({QBait}))
                    {{
                        message_obj({Felix}, {p.Say(ChapterLine.BobAfter)});
                    }}
                    else
                    {{
                        message_obj({Felix}, {p.Say(ChapterLine.BobWheel)});
                        if ({BaitHeld} == var_game({QBait}))
                        {{
                            message_obj(0, {p.Say(ChapterLine.TyreBait)});
                            message_obj({Felix}, {p.Say(ChapterLine.TyreDeal)});
                            message_obj(0, {p.Say(ChapterLine.WheelSeen)});
                            set_var_game({QBait}, {BaitTraded});
                            set_var_game({ErrandSlot}, {ErrandTyre});
                            found_object({ErrandSlot});
                            if ({LucTold} == var_game({QLucCar}))
                            {{
                                set_var_game({QLucCar}, {WheelFound});
                            }}
                        }}
                    }}
                }}
                else if (0 != l_track_obj({Felix}) && 1250 > distance_message({Felix}))"));
                };
            });
        else p.Log.Add("The tyre at the harbour left out: no room off the town circuit by the scrap");

        // the ferry office (scene 8): Mrs. Brune (actor 3), once Twinsen has the ticket in chapter 2, and Zoe coming too as crew
        p.Edit(FerryOffice, "Mrs. Brune at the ferry office: the ticket for the Desert, and Zoe goes free as crew", _ => scripts =>
        {
            var brune = scripts.GetText(3, ScriptKind.Life);
            scripts.SetText(3, ScriptKind.Life, Loose(brune, "message(316);", $@"if (2 == chapter() && 0 < var_game({FerryTicket}))
                {{
                    message_zoe({p.Say(ChapterLine.ZoeCrew)});
                    message({p.Say(ChapterLine.Brune)});
                }}
                else
                {{
                    message(316);
                }}"));
        });
    }

    // ---- Mr. Bazoo's shop (scene 14): fishing bait ----------------------------------------------------------------------------------
    // The user, 2026-11-06: "Add fishing bait as an item in the shop. Twinsen can buy it at any time (not gated on the quest), so if he
    // already has bait he just hands it over when Felix asks." A tin of it on the counter's end (CitadelProps), sold as the game's own
    // goods are -- Twinsen's script asks when he faces it from near (distance_message: in front of him), Mr. Bazoo names the price,
    // "No, I am not interested." / "OK, I'll buy it!" (the game's 17 and 16), 2 kashes -- any chapter: QBait 1. One tin at a time.
    private static void BaitShop(StoryParts p) => p.Edit(Shop, "Mr. Bazoo sells a tin of fishing bait (2 kashes, at any time)", model =>
    {
        var tin = model.Actors.Count;
        // (off the counter once bought, as the game's meca-penguin's display is -- the user, 2026-11-08: one tin, and gone then)
        var add = p.Add(model, Citadel.CitadelProps.Actor(Citadel.CitadelProps.Bait, BaitTin.X, BaitTin.Y, BaitTin.Z, 400, settles: true), $@"void comportement_0()
{{
    if (0 < var_game({QBait}))
    {{
        suicide();
    }}
}}
");
        return scripts =>
        {
            add(scripts);
            var hero = scripts.GetText(0, ScriptKind.Life);
            scripts.SetText(0, ScriptKind.Life, Loose(hero, "else\n{\nswitch (zone())", $@"else if (0 == var_game({QBait}) && 750 > distance_message({tin}))
            {{
                bulle(0);
                if (0 < var_game({QBait}))
                {{
                    message_obj({Bazoo}, {p.Say(ChapterLine.BaitPlenty)});
                }}
                else if (1 == var_game({ShopkeeperGone}))
                {{
                    set_var_game({QBait}, {BaitHeld});
                    message_obj(0, {p.Say(ChapterLine.BaitBought)});
                    set_var_game({ErrandSlot}, {ErrandBait});
                    found_object({ErrandSlot});
                }}
                else
                {{
                    add_choice(17);
                    add_choice(16);
                    ask_choice_obj({Bazoo}, {p.Say(ChapterLine.BaitPrice)});
                    if (16 == choice())
                    {{
                        if ({BaitPrice} <= nb_gold_pieces())
                        {{
                            give_gold_pieces({BaitPrice});
                            set_var_game({QBait}, {BaitHeld});
                            message_obj(0, {p.Say(ChapterLine.BaitBought)});
                            set_var_game({ErrandSlot}, {ErrandBait});
                            found_object({ErrandSlot});
                        }}
                        else
                        {{
                            message(115);
                        }}
                    }}
                }}
                bulle(1);
            }}
            else
            {{
                switch (zone())"));
        };
    });

    // ---- the bike taxi in town (scene 48), from chapter 2 on --------------------------------------------------------------------------
    // The user, 2026-11-06: "the taxi still drives round over the race track after the rain clears". The game's motorbike Rabbibunny (entity
    // 100, scene 48's) loops the town square from chapter 2 on (its points 30-33, its tracks 0-7), and the town circuit, built the night
    // the rain clears, runs across the square. Now he waits for fares at a stand of his own beside the square, off the circuit (TaxiPark:
    // its track to the stand, and back there after a ride, his labels 3 and 6); stopped, his ride is the game's as before (in front of him
    // within 2200 he pulls up, Action asks where to).
    // (labels 8 and 9, free below 10: his script keeps a track below 10 when he pulls up for Twinsen -- stop_l_track -- and goes back to it)
    private const int TaxiEntity = 100, TaxiPark = 8, TaxiBack = 9;
    private static void TaxiStand(StoryParts p) => p.Edit(UmbrellaScene, "the bike taxi waits at a stand off the town circuit (it looped the square across it)", model =>
    {
        var taxi = model.Actors.FindIndex(a => a.Entity == TaxiEntity);
        if (taxi < 0 || model.TrackPoints.Count < 35) throw new NotTheGames("no bike taxi");
        // (his stand: off the circuit by the square's west side, where his rides come in -- point 34)
        var p34 = model.TrackPoints[34];
        double x = model.CubeX * 64 + p34.X / 512.0, z = model.CubeY * 64 + p34.Z / 512.0;
        if (OffRoad(p.Town, x, z, 2, 8) is not { } at || !RaceTrackScenes.InCube(model, at.X, at.Z)) throw new NotTheGames("no room off the circuit by the square");
        var stand = model.TrackPoints.Count;
        model.TrackPoints.Add(new SceneTrackPoint(RaceTrackScenes.CubeLocal(at.X, model.CubeX), (int)Math.Round(at.Y), RaceTrackScenes.CubeLocal(at.Z, model.CubeY)));
        var face = Facing(at, x, z).Beta;
        p.Log.Add($"the bike taxi's stand at cell ({at.X:0.#}, {at.Z:0.#}), {at.Y:0}");
        return scripts =>
        {
            var life = scripts.GetText(taxi, ScriptKind.Life);
            life = Loose(life, "else\n{\nswitch (rnd(8))", $@"else if (2 <= chapter())
    {{
        pos_point({stand});
        beta({face});
        set_track(label_{TaxiPark});
        set_comportement(comportement_1);
    }}
    else
    {{
        switch (rnd(8))");
            life = Loose(life, "if (1 == var_cube(12))\n{\nset_track(label_6);\n}\nelse\n{\nset_track(label_3);\n}", $"set_track(label_{TaxiBack});");
            // (pulled up for Twinsen, his braking carries him on a little: Twinsen gone, back to the stand, not on from where he stopped)
            life = Loose(life, "restore_l_track();", $"set_track(label_{TaxiBack});");
            scripts.SetText(taxi, ScriptKind.Life, life);
            scripts.SetText(taxi, ScriptKind.Track, scripts.GetText(taxi, ScriptKind.Track).TrimEnd() + $@"

label({TaxiPark});
anim(0);
stop();

label({TaxiBack});
anim(317);
goto_point({stand});
anim(0);
stop();
");
        };
    });

    // ---- the yard by the carport (scene 49) -------------------------------------------------------------------------------------------
    // Luc, the Tavern's boss, by his barrel car and its lost back wheel, and Zoe with her spanner: Luc tells of the wheel and Zoe of Bob's
    // tyre (Q_LUCCAR 2, the harbour's arrow); with the tyre traded for bait at the harbour (QBait BaitTraded) Zoe fits it, Luc stands them a
    // round after the race, and Zoe gives the portable radio from Baldino (item 26; Q_LUCCAR 4: the town circuit's gate opens) -- the
    // tyre first, before Luc has told (the user, 2026-11-06: "make the order not matter"), Luc says what it's for as it goes on. Luc is
    // gone from the yard once it's on (back behind his bar in the Tavern: the game's Luc, RaceTrackStory.Retired.cs, with his toast after
    // the race). Zoe asked later: the slate's hidden pages, or the two of them found.
    // (one Action, one telling: Twinsen beside them both was answered by Luc and then by Zoe too, the same lines twice -- the user,
    // 2026-11-06, "the missing back wheel is told twice". Luc, before Zoe in the scene's order, marks each frame whether he spoke
    // (var_cube Once2), and Zoe keeps quiet for an Action he has answered)
    // Luc's barrel waits in Twinsen's carport, a back wheel short, not in the pit lane (the race file's opponent_when=, OpponentWhen), and
    // the tyre handed over is a cut scene (the user, 2026-11-17: "When Twinsen hands over the tyre to Zoe to fit, we get a small scripted cut
    // scene where Zoe fits the tyre then Luc drives off to join the racers. This stops him being in two places at once"): Twinsen watching
    // from FitView, Zoe walks to the lost wheel and works at it (her animation 87), the wheel on; back by Luc, the lines; Luc walks to his
    // barrel, gets in, and drives it out of the carport and north up the path out of the yard (the car's life runs it all). Where
    // Twinsen's own car stands in the carport (the island new, or fetched home) there's no room for the barrel: none in the yard then, and
    // the tyre fitted at once as before. While the barrel is in the carport Zoe doesn't fetch Twinsen's car home (it would be made under it).
    private const int FitStage = 50, CarHere = 51, FitView = 60, ZoeFit = 60, ZoeFitted = 61, ZoeBack = 62, ZoeHome = 63, LucToCar = 60, LucAtCar = 61;
    private const int BarrelDrive = 1, BarrelGone = 2, FitClank = 510, BuggyNear = 1500;
    private static void Yard(StoryParts p)
    {
        var luc = Copy(p.Originals, TavernScene, TavernLuc);
        var zoe = Copy(p.Originals, OpeningScene, Zoe);
        if (luc is null || zoe is null || OffRoad(p.Town, YardSpot.X, YardSpot.Z, 1) is not { } lucAt || OffRoad(p.Town, lucAt.X + 1.5, lucAt.Z - 1, 1, 3) is not { } zoeAt
            || OutsideScene(p.Store, lucAt.X, lucAt.Z) is not (var scene and >= 0) || OutsideScene(p.Store, zoeAt.X, zoeAt.Z) != scene)
        {
            p.Log.Add("Luc and Zoe in the yard left out: no room off the town circuit by the carport");
            return;
        }
        p.Edit(scene, $"Luc and Zoe in the yard at cell ({lucAt.X:0.#}, {lucAt.Z:0.#}): his barrel car's wheel, Felix's tyre, the radio", model =>
        {
            Place(luc, model, Facing(lucAt, zoeAt.X, zoeAt.Z));
            Place(zoe, model, Facing(zoeAt, lucAt.X, lucAt.Z));
            var lucIndex = model.Actors.Count;
            var zoeIndex = lucIndex + 1;
            var tyre = $"{WheelFitted} > var_game({QLucCar}) && {BaitTraded} == var_game({QBait})";
            // (the lines once the wheel's on -- said in the cut scene by the barrel's life, or at once without it -- and what it does)
            var fittedLines = $@"                message_obj({zoeIndex}, {p.Say(ChapterLine.ZoeGoodAsOld)});
                message_obj({lucIndex}, {p.Say(ChapterLine.LucRound)});
                if ({Scolded} == var_game({Drunk}))
                {{
                    message_obj(0, {EveningId(p.Say, EveningLine.TwinsenLemonade)});
                }}
                message_obj({zoeIndex}, {EveningId(p.Say, EveningLine.ZoeNoDrink)});
                message_obj({zoeIndex}, {p.Say(ChapterLine.ZoeRadio)});
                found_object({Radio});
                set_var_game({Radio}, 1);
                message_obj({zoeIndex}, {p.Say(ChapterLine.ZoePitBox)});";
            var fitted = $@"                if ({LucTold} > var_game({QLucCar}))
                {{
                    message_obj({lucIndex}, {p.Say(ChapterLine.LucTyre)});
                }}
{fittedLines}
                set_var_game({QLucCar}, {WheelFitted});
                set_var_game({ErrandSlot}, 0);
                clr_holo_pos({WheelArrow});";
            var handOver = $@"                if (1 == var_cube({CarHere}))
                {{
                    if ({LucTold} > var_game({QLucCar}))
                    {{
                        message_obj({lucIndex}, {p.Say(ChapterLine.LucTyre)});
                    }}
                    set_var_cube({FitStage}, 1);
                }}
                else
                {{
{fitted}
                }}";
            var told = $@"                message_obj({lucIndex}, {p.Say(ChapterLine.LucWheel)});
                message_obj({zoeIndex}, {p.Say(ChapterLine.ZoeFitIt)});
                set_var_game({QLucCar}, {LucTold});
                set_holo_pos({WheelArrow});";
            luc.Move = 3; zoe.Move = 3;
            var lucLife = p.Add(model, luc, Talker($"2 == chapter() && {WheelFitted} > var_game({QLucCar})", $@"            if (0 == var_cube({FitStage}))
            {{
            set_var_cube({Once2}, 1);
            if ({tyre})
            {{
{handOver}
            }}
            else if ({WheelFitted} > var_game({QLucCar}))
            {{
{told}
            }}
            else
            {{
                message({p.Say(ChapterLine.LucRound)});
            }}
            }}", 1200, $"    set_var_cube({Once2}, 0);\n"));
            // (first, the car left abandoned in another of the island's scenes -- RACEMOD.CPP car_home=: she has had it brought home, and it
            // is made again under the carport the next time the yard is entered. LBRA issues #17 and #16, the user: "when the car is in a
            // different scene she tells us she found it abandoned and returned it to the house")
            var zoeLife = p.Add(model, zoe, Talker("2 == chapter()", $@"            if (0 != var_cube({FitStage}))
            {{
            }}
            else if (0 == var_cube({Once2}) && 1 == var_game({CarAwayVar}) && 0 == var_cube({CarHere}))
            {{
                message({EveningId(p.Say, EveningLine.ZoeCarHome)});
                set_var_game({CarFetchVar}, 1);
            }}
            else if (0 == var_cube({Once2}) && {tyre})
            {{
{handOver}
            }}
            else if (0 == var_cube({Once2}) && {WheelFitted} > var_game({QLucCar}))
            {{
{told}
            }}
            else if (0 != var_cube({Once2}))
            {{
                set_var_cube({Once2}, 0);
            }}
            else if (1 == var_game({BallWanted}) && 0 == var_game(1) && 0 == var_game(4))
            {{
                message_obj(0, {CitadelLaterId(p.Say, CitadelLater.TwinsenBallZoe)});
                message({CitadelLaterId(p.Say, CitadelLater.ZoeBallWhere)});
            }}
            else if (2 == var_game({QSheet}))
            {{
                message({p.Say(ChapterLine.ZoeTwoTracks)});
            }}
            else if (0 < var_game({Slate}) && (2 > var_game({QBlueprint}) || 2 > var_game({QSheet})))
            {{
                message({p.Say(ChapterLine.ZoeSlate)});
            }}
            else
            {{
                message({p.Say(ChapterLine.ZoePitBox)});
            }}", 1000));

            // the barrel in the carport, where Twinsen's car stands (CarHome), nose in: its lost back wheel on the open side, towards the
            // camera; Twinsen's car (the carport's actor, the one there) -- if it is here, the barrel isn't
            int Local(double cells, int cube) => Math.Clamp(RaceTrackScenes.CubeLocal(cells, cube), 0, IslandFile.CubeSize - 1);
            var home = RaceTrackIsland.Citadel.CarHome!.Value;
            var (carX, carZ) = (Local(home.X, model.CubeX), Local(home.Z, model.CubeY));
            const int CarY = 250, NoseIn = 3072;
            // (Twinsen's car: the buggy's entity's actor, as RaceTrackScenes finds it -- where the scene file has it isn't the carport, the
            // engine puts it there as the scene starts: InitBuggy)
            var buggy = model.Actors.FindIndex(1, a => a.Entity == RaceTrackScenes.BuggyEntity);
            var buggyHere = buggy > 0 ? $" || {BuggyNear} > distance({buggy})" : "";
            var barrel = SceneOps.BlankActor(SceneGame.Lba2, carX, CarY, carZ, RaceTrackBaldinoCar.RacerEntity);
            barrel.Body = RaceTrackCharacterCars.LucShortGeneric; barrel.Beta = NoseIn;
            // (a carrier: a body glides on goto_point_3d only as one -- GERETRAK.CPP TM_GOTO_POINT_3D)
            barrel.Flags = 0x1000u | RaceTrackScenes.CarrierFlag; barrel.Move = 3; barrel.LifePoints = -1;
            int Point(int x, int z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, CarY, z));
            // (Zoe at the lost wheel, outside it, facing it: the back axle 310 behind the barrel's middle, its wheel 470 out; by a point
            // clear of the house's corner, there and back; Luc to the same spot; Twinsen watching from the yard, clear of the barrel's
            // way out; the barrel's way: backed out east, then north up the path to the road, past the yard's edge)
            const int ViaX = 1850, ViaZ = 50;
            var via = Point(carX + ViaX, carZ + ViaZ);
            // (a walk's goto_point is done 500 short of its point: each walker's point that far past where he is to stop, along his way
            // from `via`)
            int Walk(int x, int z, int fromX, int fromZ)
            {
                double dx = x - fromX, dz = z - fromZ, d = Math.Max(1, Math.Sqrt(dx * dx + dz * dz));
                return Point((int)Math.Round(x + dx / d * 500), (int)Math.Round(z + dz / d * 500));
            }
            var atWheel = Walk(carX + 310, carZ + 850, carX + ViaX, carZ + ViaZ);
            // (Zoe's way between her spot and `via` passes Luc where he stands, 538 off -- and walking off turned to Twinsen, who had
            // talked to her from Luc's side, she came round in an arc into Luc's side and walked into it for ever: the user, 2026-12-13,
            // "Zoe getting stuck walking into Luc when going to fix Luc's car", seen again in the engine with her there. Now every leg
            // starts turned to where it goes (TurnTo), and the way bends round him at `round`: a point on the far side of the line from
            // him, RoundClear off, each leg from it clear of him by more than that)
            const int RoundClear = 900;
            var (homeX, homeZ) = (model.Actors[zoeIndex].X, model.Actors[zoeIndex].Z);
            var (lucX, lucZ) = (model.Actors[lucIndex].X, model.Actors[lucIndex].Z);
            var (viaAtX, viaAtZ) = (carX + ViaX, carZ + ViaZ);
            (int X, int Z)? round = null;
            {
                double sx = viaAtX - homeX, sz = viaAtZ - homeZ, len2 = Math.Max(1, sx * sx + sz * sz);
                var t = Math.Clamp(((lucX - homeX) * sx + (lucZ - homeZ) * sz) / len2, 0, 1);
                double cx = homeX + sx * t - lucX, cz = homeZ + sz * t - lucZ, off = Math.Sqrt(cx * cx + cz * cz);
                if (off < RoundClear)
                {
                    // (away from him across the line; were he on it, to its right)
                    if (off < 1) { cx = sz; cz = -sx; off = Math.Sqrt(cx * cx + cz * cz); }
                    round = ((int)Math.Round(lucX + cx / off * RoundClear), (int)Math.Round(lucZ + cz / off * RoundClear));
                }
            }
            string TurnTo(int fromX, int fromZ, int toX, int toZ) => $"anim(0);\nangle({RaceTrackMath.Turn(Math.Atan2(toX - fromX, toZ - fromZ))});\nanim(1);\n";
            var zoeOut = round is { } r1
                ? TurnTo(homeX, homeZ, r1.X, r1.Z) + $"goto_point({Walk(r1.X, r1.Z, homeX, homeZ)});\n" + TurnTo(r1.X, r1.Z, viaAtX, viaAtZ)
                : TurnTo(homeX, homeZ, viaAtX, viaAtZ);
            var zoeHomePt = round is { } r2 ? Walk(homeX, homeZ, r2.X, r2.Z) : Walk(homeX, homeZ, viaAtX, viaAtZ);
            var zoeIn = round is { } r3
                ? TurnTo(viaAtX, viaAtZ, r3.X, r3.Z) + $"goto_point({Walk(r3.X, r3.Z, viaAtX, viaAtZ)});\n" + TurnTo(r3.X, r3.Z, homeX, homeZ)
                : TurnTo(viaAtX, viaAtZ, homeX, homeZ);
            var toWheel = TurnTo(viaAtX, viaAtZ, carX + 310, carZ + 850);
            // (Luc in by the open side, where Zoe worked: a point past the barrel's back is inside its box, and he walked into it for ever)
            var lucCarPt = atWheel;
            var (viewX, viewZ) = (carX + 1550, carZ + 1050);
            var view = Point(viewX, viewZ);
            var out1 = Point(carX + 3050, carZ);
            var out2 = Point(carX + 3450, carZ - 4230);
            var out3 = Point(carX + 3450, 300);
            // (all three seen from the cubes beside the yard's too -- from the path below it, Zoe and Luc weren't there till he crossed:
            // RaceTrackStory.Neighbours)
            WantStandIn(scene, luc, $"2 == chapter() && {WheelFitted} > var_game({QLucCar})", "Luc in the yard");
            WantStandIn(scene, zoe, "2 == chapter()", "Zoe in the yard");
            WantStandIn(scene, barrel, $"2 == chapter() && {WheelFitted} > var_game({QLucCar})", "Luc's barrel car in the yard");
            var barrelIndex = model.Actors.Count;
            var barrelLife = p.Add(model, barrel, $@"void comportement_0()
{{
    if (2 != chapter() || {WheelFitted} <= var_game({QLucCar}){buggyHere})
    {{
        invisible(1);
        suicide();
    }}
    else
    {{
        set_var_cube({CarHere}, 1);
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if (1 == var_cube({FitStage}))
    {{
        set_var_cube({FitStage}, 2);
        cinema_mode(1);
        set_dir_obj(0, NO_MOVE);
        set_track_obj(0, label_{FitView});
        set_track_obj({zoeIndex}, label_{ZoeFit});
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if ({ZoeFitted} == l_track_obj({zoeIndex}))
    {{
        body({RaceTrackCharacterCars.LucEmptyGeneric});
        set_track_obj({zoeIndex}, label_{ZoeBack});
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    if ({ZoeHome} == l_track_obj({zoeIndex}))
    {{
{fittedLines}
        set_track_obj({lucIndex}, label_{LucToCar});
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    if ({LucAtCar} == l_track_obj({lucIndex}))
    {{
        kill_obj({lucIndex});
        body({RaceTrackCharacterCars.Luc.Generic});
        set_track(label_{BarrelDrive});
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
    if ({BarrelGone} == l_track())
    {{
        set_var_game({QLucCar}, {WheelFitted});
        set_var_game({ErrandSlot}, 0);
        clr_holo_pos({WheelArrow});
        set_var_cube({CarHere}, 0);
        set_var_cube({FitStage}, 0);
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        invisible(1);
        suicide();
    }}
}}
");
            var viewBeta = RaceTrackMath.Turn(Math.Atan2(carX - viewX, carZ - viewZ));
            return scripts =>
            {
                lucLife(scripts); zoeLife(scripts); barrelLife(scripts);
                // (turned to the path north in steps a tenth of a second apart: the racer entity's own turning, angle(), took half a minute)
                var turn = string.Concat(Enumerable.Range(1, 8).Select(k => $"beta({NoseIn - 128 * k});\nwait_nb_dizieme(1);\n"));
                scripts.SetText(barrelIndex, ScriptKind.Track, $"label(0);\nstop();\n\nlabel({BarrelDrive});\nspeed(1400);\ngoto_point_3d({out1});\n{turn}speed(2600);\ngoto_point_3d({out2});\ngoto_point_3d({out3});\n\nlabel({BarrelGone});\nstop();\n");
                scripts.SetText(zoeIndex, ScriptKind.Track, $"label(0);\nstop();\n\nlabel({ZoeFit});\n{zoeOut}goto_point({via});\n{toWheel}goto_point({atWheel});\nanim(0);\nangle(2048);\nanim(87);\nwait_nb_dizieme(6);\nsample({FitClank});\nwait_nb_dizieme(8);\nsample({FitClank});\nwait_nb_dizieme(8);\nsample({FitClank});\nwait_nb_dizieme(8);\nanim(0);\n\nlabel({ZoeFitted});\nstop();\n\nlabel({ZoeBack});\n{TurnTo(carX + 310, carZ + 850, viaAtX, viaAtZ)}goto_point({via});\n{zoeIn}goto_point({zoeHomePt});\nanim(0);\nangle({model.Actors[zoeIndex].Beta});\n\nlabel({ZoeHome});\nstop();\n");
                scripts.SetText(lucIndex, ScriptKind.Track, $"label(0);\nstop();\n\nlabel({LucToCar});\n{TurnTo(lucX, lucZ, viaAtX, viaAtZ)}goto_point({via});\n{toWheel}goto_point({lucCarPt});\nanim(0);\n\nlabel({LucAtCar});\nstop();\n");
                scripts.SetText(0, ScriptKind.Track, scripts.GetText(0, ScriptKind.Track).TrimEnd() + $"\n\nlabel({FitView});\npos_point({view});\nbeta({viewBeta});\nanim(0);\nstop();\n");
            };
        });
    }

    // ---- the game's Zoe in the yard, the morning of the storm (scene 49) ---------------------------------------------------------------
    // The user, 2026-11-06: "Zoe still tells Twinsen that she's off to watch the race practice, but then goes to the dinofly." The game's
    // Zoe (actor 4) comes out of the door after Twinsen (var 40 2: her place by the door, then comportement_9) with "I'm off to watch the
    // race practice..." (the game's 212, retold), or out of the door once he is away from it (var 40 1: comportement_5), and walks the
    // game's way to the Dino-Fly (track labels 2-13: var 40 3-13, 14 there), where she stays the chapter. In chapter 1 she goes the way
    // she says: north up the path out of the yard, towards the storm track (two points of her own: past the door, and the yard's north
    // edge, where the path goes into the storm track's scene), and is gone there; var 40 is 14 from her first step, as the game's
    // walk ends, so the house and the island's other scenes go on as they did, and the yard has no Zoe in chapter 1 after it (var 40
    // 3-14). Chapter 2's yard has the story's own Zoe (Yard; the game's gone there, RaceTrackStory.Retired.cs). She walks all the way to the
    // yard's edge, and is gone only once Twinsen is well away from her there (the user, 2026-11-06: "after she talks to Twinsen she walks a
    // few steps and then vanishes. Instead she should walk all the way to her new position if it stays in view"): she was gone as she came
    // within reach of her last point, still in the yard; her new place is by the storm track's start line, where she watches the
    // practice (RaceTrackStory.Apply step 4).
    private static readonly (int X, int Y, int Z) YardPath = (18816, 250, 4400), YardNorthEdge = (18816, 250, 60);
    // (the storm track's scene, where the yard's path comes into it -- Twinsen comes in at its edge, z 32512 -- a little further on)
    private static readonly (int X, int Y, int Z) YardPathIn = (18816, 250, 31300);
    private const int ZoeOutOfSight = 4500;
    private const int YardZoe = 4, ZoeOff = 40, ZoeGone = 41, ZoeOffComportement = 11;
    // (her way on into the storm track's scene: 1 from her first step out of the yard, till the start line's Zoe there has walked on from
    // the path's end to her place, 2 -- the user, 2026-11-08, third report: following her up the path, Twinsen went into that scene ahead
    // of her, and the yard's Zoe was gone with the yard: RaceTrackStory.Apply's start line Zoe)
    internal const int ZoeOnHerWay = 242;
    private static void YardZoeLeaves(StoryParts p) => p.Edit(CarScene, "the game's Zoe in the yard in chapter 1: off up the path to the race practice she speaks of, not to the Dino-Fly", model =>
    {
        var first = model.TrackPoints.Count;
        model.TrackPoints.Add(new SceneTrackPoint(YardPath.X, YardPath.Y, YardPath.Z));
        model.TrackPoints.Add(new SceneTrackPoint(YardNorthEdge.X, YardNorthEdge.Y, YardNorthEdge.Z));
        return scripts =>
        {
            var life = scripts.GetText(YardZoe, ScriptKind.Life);
            if (!life.Contains("set_track(label_51);") || !life.Contains("message(212);")) throw new NotTheGames("the yard's Zoe");
            // (gone as the yard starts once she has left: before the game's own start, which the retirements' gate finds as it was)
            life = Loose(life, "void comportement_0()\n{", $@"void comportement_0()
{{
    if (2 > chapter() && 2 < var_game(40) && 15 > var_game(40))
    {{
        suicide();
    }}");
            // (by the door, her line said: off north; the game's walk to the Dino-Fly from chapter 2 on -- where it never comes, she's
            // gone from the yard then)
            life = Loose(life, "set_comportement(comportement_1);\nset_dir_obj(0, MOVE_MANUAL);\nset_track(label_2);", $@"set_dir_obj(0, MOVE_MANUAL);
        if (2 > chapter())
        {{
            set_var_game(40, 14);
            set_var_game({ZoeOnHerWay}, 1);
            set_track(label_{ZoeOff});
            set_comportement(comportement_{ZoeOffComportement});
        }}
        else
        {{
            set_comportement(comportement_1);
            set_track(label_2);
        }}");
            // (out of the door after him, once he is away: the same way)
            life = Loose(life, "set_var_game(40, 3);\nset_track(label_2);\nset_comportement(comportement_1);", $@"if (2 > chapter())
            {{
                set_var_game(40, 14);
                set_var_game({ZoeOnHerWay}, 1);
                set_track(label_{ZoeOff});
                set_comportement(comportement_{ZoeOffComportement});
            }}
            else
            {{
                set_var_game(40, 3);
                set_track(label_2);
                set_comportement(comportement_1);
            }}");
            life = life.TrimEnd() + $@"

void comportement_{ZoeOffComportement}()
{{
    if ({ZoeGone} == l_track() && {ZoeOutOfSight} < distance(0))
    {{
        suicide();
    }}
}}
";
            scripts.SetText(YardZoe, ScriptKind.Life, life);
            scripts.SetText(YardZoe, ScriptKind.Track, scripts.GetText(YardZoe, ScriptKind.Track).TrimEnd() + $@"

label({ZoeOff});
anim(89);
goto_point({first});
goto_point({first + 1});
anim(88);
angle(2048);

label({ZoeGone});
stop();
");
        };
    });

    // ---- the town circuit's start line (its start scene) ------------------------------------------------------------------------------
    // The Esmer herald beside the line: the Two Worlds Cup, the entry, six cars, and the magic slate (item 28); and Flick at her place.
    private static void StartLine(StoryParts p)
    {
        Marshal(p, p.Town, "1 < chapter()", $@"            if ({WheelFitted} > var_game({QLucCar}))
            {{
                message({p.Say(ChapterLine.FlickTown)});
            }}
            else if (0 < var_game({WonVar}))
            {{
                message({p.Say(ChapterLine.FlickTownWon)});
            }}
            else if (0 == var_game({EntryPaid}))
            {{
                message({p.Say(ChapterLine.FlickTownEntry)});
            }}
            else if (0 == var_game({Citadel.CitadelOveralls.OverallsSlot}))
            {{
                message({p.Say(ChapterLine.FlickTownOutfit)});
                set_var_game({OutfitTold}, 1);
            }}
            else
            {{
                message({p.Say(ChapterLine.FlickTownReady)});
            }}", "the town circuit's");
        PitTalk(p);
        if (p.TownScenes.StartScene < 0 || p.Town.StartLine.Count == 0) { p.Log.Add("the herald at the town circuit's start line left out: no start scene"); return; }
        var herald = Copy(p.Originals, AliensScene, Alien);
        var start = p.Town.StartLine[0];
        p.Edit(p.TownScenes.StartScene, "the Esmer herald by the town circuit's start line: the Cup, the entry, six cars, the magic slate", model =>
        {
            var sides = new[] { -1, 1 };
            var edits = new List<Action<SceneScripts>>();
            // (beside the line, or -- the town circuit's line is on its bridge, over the sea -- on the nearest ground off the roads, in the
            // start scene's cube)
            bool InCube((double X, double Z, double Y, int Beta) at) => (int)Math.Floor(at.X / 64) == model.CubeX && (int)Math.Floor(at.Z / 64) == model.CubeY;
            // (clear of the Wizard's encore -- his spot is the nearest ground to the line too, and the herald stood right behind him: the user,
            // 2026-11-22, "At the race start line there's an alien sup standing right behind the wizard, let's move it")
            var wizardAt = TownWizardSpot(p, model.CubeX, model.CubeY);
            bool ClearOfWizard(double x, double z, double cells) => wizardAt is not { } w || (x - w.X) * (x - w.X) + (z - w.Z) * (z - w.Z) >= cells * cells;
            (double X, double Z, double Y, int Beta)? Near(double back, double aside)
            {
                if (Beside(p.Town, start, back, 1, sides) is { } b && InCube(b) && ClearOfWizard(b.X, b.Z, 2.5)) return b;
                double x = start.X - start.DirX * back - start.DirZ * aside, z = start.Z - start.DirZ * back + start.DirX * aside;
                return OffRoad(p.Town, x, z, 1, 24, (px, pz) => ClearOfWizard(px, pz, 2.5)) is { } o && Facing(o, start.X, start.Z) is var f && InCube(f) ? f : null;
            }
            int heraldIndex = -1;
            (double X, double Z, double Y, int Beta)? heraldSpot = null;
            if (herald is not null && Near(3, 0) is { } h)
            {
                Place(herald, model, h);
                (heraldIndex, heraldSpot) = (model.Actors.Count, h);
                p.Log.Add($"the herald at cell ({h.X:0.#}, {h.Z:0.#}), {h.Y:0}");
                // (the slate once the entry's paid, not before -- the user, 2026-12-01: "The Magic slate to be given to Twinsen after he's
                // paid the race entry fee instead of before"; till then the herald's welcome)
                // (and the entry, twenty kashes, paid to him, as it was to Mr. Paul beside him till 2026-12-14 -- the user: "we appear to have
                // Mr. Paul by the race track and also driving, let's remove him from besides the race track and give his line to either the
                // wizard or the esmer": the Esmers run the Cup and pay its purse. Asked when Twinsen has the kashes, else to come back with
                // them; paid, he's on the grid -- the start line's gate, ENTRY_PAID, open; a lost race runs again without paying twice. His
                // welcome, the Cup's way, once a visit -- var_cube HeraldWelcomed -- then the entry)
                edits.Add(p.Add(model, herald, Talker("2 == chapter()", $@"            if (0 != var_game({WonVar}))
            {{
                message({p.Say(ChapterLine.HeraldLeads)});
            }}
            else if (0 < var_game({EntryPaid}) && 0 == var_game({Slate}))
            {{
                message({p.Say(ChapterLine.HeraldSlate)});
                found_object({Slate});
                set_var_game({Slate}, 1);
            }}
            else if (0 < var_game({EntryPaid}))
            {{
                message({p.Say(ChapterLine.PaulOnGrid)});
            }}
            else
            {{
                if (0 == var_cube({HeraldWelcomed}))
                {{
                    message({p.Say(ChapterLine.HeraldWelcome)});
                    set_var_cube({HeraldWelcomed}, 1);
                }}
                if ({EntryFee} > nb_gold_pieces())
                {{
                    message({p.Say(ChapterLine.PaulEntry)});
                    message({p.Say(ChapterLine.PaulShort)});
                }}
                else
                {{
                    message({p.Say(ChapterLine.PaulEntry)});
                    add_choice({p.Say(ChapterLine.PaulPay)});
                    add_choice({p.Say(ChapterLine.PaulNotNow)});
                    ask_choice({p.Say(ChapterLine.PaulAsk)});
                    if ({p.Say(ChapterLine.PaulPay)} == choice())
                    {{
                        give_gold_pieces({EntryFee});
                        set_var_game({EntryPaid}, 1);
                        message({p.Say(ChapterLine.PaulPaid)});
                        message({p.Say(ChapterLine.HeraldSlate)});
                        found_object({Slate});
                        set_var_game({Slate}, 1);
                    }}
                }}
            }}
            if (0 == var_game({WonVar}) && {WheelFitted} > var_game({QLucCar}))
            {{
                message({p.Say(ChapterLine.PaulSix)});
            }}
            if (0 == var_game({WonVar}) && 0 == var_game({Citadel.CitadelOveralls.OverallsSlot}))
            {{
                message({p.Say(ChapterLine.HeraldOutfit)});
                set_var_game({OutfitTold}, 1);
            }}")));
            }
            // (Mr. Paul no longer stands beside the herald: he drives in the race -- his car on the grid, his word from it -- and won, he is
            // back at the port, the game's own Mr. Paul on the quay)
            if (edits.Count == 0) throw new NotTheGames("no room by the start line");
            edits.Add(PrizeAtLine(p, model, start, heraldIndex, heraldSpot, -1, null));
            return scripts => { foreach (var e in edits) e(scripts); };
        });
    }

    // The town circuit won: the prize given at the start line by those who give it, seen -- Twinsen, out of his car here, walked up to Mr.
    // Paul and the herald (the cut scene's bars across), their words and the purse, the trophy and the slate, and his again. Anywhere else
    // on the island it waits for the line (RaceTrackStory's prize helper gives it only where neither stands here). The user, 2026-11-24:
    // "After the Citadel race (citabau.ile) Twinsen has somebody talking to him at the end of the race, but they're not on screen. Let's see
    // if we can walk Twinsen over to who ever is talking and make sure they're clearly on screen before the dialogue starts". His walk is
    // his track's labels PrizeWalk on (past the game's 0-8 and 60 here); a walk that hasn't got there in PrizeTimeout frames (something in
    // his way) puts him there.
    private const int PrizeWalk = 250, PrizeTick = 70, PrizeWait = 71, PrizeTimeout = 40;   // (PrizeWait counts tens of frames)
    // (the start scene's var_cube: the herald's welcome said this visit)
    private const int HeraldWelcomed = 72;
    private const double PrizeBack = 2.2;
    private static Action<SceneScripts> PrizeAtLine(StoryParts p, SceneModel model, (double X, double Z, double Y, double DirX, double DirZ) start,
        int heraldIndex, (double X, double Z, double Y, int Beta)? heraldSpot, int paulIndex, (double X, double Z, double Y, int Beta)? paulSpot)
    {
        // (who says what: Mr. Paul the purse and the trophy, the herald the slate and Twinsen's lead -- either, the other's lines too)
        int paulSays = paulIndex >= 0 ? paulIndex : heraldIndex, heraldSays = heraldIndex >= 0 ? heraldIndex : paulIndex;
        var spots = new[] { heraldSpot, paulSpot }.Where(s => s is not null).Select(s => s!.Value).ToList();
        double mx = spots.Average(s => s.X), mz = spots.Average(s => s.Z), my = spots.Average(s => s.Y);
        // (beside them as the camera sees them, not before them: the island's camera looks along -x -z, so a step along (1, -1) or (-1, 1)
        // is across the screen -- the side nearer the start line. Before them, he stood between the camera and Mr. Paul)
        double side = (start.X - mx) - (start.Z - mz) >= 0 ? 1 : -1;
        double tx = mx + side * PrizeBack / Math.Sqrt(2), tz = mz - side * PrizeBack / Math.Sqrt(2);
        var talk = model.TrackPoints.Count;
        model.TrackPoints.Add(new SceneTrackPoint(RaceTrackScenes.CubeLocal(tx, model.CubeX), (int)Math.Round(p.Town.GroundAfter?.Invoke(tx, tz) ?? my),
            RaceTrackScenes.CubeLocal(tz, model.CubeY)));
        var beta = RaceTrackMath.Turn(Math.Atan2(mx - tx, mz - tz));
        p.Log.Add($"the town circuit's prize at its start line: Twinsen walked to cell ({tx:0.#}, {tz:0.#}) before {(paulIndex >= 0 ? "Mr. Paul" : "")}{(paulIndex >= 0 && heraldIndex >= 0 ? " and " : "")}{(heraldIndex >= 0 ? "the herald" : "")}");
        var controller = RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2);
        var life = p.Add(model, controller, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({Driving} == comportement_hero() && 0 == var_game({HasCar}))
    {{
        set_var_game({HasCar}, 1);
    }}
    if (1 == var_game({WonVar}) && {Driving} != comportement_hero())
    {{
        cinema_mode(1);
        set_dir_obj(0, NO_MOVE);
        set_track_obj(0, label_{PrizeWalk});
        set_var_cube({PrizeTick}, 0);
        set_var_cube({PrizeWait}, 0);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if ({PrizeWalk + 1} == l_track_obj(0) || {PrizeWalk + 3} == l_track_obj(0))
    {{
        set_comportement(comportement_3);
    }}
    else
    {{
        add_var_cube({PrizeTick}, 1);
        if (10 < var_cube({PrizeTick}))
        {{
            set_var_cube({PrizeTick}, 0);
            add_var_cube({PrizeWait}, 1);
        }}
        if ({PrizeTimeout} == var_cube({PrizeWait}))
        {{
            set_track_obj(0, label_{PrizeWalk + 2});
        }}
    }}
}}

void comportement_3()
{{
    message_obj({paulSays}, {p.Said(Line.PaulTicket)});
    add_gold_pieces({Purse});
    message_obj({paulSays}, {p.Say(ChapterLine.PaulTrophy)});
    set_var_game({ErrandSlot}, {ErrandTrophy});
    found_object({ErrandSlot});
    if (0 == var_game({Slate}))
    {{
        message_obj({heraldSays}, {p.Say(ChapterLine.HeraldSlate)});
        found_object({Slate});
        set_var_game({Slate}, 1);
    }}
    message_obj({heraldSays}, {p.Say(ChapterLine.HeraldLeads)});
    set_var_game({WonVar}, 2);
    cinema_mode(0);
    set_dir_obj(0, MOVE_MANUAL);
    set_comportement(comportement_1);
}}
");
        return scripts =>
        {
            life(scripts);
            scripts.SetText(0, ScriptKind.Track, scripts.GetText(0, ScriptKind.Track).TrimEnd() +
                $"\n\nlabel({PrizeWalk});\nanim(1);\ngoto_point({talk});\nanim(0);\nbeta({beta});\n\nlabel({PrizeWalk + 1});\nstop();\n" +
                $"\nlabel({PrizeWalk + 2});\npos_point({talk});\nbeta({beta});\nanim(0);\n\nlabel({PrizeWalk + 3});\nstop();\n");
        };
    }
}
