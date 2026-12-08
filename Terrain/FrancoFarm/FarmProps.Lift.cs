using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift's bodies (30-39; FarmRoom.Lift.cs places them) -- the user, 2026-12-09: "an elevator perhaps similar to the one in the
// wannies mines (122: Wannies Island, the mine, 1st room (room #72)) that carries the manure from the animals back up to the top room where
// it's used to help fertilise the hydroponics". The mine's is a paternoster: two dark steel towers, a spoked wheel at each one's top, the
// chain over them, platforms going up one side and coming down the other. The farm's is its cousin for muck: a pivoted-bucket elevator,
// galvanised tubs hanging level between two chains (each on a pin at either end), up the west leg full, along the top over two sprockets,
// tipped by a trip into the head's hopper, down the east leg empty, round the boot's two sprockets at the bottom, filled from the ant floor's
// screw feeder. It stands in the north-west corner of all three floors (FarmRoom.LiftArea), the same on each, its legs two trunks of
// machinery-green steel on a concrete plinth:
//   - the grow floor (the top): the legs rise out of their collars to the head -- the sprockets on stub shafts, the top run, the tripper,
//     the hopper between the legs, the chute out to the fertiliser plant (FarmRoom.LiftDischarge), the drive's motor and gearbox;
//   - the owl floor (the middle): the legs pass through, open between a collar at the floor and the casing up into the ceiling;
//   - the ant floor (the bottom): the boot -- its sprockets and the bottom run in an open-fronted box, the screw feeder from the loading
//     hopper (FarmRoom.LiftLoading), the take-ups; the legs up into the ceiling.
// Each floor's lift is two bodies at their places (LiftPlan), drawn in the right order by their boxes: what's behind the buckets (the
// legs' back faces, the north chain, the hopper, the drive, and the guard rail along the south with its sign: a backdrop), the buckets
// themselves (actors on track loops), and what's in front of them (the legs' front and east faces, the south chain, the collars, the
// boot's front, the chute); the ant floor's feeder a third, in front of its boot. East of the down leg a concrete pier (the floor's own
// bricks: FarmRoom.Lift's ground) keeps anyone from walking in beside the buckets.
internal static partial class FarmProps
{
    public const int LiftBucketFull = 30, LiftBucketEmpty = 31, LiftBucketTip = 32, LiftFeeder = 33,
        LiftBackGrow = 34, LiftFrontGrow = 35, LiftBackOwls = 36, LiftFrontOwls = 37, LiftBackAnts = 38, LiftFrontAnts = 39;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> LiftBodies => new (int, string, Func<byte[], Body>)[]
    {
        (LiftBucketFull, "the manure lift's bucket, full", h => LiftKit.Bucket(h, LiftBucketLook.Full)),
        (LiftBucketEmpty, "the manure lift's bucket, empty", h => LiftKit.Bucket(h, LiftBucketLook.Empty)),
        (LiftBucketTip, "the manure lift's bucket, tipping", h => LiftKit.Bucket(h, LiftBucketLook.Tipping)),
        (LiftFeeder, "the manure lift's loading hopper and screw feeder", LiftKit.Feeder),
        (LiftBackGrow, "the manure lift's head, behind", h => LiftKit.Back(h, FarmRoom.Level.Grow)),
        (LiftFrontGrow, "the manure lift's head, in front", h => LiftKit.Front(h, FarmRoom.Level.Grow)),
        (LiftBackOwls, "the manure lift's legs, behind", h => LiftKit.Back(h, FarmRoom.Level.Owls)),
        (LiftFrontOwls, "the manure lift's legs, in front", h => LiftKit.Front(h, FarmRoom.Level.Owls)),
        (LiftBackAnts, "the manure lift's boot, behind", h => LiftKit.Back(h, FarmRoom.Level.Ants)),
        (LiftFrontAnts, "the manure lift's boot, in front", h => LiftKit.Front(h, FarmRoom.Level.Ants)),
    };
    public static int LiftBackOf(FarmRoom.Level l) => l switch { FarmRoom.Level.Grow => LiftBackGrow, FarmRoom.Level.Owls => LiftBackOwls, _ => LiftBackAnts };
    public static int LiftFrontOf(FarmRoom.Level l) => l switch { FarmRoom.Level.Grow => LiftFrontGrow, FarmRoom.Level.Owls => LiftFrontOwls, _ => LiftFrontAnts };

    // Their boxes (relative to their origins, the room's axes): the buckets' about their pivots; the backs' all north of the buckets, the
    // fronts' all south of them, the rails' all east of them -- so each floor's are drawn behind, among and in front of the buckets
    private static short[]? LiftBox(int generic) => generic switch
    {
        LiftBucketFull or LiftBucketEmpty or LiftBucketTip => LiftRel(LiftPlan.BucketBox, Vector3.Zero),
        LiftFeeder => LiftRel(LiftPlan.FeederBox, LiftPlan.FeederAt),
        LiftBackGrow or LiftBackOwls or LiftBackAnts => LiftRel(LiftPlan.BackBox, LiftPlan.BackAt),
        LiftFrontGrow or LiftFrontOwls => LiftRel(LiftPlan.FrontBox, LiftPlan.FrontAt),
        LiftFrontAnts => LiftRel(LiftPlan.BootFrontBox, LiftPlan.FrontAt),
        _ => null,
    };
    private static short[] LiftRel((int X0, int Y0, int Z0, int X1, int Y1, int Z1) b, Vector3 o) =>
        new[] { (short)(b.X0 - o.X), (short)(b.Y0 - o.Y), (short)(b.Z0 - o.Z), (short)(b.X1 - o.X), (short)(b.Y1 - o.Y), (short)(b.Z1 - o.Z) };

    // The lift's plan, in the room's units (FarmRoom.LiftArea: x 3072-7167, z 5120-8191)
    internal static class LiftPlan
    {
        // the loop's plane (z: the buckets' middles) and its legs (x): the west leg goes up (full), the east leg comes down (empty)
        public const int Zc = 6000, Xw = 4120, Xe = 6120, Xc = (Xw + Xe) / 2;
        // the legs' trunks' half sizes (x, z); the chains either side of the buckets (z: Zc -+ ChainZ)
        public const int TrunkX = 400, TrunkZ = 420, ChainZ = 380;
        // the plinth (FarmRoom.Lift's ground: a layer over the floor, cells x 6-13, z 10-12): its top, its south and east edges
        public const int Base = FarmRoom.FloorY + 256, PlinthFront = 13 * 512, PlinthEast = 14 * 512;
        // heights: the collar at the floor (the legs closed up to here), the casing up into the ceiling (from here), the walls' top
        public const int CollarTop = 1900, UpperCasing = 3500, Ceiling = 4352;
        // the bucket (about its pivot: its rim just under it, its bottom 420 down; its ends' pins out to the chains)
        public const int BucketRx = 240, BucketRz = 290, BucketRim = -30, BucketBottom = -420;
        // the sprockets at the head's and the boot's corners: their pitch radius (the chain round them, the pivots on it)
        public const int CornerR = 400;
        // the grow floor's top run (its pivots' height) and the ant floor's bottom run
        public const int RunY = 4200, BootY = 1520;
        // where the legs' buckets go out of sight: in the collar at the floor (their pivots' height), up in the casing
        public const int LegLow = 1700, LegHigh = 4100;
        // the head's tripper (where the buckets tip: x along the top run); the hopper between the legs under it, its outlet
        public const int TripX0 = 5000, TripX1 = 5380;
        public const int HopperX0 = 4980, HopperX1 = 5640, HopperTop = 3700;
        public static readonly Vector3 HopperOutlet = new(5310, 3250, Zc);
        // the boot's feed spout (x over the bottom run, between the boot's sprockets: where the buckets fill)
        public const int FeedX = 5120;
        // the legs' inner columns stop under the head's sprockets (the grow floor) and start over the boot's (the ant floor)
        public const int HeadFoot = 3350, BootTop = 2450, HeadTop = 4450;

        // the actors' origins (y: the plinth's top, or the floor for the rails) and their boxes (the room's units)
        // (the front's origin in the pier's row of cells, east of the lift and north of its front: the bricks the engine draws again over an
        // actor are those at its origin's cell and south and east of it -- so the pier is drawn over the lift's front, which it stands in
        // front of, and the plinth under it is not)
        public static readonly Vector3 BackAt = new(4000, Base, 5400), FrontAt = new(6400, Base, 5300), FeederAt = new(6900, FarmRoom.FloorY, 7200);
        public static readonly (int X0, int Y0, int Z0, int X1, int Y1, int Z1) BackBox = (3072, Base, 5120, 7167, 4450, 5655);
        // (the grow and owl floors' fronts: from the buckets to the guard rail, the floor east of the rail's end clear up to the pier)
        public static readonly (int X0, int Y0, int Z0, int X1, int Y1, int Z1) FrontBox = (3072, FarmRoom.FloorY, 6345, 6600, 4450, 7680);
        // (the ant floor's: its boot's front, then the feeder in front of it -- the feeder drawn after it)
        public static readonly (int X0, int Y0, int Z0, int X1, int Y1, int Z1) BootFrontBox = (3072, FarmRoom.FloorY, 6345, 7167, 4450, 6599);
        public static readonly (int X0, int Y0, int Z0, int X1, int Y1, int Z1) FeederBox = (3072, FarmRoom.FloorY, 6600, 7167, 2600, 7680);
        public static readonly (int X0, int Y0, int Z0, int X1, int Y1, int Z1) BucketBox = (-280, -440, -340, 280, 100, 340);
        // the sprockets' middles: the head's (the grow floor: the top run over them) and the boot's (the ant floor: the bottom run under them)
        public const int WheelW = Xw + CornerR, WheelE = Xe - CornerR, HeadWheelY = RunY - CornerR, BootWheelY = BootY + CornerR;

        // A bucket's round on a floor (its pivot's path in the loop's plane, z Zc): each stop where it goes in a straight line to (or, Jump,
        // is put at once: where it goes out of sight in one place and comes into it in another -- the floors above and below), the body it
        // takes on arriving (null: as it was)
        public readonly record struct Stop(int X, int Y, int? Body = null, bool Jump = false);
        public static Stop[] Round(FarmRoom.Level level)
        {
            static IEnumerable<Stop> Arc(int cx, int cy, int from, int to)
            {
                for (var k = 1; k < 3; k++)
                {
                    var a = (from + (to - from) * k / 3.0) * Math.PI / 180;
                    yield return new Stop((int)Math.Round(cx + CornerR * Math.Cos(a)), (int)Math.Round(cy + CornerR * Math.Sin(a)));
                }
            }
            var stops = new List<Stop>();
            switch (level)
            {
                case FarmRoom.Level.Grow:
                    // up the west leg out of the floor full, over the west sprocket, along the top run (the tripper tips it), over the east
                    // sprocket, down the east leg into the floor
                    stops.Add(new Stop(Xw, LegLow, LiftBucketFull, Jump: true));
                    stops.Add(new Stop(Xw, HeadWheelY));
                    stops.AddRange(Arc(WheelW, HeadWheelY, 180, 90));
                    stops.Add(new Stop(WheelW, RunY));
                    stops.Add(new Stop(TripX0, RunY, LiftBucketTip));
                    stops.Add(new Stop(TripX1, RunY, LiftBucketEmpty));
                    stops.Add(new Stop(WheelE, RunY));
                    stops.AddRange(Arc(WheelE, HeadWheelY, 90, 0));
                    stops.Add(new Stop(Xe, HeadWheelY));
                    stops.Add(new Stop(Xe, LegLow));
                    break;
                case FarmRoom.Level.Owls:
                    // up the west leg full (out of the collar, into the casing), down the east leg empty
                    stops.Add(new Stop(Xw, LegLow, LiftBucketFull, Jump: true));
                    stops.Add(new Stop(Xw, LegHigh));
                    stops.Add(new Stop(Xe, LegHigh, LiftBucketEmpty, Jump: true));
                    stops.Add(new Stop(Xe, LegLow));
                    break;
                default:
                    // down the east leg out of the casing empty, under the east sprocket, along the bottom run (the spout fills it), under the
                    // west sprocket, up the west leg into the casing
                    stops.Add(new Stop(Xe, LegHigh, LiftBucketEmpty, Jump: true));
                    stops.Add(new Stop(Xe, BootWheelY));
                    stops.AddRange(Arc(WheelE, BootWheelY, 0, -90));
                    stops.Add(new Stop(WheelE, BootY));
                    stops.Add(new Stop(FeedX, BootY, LiftBucketFull));
                    stops.Add(new Stop(WheelW, BootY));
                    stops.AddRange(Arc(WheelW, BootWheelY, 270, 180));
                    stops.Add(new Stop(Xw, BootWheelY));
                    stops.Add(new Stop(Xw, LegHigh));
                    break;
            }
            return stops.ToArray();
        }
        // how many buckets each floor's round shows (one every 640-700 along it, as the chain carries them)
        public static int Buckets(FarmRoom.Level level) => level == FarmRoom.Level.Owls ? 7 : 10;
        // the buckets' speed (units a second)
        public const int Speed = 350;

        // the guard rail's line along the south (z), its east end (x)
        public const int RailZ = 7600, RailEnd = 6560;
        // the pier east of the down leg (FarmRoom.Lift's ground: cells x 13, z 10-12, three layers over the floor -- nobody climbs it, so
        // nobody walks in beside the buckets): its west edge, its top
        public const int PierWest = 13 * 512, PierTop = FarmRoom.FloorY + 3 * 256;
    }
}
