using System;
using System.Collections.Generic;
using System.Linq;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.DottieCave;

namespace LBAAssembler.Terrain;

// The islet across from the Hacienda (scene 73), the coffee flask hunt's stops 13 and 15 (the user, 2026-12-20, plan v3: "Islet (73) -- the
// rock fall over the cave mouth -- Action on the rubble: a note wedged in it"; "a NEW red-painted wedge in the rock fall -- Action: the rocks
// roll aside, the cave opens"; 2026-12-21: "Let's start please"). The cave in its south cliff (the islet's door into scene 183, Dottie's
// valve grotto: DottieCaves) was shut by a rock fall since 12-15, nothing of the story's in it; now:
//   - the rock fall: two big boulders and one on top across the mouth, rubble round them, and low on its left (its east side, to whoever
//     faces it from the water) Dottie's red-painted wedge, its rope loop out;
//   - Action before the rubble with note 13 (HuntNotes 13): note 14 found in it -- Twinsen's lead-in, 382 to 14, the note shown (the
//     engine's: NoteGiven); before the rock fall otherwise, while it stands: it's sealed tight;
//   - Action before the wedge: with note 15 (the skeleton miner's: pull it and stand well back) Twinsen pulls it -- it pops out, the rock
//     fall comes down (the rumble), the boulders roll aside to either side of the mouth and into the water, and the mouth stands open
//     (DottieCave 1) -- on every visit after, the rocks where they rolled; before note 15, only a look at it;
//   - the mouth's door into the grotto: off (its switch, IsletSwitch) until the rock fall is down -- the game had it on only for a
//     proto-pack -- and the boulders' boxes over it while they stand there, so nobody reaches it on foot or in the hovercraft;
//   - the landing before the mouth (IsletLanding, the island's ground): the channel's end, where the cliffs close in on it, a small beach
//     of the islet's own sand -- the hovercraft is left on it and Twinsen walks up to the rocks (no walk from the islet's top reaches it).
//     (wading water until 2026-12-28, which looked like the open sea it lay in: the user, "Twinsen doesn't seem to be able to access the
//     rubble in the cave mouth to trigger the note as there's water there, and accessing it on the hydroglider seems to have no effect" --
//     its nose met the rocks with the ground under its middle still too low for the engine to let him out, so Action did nothing at all)
internal static partial class RaceTrackStory
{
    private const int HaciendaIslet = DottieCaves.Islet, IsletCave = DottieCaves.Grotto;
    // the islet's cube; the landing's cells (the cube's own), a row each from LandingZ0 on: its first and last cell along x, the first
    // LandingCut rows' two only half sand (cut corner to corner, the shore a slant and no stairs); and its rise over the sea at each row's
    // start (and the last one's end) -- 40 and more is ground the hovercraft lets Twinsen out on (RACEMOD.CPP HoverOverWater), and its middle
    // is at row 34.7 when its nose is at the rocks. `SandCell`: the beach along the channel's east side, whose sand this is (its colour, no
    // texture), and the light on it by rows (the sea's own ground is dark; that beach's is 9 to 12)
    private const int IsletCubeX = 10, IsletCubeZ = 11, LandingZ0 = 32, LandingCut = 3;
    private static readonly (int X, int Z) SandCell = (43, 27);
    private static readonly (int X0, int X1)[] LandingRows = { (41, 44), (40, 45), (39, 46), (38, 46), (40, 45), (41, 44) };
    private static readonly short[] LandingRise = { 45, 55, 65, 70, 85, 100, 120 };
    private static readonly int[] SandLight = { 12, 11, 11, 10, 10, 9, 8 };

    // The landing before the islet's cave mouth (RaceTrackIsland.Desert's MoreGround): the channel's water cells at its south end sand, a
    // little over the sea; the cliffs' cells as they are
    internal static IslandFile IsletLanding(IslandFile island, List<string> log)
    {
        if (island.CubeAt(IsletCubeX, IsletCubeZ) is not { } cube) { log.Add($"the islet's landing left out: no cube ({IsletCubeX}, {IsletCubeZ})"); return island; }
        const int V = IslandCube.Vertices;
        static bool Water(IslandPolygon p) => p.CodeJeu is 1 or 12 or 15 && (!p.Col || p.CodeJeu == 15);
        var sand = new IslandPolygon(cube.Polygon(SandCell.X, SandCell.Z, 0));
        if (sand.TexFlag != 0 || sand.PolyFlag == 0 || sand.CodeJeu != 0) { log.Add($"the islet's landing left out: cell ({SandCell.X}, {SandCell.Z}) of its cube isn't the beach's sand"); return island; }
        var laid = 0;
        void Rise(int x, int z)
        {
            var r = z - LandingZ0;
            cube.Heights[z * V + x] = Math.Max(cube.Heights[z * V + x], LandingRise[r]);
            if (cube.HasIntensity && cube.Light(x, z) < SandLight[r] + ((x + z) & 1)) cube.SetLight(x, z, SandLight[r] + ((x + z) & 1));
        }
        for (var r = 0; r < LandingRows.Length; r++)
            for (var x = LandingRows[r].X0; x <= LandingRows[r].X1; x++)
            {
                var z = LandingZ0 + r;
                // (a cell's halves: cut from (0, 0) to (1, 1), the first has the corner (0, 1); from (1, 0) to (0, 1), the second has (1, 1) --
                // IslandGround.HalfCorners)
                var first = r < LandingCut && x == LandingRows[r].X0;
                var last = r < LandingCut && x == LandingRows[r].X1;
                if ((first || last) && Water(new IslandPolygon(cube.Polygon(x, z, 0))) && Water(new IslandPolygon(cube.Polygon(x, z, 1))))
                    cube.SetPolygon(x, z, 0, new IslandPolygon(cube.Polygon(x, z, 0)).With(diagonal: first).Raw);
                else first = last = false;
                for (var half = 0; half < 2; half++)
                {
                    var p = new IslandPolygon(cube.Polygon(x, z, half));
                    if (!Water(p) || first && half == 0 || last && half == 1) continue;
                    cube.SetPolygon(x, z, half, p.With(bank: sand.Bank, texFlag: 0, polyFlag: sand.PolyFlag, sampleStep: sand.SampleStep, codeJeu: 0, col: false).Raw);
                    laid++;
                }
                if (!first) Rise(x, z);
                if (!last) Rise(x + 1, z);
                Rise(x, z + 1);
                Rise(x + 1, z + 1);
            }
        log.Add($"the islet's landing before its cave mouth: {laid} half-cells of cube ({IsletCubeX}, {IsletCubeZ}) sand, up to {LandingRise[^1]} over the sea");
        return island;
    }

    public enum IsletLine { RubbleNote, RubbleShut, WedgeLook, WedgePull, WedgeDone, CaveOpen }
    private static readonly string[][] IsletLines =
    {
        new[]
        {
            "A note, tucked in between the rocks! It's Dottie's handwriting.",
            "Une note, coincée entre les rochers ! C'est l'écriture de Dottie.",
            "Ein Zettel, zwischen die Felsen gesteckt! Das ist Dotties Handschrift.",
            "¡Una nota, metida entre las rocas! Es la letra de Dottie.",
            "Un biglietto, infilato tra le rocce! È la calligrafia di Dottie.",
            "Uma nota, entalada entre as rochas! É a letra da Dottie.",
        },
        new[]
        {
            "A rock fall. The cave behind it is sealed tight.",
            "Un éboulement. La grotte derrière est complètement bouchée.",
            "Ein Steinschlag. Die Höhle dahinter ist völlig verschüttet.",
            "Un derrumbe. La cueva de detrás está completamente tapada.",
            "Una frana. La grotta dietro è chiusa del tutto.",
            "Um desmoronamento. A gruta lá atrás está completamente tapada.",
        },
        new[]
        {
            "A wedge, painted red, jammed in under the rocks. It looks like it's holding the whole rock fall up... I'd better not touch it without a good reason.",
            "Une cale peinte en rouge, coincée sous les rochers. On dirait qu'elle retient tout l'éboulement... Mieux vaut ne pas y toucher sans une bonne raison.",
            "Ein rot bemalter Keil, unter die Felsen geklemmt. Sieht aus, als hielte er den ganzen Steinschlag ... Den fasse ich besser nicht ohne guten Grund an.",
            "Una cuña pintada de rojo, encajada bajo las rocas. Parece que sostiene todo el derrumbe... Mejor no tocarla sin una buena razón.",
            "Un cuneo dipinto di rosso, incastrato sotto le rocce. Sembra che regga tutta la frana... Meglio non toccarlo senza un buon motivo.",
            "Uma cunha pintada de vermelho, metida debaixo das rochas. Parece que segura o desmoronamento todo... É melhor não lhe mexer sem uma boa razão.",
        },
        new[]
        {
            "Dottie's red wedge. One good pull... and stand back!",
            "La cale rouge de Dottie. Un bon coup... et je recule !",
            "Dotties roter Keil. Einmal kräftig ziehen ... und zurück!",
            "La cuña roja de Dottie. Un buen tirón... ¡y atrás!",
            "Il cuneo rosso di Dottie. Uno strattone deciso... e indietro!",
            "A cunha vermelha da Dottie. Um bom puxão... e para trás!",
        },
        new[]
        {
            "The wedge is out, and the way into the cave is clear.",
            "La cale est retirée, et l'entrée de la grotte est dégagée.",
            "Der Keil ist raus, und der Weg in die Höhle ist frei.",
            "La cuña está fuera y la entrada de la cueva está despejada.",
            "Il cuneo è fuori, e l'ingresso della grotta è libero.",
            "A cunha saiu, e a entrada da gruta está livre.",
        },
        new[]
        {
            "The rocks have rolled clear. There's a cave in there!",
            "Les rochers ont roulé sur le côté. Il y a une grotte là-dedans !",
            "Die Felsen sind beiseitegerollt. Da drin ist eine Höhle!",
            "Las rocas se han apartado rodando. ¡Ahí dentro hay una cueva!",
            "Le rocce sono rotolate via. Lì dentro c'è una grotta!",
            "As rochas rolaram para o lado. Há ali uma gruta!",
        },
    };

    // ---- the rock fall (the islet's own units): where each boulder lies across the mouth, and the way it rolls aside -- its points, the
    // last where it lies after (on every visit once the wedge is out); `wait` tenths of a second after the pull it starts
    public sealed record IsletRock(int Generic, int X, int Y, int Z, int Beta, int Wait, (int X, int Y, int Z)[] Roll);
    public static readonly IsletRock[] IsletRocks =
    {
        // the two big ones across the mouth's gap (their boxes over the door's zone while they stand), the third on top of them: into the
        // shallows at the side, out of a hydroglider's way in
        new(Citadel.CitadelProps.Boulder, 21400, 60, 19250, 300, 5, new[] { (21250, 200, 19000), (21050, 120, 18750), (20850, 80, 18550), (20650, 40, 18350) }),
        new(Citadel.CitadelProps.Boulder, 22250, 60, 19200, 1900, 6, new[] { (22500, 200, 19050), (22850, 120, 18950), (23200, 80, 18800), (23400, 60, 18700) }),
        new(Citadel.CitadelProps.Boulder2, 21800, 950, 19550, 2900, 3, new[] { (21800, 700, 19250), (21750, 300, 18950), (21600, 120, 18500), (21200, 40, 17950), (20750, -60, 17450) }),
        // rubble before them: the one in the middle rolls off; the others, out of the way, stay
        new(Citadel.CitadelProps.SmallBoulder, 21750, 100, 18750, 1700, 2, new[] { (21500, 90, 18500), (21200, 60, 18250), (20850, 40, 18100) }),
        new(Citadel.CitadelProps.SmallBoulder, 20950, 60, 18950, 400, 0, Array.Empty<(int, int, int)>()),
        new(Citadel.CitadelProps.SmallBoulder, 22750, 80, 19250, 2400, 0, Array.Empty<(int, int, int)>()),
        new(Citadel.CitadelProps.SmallBoulder, 20800, 40, 19350, 1100, 0, Array.Empty<(int, int, int)>()),
    };
    // the wedge: low on the rock fall's left (east), its point in under the east boulder, its butt and rope out north; pulled, it pops out
    // and lies askew
    public static readonly (int X, int Y, int Z, int Beta) IsletWedge = (22550, 110, 18700, 0), IsletWedgeOut = (22620, 100, 18520, 420);
    private const int WedgeReach = 900, RubbleReach = 1800, RockRollSpeed = 1700, RockSpin = 380;
    // From the hired hydroglider, Talk/Search (W, End) as from the car (the user, 2026-12-29: "can we check if this also works when he's in the
    // hydroglider to trigger Dottie's steps at 13, 15 - the note and the wedge in the rocks by the cave"): the engine stops it that near the
    // mouth and the key is the islet's Action (RACEMOD.CPP hover_talk=). Its nose at the rocks he sits about 950 from the wedge and 1,450
    // from the boulders. The wedge pulled, it draws back up the channel out of the way of the rocks, held till they lie (car_still=)
    private const int AfloatWedge = 2400, AfloatLook = 1300, AfloatRubble = 2700, AfloatReach = 2700;
    private static readonly (int X, int Z) IsletMouth = (21700, 18850), AfloatBack = (22100, 15800);
    internal static string IsletAfloatLines => $"car_still={HaciendaIslet} {IsletBusy} 0 {AfloatBack.X} {AfloatBack.Z}\nhover_talk={HaciendaIslet} {IsletMouth.X} {IsletMouth.Z} {AfloatReach}\n";
    // the shot over the landing (a camera zone, the scene's 1-3 the Hacienda's cut scene's): its cells x 40-45, z 34-37; its
    // target the mouth (cells, layers: x 42, y 2, z 37), looking south (beta 2048) from 37 degrees up (alpha 420), 7,000 off; 9 on and forced
    private const int IsletCamera = 4;
    private static readonly (int X0, int X1, int Z0, int Z1) IsletShotBox = (40 * 512, 46 * 512 - 1, 34 * 512, 38 * 512 - 1);
    private static readonly int[] IsletShot = { 42, 2, 37, 420, 2048, 0, 7000, 9 };
    // (a scene variable of the islet's: the rock fall coming down, no Action meanwhile -- the game's own script has 0 and 1)
    private const int IsletBusy = 21;

    private static void DottieIslet(IslandBeatsA b)
    {
        if (!b.Store.SceneExists(HaciendaIslet)) return;
        var first = GroupB.AddLines(b.GameDirectory, DesertTexts, IsletLines, b.Log, "Dottie's islet's");
        int Say(IsletLine l) => first + (int)l;
        var entity = DottieCaveProps.Entity(b.GameDirectory);
        var sounds = DottieCaveSounds.Install(b.GameDirectory);
        b.Edit(HaciendaIslet, $"the islet's rock fall and Dottie's red wedge (the coffee flask hunt's notes 14 and 15; DottieCave {DottieCave})", model =>
        {
            var door = model.Zones.FirstOrDefault(z => z.Type == 0 && z.Num == IsletCave);
            if (door is null) throw new NotTheGames($"no door into scene {IsletCave}");
            if (entity < 0) throw new NotTheGames("no entity for Dottie's wedge");
            // (the mouth's door: the rocks' gap, a little way in under the arch; into the grotto's causeway, off till the rocks are down)
            (door.X0, door.X1, door.Z0, door.Z1, door.Y0, door.Y1) = (DottieCaves.IsletDoorX0, DottieCaves.IsletDoorX1, DottieCaves.IsletDoorZ0, DottieCaves.IsletDoorZ1, -1000, 1500);
            door.Info = DottieCaves.IsletDoorInfo;
            foreach (var side in DottieCaves.IsletSides)
                model.Zones.Add(new SceneZoneModel
                {
                    Type = 0, Num = IsletCave, X0 = side.X0, X1 = side.X1, Y0 = door.Y0, Y1 = door.Y1, Z0 = DottieCaves.IsletSideZ0, Z1 = DottieCaves.IsletDoorZ1,
                    Info = new[] { side.X, door.Info[1], door.Info[2], door.Info[3], door.Info[4], 0, 0, 0 },
                });
            // (the shot over the landing: the island's camera looks north up the channel from over the islet, the mouth in the cliff under
            // its near edge -- Twinsen on his way to it walked out of the picture and the rock fall was never seen. Here a camera zone, on and
            // forced, looks south down the channel at the mouth from over the water)
            if (model.Zones.Any(z => z.Type == 1 && z.Num == IsletCamera)) throw new NotTheGames($"a camera zone {IsletCamera} there already");
            model.Zones.Add(new SceneZoneModel { Type = 1, Num = IsletCamera, X0 = IsletShotBox.X0, X1 = IsletShotBox.X1, Y0 = -1500, Y1 = 3000, Z0 = IsletShotBox.Z0, Z1 = IsletShotBox.Z1, Info = IsletShot.ToArray() });
            int Point(int x, int y, int z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, y, z));
            var adds = new List<Action<SceneScripts>>();
            var rocks = new List<int>();
            foreach (var r in IsletRocks)
            {
                var a = Citadel.CitadelProps.Actor(r.Generic, r.X, r.Y, r.Z, r.Beta);
                var index = model.Actors.Count;
                if (r.Roll.Length == 0) { adds.Add(IslandBeatsA.Add(model, a, "void comportement_0()\n{\n}\n")); rocks.Add(index); continue; }
                // (a carrier: the track's goto_point_3d glides only a carrier's body, or a sprite -- a plain prop stays where it is)
                a.Move = 3; a.Flags |= RaceTrackScenes.CarrierFlag;
                var points = r.Roll.Select(p => Point(p.X, p.Y, p.Z)).ToArray();
                var endBeta = (r.Beta + RockSpin * points.Length) & 4095;
                var add = IslandBeatsA.Add(model, a, $"void comportement_0()\n{{\n    if ({CaveOpen} <= var_game({DottieCave}))\n    {{\n        pos_point({points[^1]});\n        beta({endBeta});\n    }}\n    set_comportement(comportement_1);\n}}\n\nvoid comportement_1()\n{{\n}}\n");
                var roll = string.Concat(points.Select((p, k) => $"goto_point_3d({p});\nbeta({(r.Beta + RockSpin * (k + 1)) & 4095});\n"));
                var track = $"label(0);\nstop();\nlabel(1);\n{(r.Wait > 0 ? $"wait_nb_dizieme({r.Wait});\n" : "")}speed({RockRollSpeed});\n{roll}label(2);\nstop();\n";
                adds.Add(scripts => { add(scripts); scripts.SetText(index, ScriptKind.Track, track); });
                rocks.Add(index);
            }
            // (the wedge: pulled, it pops out and lies askew)
            var w = Citadel.CitadelProps.Actor(DottieCaveProps.Wedge, IsletWedge.X, IsletWedge.Y, IsletWedge.Z, IsletWedge.Beta);
            w.Entity = entity; w.Move = 3; w.Flags |= RaceTrackScenes.CarrierFlag;
            var wedge = model.Actors.Count;
            var wedgeOut = Point(IsletWedgeOut.X, IsletWedgeOut.Y, IsletWedgeOut.Z);
            var addWedge = IslandBeatsA.Add(model, w, $"void comportement_0()\n{{\n    if ({CaveOpen} <= var_game({DottieCave}))\n    {{\n        pos_point({wedgeOut});\n        beta({IsletWedgeOut.Beta});\n    }}\n    set_comportement(comportement_1);\n}}\n\nvoid comportement_1()\n{{\n}}\n");
            adds.Add(scripts => { addWedge(scripts); scripts.SetText(wedge, ScriptKind.Track, $"label(0);\nstop();\nlabel(1);\nspeed(900);\ngoto_point_3d({wedgeOut});\nbeta({IsletWedgeOut.Beta});\nlabel(2);\nstop();\n"); });
            // (the last to stop rolling -- its wait and its way at its speed: the hero waits for it before he speaks)
            static double Rolled(IsletRock r) => r.Wait / 10.0 + r.Roll.Select((q, k) => (q, from: k == 0 ? (r.X, r.Y, r.Z) : r.Roll[k - 1]))
                .Sum(s => Math.Sqrt(Math.Pow(s.q.X - s.from.Item1, 2) + Math.Pow(s.q.Y - s.from.Item2, 2) + Math.Pow(s.q.Z - s.from.Item3, 2))) / RockRollSpeed;
            var longest = IsletRocks.Select((r, k) => (r, k)).Where(t => t.r.Roll.Length > 0).MaxBy(t => Rolled(t.r)).k;
            var last = rocks[longest];
            var rolling = rocks.Where((_, k) => IsletRocks[k].Roll.Length > 0).ToArray();
            var big = rocks.Take(3).ToArray();

            // (what Action before the wedge does)
            string Wedge() => $@"                if ({CaveOpen} <= var_game({DottieCave}))
                {{
                    message({Say(IsletLine.WedgeDone)});
                }}
                else if (15 <= var_game({HuntNotes}))
                {{
                    message({Say(IsletLine.WedgePull)});
                    set_var_game({DottieCave}, {CaveOpen});
                    set_var_cube({IsletBusy}, 1);
                    set_track_obj({wedge}, label_1);
{string.Concat(rolling.Select(r => $"                    set_track_obj({r}, label_1);\n"))}{(sounds.Rumble >= 0 ? $"                    sample({sounds.Rumble});\n" : "")}                    set_comportement(comportement_9);
                }}
                else
                {{
                    message({Say(IsletLine.WedgeLook)});
                }}
";
            string RubbleNear(int reach) => string.Join(" || ", big.Select(r => $"{reach} > distance({r})"));
            var action = $@"        if ({Driving} == comportement_hero() && 0 == var_cube({IsletBusy}))
        {{
            // (from the hydroglider: the note first, then the wedge from as far as its nose lets him, else the rocks)
            if (12 <= var_game({HuntNotes}) && 13 >= var_game({HuntNotes}) && ({RubbleNear(AfloatRubble)}))
            {{
{Rubble()}            }}
            else if ((15 <= var_game({HuntNotes}) && {AfloatWedge} > distance({wedge})) || {AfloatLook} > distance({wedge}))
            {{
{Wedge()}            }}
            else if ({RubbleNear(AfloatRubble)})
            {{
{Rubble()}            }}
        }}
        if ({Driving} != comportement_hero() && 0 == var_cube({IsletBusy}))
        {{
            if (12 <= var_game({HuntNotes}) && 13 >= var_game({HuntNotes}) && ({RubbleNear(RubbleReach)}))
            {{
{Rubble()}            }}
            else if ({WedgeReach} > distance_message({wedge}))
            {{
{Wedge()}            }}
            else if ({RubbleReach} > distance({big[0]}))
            {{
{Rubble()}            }}
            else if ({RubbleReach} > distance({big[1]}))
            {{
{Rubble()}            }}
            else if ({RubbleReach} > distance({big[2]}))
            {{
{Rubble()}            }}
        }}
";
            // (with note 12 as with 13: the postcard shows this rock, and whoever comes straight here has found it)
            string Rubble() => $@"                if (12 <= var_game({HuntNotes}) && 13 >= var_game({HuntNotes}))
                {{
                    message({Say(IsletLine.RubbleNote)});
                    {NoteGiven(14)}
                }}
                else if ({CaveShut} == var_game({DottieCave}))
                {{
                    message({Say(IsletLine.RubbleShut)});
                }}
";
            adds.Add(scripts =>
            {
                var hero = scripts.GetText(0, ScriptKind.Life);
                // (the mouth's door on once the rocks are down: the game's had it on for the proto-pack alone)
                hero = Loose(hero, "if (4 == comportement_hero())\n    {\n        set_change_cube(1, 1);\n    }", $"if ({CaveOpen} <= var_game({DottieCave}))\n    {{\n        set_change_cube({DottieCaves.IsletSwitch}, 1);\n    }}");
                hero = Loose(hero, "swif (1 == action())\n    {\n", "swif (1 == action())\n    {\n" + action);
                hero = hero.TrimEnd() + $"\n\nvoid comportement_9()\n{{\n    if (2 == l_track_obj({last}))\n    {{\n        message({Say(IsletLine.CaveOpen)});\n        set_var_cube({IsletBusy}, 0);\n        set_comportement(comportement_1);\n    }}\n}}\n";
                scripts.SetText(0, ScriptKind.Life, hero);
            });
            return scripts => { foreach (var add in adds) add(scripts); };
        });
    }
}
