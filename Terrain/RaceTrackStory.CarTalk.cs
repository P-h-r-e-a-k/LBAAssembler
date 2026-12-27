using System.IO;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Who Twinsen can talk to from his car (the user, 2026-12-27: "Let's also make a change so Twinsen can talk to people whilst in the car by
// using the Talk/Search button which I think defaults to W/End"). Every script that talks asks for him on foot (`12 != comportement_hero()`),
// near and facing them; the engine shows the one he talks to a Twinsen standing there (RACEMOD.CPP CarTalk), so no script is changed. The
// game folder's CARTALK.TXT is every actor whose life answers Action with words, read from the scripts once they are all made, a line each:
// "<scene> <actor> <kind>".
//   1: talks to him at the wheel;
//   2: moves him, films him or takes him somewhere as it talks (the lighthouse, the ferries, a seat) -- what the car would be in the way of:
//      the engine lets him out of it first, and he talks on foot as before.
// Which of them are people the engine sees as it plays (a sign answers Action too).
internal static partial class RaceTrackStory
{
    public const string CarTalkFile = "CARTALK.TXT";
    private static readonly Regex AnswersAction = new(@"\b1 == action\(\)", RegexOptions.CultureInvariant);
    private static readonly Regex TalkWords = new(@"\b(message|message_obj|message_zoe|ask_choice|ask_choice_obj|say_message|say_message_obj|message_chapter|add_message|speak)\s*\(", RegexOptions.CultureInvariant);
    // (Twinsen's own body, track, dir and behaviour set, the camera on something else, another scene, a film: a command, at a line's start --
    // `15 == anim_obj(0)` only asks)
    private static readonly Regex MovesTwinsen = new(@"^\s*(((set_dir|set_track|set_comportement|anim|body|hit|set_beta)_obj\(0,)|change_cube\(|cam_follow\(|set_comportement_hero\(|play_acf\(|save_hero\()",
        RegexOptions.CultureInvariant | RegexOptions.Multiline);

    internal static List<string> CarTalk(string gameDirectory)
    {
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var lines = new List<string> { "# Who Twinsen can talk to from his car (LBA Assembler, RaceTrackStory.CarTalk.cs): <scene> <actor> <1 at the wheel, 2 out of the car first>" };
        int at = 0, onFoot = 0;
        for (var scene = 0; scene < store.SceneCount; scene++)
        {
            if (!store.SceneExists(scene)) continue;
            SceneScripts scripts;
            try { scripts = SceneScripts.Load(store.LoadRecord(scene), scene); }
            catch (Exception e) when (e is InvalidDataException or SceneEditException or ArgumentException or IndexOutOfRangeException) { continue; }
            for (var actor = 1; actor < scripts.ActorCount; actor++)
            {
                string life;
                try { life = scripts.GetText(actor, ScriptKind.Life); }
                catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException) { continue; }
                if (!AnswersAction.IsMatch(life) || !TalkWords.IsMatch(life)) continue;
                var moves = MovesTwinsen.IsMatch(life);
                lines.Add($"{scene} {actor} {(moves ? 2 : 1)}");
                if (moves) onFoot++; else at++;
            }
        }
        File.WriteAllLines(Path.Combine(gameDirectory, CarTalkFile), lines);
        return new List<string> { $"talking from the car: {at} who can be talked to at the wheel, {onFoot} he gets out for ({CarTalkFile})" };
    }
}
