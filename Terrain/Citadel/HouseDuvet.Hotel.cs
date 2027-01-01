using System.IO;
using System.Numerics;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen's nights at the Imperial Hotel under a duvet (the user, 2026-12-16, "now we have the duvet looking good for Twinsen we shoudl do
// the other variants" -- those of 2026-12-11, the night in the night house with Zoe (HouseDuvet.Couple.cs) and Twinsen under a duvet in
// the Imperial Hotel's three beds). Each room's bed has a duvet the size of its mattress, made by day; on his night it is turned down, he
// is sat in the bed in the dark and lies down drawing it up over himself, and in the morning he throws it back and gets up -- his hands'
// animations the house's (HouseDuvet.Hands.cs): every duvet's head end, and where he lies under it, are the house's.
//   - The Classic Room's and the Junior Suite's beds are the game's own (room 79's bricks, block 21: a black four-post bed, a white spread
//     with a teal dragon, a white bolster), their heads to the west: the hotel's duvet (HotelBed), white with a teal hem, lies at beta
//     1024 -- its own east to the room's north, away from the camera; its west, hanging down the bed's side, to the room's south.
//     Measured on the screen (2026-12-16, the Classic Room, Twinsen lying on its bed, the room's camera's projection fitted to him): the
//     posts at x 656 and 2,299, z 2,672 and 3,824; the mattress a little inside them -- z 2,700 to 3,800, its foot at x 2,250 -- its
//     top at y 700, where he lies; he lies 80 south of its middle.
//   - The Imperial Suite's four-poster (HotelProps.FourPoster): its mattress 1,620 across, 1,920 long, its top 630 over the floor, its
//     footboard over the mattress's foot. The suite's duvet (SuiteBed), teal with a white hem, as wide as the mattress, lies at beta 0 as
//     the house's does, its east side toward the camera. Drawn after the bed, it has the bed's footboard, its posts at the foot and what
//     hangs between them and the camera over again, in front of it and of him (HotelProps.PosterInFront; 2027-01-01).
// HotelDuvetVar: 0 the bed made (by day: the room's scripts set it as the scene opens), 1 turned down (his night, before he is in it) or
// thrown back (once he has got up).
internal static partial class HouseDuvet
{
    public const int HotelDuvetVar = 367;
    private const string HotelWhat = "the Imperial Hotel's duvet", SuiteWhat = "the Imperial Suite's duvet";
    // (the hotel's linen and its teal cloth: HotelProps.Rooms' WhiteLinen and TealCloth, a shade lighter underneath)
    private static readonly Finish HotelLinen = new(3 * 16 + 6, 0.8f), HotelLinenUnder = new(3 * 16 + 7, 0.8f), HotelTeal = new(11 * 16 + 2, 0.85f), HotelTealUnder = new(11 * 16 + 3, 0.85f);

    // The beds. Across, the duvet's own x from its place (he lies at 524): the hotel's bed's mattress from 52 (the room's z 3,800, toward
    // the camera) to 1,152 (z 2,700), out 90 past it toward the camera and hanging down 190 there, 70 at the far side; the suite's from
    // -286 (the mattress's west side) to 1,334 (its east), out 90 to the east and hanging down 190 there. Tufts 140 across between his
    // hands' lines (121 to 821, as at home), wider ones out to the sides. Along, the foot end at the mattress's foot (inside the suite's
    // footboard), six tufts from the hinge
    internal static DuvetBed HotelBed => new(Lines(-38, 41, 121, 261, 401, 541, 681, 821, 987, 1152), 920, 6, 190, 70, 120, HotelLinen, HotelLinenUnder, HotelTeal,
        new Vector3(-1, 0.8f, 1), 1024);
    internal static DuvetBed SuiteBed => new(Lines(-286, -82, 121, 261, 401, 541, 681, 821, 1022, 1223, 1424), 900, 6, 70, 190, 70, HotelTeal, HotelTealUnder, HotelLinen,
        new Vector3(1, 0.8f, 1), Front: header => HotelProps.PosterInFront(header).Select(part => (part, new Vector3(Bed.X - Place.X, -HotelProps.BedTop - 10, Bed.Z - Place.Z))));
    internal static Shape HotelShape => ShapeOn(HotelWhat, HotelBed, HotelOver);
    internal static Shape SuiteShape => ShapeOn(SuiteWhat, SuiteBed, SuiteOver);
    private static Shape ShapeOn(string what, DuvetBed bed, float[][] over)
        => new(what, 0, bed.AcrossX.Length - 1, over,
            FlatOf(bed.AcrossX, bed.RowZ.Length), bed);
    // (their tops over him, as HouseDuvet.Over is the house's: duvetpreview's `fit bed=hotel` and `fit bed=suite`)
    internal static readonly float[][] HotelOver =
    {
        new float[] { Base, 58, 61, 63, 63, 70, 72, 87, 105, 130, 154, 177, 201, 227, 247, 277, 257, 210, 188, 163, 144, 124, 111, 93, 80, 70, 63, 52 },
        new float[] { Base, Base, Base, 63, Base, Base, 73, Base, Base, 132, Base, Base, 202, Base, Base, 233, Base, Base, 186, Base, Base, 127, Base, Base, 80, Base, Base, 52 },
        new float[] { Base, 59, 61, Base, 65, 70, Base, 83, 112, Base, 150, 188, Base, 217, 236, Base, 229, 200, Base, 169, 137, Base, 111, 90, Base, 71, 63, Base },
        new float[] { Base, 60, 62, Base, 66, 71, Base, 84, 113, Base, 158, 193, Base, 225, 236, Base, 226, 202, Base, 168, 139, Base, 110, 90, Base, 73, 65, Base },
        new float[] { Base, Base, Base, 65, Base, Base, 75, Base, Base, 138, Base, Base, 218, Base, Base, 241, Base, Base, 187, Base, Base, 125, Base, Base, 81, Base, Base, 53 },
        new float[] { Base, 61, 62, Base, 67, 71, Base, 85, 116, Base, 163, 207, Base, 243, 255, Base, 239, 207, Base, 172, 141, Base, 112, 91, Base, 73, 65, Base },
        new float[] { Base, 61, 63, Base, 68, 72, Base, 86, 119, Base, 173, 220, Base, 266, 276, Base, 252, 219, Base, 176, 144, Base, 113, 92, Base, 74, 66, Base },
        new float[] { Base, Base, Base, 67, Base, Base, 78, Base, Base, 148, Base, Base, 282, Base, Base, 327, Base, Base, 199, Base, Base, 131, Base, Base, 84, Base, Base, 54 },
        new float[] { Base, 62, 64, Base, 69, 74, Base, 88, 122, Base, 177, 231, Base, 332, 343, Base, 264, 226, Base, 182, 148, Base, 117, 94, Base, 75, 67, Base },
        new float[] { Base, 62, 65, Base, 69, 74, Base, 89, 123, Base, 176, 231, Base, 307, 316, Base, 268, 230, Base, 187, 154, Base, 120, 97, Base, 77, 68, Base },
        new float[] { Base, Base, Base, 67, Base, Base, 81, Base, Base, 150, Base, Base, 254, Base, Base, 282, Base, Base, 214, Base, Base, 143, Base, Base, 86, Base, Base, 55 },
        new float[] { Base, 63, 67, Base, 70, 77, Base, 92, 123, Base, 174, 218, Base, 257, 270, Base, 259, 229, Base, 192, 162, Base, 129, 99, Base, 82, 71, Base },
        new float[] { Base, 63, 67, Base, 70, 78, Base, 94, 123, Base, 170, 210, Base, 243, 260, Base, 250, 232, Base, 196, 166, Base, 136, 106, Base, 83, 73, Base },
        new float[] { Base, Base, Base, 68, Base, Base, 84, Base, Base, 146, Base, Base, 236, Base, Base, 272, Base, Base, 215, Base, Base, 165, Base, Base, 93, Base, Base, 58 },
        new float[] { Base, 64, 68, Base, 71, 78, Base, 95, 122, Base, 168, 204, Base, 240, 252, Base, 255, 224, Base, 195, 170, Base, 139, 110, Base, 86, 74, Base },
        new float[] { Base, 64, 69, Base, 71, 79, Base, 95, 123, Base, 166, 208, Base, 234, 248, Base, 238, 220, Base, 195, 171, Base, 143, 113, Base, 88, 76, Base },
        new float[] { Base, Base, Base, 69, Base, Base, 85, Base, Base, 146, Base, Base, 232, Base, Base, 259, Base, Base, 206, Base, Base, 170, Base, Base, 98, Base, Base, 59 },
        new float[] { Base, 65, 70, Base, 73, 80, Base, 97, 124, Base, 167, 199, Base, 236, 233, Base, 228, 218, Base, 196, 175, Base, 146, 116, Base, 90, 78, Base },
        new float[] { Base, 66, 71, Base, 74, 82, Base, 99, 128, Base, 168, 200, Base, 219, 228, Base, 224, 213, Base, 200, 181, Base, 153, 120, Base, 92, 80, Base },
        new float[] { Base, Base, Base, 71, Base, Base, 90, Base, Base, 153, Base, Base, 215, Base, Base, 221, Base, Base, 222, Base, Base, 185, Base, Base, 104, Base, Base, 61 },
        new float[] { Base, 67, 72, Base, 76, 84, Base, 102, 138, Base, 183, 208, Base, 223, 215, Base, 214, 216, Base, 209, 193, Base, 161, 124, Base, 94, 80, Base },
        new float[] { Base, 67, 72, Base, 76, 85, Base, 108, 139, Base, 188, 266, Base, 216, 211, Base, 207, 207, Base, 223, 224, Base, 163, 123, Base, 92, 79, Base },
        new float[] { Base, Base, Base, 71, Base, Base, 90, Base, Base, 220, Base, Base, 262, Base, Base, 195, Base, Base, 244, Base, Base, 216, Base, Base, 101, Base, Base, 60 },
        new float[] { Base, 66, 71, Base, 74, 83, Base, 105, 132, Base, 181, 196, Base, 197, 191, Base, 188, 188, Base, 190, 179, Base, 153, 115, Base, 87, 76, Base },
        new float[] { Base, 64, 68, Base, 71, 78, Base, 92, 121, Base, 148, 164, Base, 170, 164, Base, 162, 165, Base, 161, 150, Base, 127, 104, Base, 82, 72, Base },
        new float[] { Base, Base, Base, 67, Base, Base, 80, Base, Base, 122, Base, Base, 151, Base, Base, 153, Base, Base, 148, Base, Base, 135, Base, Base, 86, Base, Base, 56 },
        new float[] { Base, 62, 65, Base, 67, 73, Base, 85, 101, Base, 123, 136, Base, 142, 144, Base, 142, 140, Base, 135, 127, Base, 113, 93, Base, 75, 68, Base },
        new float[] { Base, 60, 64, Base, 66, 71, Base, 80, 95, Base, 114, 126, Base, 133, 135, Base, 134, 131, Base, 126, 119, Base, 105, 86, Base, 75, 66, Base },
        new float[] { Base, Base, Base, 63, Base, Base, 73, Base, Base, 104, Base, Base, 128, Base, Base, 132, Base, Base, 127, Base, Base, 115, Base, Base, 77, Base, Base, 54 },
    };
    internal static readonly float[][] SuiteOver =
    {
        new float[] { Base, 49, 58, 61, 68, 101, 114, 127, 138, 154, 172, 190, 211, 230, 254, 278, 251, 213, 193, 172, 159, 143, 127, 82, 73, 68, 53, 50, 49, 46, 45 },
        new float[] { Base, Base, Base, 62, Base, Base, 114, Base, Base, 156, Base, Base, 211, Base, Base, 235, Base, Base, 191, Base, Base, 144, Base, Base, 73, Base, Base, 50, Base, Base, 45 },
        new float[] { Base, 49, 59, Base, 69, 99, Base, 121, 144, Base, 170, 200, Base, 224, 238, Base, 231, 203, Base, 176, 151, Base, 124, 84, Base, 69, 54, Base, 49, 46, Base },
        new float[] { Base, 51, 58, Base, 73, 98, Base, 121, 145, Base, 177, 206, Base, 231, 238, Base, 226, 204, Base, 175, 149, Base, 122, 89, Base, 67, 56, Base, 49, 47, Base },
        new float[] { Base, Base, Base, 63, Base, Base, 114, Base, Base, 162, Base, Base, 227, Base, Base, 241, Base, Base, 191, Base, Base, 142, Base, Base, 76, Base, Base, 51, Base, Base, 45 },
        new float[] { Base, 51, 59, Base, 74, 99, Base, 122, 148, Base, 183, 220, Base, 250, 255, Base, 237, 208, Base, 177, 150, Base, 123, 90, Base, 69, 56, Base, 50, 47, Base },
        new float[] { Base, 52, 59, Base, 74, 99, Base, 124, 151, Base, 193, 234, Base, 272, 275, Base, 249, 218, Base, 181, 153, Base, 124, 91, Base, 69, 57, Base, 50, 47, Base },
        new float[] { Base, Base, Base, 65, Base, Base, 117, Base, Base, 172, Base, Base, 297, Base, Base, 307, Base, Base, 201, Base, Base, 147, Base, Base, 78, Base, Base, 52, Base, Base, 45 },
        new float[] { Base, 52, 60, Base, 76, 101, Base, 126, 155, Base, 198, 245, Base, 347, 330, Base, 259, 224, Base, 186, 157, Base, 128, 94, Base, 71, 57, Base, 50, 47, Base },
        new float[] { Base, 52, 61, Base, 77, 103, Base, 128, 156, Base, 196, 245, Base, 322, 300, Base, 262, 229, Base, 190, 161, Base, 131, 96, Base, 72, 58, Base, 51, 48, Base },
        new float[] { Base, Base, Base, 67, Base, Base, 123, Base, Base, 175, Base, Base, 259, Base, Base, 278, Base, Base, 215, Base, Base, 157, Base, Base, 82, Base, Base, 53, Base, Base, 46 },
        new float[] { Base, 54, 60, Base, 83, 105, Base, 131, 157, Base, 194, 231, Base, 261, 270, Base, 256, 229, Base, 196, 168, Base, 136, 107, Base, 72, 62, Base, 51, 48, Base },
        new float[] { Base, 54, 62, Base, 82, 107, Base, 134, 157, Base, 189, 220, Base, 247, 262, Base, 250, 231, Base, 199, 174, Base, 142, 108, Base, 76, 62, Base, 52, 48, Base },
        new float[] { Base, Base, Base, 70, Base, Base, 130, Base, Base, 171, Base, Base, 239, Base, Base, 274, Base, Base, 215, Base, Base, 171, Base, Base, 91, Base, Base, 56, Base, Base, 46 },
        new float[] { Base, 54, 63, Base, 84, 109, Base, 136, 157, Base, 186, 213, Base, 244, 251, Base, 255, 225, Base, 198, 178, Base, 146, 111, Base, 79, 64, Base, 53, 49, Base },
        new float[] { Base, 55, 63, Base, 85, 111, Base, 137, 158, Base, 184, 211, Base, 235, 251, Base, 238, 221, Base, 198, 178, Base, 148, 114, Base, 81, 65, Base, 53, 50, Base },
        new float[] { Base, Base, Base, 72, Base, Base, 135, Base, Base, 171, Base, Base, 229, Base, Base, 257, Base, Base, 207, Base, Base, 175, Base, Base, 96, Base, Base, 58, Base, Base, 47 },
        new float[] { Base, 56, 65, Base, 88, 115, Base, 142, 160, Base, 186, 208, Base, 233, 234, Base, 228, 216, Base, 196, 182, Base, 152, 117, Base, 83, 67, Base, 54, 50, Base },
        new float[] { Base, 57, 67, Base, 90, 118, Base, 146, 166, Base, 190, 210, Base, 223, 232, Base, 223, 212, Base, 200, 184, Base, 157, 121, Base, 86, 68, Base, 55, 51, Base },
        new float[] { Base, Base, Base, 77, Base, Base, 145, Base, Base, 181, Base, Base, 224, Base, Base, 225, Base, Base, 206, Base, Base, 189, Base, Base, 103, Base, Base, 61, Base, Base, 47 },
        new float[] { Base, 58, 68, Base, 94, 124, Base, 153, 178, Base, 204, 218, Base, 228, 220, Base, 215, 214, Base, 207, 199, Base, 170, 129, Base, 89, 70, Base, 56, 51, Base },
        new float[] { Base, 58, 69, Base, 95, 125, Base, 160, 182, Base, 210, 254, Base, 221, 216, Base, 212, 210, Base, 212, 223, Base, 177, 129, Base, 89, 70, Base, 56, 51, Base },
        new float[] { Base, Base, Base, 79, Base, Base, 149, Base, Base, 241, Base, Base, 264, Base, Base, 202, Base, Base, 243, Base, Base, 234, Base, Base, 104, Base, Base, 61, Base, Base, 47 },
        new float[] { Base, 58, 69, Base, 93, 122, Base, 156, 176, Base, 220, 211, Base, 206, 200, Base, 196, 198, Base, 220, 193, Base, 163, 121, Base, 86, 68, Base, 56, 51, Base },
        new float[] { Base, 58, 67, Base, 91, 117, Base, 141, 163, Base, 177, 185, Base, 185, 177, Base, 176, 180, Base, 177, 172, Base, 146, 115, Base, 82, 67, Base, 55, 51, Base },
        new float[] { Base, Base, Base, 75, Base, Base, 131, Base, Base, 157, Base, Base, 170, Base, Base, 168, Base, Base, 166, Base, Base, 153, Base, Base, 91, Base, Base, 58, Base, Base, 47 },
        new float[] { Base, 57, 66, Base, 85, 107, Base, 129, 141, Base, 153, 158, Base, 161, 160, Base, 158, 157, Base, 153, 144, Base, 124, 101, Base, 77, 64, Base, 54, 50, Base },
        new float[] { Base, 57, 65, Base, 84, 104, Base, 122, 134, Base, 144, 149, Base, 152, 152, Base, 151, 149, Base, 144, 135, Base, 119, 97, Base, 74, 63, Base, 54, 50, Base },
        new float[] { Base, Base, Base, 72, Base, Base, 119, Base, Base, 137, Base, Base, 149, Base, Base, 149, Base, Base, 144, Base, Base, 132, Base, Base, 83, Base, Base, 57, Base, Base, 47 },
    };

    // The rooms: the scene, where he lies in its bed (RaceTrackStory.OtringalNight puts him there: x, y, z, beta), which duvet, and the
    // bed's rectangle on the room's floor (cover=: the bed's cells, the four-poster's box)
    internal static readonly (int Scene, (int X, int Y, int Z, int Beta) Him, bool Suite, (int X0, int Z0, int X1, int Z1) Rect)[] HotelRooms =
    {
        (OtringalHotel.Classic, (1280, 256 + 450, 3328, 1024), false, (512, 2560, 2559, 4095)),
        (OtringalHotel.Junior, (1280, 256 + 450, 2300, 1024), false, (512, 1536, 2559, 3071)),
        (OtringalHotel.Suite, (OtringalHotel.SuiteBed.X, 256 + HotelProps.BedTop + 10, OtringalHotel.SuiteBed.Z, 0), true,
            (OtringalHotel.SuiteBed.X - 960, OtringalHotel.SuiteBed.Z - 1100, OtringalHotel.SuiteBed.X + 960, OtringalHotel.SuiteBed.Z + 1100)),
    };

    // The two duvets' entities (his animations in the bed are the house's: Install's)
    public static List<string> InstallHotel(string gameDirectory) => new()
    {
        CitadelProps.InstallOwn(gameDirectory, HotelWhat, OwnOf(HotelShape)).Log,
        CitadelProps.InstallOwn(gameDirectory, SuiteWhat, OwnOf(SuiteShape)).Log,
    };
    public static int HotelEntity(string gameDirectory, bool suite, bool lookOnly = false)
        => suite ? CitadelProps.InstallOwn(gameDirectory, SuiteWhat, OwnOf(SuiteShape), lookOnly).Entity : CitadelProps.InstallOwn(gameDirectory, HotelWhat, OwnOf(HotelShape), lookOnly).Entity;

    // A room's duvet's actor: walked through, over the bed where he lies under it at his place in the duvet (Bed from Place, turned by
    // the bed's beta)
    public static SceneActorModel HotelActor(int entity, (int X, int Y, int Z, int Beta) him)
    {
        var (x, z) = him.Beta == 1024 ? (him.X - (Bed.Z - Place.Z), him.Z + (Bed.X - Place.X)) : (him.X - (Bed.X - Place.X), him.Z - (Bed.Z - Place.Z));
        var a = CitadelProps.Actor(Generic, x, him.Y, z, him.Beta);
        a.Entity = entity;
        a.Armor = RaceTrackStory.WalkOverArmour;
        return a;
    }

    // The race file's lines for the hotel's rooms (as Keys' for the house's): each duvet's stages and his two animations that move it,
    // then each room's pull= and cover=
    private static string HotelKeys(string gameDirectory)
    {
        var text = new System.Text.StringBuilder();
        static int Units(float degrees) => (int)MathF.Round(degrees * 4096 / 360);
        static string Rel(float[] a) => $"{Units(a[0])} {Units(a[1] - a[0])} {Units(a[2] - a[1])}";
        foreach (var suite in new[] { false, true })
        {
            var entity = HotelEntity(gameDirectory, suite, true);
            if (entity < 0) continue;
            foreach (var st in StageList) text.Append($"pull_stage={entity} {st.Generic} {(st.ArmsOver ? 1 : 0)} {Rel(st.From)} {Rel(st.To)}\n");
            text.Append($"pull_anim={entity} {BedSitUp} {string.Join(" ", SitUpPhases.Select(p => (int)MathF.Round(p * 100)))}\n");
            text.Append($"pull_anim={entity} {BedLieDown} {string.Join(" ", LieDownPhases.Select(p => (int)MathF.Round(p * 100)))}\n");
            foreach (var room in HotelRooms.Where(r => r.Suite == suite))
            {
                text.Append($"pull={room.Scene} {entity} {HotelDuvetVar} {FoldMs} {FoldAxis} {ArmBones} {Made}\n");
                text.Append($"cover={room.Scene} {entity} {Generic} {room.Rect.X0} {room.Rect.Z0} {room.Rect.X1} {room.Rect.Z1} {HisBedAnims}\n");
            }
        }
        return text.ToString();
    }
}
