using LBAAssembler.Terrain.TempleCoin;

namespace ScriptRoundTrip;

// The five-zlito coin over the altar in Celebration Island's temple (TempleCoin, scene 93):
//   templecoin <game folder>   put into a built story game folder on its own, for testing without a whole story build. Start from fresh
//                              copies of SCENE.HQR, RESS.HQR and BODY.HQR each time: every install adds an entity, a body and an actor
internal static class TempleCoinCommand
{
    public static int Install(string[] args)
    {
        foreach (var line in TempleCoin.Install(args[1])) Console.WriteLine(line);
        return 0;
    }
}
