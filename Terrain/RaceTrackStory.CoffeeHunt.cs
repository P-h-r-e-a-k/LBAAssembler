namespace LBAAssembler.Terrain;

// Dottie's pace notes: the coffee flask hunt (the user, 2026-12-20: "Plan out a scavenger hunt of clues that Twinsen has to follow across
// Citadel and Desert island, when he solves the last clue he's going to find a special item, which will be a coffee flask that he'll be able
// to fill up and drink from for a temporary speed boost. The speed boost will last as long as our current coffee does. Let's have the coffee
// flask store 4 drinks"; the plan, v3, 2026-12-20; 2026-12-21: "Let's start please").
// Dottie, the Citadel Cycles owner's great-aunt, a rally co-driver who ran a coffee pit-stop at every rally, hid her flask and left a trail of
// pace notes across Citadel and the White Leaf Desert: seventeen notes, then the flask in her old camp in the islet's caves.
//   - HuntNotes: the last of her notes Twinsen has, 0 (not started) to 17. A stop gives note k+1 when he has note k: in order, each once.
//     Stop 0, Citadel Cycles' owner and Dottie's photo: note 1 and her pace-note book (the Horn's square, PaceBookSlot; used, it shows the
//     note he has). Citadel, notes 1-6 from chapter 1, the lighthouse's 7 after the storm spell, the ferry office's 8 from chapter 2; the
//     Desert's from chapter 3.
//   - LockerKey: the Hacienda's owner has given him the key to locker 7 in the men's bath (1), used on it (2).
//   - DottieCave: the islet across from the Hacienda (scene 73) and its caves (183, 184): 0 the rock fall shut; 1 the red wedge pulled, the
//     rocks rolled aside, the way into the caves open; 2 the three valves turned in Dottie's order (Mild, Medium, Strong), the door to her
//     camp open; 3 her tin chest opened -- note 17 and the flask (FlaskSlot, the Dissidents' ring's square), full.
//   - FlaskDrinks: the drinks in the flask, 0-4. Used from the inventory, one drunk: quicker on foot as a Citadel Cycles coffee is, the
//     drinks stacking (RACEMOD.CPP coffee_levels=). Filled at Citadel Cycles' bar (a cup for CoffeePrice kashes) and from the house's coffee
//     pot, free once a morning (HousePotMorning).
internal static partial class RaceTrackStory
{
    internal const int HuntNotes = 382, FlaskDrinks = 383, HousePotMorning = 384, DottieCave = 387, LockerKey = 388;
    internal const int PaceBookSlot = 22, FlaskSlot = 16, FlaskFull = 4;
    // DottieCave's values
    internal const int CaveShut = 0, CaveOpen = 1, CampOpen = 2, ChestOpened = 3;
}
