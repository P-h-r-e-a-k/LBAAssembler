using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Citadel;

namespace LBAAssembler.Terrain;

// The tunnels' timber, railway, signs and dressing, placed (TunnelProps builds the bodies, on the tunnels' own entity): every place is the
// floor's (FloorY), each body built as it stands (beta 0).
//   - the square sets across the passages, walked through (their posts at the passages' edges, the cap over Twinsen's head), never over an
//     elevator (its plates ride up through where a cap would be) nor across a side tunnel's mouth (a post would stand in it);
//   - the doors' portals and the farm's gate, walked through (the doors' zones are in them);
//   - the railway flat on the floor, walked over and drawn as the background is (Twinsen always over it);
//   - the signposts and the dressing, solid, along the far walls and in the corners the junctions leave, clear of where Twinsen arrives
//     from the buildings (FrancoTunnels.Exit: the corner and a cell or three on from it) and of the way between the doors and the lifts;
//   - stops (TunnelProps.Stops.cs), invisible boxes at what of the sets and the portals stands at his height in a passage, the passage
//     between them kept open (the user, 2026-12-10: "Check all farm scenes please" -- the tunnels lead to the farm).
internal static partial class FrancoTunnels
{
    // a set: across a north-south tunnel (along z: its posts either side in x) or an east-west one, its middle, a lamp on it, how many cells
    // to the next set (its cables and the water main run on to it; 0: they end there -- an elevator, a mouth or the tunnel's end comes next)
    public sealed record SetPlace(bool AlongZ, int X, int Z, bool Lamp, float Next);
    // the tunnels' floors' middles: the refinery's (x), the long tunnel's (z), the huts' (x), the farm's (x); the stubs' (z): the refinery's
    // upper door's, the north hut's, the west hut's
    private const int RefineryX = 14848, LongZ = 15616, HutsX = 8192, FarmX = 21504, RefineryStubZ = 8960, NorthHutStubZ = 21760, WestHutStubZ = 26880;
    public static readonly SetPlace[] Sets =
    {
        // the refinery's tunnel: between its lower door's elevator and the stub to its upper door; at its foot, past the railway's buffer stop
        new(true, RefineryX, 7168, true, 0),
        new(true, RefineryX, 14080, true, 0),
        // the long tunnel: between the huts' and the refinery's mouths, and between the refinery's and the farm's
        new(false, 10240, LongZ, false, 5),
        new(false, 12800, LongZ, true, 0),
        new(false, 17408, LongZ, true, 4),
        new(false, 19456, LongZ, false, 0),
        // the farm's branch, down to its gate (the first a few cells in: a cap close to the long tunnel hid Twinsen in it to his chest)
        new(true, FarmX, 17408, true, 4),
        new(true, FarmX, 19456, false, 4),
        new(true, FarmX, 21504, true, 0),
        // the huts' tunnel: down to the north hut's stub (from a few cells in, as the farm's); between its elevators and the west hut's stub
        new(true, HutsX, 17408, true, 3),
        new(true, HutsX, 18944, false, 3),
        new(true, HutsX, 20480, true, 0),
        new(true, HutsX, 25600, true, 0),
        new(true, HutsX, 28160, false, 0),
        // the west hut's stub (the others' sets would stand in front of the tunnels they come off, hiding Twinsen in them: their portal sets
        // at their ends only) -- at its mouth, east of where Twinsen comes out of the hut (a set east of him, closer, hid his head)
        new(false, 5888, WestHutStubZ, true, 0),
    };

    // the rest: each body, where it stands, how it's placed
    private enum Placing { Through, Flat, Solid, Stop }
    private static readonly (int Generic, int X, int Z, Placing How)[] Things =
    {
        // the doors' portals: the refinery's lower door (the north end wall's face), the west hut's (the west end wall's), the end sets before
        // the refinery's upper door and the north hut's (just short of their zones); the farm's gate in its branch's west wall, on the line
        // its zone ends at
        (TunnelProps.Portal140, RefineryX, 5 * 512, Placing.Through),
        (TunnelProps.Portal171, 6 * 512, WestHutStubZ, Placing.Through),
        (TunnelProps.PortalRefineryEast, 36 * 512 + 256 - 200, RefineryStubZ, Placing.Through),
        (TunnelProps.PortalHutEast, 23 * 512 + 256 - 200, NorthHutStubZ, Placing.Through),
        (TunnelProps.FarmGate, FarmGateFace, (FarmGateRow + 1) * 512, Placing.Through),
        (TunnelProps.FarmGateDoors, FarmGateFace, (FarmGateRow + 1) * 512, Placing.Through),
        // (their stops: the lower door's west jamb, the west hut's two, the end sets' signs and near posts, the gate's doors)
        (TunnelProps.StopPortal140West, RefineryX, 5 * 512, Placing.Stop),
        (TunnelProps.StopPortal171South, 6 * 512, WestHutStubZ, Placing.Stop),
        (TunnelProps.StopPortal171North, 6 * 512, WestHutStubZ, Placing.Stop),
        (TunnelProps.StopEndSign, 36 * 512 + 256 - 200, RefineryStubZ, Placing.Stop),
        (TunnelProps.StopEndPost, 36 * 512 + 256 - 200, RefineryStubZ, Placing.Stop),
        (TunnelProps.StopEndSign, 23 * 512 + 256 - 200, NorthHutStubZ, Placing.Stop),
        (TunnelProps.StopEndPost, 23 * 512 + 256 - 200, NorthHutStubZ, Placing.Stop),
        (TunnelProps.StopGateDoorNorth, FarmGateFace, (FarmGateRow + 1) * 512, Placing.Stop),
        (TunnelProps.StopGateDoorSouth, FarmGateFace, (FarmGateRow + 1) * 512, Placing.Stop),
        // the signposts: the refinery tunnel's foot (on the long tunnel's south side, facing up it), the huts' tunnel's head (at the ridge's
        // corner), the farm's branch's (its west corner, inside the railway's curve)
        (TunnelProps.SignpostHub, RefineryX, 16200, Placing.Solid),
        (TunnelProps.SignpostHuts, 9350, 16260, Placing.Solid),
        (TunnelProps.SignpostFarm, 20100, 16250, Placing.Solid),
        // the dressing: the carts on the railway (eggs from the farm halfway up its branch, sacks at the buffer stop), the farm junction's
        // dead corner's crates, the long tunnel's north wall (barrels at the huts' corner, a cable drum, spare timber, the telephone at the
        // refinery's mouth), the huts' tunnel's west wall (the tool rack, the fire point, barrels), sacks at the north hut's stub, the pump in
        // the refinery's upper stub, a bench by the west hut's, a wheelbarrow across from the farm's gate
        (TunnelProps.CartEggs, FarmX, 20480, Placing.Solid),
        (TunnelProps.CartSacks, RefineryX, 13330, Placing.Solid),
        (TunnelProps.Crates, 22000, 15200, Placing.Solid),
        (TunnelProps.Barrels, 7700, 15300, Placing.Solid),
        (TunnelProps.CableDrum, 9660, 15200, Placing.Solid),
        (TunnelProps.TimberPile, 11520, 15190, Placing.Solid),
        (TunnelProps.Telephone, 13400, 15000, Placing.Solid),
        (TunnelProps.ToolRackEast, 7380, 18200, Placing.Solid),
        (TunnelProps.FirePointEast, 7280, 19700, Placing.Solid),
        (TunnelProps.BarrelsTwo, 7700, 21500, Placing.Solid),
        (TunnelProps.Sacks, 9720, 21352, Placing.Solid),
        (TunnelProps.Pump, 16300, 8500, Placing.Solid),
        (TunnelProps.Bench, 5000, 26340, Placing.Solid),
        (TunnelProps.Barrow, 22240, 22900, Placing.Solid),
        // (the farm branch's dead end, south of the gate: sacks of feed, barrels)
        (TunnelProps.Sacks, 21050, 24150, Placing.Solid),
        (TunnelProps.BarrelsTwo, 22040, 24300, Placing.Solid),
    };

    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;

    private static List<string> PlaceProps(string gameDirectory, SceneModel model, Dictionary<int, (string Life, string Track)> texts, Notices? notices)
    {
        var (entity, line) = TunnelProps.Install(gameDirectory);
        var log = new List<string> { line };
        if (entity < 0) { log.Add("The Francos' tunnels: their timber, railway and dressing left out (no entity)"); return log; }
        var count = 0;
        void Place(int generic, int x, int z, Placing how)
        {
            var a = CitadelProps.Actor(generic, x, FloorY, z);
            a.Entity = entity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            if (how is Placing.Through or Placing.Flat) a.Armor = RaceTrackStory.WalkOverArmour;
            if (how == Placing.Flat) a.Flags |= ObjBackground | NoPreClip;
            if (how == Placing.Stop) a.Flags |= RaceTrackScenes.InvisibleFlag;
            texts[SceneOps.AddActor(model, a)] = (Still(), Idle);
            count++;
        }
        foreach (var s in Sets) Place(TunnelProps.SetGeneric(s.AlongZ, s.Lamp, s.Next), s.X, s.Z, Placing.Through);
        // (an east-west set's near post's foot stands in the passage's edge: a stop; a north-south set's posts are in the ledge's and the
        // ridge's bricks)
        foreach (var s in Sets.Where(s => !s.AlongZ)) Place(TunnelProps.StopSetNearPost, s.X, s.Z, Placing.Stop);
        foreach (var r in TunnelProps.RailPieces) Place(r.Generic, (int)r.Origin.X, (int)r.Origin.Z, Placing.Flat);
        foreach (var (generic, x, z, how) in Things) Place(generic, x, z, how);
        log.Add($"The Francos' tunnels' timber, railway and dressing: {Sets.Length} square sets, {TunnelProps.RailPieces.Length} lengths of railway, {Things.Length} more -- {count} actors");
        if (notices is not null) log.Add(PlaceGrille(model, texts, entity, notices));
        return log;
    }
}
