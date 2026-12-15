using System.IO;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.FrancoFarm;

// The barley field (Level.Field, scene FieldScene) and its ten clockwork hens (the user, 2026-12-14: "I also want to enhance the farm area
// to include a mini-game featuring the mechanical chickens that we already have but aren't being used ... we could model an extra farm
// scene of a field of crops and Twinsen has to destroy all of the mechanical chickens, perhaps 10 in order to further the story line, and
// to prevent the mechanical chickens destroying the crops. When he shoots a chicken it should explode and scatter a mixture of cogs and
// other mechanical parts in the air"). A cavern the grow floor's size beside it:
//   - the way in: the grow floor's main aisle runs east to a gate in its rim (GateCellZ: a gap of two cells, boards across it, a farm gate
//     standing open -- low, nothing tall in a door on the camera's side); through it he comes out of the doorway in the field's west wall
//     (FieldDoorCellZ) walking east, and back west through that doorway he is in at the gate walking west;
//   - the yard inside the doorway (x 6-13): concrete, the gardener's sacks, bales and barrow, the hens' shed against the north wall with
//     its door hanging open (somebody let them out);
//   - the barley: FieldRows rows along x (each FieldRowDeep cells deep, an aisle of FieldAisle cells between), each row FieldPatches
//     patches of FieldPatchCells cells -- every patch an actor of three bodies (FarmProps.Field.cs: standing, pecked over, bare) the
//     engine swaps as the hens eat; he walks round the rows, down the aisles, and throws over them;
//   - the lamps: the farm's lamp posts at the rows' ends and down the aisles' middles, their pools on the straw (a lamp hung from the
//     roof stands, on this camera, over a row four cells off: a post says where it is);
//   - the hens (FarmAnimals.Hen.cs, on the mechanic owl's bones), ten, the engine's to move (RACEHENS.CPP, from HENFIELD.TXT): each
//     walks the aisles to a patch with barley left and pecks it a stage barer. They never go for Twinsen. Hit by anything, a hen bursts
//     into its parts (FarmAnimals.HenParts.cs). All ten: Q_HENS 2. The field bare first: the gardener sows it again and the round
//     starts over. He leaves mid-round: the round starts over when he is back;
//   - the field's gardener by the yard (a Franco in his oilskin, entity FieldGardenerEntity): tells Twinsen the gist if nobody has (Q_HENS
//     0 -> 1), lends him the farm's ball if he has none of his own (the engine's: its variable LentVar), says his line when the field is
//     bare and when the tenth hen is down.
internal static partial class FarmRoom
{
    // the quest (the story's Q_HENS: 0 nobody has asked, 1 asked, 2 all ten down, 3 thanked) and the farm's ball lent (1 while lent)
    public const int HensVar = 359, LentVar = 360;
    // the field's scene variables: the field eaten bare (the engine 1, the gardener's line said 2), the tenth hen down (the engine 1, his
    // line said 2), his word on the way in said (1; 2 once the lent ball's is said too)
    private const int FailCube = 10, WonCube = 11, GreetedCube = 12;
    public const int HenCount = 10;

    // the grow floor's gate in its east rim (two cells from GateCellZ: the main aisle's), the field's doorway in its west wall
    public const int GateCellZ = 20, FieldDoorCellZ = 26;
    public const int GateZ = (GateCellZ + 1) * 512, FieldDoorZ = (FieldDoorCellZ + 1) * 512;

    // the rows: their first cells x and z, FieldRows rows each FieldRowDeep deep and FieldAisle apart, FieldPatches patches of
    // FieldPatchCells cells along each
    public const int FieldX0 = 16, FieldZ0 = 13, FieldRows = 6, FieldRowDeep = 2, FieldAisle = 3, FieldPatches = 8, FieldPatchCells = 4;
    public const int FieldX1 = FieldX0 + FieldPatches * FieldPatchCells - 1;
    private static int RowZ(int row) => FieldZ0 + row * (FieldRowDeep + FieldAisle);
    private static bool InRows(int x, int z) => x >= FieldX0 && x <= FieldX1 && z >= FieldZ0 && (z - FieldZ0) % (FieldRowDeep + FieldAisle) < FieldRowDeep && (z - FieldZ0) / (FieldRowDeep + FieldAisle) < FieldRows;
    // the yard inside the doorway, the shed's plinth on the north wall
    private static readonly Area FieldYard = new(6, 13, 10, 45), ShedPad = new(8, 12, 10, 12);
    public const int ShedX = 10 * 512 + 256, FieldGardenerEntity = 195;
    public static readonly (int X, int Z, int Beta) FieldGardenerSpot = (WestFace + 2700, FieldDoorZ - 1500, 512);

    // ---- the field's ground: the yard's concrete and straw, soil under the barley, gravel down the aisles and headlands
    private static Cell? FieldGround(int x, int z)
    {
        if (ShedPad.Has(x, z)) return new Cell(Ground.Planks, 0, Ground.Concrete);
        if (FieldYard.Has(x, z)) return z >= FieldDoorCellZ - 2 && z <= FieldDoorCellZ + 3 || x >= 12 ? new Cell(Ground.Concrete) : new Cell(Ground.Straw);
        if (InRows(x, z)) return new Cell(Ground.Soil);
        // (the aisles and headlands: gravel, grey under the barley's gold -- on straw the rows were lost)
        return new Cell(Ground.Gravel);
    }

    // the lamp posts (units; their arms reach south): one at each end of every row, two down the middle of each aisle between rows
    private static IEnumerable<(int X, int Z)> FieldLamps()
    {
        for (var row = 0; row < FieldRows; row++)
        {
            var z = RowZ(row) * 512 + FieldRowDeep * 256 - 300;
            yield return (FieldX0 * 512 - 230, z);
            yield return ((FieldX1 + 1) * 512 + 230, z);
            if (row == FieldRows - 1) continue;
            var aisle = (RowZ(row) + FieldRowDeep) * 512 + FieldAisle * 256 - 330;
            for (var k = 0; k < 2; k++)
                yield return (FieldX0 * 512 + (k * 2 + 1) * FieldPatches * FieldPatchCells * 128 + (row % 2 == 0 ? -1024 : 1024), aisle);
        }
    }
    private static IEnumerable<Glow> FieldGlows
    {
        get
        {
            foreach (var (x, z) in FieldLamps()) yield return new Glow(x, z + 620, 2500, 1.7f);
            // the doorway's lanterns, the yard's lamp post, the shed's lamp
            yield return new Glow(WestFace + 400, FieldDoorZ, 1900, 2.2f);
            yield return new Glow(ShedX, NorthFace + 1500, 1600, 1.5f);
        }
    }
    // the gate's lamp on the grow floor
    private static IEnumerable<Glow> FieldGateGlows => new[] { new Glow(EastEdge - 500, GateZ, 1700, 1.8f) };

    // the grow floor's gate: its two halves, each at its post (a body and a box of its own: he walks between them)
    private static IEnumerable<Placement> FieldGatePlacements(Context c)
    {
        yield return new Placement(Kind.Prop, FarmProps.FieldGateNorth, EastEdge, c.Floor, GateZ);
        yield return new Placement(Kind.Prop, FarmProps.FieldGateSouth, EastEdge, c.Floor, GateZ);
        // (and the way between them shut to him till his laser pistol works: FarmRoom.Pistol.cs)
        if (c.Say is { } say) yield return new Placement(Kind.Stop, FarmProps.StopFieldGate, EastEdge, c.Floor, GateZ, Life: GateStopLife(say, c.Point(EastEdge - 2048, c.Floor - 3000, GateZ)));
    }

    // a patch's middle (units)
    private static (int X, int Z) PatchMid(int row, int k) =>
        ((FieldX0 + k * FieldPatchCells) * 512 + FieldPatchCells * 256, RowZ(row) * 512 + FieldRowDeep * 256);

    // where the round starts the hens: down the aisles, away from the doorway (cells x, z; the looks in turn)
    private static readonly (int X, int Z)[] HenStarts =
    {
        (22, 11), (40, 11), (30, 16), (46, 16), (20, 21), (36, 21), (44, 26), (26, 31), (38, 36), (24, 41),
    };

    private static IEnumerable<Placement> FieldPlacements(Context c)
    {
        var y = c.Floor;
        // ---- the doorway in the west wall (drawn as the wall is), its posts' stops
        yield return new Placement(Kind.Backdrop, FarmProps.FieldDoor, WestFace, y, FieldDoorZ);
        yield return new Placement(Kind.Backdrop, FarmProps.FieldDoorLeaves, WestFace, y, FieldDoorZ);
        yield return new Placement(Kind.Stop, FarmProps.StopFieldDoorNorth, WestFace, y, FieldDoorZ);
        yield return new Placement(Kind.Stop, FarmProps.StopFieldDoorSouth, WestFace, y, FieldDoorZ);
        // ---- the barley, standing: a patch an actor (its bodies swapped by the engine as it is eaten)
        for (var row = 0; row < FieldRows; row++)
            for (var k = 0; k < FieldPatches; k++)
            {
                var (px, pz) = PatchMid(row, k);
                yield return new Placement(Kind.Prop, FarmProps.BarleyOf((row + k) % FarmProps.BarleyKinds, 0), px, y, pz, Tag: $"patch{row}_{k}");
            }
        // ---- the lamp posts
        foreach (var (lx, lz) in FieldLamps()) yield return new Placement(Kind.Prop, FarmProps.LampPost, lx, y, lz);
        // ---- the yard: the hens' shed on the north wall, its door open; the gardener's things; a lamp post
        yield return new Placement(Kind.Backdrop, FarmProps.HenShed, ShedX, y, NorthFace);
        yield return new Placement(Kind.Stop, FarmProps.StopHenShed, ShedX, y, NorthFace);
        yield return new Placement(Kind.Prop, FarmProps.FeedSacks, WestFace + 900, y, NorthFace + 4300);
        yield return new Placement(Kind.Prop, FarmProps.HayBales, WestFace + 1500, y, SouthEdge - 2600);
        yield return new Placement(Kind.Prop, FarmProps.Wheelbarrow, WestFace + 3300, y, SouthEdge - 1500, 3400);
        // ---- the hens
        for (var k = 0; k < HenStarts.Length; k++)
            yield return new Placement(Kind.Hen, k % FarmAnimals.HenLooks, HenStarts[k].X * 512 + 256, y, HenStarts[k].Z * 512 + 256, Beta: (k * 1400) & 4095, Tag: $"hen{k}");
    }

    // ---- what the engine's round needs (HENFIELD.TXT): noted as the field's scene is built
    private static List<string>? fieldLines;
    private static void NoteField(List<(int Actor, Placement P)> placed)
    {
        var lines = new List<string>
        {
            // (the room a part stays in; the headlands at the rows' ends)
            $"hen_field={FieldScene} {HensVar} {LentVar} {FailCube} {WonCube} {FloorY} {WestFace + 200} {NorthFace + 200} {EastEdge - 200} {SouthEdge - 200} " +
            $"{FieldX0 * 512 - 700} {(FieldX1 + 1) * 512 + 700}",
            $"hen_anims={FarmAnimals.HenWalk} {FarmAnimals.HenPeck} {FarmAnimals.HenStand}",
            $"hen_sounds={FarmAnimals.HenSample} {FarmAnimals.PeckSample}",
        };
        lines.AddRange(FarmAnimals.HenPartModels.Select(m => $"hen_part={m.Model} {m.Lie}"));
        foreach (var (actor, p) in placed)
        {
            if (p.Kind == Kind.Hen) lines.Add($"hen={actor} {p.X} {p.Z} {p.Generic}");
            if (p.Tag is { } tag && tag.StartsWith("patch"))
            {
                var kind = FarmProps.BarleyKindOf(p.Generic);
                int hx = FieldPatchCells * 256, hz = FieldRowDeep * 256;
                lines.Add($"hen_patch={actor} {p.X - hx} {p.Z - hz} {p.X + hx} {p.Z + hz} {FarmProps.BarleyOf(kind, 0)} {FarmProps.BarleyOf(kind, 1)} {FarmProps.BarleyOf(kind, 2)}");
            }
        }
        fieldLines = lines;
    }
    private static string WriteHenField(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, "HENFIELD.TXT");
        if (fieldLines is null || FarmAnimals.HenPartModels.Count == 0) { if (File.Exists(path)) File.Delete(path); return "The barley field's round left out: no HENFIELD.TXT (its scene or its hens' parts not made)"; }
        File.WriteAllLines(path, fieldLines);
        return $"The barley field's round: HENFIELD.TXT, {fieldLines.Count(l => l.StartsWith("hen="))} hens, {fieldLines.Count(l => l.StartsWith("hen_patch="))} patches of barley, " +
               $"{FarmAnimals.HenPartModels.Count} parts' models; the quest's game variable {HensVar}, the lent ball's {LentVar}";
    }

    // ---- the field's gardener: his words as Twinsen comes in, when the field is bare, when the tenth hen is down, and on Action
    private const int FieldGreetReach = 3200;
    private static int AddFieldGardener(SceneModel model, Dictionary<int, (string Life, string Track)> texts, Func<FarmLine, int> say)
    {
        var a = SceneOps.BlankActor(SceneGame.Lba2, FieldGardenerSpot.X, FloorY, FieldGardenerSpot.Z, FieldGardenerEntity);
        a.Body = 0; a.Anim = 0; a.Beta = FieldGardenerSpot.Beta; a.Flags = 0x0803;
        a.Armor = PeopleArmour; a.LifePoints = -1; a.Move = 0; a.CoulObj = RaceTrackStory.DefaultVoice;
        a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
        texts[SceneOps.AddActor(model, a)] = ($@"void comportement_0()
{{
    if (1 == var_cube({FailCube}))
    {{
        message({say(FarmLine.FieldSown)});
        set_var_cube({FailCube}, 2);
    }}
    if (1 == var_cube({WonCube}))
    {{
        message({say(FarmLine.FieldAllTen)});
        set_var_cube({WonCube}, 2);
    }}
    if (0 == var_cube({GreetedCube}))
    {{
        if (2 > var_game({HensVar}))
        {{
            if ({FieldGreetReach} > distance(0))
            {{
                set_var_cube({GreetedCube}, 1);
                if (0 == var_game({HensVar}))
                {{
                    message({say(FarmLine.FieldGist)});
                    set_var_game({HensVar}, 1);
                }}
                else
                {{
                    message({say(FarmLine.FieldGo)});
                }}
            }}
        }}
    }}
    if (1 == var_cube({GreetedCube}))
    {{
        set_var_cube({GreetedCube}, 2);
        if (1 == var_game({LentVar}))
        {{
            message({say(FarmLine.FieldLend)});
        }}
    }}
    swif (1 == action())
    {{
        if ({TalkReach} > distance(0))
        {{
            if (2 > var_game({HensVar}))
            {{
                message({say(FarmLine.FieldTalkRound)});
            }}
            else
            {{
                message({say(FarmLine.FieldTalkAfter)});
            }}
        }}
    }}
}}
", Stop);
        return 1;
    }
}
