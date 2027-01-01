using LBAAssembler.Scenes;
using LBAAssembler.LbaScript;

namespace LBAAssembler.Terrain;

// The moon base's crew (the user, 2026-12-01: unarmed people with a part in the story on the Emerald Moon; 2026-12-02: "No tourists track
// side on the Emerald moon as a spacesuit is required to breathe outside. We need to be careful what we put in Baldino's old cell as that's
// where the trigger for the strip club is so that rules the Archivist out from the cell, perhaps somewhere else would work though"). The
// base's hall (scene 13, the bunks and the mess -- where the game's guards stood, gone in the story): the quartermaster at his counter, a
// maintenance worker by the pipes, the archivist at the records counter; the airlock (scene 52, where its guard waited): the attendant in
// a spacesuit. Each answers Action with a word on HAL as the story goes -- broken (breadcrumbs to his room and the radio), mended, the race
// won (the black car of HAL's log). None in Baldino's old cell (scene 23, HAL's room's side): the club's way in is there. And aboard the
// Esmers' saucer once the moon is won (scene 115): a hostess and the pilot, a word each before the lift-off (MoonSaucer).
internal static partial class RaceTrackStory
{
    private const int MoonHall = 13, MoonAirlock = 52, CrewTemplateScene = 13, CrewTemplate = 7;
    // (the bodies: entity, its body number -- the Esmers' own; the attendant in the base's spacesuit, the pilot in his cap)
    private static readonly (int Entity, int Body) Quartermaster = (57, 94), Worker = (56, 0), Archivist = (56, 93), Attendant = (180, 0),
        Hostess = (98, 0), Pilot = (266, 0); // (the hostess: the saucer's stewardess)
    private static readonly (string Who, (int Entity, int Body) Look, int Scene, int X, int Y, int Z, int Beta, MoonLine Broken, MoonLine Mended, MoonLine Won)[] Crew =
    {
        ("the quartermaster at his counter", Quartermaster, MoonHall, 16896, 512, 2560, 1024, MoonLine.QuartermasterBroken, MoonLine.QuartermasterMended, MoonLine.QuartermasterWon),
        ("a maintenance worker by the pipes", Worker, MoonHall, 2560, 512, 3744, 0, MoonLine.WorkerBroken, MoonLine.WorkerMended, MoonLine.WorkerWon),
        ("the archivist at the records counter", Archivist, MoonHall, 4608, 512, 11776, 1024, MoonLine.ArchivistBroken, MoonLine.ArchivistMended, MoonLine.ArchivistWon),
        ("the airlock's attendant, in a spacesuit", Attendant, MoonAirlock, 12600, 512, 27500, 0, MoonLine.AttendantBroken, MoonLine.AttendantMended, MoonLine.AttendantWon),
    };
    // (the attendant in the airlock's room by its back wall, between the fire extinguisher and the ring: in the doorway to the hall, where its
    // guard waited, the way in was shut by him -- the user, 2027-01-01: "The NPC inside the O entrance room on Emerald Moon blocks the door and
    // prevents Twinsen from using it"; aboard: the
    // stewardess -- the game's own, the Sup in her blue cap (BODY 144) -- by the car on the deck, the pilot at the left-hand consoles
    // (behind the stairs' railing at the back he was out of sight))
    private static readonly (int X, int Y, int Z, int Beta) HostessSpot = (4352, 1536, 4864, 1024), PilotSpot = (3072, 1536, 5376, 2048);

    // One of the crew: the template (a person of the hall's, scene 13's actor 7) dressed as `look`, standing still where it is put
    private static SceneActorModel? CrewMember(IslandBeatsA b, (int Entity, int Body) look, int x, int y, int z, int beta)
    {
        var a = Copy(b.Originals, CrewTemplateScene, CrewTemplate);
        if (a is null) return null;
        (a.X, a.Y, a.Z, a.Beta) = (x, y, z, beta);
        a.Entity = look.Entity;
        a.Body = unchecked((sbyte)look.Body);
        a.Anim = 0;
        a.Move = 0;
        a.CoulObj = 0;
        GiveVoice(a, b.Store);
        return a;
    }

    private static void MoonCrew(IslandBeatsA b, Func<MoonLine, int> say)
    {
        foreach (var group in Crew.GroupBy(c => c.Scene))
        {
            if (!b.Store.SceneExists(group.Key)) { b.Log.Add($"the moon base's crew in scene {group.Key} left out: no such scene"); continue; }
            b.Edit(group.Key, $"the moon base's crew: {string.Join(", ", group.Select(c => c.Who))} -- a word each on HAL as the story goes", model =>
            {
                var adds = new List<Action<SceneScripts>>();
                foreach (var c in group)
                {
                    if (CrewMember(b, c.Look, c.X, c.Y, c.Z, c.Beta) is not { } a) { b.Log.Add($"{c.Who} left out: no scene {CrewTemplateScene} actor {CrewTemplate} to dress"); continue; }
                    adds.Add(IslandBeatsA.Add(model, a, Talker("4 <= chapter()", $@"            if ({HalMended} > var_game({QHal}))
            {{
                message({say(c.Broken)});
            }}
            else if ({HalWon} > var_game({QHal}))
            {{
                message({say(c.Mended)});
            }}
            else
            {{
                message({say(c.Won)});
            }}")));
                }
                return scripts => { foreach (var add in adds) add(scripts); };
            });
        }
    }

    // The saucer's hostess and pilot (MoonSaucer's scene 115): aboard for its two flights -- bringing Twinsen and his car to the moon
    // (MoonArrival, chapter 4 till he has driven out) and taking him on once it is won and HAL's log told; their indices, for the
    // lift-off's words (-1 each when left out)
    private static (int Hostess, int Pilot, Action<SceneScripts> Add) SaucerCrew(IslandBeatsA b, SceneModel model)
    {
        var life = $@"void comportement_0()
{{
    if (4 == chapter() && 0 == var_game({MoonInCar}))
    {{
        set_comportement(comportement_1);
    }}
    else if (5 <= chapter() && {HalDone} == var_game({QHal}))
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
}}
";
        int hostess = -1, pilot = -1;
        var adds = new List<Action<SceneScripts>>();
        if (CrewMember(b, Hostess, HostessSpot.X, HostessSpot.Y, HostessSpot.Z, HostessSpot.Beta) is { } h) { hostess = model.Actors.Count; adds.Add(IslandBeatsA.Add(model, h, life)); }
        if (CrewMember(b, Pilot, PilotSpot.X, PilotSpot.Y, PilotSpot.Z, PilotSpot.Beta) is { } p) { pilot = model.Actors.Count; adds.Add(IslandBeatsA.Add(model, p, life)); }
        return (hostess, pilot, scripts => { foreach (var add in adds) add(scripts); });
    }
}
