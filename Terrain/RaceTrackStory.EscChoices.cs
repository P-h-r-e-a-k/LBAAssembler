using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Esc in a question takes the status quo (the user, 2026-12-01: "ESCAPE in a choice must default to the status quo -- generally no /
// not buying"; Zoe's "are you coming home?" -- Esc is Twinsen's "I'll come home soon"). The game's Esc takes a question's first answer
// (GAMEMENU.CPP GameAskChoice), and a first answer is often "Yes" or the buying one. Once every scene of a story build is made, every
// question in every scene's scripts -- the game's own and the story's: add_choice(answer)... then ask_choice(question) or
// ask_choice_obj(n, question) -- is looked at in English, and the answer that leaves things as they are (no, not now, later, staying,
// leaving it...) is the one Esc takes: the game folder's ESCPICK.TXT, a line "<island> <question> <answer>" each (the text ids are the
// island's bank's), read by the engine (RACEMOD.CPP RaceMod_EscPick). Questions whose first answer is already that, or with no such
// answer (a choice between places, games, prices), keep the game's first; the build's log lists the second kind.
internal static partial class RaceTrackStory
{
    public const string EscPickFile = "ESCPICK.TXT";

    // (an answer that leaves things as they are, in English: a no, a not now, a later, staying put, leaving it, too dear; "One more
    // lap!" to "Shall I take the bike back?" -- keeping what he has)
    private static readonly Regex StatusQuo = new(
        @"^(no\b|nope\b|nah\b|not\b|neither\b|never mind|nothing\b|maybe later|later\b|i'll pass|i'll think|i'll come .*\b(soon|later)\b|i'm staying|i'll stay|i am not|one more\b|" +
        @"leave it|forget it|i'm fine|i'm ok|i'm good|i'm not|i don't|don't\b|no thanks|no, thanks|cancel\b|keep\b|stay\b|let me think)" +
        @"|\b(not now|not yet|not today|no thanks|no, thank|another time|some other time|next time|later\.?$|maybe later|i'll stay|stay here|staying here|too much|too expensive|changed my mind)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex AddChoice = new(@"\badd_choice\s*\(\s*(\d+)\s*\)", RegexOptions.CultureInvariant);
    private static readonly Regex AskChoice = new(@"\bask_choice(?:_obj)?\s*\((?:[^;()]*?,)?\s*(\d+)\s*\)", RegexOptions.CultureInvariant);

    internal sealed record EscQuestion(int Island, int Scene, int Actor, int Question, string QuestionWords, int[] Answers, string[] AnswerWords, int Pick);

    // every question in the folder's scenes, each with the answer Esc should take (-1: none found)
    internal static List<EscQuestion> EscQuestions(string gameDirectory)
    {
        var found = new List<EscQuestion>();
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        if (!File.Exists(textPath)) return found;
        var text = HqrArchive.Open(textPath);
        var english = Lba2TextBank.English(text);
        var banks = new Dictionary<int, Dictionary<int, string>>();
        string Words(int island, int id)
        {
            if (!banks.TryGetValue(island, out var bank))
            {
                bank = new Dictionary<int, string>();
                try { foreach (var t in Lba2TextBank.Load(text, english, island + 3).Texts) bank[t.Id] = t.Value; }
                catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException) { }
                banks[island] = bank;
            }
            return bank.TryGetValue(id, out var w) ? w.Replace("\r", " ").Replace("\n", " ").Trim() : "";
        }
        for (var scene = 0; scene < store.SceneCount; scene++)
        {
            if (!store.SceneExists(scene)) continue;
            SceneModel model;
            SceneScripts scripts;
            try { model = store.Load(scene); scripts = SceneScripts.Load(store.LoadRecord(scene), scene); }
            catch (Exception e) when (e is InvalidDataException or SceneEditException or ArgumentException or IndexOutOfRangeException) { continue; }
            for (var actor = 0; actor < scripts.ActorCount; actor++)
            {
                string life;
                try { life = scripts.GetText(actor, ScriptKind.Life); }
                catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException) { continue; }
                if (!life.Contains("ask_choice", StringComparison.Ordinal)) continue;
                var answers = new List<int>();
                foreach (var line in life.Split('\n'))
                {
                    foreach (Match a in AddChoice.Matches(line)) answers.Add(int.Parse(a.Groups[1].Value));
                    if (AskChoice.Match(line) is not { Success: true } q) continue;
                    var question = int.Parse(q.Groups[1].Value);
                    if (answers.Count > 1)
                    {
                        var words = answers.Select(id => Words(model.Island, id)).ToArray();
                        var pick = Array.FindIndex(words, w => StatusQuo.IsMatch(w));
                        found.Add(new EscQuestion(model.Island, scene, actor, question, Words(model.Island, question), answers.ToArray(), words, pick));
                    }
                    answers.Clear();
                }
            }
        }
        return found;
    }

    // the folder's ESCPICK.TXT: the questions whose status quo isn't their first answer; the log's lines say what was done
    internal static List<string> EscChoices(string gameDirectory)
    {
        var log = new List<string>();
        var questions = EscQuestions(gameDirectory);
        var lines = new SortedSet<string>(StringComparer.Ordinal);
        var none = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var q in questions)
        {
            if (q.Pick > 0) lines.Add($"{q.Island} {q.Question} {q.Answers[q.Pick]}");
            else if (q.Pick < 0) none.Add($"  island {q.Island}, question {q.Question} \"{q.QuestionWords}\": {string.Join(" / ", q.AnswerWords.Select(w => $"\"{w}\""))}");
        }
        var file = new StringBuilder("# Esc in these questions takes this answer, not the first: <island> <question text> <answer text> (RACEMOD.CPP RaceMod_EscPick)\n");
        foreach (var l in lines) file.Append(l).Append('\n');
        File.WriteAllText(Path.Combine(gameDirectory, EscPickFile), file.ToString());
        log.Add($"Esc in a question: {questions.Count} questions; {lines.Count} take a later answer on Esc ({EscPickFile}); {questions.Count(q => q.Pick == 0)} keep their first; {none.Count} with no answer that leaves things as they are (first kept):");
        log.AddRange(none);
        return log;
    }
}
