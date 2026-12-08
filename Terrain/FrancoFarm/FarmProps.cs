using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The Francos' underground farm's own bodies (the user, 2026-12-08: "We need to create a new underground location for the island of the
// franco's. The new location is going to be a large farm area complete with milking parlour, instead of cows however let's milk ants loosely
// based on this NPC '257: Ant guy with backpack on Zeelich' ... some crops growing under artificial lights ... an egg laying area using '375:
// Mechanic owl' as inspiration in place of hens. This NPC is mechanical so let's have it produce mechanical eggs"). FarmRoom builds the room.
// Each body stands on the floor at its origin, its front towards +z (an actor's beta 0 looks along +z); a wall piece's back on z 0. On an
// entity of the farm's own (CitadelProps.InstallOwn). The families, each in a file and a range of numbers of its own (properties, not fields:
// a partial class's static fields across files start in no set order):
//   - FarmProps.Walls.cs     1-39    the cavern's walls' farm dressing, the door to the tunnels, the sections' partitions
//   - FarmProps.Parlour.cs   40-79   the milking parlour (the dairy ants themselves: FarmAnimals.Ant)
//   - FarmProps.Crops.cs     80-119  the crops under artificial lights
//   - FarmProps.Eggs.cs      120-159 the egg-laying house and its mechanical eggs (the clockwork hens themselves: FarmAnimals.Hen)
//   - FarmProps.Dressing.cs  160-199 the farmyard's: bales, carts, tools, the sign
internal static partial class FarmProps
{
    private const string What = "the Francos' underground farm";

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        WallBodies.Concat(ParlourBodies).Concat(CropBodies).Concat(EggBodies).Concat(DressingBodies);
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in, in the room's own axes (at beta 0: the engine never turns a box with its actor -- a body placed turned a
    // quarter needs a box of its own, or one square enough either way); null: the body's own extent
    public static short[]? Box(int generic) => WallBox(generic) ?? ParlourBox(generic) ?? CropBox(generic) ?? EggBox(generic) ?? DressingBox(generic);
}
