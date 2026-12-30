using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.FrancoTrail;

namespace LBAAssembler.Terrain;

// The trail of chapter 7 on the Island of the Francos, from the start line to De La Fontaine's office (the user, 2026-12-27: "Maybe with
// Franco's instead of Twinsen talking to De La Fontaine right at the start he has to follow bread crumbs in order to locate him", "Perhaps we
// relocate De La Fontaine into an office in the gazogem refinery", "Perhaps Twinsen completing the farm quest could give him a key to access the
// refinery area that's fenced off. There's a large gate that in retail doesn't open, it'd be nice if we could make that into a real gate that
// opens once Twinsen has the key"; the plan approved 2026-12-28). The people and their lines are RaceTrackStory.Francos.cs's; here the refinery's
// south gate and its yard -- its porter in his hut, who says whose key it takes; the gate opened with the farm's key, on foot or in the car,
// in a short film; the loader at the yard's loading rack; the staff door up on its porch, which opens from outside only once De La Fontaine
// has said so -- and the holomap's arrow at the hatch down to the farm. The six rooms of the refinery are RaceTrackStory.Refinery.cs's, the
// office RaceTrackStory.FrancoOffice.cs's, the grille across the tunnels under the refinery FrancoTunnels.Grille.cs's.
internal static partial class RaceTrackStory
{
    // The refinery's yard key: 1 in Twinsen's hand (the farm's manager's), 2 the south gate opened with it, for good
    public const int YardKeyVar = 400, YardKeyHeld = 1, YardGateOpen = 2;
    // 1: the south gate found shut, its porter's words heard -- the farm's manager is asked about it from then on (FarmRoom.YardKey.cs)
    public const int GateShutVar = 406;
    // How far through the plant he is: 1 to 4 its halls passed, 5 the Nose rung (the halls' own scripts), 6 De La Fontaine met in his office
    public const int PlantVar = 401, PlantHallFour = 4, PlantNose = 5, PlantBossMet = 6;

    // The south gate: the game's own two leaves of blue lattice, object 67 of the island, each standing on its lamp post's foot -- its hinge --
    // in cube (9, 8) of the island built twice its size: the left leaf from x 10,752, the right one from x 16,896, both along z 13,824, the
    // post between them (object 45) at 13,824. Swung open they stand a quarter turned into the yard.
    private const int GateCubeX = 9, GateCubeZ = 8, GateLeafBody = 67, GateLine = 13824, GateLeft = 10752, GateRight = 16896, GateGround = 3200;
    private const int GateSwingMs = 2000;

    // The race file's lines for it (RACEMOD.CPP swing_gate=): the leaves turned by the game itself once the variable says so, so the gate is seen
    // as it stands from every scene round it and in the race, with nobody standing in for it. Null when the built island hasn't the two leaves
    // there.
    internal static string? SouthGateKeys(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, RaceTrackIsland.Knartas.IleFile);
        if (!File.Exists(path)) return null;
        try
        {
            var island = IslandFile.Load(path);
            if (island.CubeAt(GateCubeX, GateCubeZ) is not { } cube) return null;
            bool Leaf(int x, int turn) => cube.Decors.Any(d => (d.Body & 0xFFFF) == GateLeafBody && d.X == x && d.Z == GateLine && (d.Beta & 0xFFF) == turn);
            if (!Leaf(GateLeft, 0) || !Leaf(GateRight, 2048)) return null;
            var file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            string Key(int x, int shut) => $"swing_gate={file} {GateCubeX} {GateCubeZ} {x} {GateLine} {GateLeafBody} 294 2794 90 {shut} 1024 {YardKeyVar} {YardGateOpen} {GateSwingMs}\n";
            return Key(GateLeft, 0) + Key(GateRight, 2048);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { return null; }
    }

    // The gate's scene (that cube's), and its variable that holds the car while the gate opens before him (RACEMOD.CPP car_still=: braking to
    // a stop, the porter's words said to him in it)
    private const int GateScene = 260, GateCarStill = 60, GatePorterSaid = 61, GateCarBrake = 7000;
    internal static string GateCarLine() => $"car_still={GateScene} {GateCarStill} {GateCarBrake}";

    // The holomap's arrow at the hatch by the huts, the way down to the farm (a record the game's demo scenes left empty, as Hints' are)
    internal const int HatchArrow = 222;
    private static readonly string[] HatchArrowLabel =
    {
        "The hatch by the huts", "La trappe près des cabanes", "Die Luke bei den Hütten", "La trampilla junto a las chozas", "La botola vicino alle capanne", "O alçapão ao pé das cabanas",
    };

    // Where things stand in the gate's scene (its cube's units; the yard's ground 3,200, the road's before the gate 3,100). The porter in the
    // nook between the east gatepost and its lamp's foot, his hut behind him against the fence; the lock on the gatepost's face; the
    // refinery's name over the middle post. In the yard, clear of the way from the gate to the refinery's doors and of the machine house's
    // own door on the west side (scene 144's, x 7,360, z 4,672 to 7,744), between two of the race deck's legs: the loading rack, the tanker
    // at it, drums by its ladder, the loader at the tanker's tail toward the gate
    private const int YardGround = 3200, RoadGround = 3100;
    private static readonly (int X, int Z) PorterSpot = (16780, 14560), HutSpot = (18330, 14480), RackSpot = (10250, 2250), DrumsSpot = (12950, 3150), LoaderSpot = (13250, 4550);
    private static readonly (int X, int Z) TankerSpot = (RackSpot.X, RackSpot.Z + YardProps.TankerAhead);
    private const int LockY = YardGround + 120, LockZ = GateLine + 280, NameY = 6836, GateMiddle = 13824;
    // The ground before the gate where the key turns and the porter speaks up; and just inside it, where it opens for whoever is in there
    // without a key (a saved game's). The two never touch.
    private const int GateBefore = 90, GateInside = 91, StaffDoorZone = 92;
    // the film's eye: down the road, a little to its west and between the race deck's legs, the lamps either side of the picture, on the gate, its
    // name over it and the porter in his nook (of nine tries' pictures)
    private const int GateCamera = 51;
    private const uint CheckZone = 4; // (the camera's zone is found for whoever the picture follows only with this flag of his)
    private static readonly int[] GateShot = { 250, 160, 8000 };

    // The gate, its porter, the yard's loader and what they stand by, in the gate's scene
    private static void FrancoGateEdits(IslandBeatsA b, RaceTrackReport report, Func<FrancosLine, int> Say, List<string> log)
    {
        if (b.SceneAt(RefineryGate.X, RefineryGate.Z) != GateScene) { log.Add($"WARNING: the refinery's gate left out: its cube isn't scene {GateScene}'s"); return; }
        var (props, propsLine) = YardProps.Install(b.GameDirectory);
        log.Add(propsLine);
        var ((porterEntity, porterBody), (loaderEntity, loaderBody)) = TrailPeople.Install(b.GameDirectory, log);
        SceneActorModel? Franco(int entity, int body)
        {
            // (a villager's copy, as the watchman is)
            if (entity < 0 || Copy(b.Originals, VillageScene, VillagerTemplate) is not { } a) return null;
            a.Entity = entity; a.Body = body; a.Anim = 0; a.HitForce = 0; a.Flags |= 0x800u;
            return a;
        }
        if (props < 0 || Franco(porterEntity, porterBody) is not { } porter || Franco(loaderEntity, loaderBody) is not { } loader) { log.Add("WARNING: the refinery's gate left out: its people or its props aren't there"); return; }
        const string here = "7 <= chapter()";
        b.Edit(GateScene, $"the refinery's south gate: its porter, its key (variable {YardKeyVar}), the yard's loader, rack and tanker", model =>
        {
            static int Heading(int fromX, int fromZ, int toX, int toZ) => (int)Math.Round(Math.Atan2(toX - fromX, toZ - fromZ) * 2048 / Math.PI) & 4095;
            var adds = new List<Action<SceneScripts>>();
            const string standing = "void comportement_0()\n{\n}\n";
            int Prop(int generic, int x, int y, int z, string life = standing, string? shown = "0 <= chapter()", bool box = true)
            {
                var a = Citadel.CitadelProps.Actor(generic, x, y, z);
                a.Entity = props;
                if (!box) a.Armor = WalkOverArmour;
                var index = model.Actors.Count;
                adds.Add(IslandBeatsA.Add(model, a, life));
                if (shown is not null) WantStandIn(GateScene, a, shown, YardProps.AllBodies.First(p => p.Generic == generic).Name);
                return index;
            }
            Prop(YardProps.Hut, HutSpot.X, RoadGround, HutSpot.Z);
            // (the lock's lamp: red and green are two, each there while its colour is; the red one turns green as the key does)
            var opened = $"{YardGateOpen} <= var_game({YardKeyVar})";
            string Lamp(string goes, string turns) => $@"void comportement_0()
{{
    if ({goes})
    {{
        suicide();
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
{turns}}}
";
            Prop(YardProps.LockShut, GateRight, LockY, LockZ, Lamp(opened, $"    if ({opened})\n    {{\n        body({YardProps.LockOpen});\n    }}\n"), $"{YardGateOpen} > var_game({YardKeyVar})", box: false);
            Prop(YardProps.LockOpen, GateRight, LockY, LockZ + 2, Lamp($"{YardGateOpen} > var_game({YardKeyVar})", ""), opened, box: false);
            Prop(YardProps.NameBoard, GateMiddle, NameY, GateLine, box: false);
            Prop(YardProps.Rack, RackSpot.X, YardGround, RackSpot.Z);
            Prop(YardProps.Tanker, TankerSpot.X, YardGround, TankerSpot.Z);
            Prop(YardProps.TankerCab, TankerSpot.X + 1, YardGround, TankerSpot.Z);
            Prop(YardProps.Drums, DrumsSpot.X, YardGround, DrumsSpot.Z);

            (porter.X, porter.Y, porter.Z, porter.Beta) = (PorterSpot.X, RoadGround + 60, PorterSpot.Z, Heading(PorterSpot.X, PorterSpot.Z, GateMiddle, GateLine + 3300));
            (loader.X, loader.Y, loader.Z, loader.Beta) = (LoaderSpot.X, YardGround, LoaderSpot.Z, Heading(LoaderSpot.X, LoaderSpot.Z, GateMiddle + 1500, GateLine));
            var porterIndex = model.Actors.Count;
            var met = $"{PlantBossMet} <= var_game({PlantVar})";
            adds.Add(IslandBeatsA.Add(model, porter, Talker(here, $@"            if ({met})
            {{
                message({Say(FrancosLine.PorterStaff)});
            }}
            else if ({YardGateOpen} <= var_game({YardKeyVar}))
            {{
                message({Say(FrancosLine.PorterAfter)});
            }}
            else if (0 == var_cube({GatePorterSaid}))
            {{
                set_var_cube({GatePorterSaid}, 1);
                set_var_game({GateShutVar}, 1);
                message({Say(FrancosLine.PorterShut)});
            }}
            else
            {{
                set_var_game({GateShutVar}, 1);
                message({Say(FrancosLine.PorterAgain)});
            }}", FrancoReach)));
            WantStandIn(GateScene, porter, here, "the refinery's porter");
            adds.Add(IslandBeatsA.Add(model, loader, Talker(here, $@"            if ({met})
            {{
                message({Say(FrancosLine.LoaderAfter)});
            }}
            else
            {{
                message({Say(FrancosLine.LoaderShort)});
            }}", FrancoReach)));
            WantStandIn(GateScene, loader, here, "the yard's loader");

            model.Zones.Add(new SceneZoneModel { Type = 2, Num = GateBefore, X0 = 10900, X1 = 16900, Y0 = 2600, Y1 = 5000, Z0 = GateLine + 100, Z1 = 15700, Info = new int[8] });
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = GateInside, X0 = 10900, X1 = 16900, Y0 = 2600, Y1 = 5000, Z0 = 11900, Z1 = GateLine - 80, Info = new int[8] });
            // the film of it: an unseen man on the gate's top, whom the picture follows in his own camera's zone -- he runs it all, so the porter
            // himself is only ever talked to (a person whose own script holds Twinsen can't be spoken to from the car: RACEMOD.CPP CARTALK)
            var director = RaceTrackScenes.InvisibleHelper(GateMiddle, YardGround + 1700, GateLine - 400, DefaultVoice);
            director.Flags = director.Flags & ~0x800u | CheckZone;
            var info = new[] { GateMiddle / 512, (YardGround + 1920) / 256, GateLine / 512, GateShot[0], GateShot[1], 0, GateShot[2], 8 };
            model.Zones.Add(new SceneZoneModel { Type = 1, Num = GateCamera, X0 = director.X - 300, X1 = director.X + 300, Y0 = director.Y - 300, Y1 = director.Y + 300, Z0 = director.Z - 300, Z1 = director.Z + 300, Info = info });
            var film = model.Actors.Count;
            var hold = $@"if ({Driving} == comportement_hero())
        {{
            set_var_cube({GateCarStill}, 1);
        }}
        else
        {{
            set_dir_obj(0, NO_MOVE);
            anim_obj(0, 0);
        }}";
            var release = $@"if (1 == var_cube({GateCarStill}))
        {{
            set_var_cube({GateCarStill}, 0);
        }}
        else
        {{
            set_dir_obj(0, MOVE_MANUAL);
        }}";
            var turned = $@"set_var_game({YardKeyVar}, {YardGateOpen});
        if ({ErrandYardKey} == var_game({ErrandSlot}))
        {{
            set_var_game({ErrandSlot}, 0);
        }}
        clr_holo_pos({FontaineAgainArrow});";
            var addFilm = IslandBeatsA.Add(model, director, $@"void comportement_0()
{{
    if ({here})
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
    if ({YardGateOpen} <= var_game({YardKeyVar}))
    {{
        set_comportement(comportement_5);
    }}
    else if ({GateBefore} == zone_obj(0))
    {{
        if ({YardKeyHeld} == var_game({YardKeyVar}))
        {{
        {hold}
        cinema_mode(1);
        set_camera({GateCamera}, 1);
        cam_follow({film});
        set_track(label_1);
        set_comportement(comportement_2);
        }}
        else if (0 == var_cube({GatePorterSaid}))
        {{
        set_var_cube({GatePorterSaid}, 1);
        {hold}
        set_track(label_5);
        set_comportement(comportement_4);
        }}
    }}
    else if ({GateInside} == zone_obj(0))
    {{
        {turned}
        sample({FrancoTunnels.LiftStart});
        set_comportement(comportement_5);
    }}
}}

void comportement_2()
{{
    if (2 == l_track())
    {{
        message_obj({porterIndex}, {Say(FrancosLine.PorterKey)});
        {turned}
        sample({FrancoTunnels.LiftStart});
        set_track(label_3);
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    if (4 == l_track())
    {{
        set_camera({GateCamera}, 0);
        cam_follow(0);
        cinema_mode(0);
        {release}
        set_comportement(comportement_5);
    }}
}}

void comportement_4()
{{
    if (6 == l_track())
    {{
        set_var_game({GateShutVar}, 1);
        message_obj({porterIndex}, {Say(FrancosLine.PorterShut)});
        {release}
        set_comportement(comportement_1);
    }}
}}

void comportement_5()
{{
}}
");
            return scripts =>
            {
                foreach (var a in adds) a(scripts);
                addFilm(scripts);
                scripts.SetText(film, ScriptKind.Track, $@"label(0);
stop();

label(1);
wait_nb_dizieme(9);

label(2);
stop();

label(3);
wait_nb_dizieme({GateSwingMs / 100});
sample({FrancoTunnels.LiftStop});
wait_nb_dizieme(8);

label(4);
stop();

label(5);
wait_nb_dizieme(6);

label(6);
stop();
");
            };
        });
    }

    // What a saved game with the race open already, from before the gate opened (Q_FUEL 6 on), has of the trail: the gate open and De La
    // Fontaine met -- as each of the island's outside scenes and the tunnels start
    internal static string TrailCaughtUp => $@"    if ({FuelOpen} <= var_game({QFuel}))
    {{
        if ({YardGateOpen} > var_game({YardKeyVar}))
        {{
            set_var_game({YardKeyVar}, {YardGateOpen});
        }}
        if ({PlantBossMet} > var_game({PlantVar}))
        {{
            set_var_game({PlantVar}, {PlantBossMet});
        }}
    }}
";

    // The staff door up on its porch (Hall 4's: scene 143), from outside: it opens once De La Fontaine has said so -- shut, its notice, read
    // with Action before it. Its zone's switch, one of the outside scene's, and one of the tunnels', whose upper door is the same door.
    internal const int StaffDoorSwitch = 34;

    // Once the scenes are saved: the yard key and the hatch's arrow
    private static List<string> FrancoTrailInstall(string gameDirectory, (int X, int Y, int Z)? kurtzDoor)
    {
        var log = YardKeyInstall(gameDirectory);
        if (RaceTrackIsland.Knartas.LiftShafts is { Length: >= 2 } shafts && kurtzDoor is { } d)
        {
            // (the huts' two hatches: the one nearer Mr. Kurtz's door, where he and the nurse send him from)
            var near = shafts.Take(2).OrderBy(s => (s.X * 512 - d.X) * (s.X * 512 - d.X) + (s.Z * 512 - d.Z) * (s.Z * 512 - d.Z)).First();
            log.AddRange(NewArrows(gameDirectory, new[] { (HatchArrow, (int)Math.Round(near.X * 512), (int)near.Rim, (int)Math.Round(near.Z * 512)) }, FontaineArrow, HatchArrowLabel, "the hatch's arrow, the way down to the farm"));
        }
        else log.Add("WARNING: the hatch's arrow left out");
        return log;
    }
}
