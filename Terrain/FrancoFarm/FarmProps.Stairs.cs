using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The stairways between the farm's floors (FarmRoom.Doorways): a doorway in the north wall's gap, the stair seen through it going down
// (or up) into the rock.
internal static partial class FarmProps
{
    private static Body BuildStairway(byte[] header, bool down) => BuildDoor(header);
}
