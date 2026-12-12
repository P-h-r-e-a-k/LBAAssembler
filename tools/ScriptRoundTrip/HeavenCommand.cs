using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Heaven;

namespace ScriptRoundTrip;

// The cloud over the Elevator Platform where God sits (Heaven.HeavenIsland, scene 406; the platform's lift's panel RaceTrackStory.Heaven):
//   heaveninstall <game folder> [--replace] [--no-lift]   the cloud installed into a built story game folder on its own, and the platform's
//                                                         panel (unless --no-lift), for testing without a whole story build (--replace: its
//                                                         scene's slot emptied first). Start from fresh copies of SCENE.HQR, RESS.HQR,
//                                                         TEXT.HQR, BODY.HQR, ANIM.HQR and ISLANDS.TXT each time: every install adds a
//                                                         palette, a sky, lines and bodies
internal static partial class HeavenCommand
{
    public static int Install(string[] args)
    {
        if (args.Contains("--replace"))
        {
            var path = Path.Combine(args[1], "SCENE.HQR");
            var scenes = HqrFile.Parse(File.ReadAllBytes(path));
            if (HeavenIsland.Scene + 1 < scenes.Count) scenes.Clear(HeavenIsland.Scene + 1);
            File.WriteAllBytes(path, scenes.ToBytes());
        }
        foreach (var line in HeavenIsland.Install(args[1])) Console.WriteLine(line);
        if (!args.Contains("--no-lift")) foreach (var line in RaceTrackStory.InstallHeavenLift(args[1])) Console.WriteLine(line);
        return 0;
    }
}
