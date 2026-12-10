using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The story's objects are in the story only (the user, 2026-12-10: "Let's have story objects that are on a track be hidden outside of
// story mode" -- one of the Dean's exam pages, driven over in an online race of the Desert, went into the inventory behind the game's
// found-object box). The scenes a track-select race, a time trial, a ghost's race or an online race is driven in are the story's own, so
// its pickups lay on the road there too. Once every scene of a story build is made, every scene's actors are looked at, and the game
// folder's STORYONLY.TXT lists the story's objects, a line "<scene> <actor> <what>" each; the engine takes each out as its scene loads
// unless the story is what is played (RACEMOD.CPP StoryOnly: gone as by its own suicide() -- not drawn, no box, no script). A story
// object is an actor other than Twinsen that is a thing to be found, not someone to talk to:
//   - its script gives an object (found_object) and says nothing -- no line, no question: the exam pages on the Desert's road, the
//     Wannie's glove, and the game's own things lying about (a key, a gem's crystal, the tunic);
//   - or its script counts one of the story's found things (PickupVars): a statuette of Celebration Island, taken from the car with no
//     found-object box, or on foot with its line after.
// Not the Meca-penguin's slot (actor 1, entity 14), which the game and the race's penguins use; not the people who give a thing as they
// talk -- they are the story's people, as before; not the Easter eggs' things nor the postcards, which are not the story's.
internal static partial class RaceTrackStory
{
    public const string StoryOnlyFile = "STORYONLY.TXT";
    private const int MecaPenguinEntity = 14;

    internal sealed record StoryObject(int Scene, int Island, int Actor, int Entity, int Body, int Sprite, bool Talks, bool Near, int[] Items, string Life)
    {
        public bool Statuette => PickupVar.Matches(Life).Any(m => int.Parse(m.Groups[1].Value) is >= StatuetteVars and < StatuetteVars + 4);
        // one of the story's things: silent and giving, or counting a found thing
        public bool StoryOnly => Actor > 1 && Entity != MecaPenguinEntity && ((Items.Length > 0 && !Talks) || Statuette);
        public string What => Statuette ? "a statuette" : Items.Length == 0 ? "a found thing" : string.Join(", ", Items.Select(i => ItemName(i, Island)));
    }

    private static string ItemName(int item, int island) => item switch
    {
        PagesSlot => island == 2 ? "one of the Dean's exam pages" : "the pyramid key's slot (item 6)",
        3 => "Sendell's ball (item 3)", 4 => "the tunic (item 4)", 5 => "the pearl (item 5)", 11 => "the Wannie's glove (item 11)",
        12 => "the Proto-Pack (item 12)", 14 => "a Meca-penguin (item 14)", 15 => "a Gazogem (item 15)", 21 => "a gem (item 21)",
        23 => "the blowgun (item 23)",
        _ => $"item {item}",
    };

    private static readonly Regex FoundObject = new(@"\bfound_object\s*\(\s*(\d+)\s*\)", RegexOptions.CultureInvariant);
    private static readonly Regex PickupVar = new(@"\bset_var_game\s*\(\s*(\d+)\s*,\s*1\s*\)", RegexOptions.CultureInvariant);
    private static readonly Regex Talk = new(@"\b(message|message_obj|message_zoe|ask_choice|ask_choice_obj|speak|message_chapter)\s*\(", RegexOptions.CultureInvariant);
    private static readonly Regex NearHero = new(@"\b(distance|distance_3d|col_obj|zone|conecote|conecote_3d)\s*\(", RegexOptions.CultureInvariant);

    // every actor but Twinsen whose life script gives an object or counts a found thing
    internal static List<StoryObject> StoryGivers(string gameDirectory)
    {
        var found = new List<StoryObject>();
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        for (var scene = 0; scene < store.SceneCount; scene++)
        {
            if (!store.SceneExists(scene)) continue;
            SceneModel model;
            SceneScripts scripts;
            try { model = store.Load(scene); scripts = SceneScripts.Load(store.LoadRecord(scene), scene); }
            catch (Exception e) when (e is InvalidDataException or SceneEditException or ArgumentException or IndexOutOfRangeException) { continue; }
            for (var actor = 1; actor < scripts.ActorCount && actor < model.Actors.Count; actor++)
            {
                string life;
                try { life = scripts.GetText(actor, ScriptKind.Life); }
                catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException) { continue; }
                var items = FoundObject.Matches(life).Select(m => int.Parse(m.Groups[1].Value)).Distinct().ToArray();
                var a = model.Actors[actor];
                var one = new StoryObject(scene, model.Island, actor, a.Entity, a.Body, a.IsSprite ? a.Sprite : -1, Talk.IsMatch(life), NearHero.IsMatch(life), items, life);
                if (items.Length == 0 && !one.Statuette) continue;
                found.Add(one);
            }
        }
        return found;
    }

    // the folder's STORYONLY.TXT; the log's lines say what is in it
    internal static List<string> StoryOnlyObjects(string gameDirectory)
    {
        var log = new List<string>();
        var objects = StoryGivers(gameDirectory).Where(o => o.StoryOnly).ToList();
        var file = new StringBuilder("# The story's objects, out of the scenes unless the story is played (LBA Assembler's story build, RaceTrackStory.StoryOnly;\n# RACEMOD.CPP StoryOnly): <scene> <actor> <what>\n");
        foreach (var o in objects) file.Append($"{o.Scene} {o.Actor} {o.What}\n");
        File.WriteAllText(Path.Combine(gameDirectory, StoryOnlyFile), file.ToString());
        log.Add($"the story's objects, in the story only: {objects.Count} actors in {objects.Select(o => o.Scene).Distinct().Count()} scenes ({StoryOnlyFile})");
        foreach (var g in objects.GroupBy(o => o.What))
            log.Add($"  {g.Key}: {string.Join(", ", g.GroupBy(o => o.Scene).Select(s => $"scene {s.Key} actor{(s.Count() > 1 ? "s" : "")} {string.Join(" ", s.Select(o => o.Actor))}"))}");
        return log;
    }
}
