using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Ballroom;

// The secret ballroom's own bodies (BallroomRoom; the user, 2026-12-08: "a large formal ball room ... all of the things typical of a formal
// ball room"). Each stands on the floor at its origin, its front towards +z (an actor's beta 0 looks along +z); a wall piece's back on z 0
// (the wall's face). On an entity of the ballroom's own (CitadelProps.InstallOwn). The families, each in files and ranges of numbers of their
// own (properties, not fields: a partial class's static fields across files start in no set order; generics are a byte):
//   - BallroomProps.Temple.cs           1-9              the way in: the temple's sinking stone (its carving of two dancers) and the passage
//   - BallroomProps.Walls*.cs           10-59            the doorcase, pilasters, windows, mirrors, drapes, sconces
//   - BallroomProps.Lights*.cs          60-79            the chandeliers, candelabra
//   - BallroomProps.Band*.cs            80-119           the bandstand's dressing: its balustrade, the musicians' chairs and stands, the piano,
//                                                        the harp, the conductor's podium
//   - BallroomProps.Furniture*.cs       120-179          settees, gilt chairs, tables, the refreshment table; the musicians' gallery over
//                                                        the doors (BallroomProps.Gallery.cs, 130-139)
//   - BallroomProps.Plants*.cs          180-209          palms in urns, flowers on pedestals, garlands
//   - BallroomProps.Stops.cs            210-229          boxes with nothing drawn, placed invisible: they stop him where a body's own box
//                                                        can't (the walls' dressing, the bandstand's chairs and stands)
internal static partial class BallroomProps
{
    private const string What = "the secret ballroom";

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies => TempleBodies.Concat(WallsBodies).Concat(LightsBodies).Concat(BandBodies).Concat(FurnitureBodies).Concat(GalleryBodies).Concat(PlantsBodies).Concat(StopBodies);
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in, in the room's own axes (at beta 0: the engine never turns a box with its actor -- a body placed turned a
    // quarter needs a box of its own, or one square enough either way); null: the body's own extent
    public static short[]? Box(int generic) => StopBox(generic) ?? TempleBox(generic) ?? WallsBox(generic) ?? LightsBox(generic) ?? BandBox(generic) ?? FurnitureBox(generic) ?? GalleryBox(generic) ?? PlantsBox(generic);
}
