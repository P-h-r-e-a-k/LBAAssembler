using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Zoe singing in the shower, seen through the bathroom window from the yard (the user, 2026-12-20: "When we added in the bathroom we removed
// a window that still exists on the outside of the house, let's add the window into the bathroom, I think it'll sit between the shower and
// the toilet. Let's have the window slightly ajar and add an Easter egg to allow Twinsen to peak in from outside, if he does so he'll see
// Zoe in the shower singing and steam coming up. We should add a sound effect of Zoe singing also"):
//   - the yard (scene 49): the house's back wall (the island's decor, its face at x 12,661) has the window, its middle at z 7,760 -- the
//     bedroom's old window, the bathroom's now (Citadel/CitadelProps.BathWindow inside). Action there facing it (the zone before it,
//     facing +x) while Zoe is at home: the bathroom (scene 396), PeekVar 1. While she's home, now and then a puff of steam drifts out of
//     the window's top -- the hint. With her out, "Nobody in the bathroom..." and nothing more;
//   - the bathroom while PeekVar is 1: Twinsen unseen and held, the cut-scene bars, the camera on Zoe in the shower (her body with her
//     bump, soap suds and a shower cap, Citadel/BathroomPeek), the shower running and its water's sound, steam rising over it and drifting to the open
//     window, and her singing (sounds\House\zoeSinging.wav) -- washing her hair, waving an arm to the tune -- for the song's length;
//     then back out to the yard, PeekVar 2: Twinsen where he stood, facing the window, and his line. (Both ways by change-cube zones
//     switched on by the scripts, as a door takes him: change_cube()'s cube is a byte, and a script's change_cube puts him at the yard's
//     start, from where moving him left the yard's camera looking straight down on him -- 2026-12-20.)
// Zoe is home as scene 0's own script has her there (actor 4: var 200 3; not chapter 2 with var 200 2; chapter 4; var 40 under 2 or var
// 42 set). Its lines at the end of Citadel Island's texts, after the eggs'.
internal static partial class RaceTrackStory
{
    private enum BathPeekLine { Peeked, Empty }
    private static readonly string[][] BathPeekLines =
    {
        new[]
        {
            "Zoe's singing in the shower... I'd better tiptoe away before she catches me peeking!",
            "Zoé chante sous la douche... Je ferais mieux de m'éclipser sur la pointe des pieds avant qu'elle me surprenne à regarder !",
            "Zoe singt unter der Dusche... Ich schleiche mich besser davon, bevor sie mich beim Spähen erwischt!",
            "Zoe está cantando en la ducha... ¡Mejor me voy de puntillas antes de que me pille mirando!",
            "Zoe canta sotto la doccia... Meglio che me ne vada in punta di piedi prima che mi becchi a sbirciare!",
            "A Zoe está a cantar no duche... É melhor sair em bicos de pés antes que ela me apanhe a espreitar!",
        },
        new[]
        {
            "Nobody in the bathroom. Just a rubber duck on the windowsill.",
            "Personne dans la salle de bain. Juste un canard en plastique sur le rebord de la fenêtre.",
            "Niemand im Badezimmer. Nur eine Quietscheente auf der Fensterbank.",
            "No hay nadie en el baño. Solo un patito de goma en el alféizar.",
            "Non c'è nessuno in bagno. Solo una paperella di gomma sul davanzale.",
            "Não está ninguém na casa de banho. Só um patinho de borracha no parapeito.",
        },
    };
    // the game variable: 1 on the way in to watch, 2 on the way back out (the yard puts him back and sets 0)
    public const int PeekVar = 378;
    private const int PeekYard = Citadel.CitadelNightHouse.Yard, PeekBathroom = Citadel.CitadelHouseRooms.Bathroom, PeekHouse = Citadel.CitadelHouseRooms.House;
    // the window outside: the back wall's face, its middle along it, its top (the steam's way out); where he stands before it, facing it
    private const int PeekWallX = 12661, PeekWindowZ = 7760, PeekWindowTop = 1800;
    private static readonly (int X, int Y, int Z) PeekStand = (12380, 250, PeekWindowZ);
    private const int PeekFacing = 1024;
    // (the zone before it: off the wall to his box's reach, along the window and a step either side of it)
    private const int PeekZoneX0 = 11900, PeekZoneZ0 = PeekWindowZ - 520, PeekZoneZ1 = PeekWindowZ + 520;
    // (the way in: a change-cube zone over it switched on by number -- change_cube()'s cube is a byte, the bathroom 396 -- landing him
    // on the bathroom's floor between the sink and the bath, its corner PeekLand, as far into it as he stood into the zone)
    private const int PeekSwitch = 225;
    private static readonly (int X, int Y, int Z) PeekLand = (3900, 2048, 2300);
    // (the way back: a change-cube zone over where he landed, a little wider, switched on as the song ends -- him put back in the yard
    // just where he stood, still facing the window)
    private const int PeekBackSwitch = 226, PeekBackMargin = 100;
    // the watch's comportement in the bathroom (the hero's); Zoe's track's labels
    private const int PeekWatching = 20, PeekSing = 10, PeekSung = 11;
    // Zoe's animations (her entity's generics): her hand up to her head (washing her hair), an arm waved high (to the tune)
    private const int ZoeHairAnim = 90, ZoeTuneAnim = 85;
    // (scene 0's Zoe: the game's actor 4)
    private const int HouseZoe = 4;
    // the flows' steam (RESS 45's 62: pale dots drifting up -- the hot spring's)
    private const int PeekSteam = 62;
    // the song's length in tenths of a second (sounds\House\zoeSinging.wav), the watch as long and a moment after
    private const int PeekSongTenths = 95;

    private static string ZoeInTheHouse => "(3 == var_game(200) || ((2 != chapter() || 2 != var_game(200)) && (4 == chapter() || 2 > var_game(40) || 0 < var_game(42))))";

    private static void BathroomPeekEgg(StoryParts p, string gameDirectory)
    {
        if (!p.Store.SceneExists(PeekBathroom) || !p.Store.SceneExists(PeekYard)) { p.Log.Add("the bathroom peek left out: no bathroom (scene 396) or yard (scene 49)"); return; }
        var zoe = Copy(p.Originals, PeekHouse, HouseZoe);
        if (zoe is null || zoe.Entity != Citadel.BathroomPeek.ZoeEntity) { p.Log.Add($"the bathroom peek left out: scene 0's actor {HouseZoe} isn't Zoe (entity {Citadel.BathroomPeek.ZoeEntity})"); return; }
        var made = Citadel.BathroomPeek.Install(gameDirectory);
        p.Log.Add(made);
        if (made.StartsWith("WARNING")) return;
        var song = Citadel.CitadelBathSounds.PutRecording(gameDirectory, Citadel.BathroomPeek.SongRecording);
        if (song < 0) p.Log.Add($"WARNING: the bathroom peek: no sounds\\House\\{Citadel.BathroomPeek.SongRecording}.wav -- Zoe doesn't sing");
        var showerSound = Citadel.CitadelBathSounds.Install(gameDirectory).Shower;
        var first = GroupB.AddLines(gameDirectory, CitadelTexts, BathPeekLines, p.Log, "the bathroom peek's");
        int Say(BathPeekLine l) => first + (int)l;

        p.Edit(PeekYard, "Twinsen's house's back window (the bathroom's): Action facing it while Zoe's home, a peek at her singing in the shower; steam out of it now and then", model =>
        {
            var zone = Enumerable.Range(20, 200).First(n => model.Zones.All(z => z.Type != 2 || z.Num != n));
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = zone, X0 = PeekZoneX0, X1 = PeekWallX - 1, Z0 = PeekZoneZ0, Z1 = PeekZoneZ1, Y0 = 0, Y1 = 2400, Info = new int[8] });
            if (model.Zones.Any(z => z.Type == 0 && z.Info != null && z.Info.Length > 4 && z.Info[4] == PeekSwitch)) throw new NotTheGames($"the yard has a change-cube zone switched by {PeekSwitch} already");
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = PeekBathroom, X0 = PeekZoneX0, X1 = PeekWallX - 1, Z0 = PeekZoneZ0, Z1 = PeekZoneZ1, Y0 = 0, Y1 = 2400,
                Info = new[] { PeekLand.X, PeekLand.Y - PeekStand.Y, PeekLand.Z, 0, PeekSwitch, 0, 1, 0 },
            });
            var steam = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(PeekWallX - 60, PeekWindowTop, PeekWindowZ));
            var life = p.Add(model, RaceTrackScenes.InvisibleHelper(PeekStand.X, PeekStand.Y, PeekStand.Z), $@"void comportement_0()
{{
    if (2 == var_game({PeekVar}))
    {{
        set_var_game({PeekVar}, 0);
        cam_follow(0);
        cinema_mode(0);
        set_comportement(comportement_2);
    }}
    else
    {{
        set_var_game({PeekVar}, 0);
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if (4 > rnd(250) && 7000 > distance(0) && {ZoeInTheHouse})
    {{
        flow_point({steam}, {PeekSteam});
    }}
    swif (1 == action())
    {{
        if ({zone} == zone_obj(0) && {Driving} != comportement_hero() && {PeekFacing - 512} < beta_obj(0) && {PeekFacing + 512} > beta_obj(0))
        {{
            if ({ZoeInTheHouse})
            {{
                set_var_game({PeekVar}, 1);
                set_change_cube({PeekSwitch}, 1);
            }}
            else
            {{
                message_obj(0, {Say(BathPeekLine.Empty)});
            }}
        }}
    }}
}}

void comportement_2()
{{
    message_obj(0, {Say(BathPeekLine.Peeked)});
    set_comportement(comportement_1);
}}
");
            return life;
        });

        p.Edit(PeekBathroom, "the peek through the window: Zoe singing in the shower, the shower running, steam rising, the camera on her; back out to the yard after the song", model =>
        {
            var shower = model.Actors.FindIndex(a => a.Body == unchecked((sbyte)Citadel.CitadelProps.Shower) || a.Body == Citadel.CitadelProps.Shower);
            if (shower < 0) throw new NotTheGames("the bathroom's shower");
            var at = model.Actors[shower];
            if (model.Zones.Any(z => z.Type == 0 && z.Info != null && z.Info.Length > 4 && z.Info[4] == PeekBackSwitch)) throw new NotTheGames($"the bathroom has a change-cube zone switched by {PeekBackSwitch} already");
            // (the way back: over where the yard's zone lands him, by as much as he stood into it -- each spot back to its own in the yard)
            int bx0 = PeekLand.X - PeekBackMargin, bz0 = PeekLand.Z - PeekBackMargin;
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = PeekYard,
                X0 = bx0, X1 = PeekLand.X + (PeekWallX - 1 - PeekZoneX0) + PeekBackMargin, Z0 = bz0, Z1 = PeekLand.Z + (PeekZoneZ1 - PeekZoneZ0) + PeekBackMargin,
                Y0 = 0, Y1 = PeekLand.Y + 2400,
                Info = new[] { PeekZoneX0 + (bx0 - PeekLand.X), PeekStand.Y - PeekLand.Y, PeekZoneZ0 + (bz0 - PeekLand.Z), 0, PeekBackSwitch, 0, 0, 0 },
            });
            // (steam: two over the shower's rain head, one at the open window's top, drifting out)
            var steam = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(at.X - 140, at.Y + 1500, at.Z - 80));
            model.TrackPoints.Add(new SceneTrackPoint(at.X + 160, at.Y + 1650, at.Z + 120));
            model.TrackPoints.Add(new SceneTrackPoint(Citadel.CitadelProps.BathWindowX + 160, at.Y + 1700, at.Z - 300));
            // (Zoe on the shower's tray, a little forward of its middle -- out from under the rain head -- facing the room's camera)
            zoe.X = at.X + 60; zoe.Y = at.Y + Citadel.BathroomPeek.TrayTop; zoe.Z = at.Z + 60; zoe.Beta = 512;
            zoe.Body = Citadel.BathroomPeek.ZoeShowerBody;
            zoe.Anim = ZoeHairAnim;
            // (no shadow, nothing to collide with: she stands inside the shower's own box, held where she's put)
            zoe.Flags = 1u << 12;
            zoe.Move = 0;
            var index = model.Actors.Count;
            var life = p.Add(model, zoe, $@"void comportement_0()
{{
    if (1 == var_game({PeekVar}))
    {{
        body_obj({shower}, {Citadel.CitadelProps.ShowerRunning});
        sample_always({showerSound});
{(song >= 0 ? $"        sample({song});\n" : "")}        set_track(label_{PeekSing});
        set_comportement(comportement_1);
    }}
    else
    {{
        invisible(1);
        suicide();
    }}
}}

void comportement_1()
{{
    if (30 > rnd(250))
    {{
        flow_point({steam}, {PeekSteam});
    }}
    if (30 > rnd(250))
    {{
        flow_point({steam + 1}, {PeekSteam});
    }}
    if (12 > rnd(250))
    {{
        flow_point({steam + 2}, {PeekSteam});
    }}
    if ({PeekSung} == l_track())
    {{
        sample_stop({showerSound});
        set_var_game({PeekVar}, 2);
        set_change_cube({PeekBackSwitch}, 1);
    }}
}}
");
            return scripts =>
            {
                life(scripts);
                var third = PeekSongTenths / 3;
                scripts.SetText(index, ScriptKind.Track, $@"label(0);
stop();

label({PeekSing});
anim({ZoeHairAnim});
wait_nb_dizieme({third});
anim({ZoeTuneAnim});
wait_nb_dizieme({third});
anim({ZoeHairAnim});
wait_nb_dizieme({PeekSongTenths - 2 * third + 8});

label({PeekSung});
stop();
");
                var hero = scripts.GetText(0, ScriptKind.Life);
                hero = Loose(hero, "void comportement_0()\n{", $@"void comportement_0()
{{
    if (1 == var_game({PeekVar}))
    {{
        invisible(1);
        set_dir(NO_MOVE);
        cinema_mode(1);
        cam_follow({index});
        set_comportement(comportement_{PeekWatching});
    }}");
                scripts.SetText(0, ScriptKind.Life, hero.TrimEnd() + $@"

void comportement_{PeekWatching}()
{{
}}
");
            };
        });
        p.Log.Add($"the bathroom peek: the yard's back window (scene {PeekYard}, x {PeekWallX}, z {PeekWindowZ}) into the bathroom (scene {PeekBathroom}) while Zoe's home, game variable {PeekVar}; her singing SAMPLES.HQR {song}, texts {first}-{first + BathPeekLines.Length - 1}");
    }
}
