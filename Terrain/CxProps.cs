using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Island CX's own things (chapter 12, RaceTrackStory.CxTower.cs), on an entity of their own (CitadelProps.InstallOwn):
//   - Bench: the soldiers' bench by the kerb of the start's deck, where FunFrock's note lies ("there's a note on the bench there") -- two
//     steel trestles, a rail between them, a seat of three planks and a back of two. Its front towards +z, its foot at its origin.
internal static class CxProps
{
    private const string What = "Island CX's bench";
    public const int Bench = 1;
    // the seat's top over the bench's foot, where the note lies
    public const int SeatHigh = 360;
    private const float Long = 1060, Deep = 330;

    private static readonly Finish Plank = new(1 * 16 + 5, 0.9f), PlankWorn = new(1 * 16 + 7, 0.9f), Steel = new(3 * 16 + 3, 0.7f), SteelDark = new(3 * 16 + 1, 0.6f);
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // (a square box: the engine never turns a box with its actor, and the bench stands along the kerb, whichever way that runs)
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own =>
        new (int, string, Func<byte[], Body>, short[]?)[] { (Bench, "the soldiers' bench", BuildBench, new short[] { -300, 0, -300, 300, SeatHigh, 300 }) };
    // (for the preview tool: clubpreview's way)
    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> Bodies => Own.Select(b => (b.Item1, b.Item2, b.Item3));
    // (no bench, -1, if it can't be made: the chapter goes on without it, the note on the deck)
    public static (int Entity, string Log) Install(string gameDirectory)
    {
        try { return Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own); }
        catch (InvalidDataException e) { return (-1, $"WARNING: {What} left out: {e.Message}"); }
    }

    private static Body BuildBench(byte[] header)
    {
        var m = new CarMesh("Island CX's bench", new[] { -1 });
        foreach (var s in new[] { -1f, 1f })
        {
            float x = s * (Long / 2 - 130);
            // a trestle: a foot along the ground, two legs leaning in to the seat's bearer, the back's post
            HotelKit.HardBox(m, V(x, 18, 0), V(70, 36, Deep + 40), SteelDark);
            HotelKit.Rod(m, V(x, 30, Deep / 2 - 10), V(x, SeatHigh - 60, Deep / 2 - 70), 20, Steel, 4);
            HotelKit.Rod(m, V(x, 30, -Deep / 2 + 10), V(x, SeatHigh - 60, -Deep / 2 + 50), 20, Steel, 4);
            HotelKit.HardBox(m, V(x, SeatHigh - 50, 0), V(56, 36, Deep - 20), Steel);
            HotelKit.Rod(m, V(x, SeatHigh - 50, -Deep / 2 + 20), V(x, 790, -Deep / 2 - 60), 20, Steel, 4);
        }
        HotelKit.Rod(m, V(-Long / 2 + 130, 150, 0), V(Long / 2 - 130, 150, 0), 15, SteelDark, 4);
        // the seat: three planks, the middle one worn paler
        for (var k = -1; k <= 1; k++)
            HotelKit.BevelBox(m, V(k * 7, SeatHigh - 16, k * (Deep / 3f)), V(Long, 32, Deep / 3f - 14), 9, Plank, k == 0 ? PlankWorn : Plank);
        // the back: two planks on the posts, leaning with them
        foreach (var (y, z) in new[] { (560f, -Deep / 2 - 12), (720f, -Deep / 2 - 38) })
            HotelKit.HardBox(m, V(0, y, z), V(Long - 40, 104, 30), y > 600 ? PlankWorn : Plank);
        return m.ToBody(header);
    }
}
