using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler;

// Tools > LBA2: Fix scripting errors, and the race-track mod's build (ApplyToBuild). Patches known retail SCENE.HQR script bugs
// (docs/LBA2_SCRIPT_BUGS.md):
//   * scene 36 (White Leaf Desert Bazaar): buying the holomap calls found_object(0) but never sets
//     var_game(0), so the holomap is paid for but the holomap feature never actually unlocks (compare the
//     Citadel Island shop, scene 14, which sets it correctly right after the same found_object(0) call).
//   * scene 100 (Wannies Island mine, Dino-Fly minecart clover box): tests var_game(242) to avoid
//     re-granting itself but never sets it, so it can be farmed by leaving and re-entering the scene.
//   * scene 180 (Island CX secret passage clover box): shares var_game(244) with the unrelated clover box
//     in scene 129 (Island Under Celebration) - collecting one breaks the other. Moved to var_game(247),
//     the next number in that block (240-246, one flag per clover box) that no script uses.
//   * scenes 10, 134 and 181 (the Temple of Bu, backstage at the bar on Otringal, the Emperor's room on Island CX): the
//     Meca-Penguin lying there sets their count, var_game(14), to 1 instead of adding one, so the ones Twinsen
//     carries are lost. Every other penguin in the game adds.
// Each entry only patches if the actor's script still has the exact known-buggy text; running this again
// (or on an already-fixed SCENE.HQR) reports nothing to change rather than touching anything.
internal static class Lba2ScriptFixes
{
    public const string Title = "Fix LBA2 scripting errors";

    public static readonly IReadOnlyList<int> TargetScenes = new[] { 10, 36, 100, 134, 180, 181 };

    internal sealed record FixResult(bool Changed, string Message, IReadOnlyList<int> TouchedScenes);

    // The clover boxes' own flags in a build with the story, whose own variables 242 (Zoe on her way) and 247 (the dream's Sendell egg) are:
    // the first two past the story's others (256 on).
    public const int StoryWanniesBoxVar = 390, StoryCxBoxVar = 391;

    // One actor's life script, each piece of it that is wrong and what it should say. Every piece has to be there, or the script is left alone.
    private sealed record Fix(int Scene, int Actor, string Summary, params (string Find, string Replace)[] Edits);

    private const string PenguinFind =
        "        found_object(14);\n" +
        "        set_var_game(14, 1);\n";
    private const string PenguinReplace =
        "        found_object(14);\n" +
        "        add_var_game(14, 1);\n";

    private static Fix[] Fixes(int wanniesBox = 242, int cxBox = 247) => new Fix[]
    {
        new(10, 43, "Temple of Bu: the Meca-Penguin lying there now adds one to Twinsen's (var_game(14)) instead of leaving him with one",
            (PenguinFind, PenguinReplace)),

        new(134, 12, "Otringal, backstage at the bar: the Meca-Penguin lying there now adds one to Twinsen's (var_game(14)) instead of leaving him with one",
            (PenguinFind, PenguinReplace)),

        new(181, 21, "Island CX, the Emperor's room: the Meca-Penguin lying there now adds one to Twinsen's (var_game(14)) instead of leaving him with one",
            (PenguinFind, PenguinReplace)),

        new(36, 0, "White Leaf Desert Bazaar: buying the holomap now sets var_game(0), so it actually unlocks",
            ("                        give_gold_pieces(10);\n" +
             "                        kill_obj(4);\n" +
             "                        found_object(0);\n" +
             "                    }\n",
             "                        give_gold_pieces(10);\n" +
             "                        kill_obj(4);\n" +
             "                        found_object(0);\n" +
             "                        set_var_game(0, 1);\n" +
             "                    }\n")),

        new(100, 5, $"Wannies Island mine: the Dino-Fly minecart clover box now marks itself collected (var_game({wanniesBox}))",
            ("    if (1 == var_game(242))\n",
             $"    if (1 == var_game({wanniesBox}))\n"),
            ("        inc_clover_box();\n" +
             "        sample(662);\n" +
             "        sample(663);\n" +
             "        suicide();\n",
             "        inc_clover_box();\n" +
             $"        set_var_game({wanniesBox}, 1);\n" +
             "        sample(662);\n" +
             "        sample(663);\n" +
             "        suicide();\n")),

        new(180, 16, $"Island CX secret passage: its clover box now uses its own flag, var_game({cxBox}), instead of scene 129's var_game(244)",
            ("        if (0 < var_game(244))\n" +
             "        {\n" +
             "            give_bonus(0);\n" +
             "        }\n" +
             "        else\n" +
             "        {\n" +
             "            inc_clover_box();\n" +
             "            set_var_game(244, 1);\n" +
             "        }\n",
             $"        if (0 < var_game({cxBox}))\n" +
             "        {\n" +
             "            give_bonus(0);\n" +
             "        }\n" +
             "        else\n" +
             "        {\n" +
             "            inc_clover_box();\n" +
             $"            set_var_game({cxBox}, 1);\n" +
             "        }\n")),
    };

    // The script with every piece put right; null when a piece isn't there (another build's script, or edited by hand), the script as it is
    // when every piece is right already.
    private static string? Patched(Fix fix, string text)
    {
        if (fix.Edits.All(e => text.Contains(e.Replace, StringComparison.Ordinal))) return text;
        foreach (var (find, replace) in fix.Edits)
        {
            if (find == replace) continue;
            if (!text.Contains(find, StringComparison.Ordinal)) return null;
            text = ReplaceOnce(text, find, replace);
        }
        return text;
    }

    // The race-track mod's build, once every scene is made (RaceTrackService.Build): the same fixes in its SCENE.HQR. A scene of the build's
    // own that no longer has the slip -- its script another, its actor gone -- is left as it is, and so is one that can't be read. `story`:
    // the build has the story, whose variables the clover boxes' are kept apart from. Returns lines for the build's log.
    public static List<string> ApplyToBuild(string gameDirectory, bool story)
    {
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var log = new List<string>();
        var changes = new List<SceneChange>();
        foreach (var fix in story ? Fixes(StoryWanniesBoxVar, StoryCxBoxVar) : Fixes())
        {
            if (!store.SceneExists(fix.Scene)) continue;
            try
            {
                var scripts = SceneScripts.Load(store.LoadRecord(fix.Scene), fix.Scene);
                if (fix.Actor >= scripts.ActorCount) continue;
                var text = scripts.GetText(fix.Actor, ScriptKind.Life);
                if (Patched(fix, text) is not { } patched || patched == text) continue;
                scripts.SetText(fix.Actor, ScriptKind.Life, patched);
                var built = scripts.Build();
                if (!built.Ok) { log.Add($"scene {fix.Scene} actor {fix.Actor}: the game's script left as it was: {string.Join("; ", built.Errors.Take(2))}"); continue; }
                changes.Add(new SceneChange(fix.Scene, SceneSerializer.Parse(SceneGame.Lba2, built.Record!), null));
                log.Add($"the game's own script put right, scene {fix.Scene} -- {fix.Summary}");
            }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or ScriptFormatException)
            {
                log.Add($"scene {fix.Scene}: its script couldn't be looked at ({e.Message})");
            }
        }
        if (changes.Count > 0) store.SaveMany(changes, allowErrors: true);
        return log;
    }

    public static FixResult Apply(ScriptSession session)
    {
        var fixes = Fixes();
        var applied = new List<string>();
        var alreadyDone = 0;
        var skipped = new List<string>();
        var touched = new List<int>();

        foreach (var fix in fixes)
        {
            var scripts = session.GetScene(fix.Scene);
            if (scripts is null) { skipped.Add($"scene {fix.Scene}: couldn't be loaded."); continue; }

            var text = scripts.GetText(fix.Actor, ScriptKind.Life);
            var patched = Patched(fix, text);
            if (patched == text) { alreadyDone++; continue; }
            if (patched is null)
            {
                skipped.Add($"scene {fix.Scene} actor {fix.Actor}: expected script text not found (already edited?) - left alone.");
                continue;
            }

            var (_, error, _) = scripts.CheckTextFull(fix.Actor, ScriptKind.Life, patched);
            if (error is not null)
            {
                skipped.Add($"scene {fix.Scene} actor {fix.Actor}: the patched script failed to compile ({error}) - left alone.");
                continue;
            }

            scripts.SetText(fix.Actor, ScriptKind.Life, patched);
            applied.Add(fix.Summary);
            touched.Add(fix.Scene);
        }

        if (applied.Count == 0)
        {
            var msg = alreadyDone == fixes.Length
                ? "All the fixes are already applied; nothing to change."
                : ("Nothing was changed." + (skipped.Count > 0 ? " " + string.Join(" ", skipped) : ""));
            return new FixResult(false, msg, Array.Empty<int>());
        }

        var save = session.SaveAll();
        if (!save.Ok) return new FixResult(false, $"Not saved: {save.Message}", Array.Empty<int>());

        var lines = applied.Select(a => "- " + a).ToList();
        if (alreadyDone > 0) lines.Add($"(already applied earlier: {alreadyDone})");
        lines.AddRange(skipped.Select(s => "! " + s));
        return new FixResult(true, string.Join("\n", lines), touched);
    }

    // Applies one, known-unique replacement. string.Replace would silently rewrite every match; this makes
    // sure exactly the one occurrence that was checked against Find is the one that changes.
    private static string ReplaceOnce(string text, string find, string replace)
    {
        var i = text.IndexOf(find, StringComparison.Ordinal);
        return text[..i] + replace + text[(i + find.Length)..];
    }
}
