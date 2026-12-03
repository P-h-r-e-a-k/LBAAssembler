using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain.Citadel;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// clubpreview <game folder> <out folder> <scale> <generic>[:beta,beta...][@x0,z0,x1,z1] ...: Stella Entities' bodies (the club's remodel,
// 2026-12-03 -- E:/dump/TEMP/dec03/club/CLUB_REMODEL_SPEC.md) drawn as HotelPreview draws the hotel's: the game's iso camera, lit the
// engine's way, at `scale` pixels a unit, turned by the betas given (all four when none), only the polygons whose middle is inside the
// x/z box when one is given (a close look at a part of the hall's big pieces), into <out>/<generic>[_<n>].png with the game's palette.
internal static class ClubPreview
{
    public static readonly Dictionary<int, (string Name, Func<byte[], Body> Build)> Bodies = new()
    {
        [CitadelProps.ClubWall] = ("the wall", CitadelProps.BuildClubWall),
        [CitadelProps.ClubCurb] = ("the curb", CitadelProps.BuildClubCurb),
        [CitadelProps.ClubStage] = ("the stage", CitadelProps.BuildClubStage),
        [CitadelProps.ClubColumn] = ("the reactor column", CitadelProps.BuildClubColumn),
        [CitadelProps.ClubPole] = ("a pole", CitadelProps.BuildClubPole),
        [CitadelProps.ClubCounter] = ("the bar, first", h => CitadelProps.BuildClubCounter(h, CitadelProps.CounterAt[0].Angle)),
        [CitadelProps.ClubCounter2] = ("the bar, middle", h => CitadelProps.BuildClubCounter(h, CitadelProps.CounterAt[1].Angle)),
        [CitadelProps.ClubCounter3] = ("the bar, last", h => CitadelProps.BuildClubCounter(h, CitadelProps.CounterAt[2].Angle)),
        [CitadelProps.ClubShelf] = ("the bottles", CitadelProps.BuildClubShelf),
        [CitadelProps.ClubTable] = ("a table", CitadelProps.BuildClubTable),
        [CitadelProps.ClubBarStool] = ("a bar stool", CitadelProps.BuildClubBarStool),
        [CitadelProps.ClubFront] = ("the name and doors", CitadelProps.BuildClubFront),
        [CitadelProps.ClubBoard] = ("the name's board", CitadelProps.BuildClubBoard),
        [CitadelProps.ClubSteps] = ("the steps", CitadelProps.BuildClubSteps),
        [CitadelProps.ClubBooth] = ("a booth", CitadelProps.BuildClubBooth),
        [CitadelProps.ChangeMachine] = ("the change machine", CitadelProps.BuildChangeMachine),
        [CitadelProps.ClubStar] = ("a star", CitadelProps.BuildClubStar),
        [CitadelProps.ClubRail] = ("the stage rail", CitadelProps.BuildClubRail),
        [CitadelProps.WingDoorway] = ("the back rooms' doorway", CitadelProps.BuildWingDoorway),
        // (the remodel's own entity's bodies, numbered here past the props' 255)
        [1000 + CitadelProps.ClubLamps] = ("the wall lamps", CitadelProps.BuildClubLamps),
        [1000 + CitadelProps.ClubDoors] = ("the doorways and the office door", CitadelProps.BuildClubDoors),
        [1000 + CitadelProps.ClubBottles] = ("the bottles", CitadelProps.BuildClubBottles),
        [CitadelProps.BoothBody0] = ("a booth of the hall", CitadelProps.BuildClubBooth),
        [CitadelProps.BoothDrape] = ("a booth's curtain", CitadelProps.BuildBoothDrape),
        [CitadelProps.TissueBin] = ("a bin", CitadelProps.BuildTissueBin),
        [CitadelProps.DressingTable] = ("the dressing table", CitadelProps.BuildDressingTable),
        [CitadelProps.CostumeRail] = ("the costume rail", CitadelProps.BuildCostumeRail),
        [CitadelProps.FoldingScreen] = ("the folding screen", CitadelProps.BuildFoldingScreen),
        [CitadelProps.Lockers] = ("the lockers", CitadelProps.BuildLockers),
        [CitadelProps.OfficeDesk] = ("the office's desk", CitadelProps.BuildOfficeDesk),
        [CitadelProps.MoonBed] = ("the office's bed", CitadelProps.BuildMoonBed),
    };

    public static int Run(string[] args)
    {
        var header = Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var raw = HqrArchive.Open(Path.Combine(args[1], "RESS.HQR")).Read(0);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[2]);
        var scale = float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
        var n = 0;
        foreach (var spec in args.Skip(4))
        {
            var at = spec.Split('@');
            var head = at[0].Split(':');
            var generic = int.Parse(head[0]);
            if (!Bodies.TryGetValue(generic, out var b)) { Console.WriteLine($"{generic}: not one of the club's bodies"); continue; }
            int[]? betas = head.Length > 1 ? head[1].Split(',').Select(int.Parse).ToArray() : null;
            Func<Vector3, bool>? keep = null;
            if (at.Length > 1)
            {
                var r = at[1].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                keep = v => v.X >= r[0] && v.Z >= r[1] && v.X <= r[2] && v.Z <= r[3];
            }
            Body body;
            try { body = b.Build(header); }
            catch (Exception ex) { Console.WriteLine($"{generic} {b.Name}: {ex.Message}"); continue; }
            var path = Path.Combine(args[2], at.Length > 1 || head.Length > 1 ? $"{generic}_{++n}.png" : $"{generic}.png");
            HotelPreview.Draw(body, palette, path, scale, betas, keep);
            Console.WriteLine($"{generic} {b.Name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Spheres.Count} spheres -> {path}");
        }
        return 0;
    }
}
