using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Citadel;

namespace LBAAssembler.Terrain;

// The refinery's grille across its tunnel, and its staff door at the end of the stub (the plan approved 2026-12-28, for the user's "a key to
// access the refinery area that's fenced off", 2026-12-27: what the yard's gate keeps in above ground is kept in below). The grille stands at
// the refinery tunnel's foot, south of both its lifts and both its doors:
//   - shut, its board says whose key it takes; with the yard's key in Twinsen's hand, or once the yard's gate is open, its two leaves swing
//     away from him into the tunnel as he comes up to it, and it stands open from the start on every visit after the gate is;
//   - from the refinery's side it always opens, key or no key: nobody is ever shut in (a saved game's Twinsen, who was in there before).
// The staff door (Hall 4's, scene 143) opens from the tunnels once De La Fontaine has said so, as the same door does up on its porch
// (RaceTrackStory.FrancoTrail); shut, its notice says so, as he comes to it and with Action.
internal static partial class FrancoTunnels
{
    // the texts of the two: the grille's sign, the staff door's notice (null: the tunnels rebuilt on their own, with neither)
    public sealed record Notices(int Grille, int StaffDoor);

    // the grille's line (north of the long tunnel's mouth: its leaves, swung in, end before the cart at the railway's buffer stop), how fast
    // its leaves turn, the scene's variable that says it is open, the ground before it, inside it, and before the staff door
    private const int GrilleZ = 14700, GrilleTurn = 520, GrilleOpen = 45, GrilleBefore = 78, GrilleInside = 79, StaffGround = 80;
    // the staff door's own switch (the lifts' are 30 to 33)
    private const int StaffSwitch = 40;
    private const int Passage0 = RefineryX - 1024, Passage1 = RefineryX + 1024;

    private static string PlaceGrille(SceneModel model, Dictionary<int, (string Life, string Track)> texts, int entity, Notices notices)
    {
        SceneActorModel Piece(int generic, int x, bool through)
        {
            var a = CitadelProps.Actor(generic, x, FloorY, GrilleZ);
            a.Entity = entity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            if (through) a.Armor = RaceTrackStory.WalkOverArmour;
            return a;
        }
        int gateVar = RaceTrackStory.YardKeyVar, gateOpen = RaceTrackStory.YardGateOpen, keyHeld = RaceTrackStory.YardKeyHeld;
        // (its variable: 1 as its leaves start to swing, 2 once they stand open)
        // its frame: the lamp green once it opens
        texts[SceneOps.AddActor(model, Piece(TunnelProps.GrilleFrameShut, RefineryX, true))] = ($@"void comportement_0()
{{
    if (1 <= var_cube({GrilleOpen}))
    {{
        body({TunnelProps.GrilleFrameOpen});
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
}}
", Idle);
        // the stop across the way, gone once they stand open
        var stop = Piece(TunnelProps.StopGrille, RefineryX, false);
        stop.Flags |= RaceTrackScenes.InvisibleFlag;
        texts[SceneOps.AddActor(model, stop)] = ($@"void comportement_0()
{{
    if (2 == var_cube({GrilleOpen}))
    {{
        suicide();
    }}
}}
", Idle);
        // its leaves, hinged at the frame's posts, each swung a quarter turn north (the west one runs along +x, the east one along -x); the
        // west one runs it all
        SceneActorModel Leaf(int generic, int x)
        {
            var a = Piece(generic, x, true);
            a.Move = 3; a.SRot = GrilleTurn;
            return a;
        }
        string Swing(int open) => $"label(0);\nstop();\n\nlabel(1);\nangle({open});\nsample({LiftStop});\n\nlabel(2);\nstop();\n\nlabel(3);\nbeta({open});\n\nlabel(4);\nstop();\n";
        var east = SceneOps.AddActor(model, Leaf(TunnelProps.GrilleEast, RefineryX + (int)TunnelProps.GrilleHinge));
        texts[east] = (Still(), Swing(3072));
        var west = SceneOps.AddActor(model, Leaf(TunnelProps.GrilleWest, RefineryX - (int)TunnelProps.GrilleHinge));
        texts[west] = ($@"void comportement_0()
{{
    if ({gateOpen} <= var_game({gateVar}))
    {{
        set_var_cube({GrilleOpen}, 2);
        set_track(label_3);
        set_track_obj({east}, label_3);
        set_comportement(comportement_3);
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if ({GrilleInside} == zone_obj(0) || ({GrilleBefore} == zone_obj(0) && {keyHeld} <= var_game({gateVar})))
    {{
        set_var_cube({GrilleOpen}, 1);
        sample({LiftStart});
        set_track(label_1);
        set_track_obj({east}, label_1);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (2 == l_track())
    {{
        set_var_cube({GrilleOpen}, 2);
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
}}
", Swing(1024));
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = GrilleBefore, X0 = Passage0, X1 = Passage1, Y0 = FloorY - 100, Y1 = FloorY + 1500, Z0 = GrilleZ, Z1 = GrilleZ + 700, Info = new int[8] });
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = GrilleInside, X0 = Passage0, X1 = Passage1, Y0 = FloorY - 100, Y1 = FloorY + 1500, Z0 = GrilleZ - 900, Z1 = GrilleZ - 1, Info = new int[8] });
        // (its sign: read facing north, towards it)
        model.Zones.Add(new SceneZoneModel { Type = 5, Num = notices.Grille, X0 = Passage0, X1 = Passage1, Y0 = FloorY - 100, Y1 = FloorY + 1500, Z0 = GrilleZ, Z1 = GrilleZ + 650, Info = new[] { 12, 0, 1, 0, 0, 0, 0, 1 } });

        // the staff door: its zone's switch, and its notice from the door itself
        var door = Doors.First(d => d.Interior == 143);
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = StaffGround, X0 = door.X0 - 700, X1 = door.X1, Y0 = FloorY - 100, Y1 = FloorY + 1500, Z0 = door.Z0, Z1 = door.Z1, Info = new int[8] });
        texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(door.X1, FloorY + 700, RefineryStubZ))] = ($@"void comportement_0()
{{
    if ({RaceTrackStory.PlantBossMet} <= var_game({RaceTrackStory.PlantVar}))
    {{
        set_change_cube({StaffSwitch}, 1);
        set_comportement(comportement_3);
    }}
    else if ({StaffGround} == zone_obj(0))
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        set_comportement(comportement_2);
    }}
}}

void comportement_1()
{{
    if ({StaffGround} != zone_obj(0))
    {{
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if ({StaffGround} == zone_obj(0))
    {{
        message({notices.StaffDoor});
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    swif (1 == action())
    {{
        if ({StaffGround} == zone_obj(0))
        {{
            message({notices.StaffDoor});
        }}
    }}
}}

void comportement_3()
{{
}}
", Idle);
        return $"The Francos' tunnels: the refinery's grille across its tunnel at z {GrilleZ}, open with the yard's key (variable {gateVar}), its sign text {notices.Grille}; the staff door on switch {StaffSwitch} once De La Fontaine has been met (variable {RaceTrackStory.PlantVar}), its notice text {notices.StaffDoor}";
    }
}
