using System.IO;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The quality sweep's mixed bag (2026-12-09, the user: "make sure everything is modelled to the same standard or higher than the retail
// game"): the bodies remodelled then, each by the name the preview draws it under (ScriptRoundTrip miscpreview) and built as its own
// code builds it for the game -- a look at one before a build.
internal static class SweepMiscBodies
{
    public static IEnumerable<(string Name, Func<Body> Build)> All(string game)
    {
        byte[] Header(int body) => Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(body), 2, allowStatic: true).Header;
        var mushroom = Header(Citadel.CitadelLba1Rooms.MushroomBody);
        // the LBA1 rooms' props (the mushroom's entity's bodies 30-34 and 50-52)
        yield return ("slab", () => Citadel.CitadelLba1Rooms.Slab(mushroom));
        yield return ("sign0", () => Citadel.CitadelLba1Rooms.Sign(mushroom, 0));
        yield return ("sign1", () => Citadel.CitadelLba1Rooms.Sign(mushroom, 1));
        yield return ("sign2", () => Citadel.CitadelLba1Rooms.Sign(mushroom, 2));
        yield return ("bottle", () => Citadel.CitadelLba1Rooms.Bottle(mushroom));
        yield return ("snowboard", () => Citadel.CitadelLba1Rooms.Snowboard(mushroom));
        yield return ("guitar", () => Citadel.CitadelLba1Rooms.Guitar(mushroom));
        yield return ("catamaran", () => Citadel.CitadelLba1Rooms.CatamaranBody(mushroom));
        // the Tralu bar's tankard (the mushroom's entity's body 47)
        yield return ("tankard", () => Citadel.TraluTankard.Build(mushroom));
        // Celebration Island's ways to the statuettes (entity 380: the ladder, a stepping slab, the block, the lift, the ladder's top)
        var prop = Header(30);   // (CitadelProps.HeaderBody: the body the props are made like)
        foreach (var (look, i) in CelebrationProps.Looks.Select((l, i) => (l, i)))
            yield return (new[] { "cel-ladder", "cel-step", "cel-pillar", "cel-lift", "cel-top" }[i], () => look.Build(prop));
        // the Volcano's piece of cave roof, dark and with the statue's toes (entity 218's bodies 100 and 101; the island's palette: pal=38)
        var racer = Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(RaceTrackBaldinoCar.RacerBody), 2).Header;
        yield return ("roof", () => RaceTrackStory.RoofLook(racer, false));
        yield return ("roof-risen", () => RaceTrackStory.RoofLook(racer, true));
        // the flag marshal's plinth (entity 77's and 317's body 41), at the Temple's marshal's size
        yield return ("plinth", () => Body.Read(Temple.TempleMarshal.MakePlinth(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(Temple.TempleMarshal.Retail)), 2));
        // the Desert's balloons: the bunch and one (the race's bodies; pal=29, the Desert's)
        yield return ("balloons", () => Temple.TempleBalloons.Bunch().ToBody(racer));
        yield return ("balloon", () => Temple.TempleBalloons.One(4).ToBody(racer));
        // the steam jets' signals, safe and dangerous (the race's bodies)
        yield return ("signal-safe", () => RaceTrackSignals.Build(false));
        yield return ("signal-danger", () => RaceTrackSignals.Build(true));
        // the Temple of Bu's short row of lane lights (entity 374's body 13; the long row is the same eight times)
        yield return ("lanelights", () => TempleRemodelProps.Props.First(p => p.Name == "a short row of lane lights").Build(prop));
        // the ninth portrait's cover in the Emperor's palace's dungeon (entity 16's body 97; pal=31)
        yield return ("cover", () => RaceTrackStory.CoverBody());
        // the hair dryer salesman as he stands (his own entity's body 0)
        yield return ("salesman", () => HairDryerSalesman.Modelled(prop));
        // Citadel Cycles' coffee bar and the cup of coffee served on it (entity 17's bodies 225 and 229)
        foreach (var (generic, _, build) in Citadel.CitadelProps.CycleShopBodies())
            if (generic is Citadel.CitadelProps.CafeBar or Citadel.CitadelProps.CoffeeCup)
                yield return (generic == Citadel.CitadelProps.CafeBar ? "cafebar" : "coffeecup", () => build(prop));
    }
}
