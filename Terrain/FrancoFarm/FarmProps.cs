using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The Francos' underground farm's own bodies (the user, 2026-12-08: "We need to create a new underground location for the island of the
// franco's. The new location is going to be a large farm area complete with milking parlour, instead of cows however let's milk ants loosely
// based on this NPC '257: Ant guy with backpack on Zeelich' ... some crops growing under artificial lights ... an egg laying area using '375:
// Mechanic owl' as inspiration in place of hens. This NPC is mechanical so let's have it produce mechanical eggs"; 2026-12-08: three floors
// and a manure lift). FarmRoom builds the floors. Each body stands on the floor at its origin, its front towards +z (an actor's beta 0 looks
// along +z); a wall piece's back on z 0. On an entity of the farm's own (CitadelProps.InstallOwn). The families, each in files and ranges
// of numbers of their own (properties, not fields: a partial class's static fields across files start in no set order; generics are a
// byte):
//   - FarmProps.Walls.cs, .Stairs.cs    1-10             the doorways in the north walls (the tunnels' door, the stairways), lamp posts, signs
//   - FarmProps.Stops.cs                11-29            boxes with nothing drawn, placed invisible: they stop him where a body's own box can't
//   - FarmProps.Lift*.cs                30-39            the manure lift (FarmRoom.Lift.cs)
//   - FarmProps.Parlour*.cs, .Ants*.cs  40-79, 200-219   the ant floor (the dairy ants themselves: FarmAnimals.Ant)
//   - FarmProps.Crops*.cs, .Grow*.cs    80-119, 220-239  the grow floor: the hydroponics, the fertiliser plant
//   - FarmProps.Eggs*.cs, .Owls*.cs     120-159, 240-254 the owl floor and its mechanical eggs (the owls themselves: FarmAnimals.Owl)
//   - FarmProps.Dressing.cs             160-166          the farm's odds and ends: bales, carts, sacks, the pump and trough, the bell
//   - FarmProps.Field.cs                167-179          the barley field: its barley standing, pecked and bare, its gate, doorway, lamps, the hens' shed
internal static partial class FarmProps
{
    private const string What = "the Francos' underground farm";

    // The most points, and the most polygons, a farm body may have: the engine draws 2,000 of each (LIB386 AFF_OBJ.CPP's MAX_NB_POINTS and
    // MAX_NB_POLYS), so a hundred to spare. Most bodies stay near the 1,100 they were first held to; the room is for bevels, frames and
    // mouldings on the big plain ones (the user, 2026-12-11: "A lot of the farm models look flat and need revisiting").
    internal const int BodyMax = 1900;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        WallBodies.Concat(LiftBodies).Concat(ParlourBodies).Concat(CropBodies).Concat(EggBodies).Concat(DressingBodies).Concat(StopBodies).Concat(FieldBodies);
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in, in the room's own axes (at beta 0: the engine never turns a box with its actor -- a body placed turned a
    // quarter needs a box of its own, or one square enough either way); null: the body's own extent
    public static short[]? Box(int generic) =>
        StopBox(generic) ?? FieldBox(generic) ?? WallBox(generic) ?? LiftBox(generic) ?? ParlourBox(generic) ?? CropBox(generic) ?? EggBox(generic) ?? DressingBox(generic);
}
