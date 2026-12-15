using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Rosa's tail (the weather wizard's cow, Citadel's pasture: entity 119, its body BODY.HQR 177). The game draws it as line primitives --
// five bones of one point each, from her rump to the tuft -- a stroke of one pixel. Seen from the lighthouse's telescope, from behind her,
// it crossed in front of the Wizard as a white line (the user, 2026-11-30: "a short white line from the cow's rump up to the wizard's
// chest ... presumably it is model related"). Here it is modelled: a thin tube tapering along each of the tail's bones, so it swishes as
// before, and a tuft at its end; the lines and the tuft's spheres gone. Once: a body whose first tail bone has more than its one point is
// left as it is.
// And the Wizard's (entity 67, BODY.HQR 111): his line primitives -- the strand from his beard to its tip at his chest, which swung out
// across him as he hops (the same telescope's shot, the stroke from Rosa's back up to his chest) -- made thin rods, each on the bone of its
// lower end. Both before the Wizard and Rosa are made one body for that shot (CitadelLighthouse's pair is built from these two).
internal static class CitadelCowTail
{
    public const int CowBody = 177;
    internal const int TailFirst = 22, TailLast = 26;
    private const int Sides = 7;
    // (the tube's radius at the rump and at the tuft; the tuft's length and its widest)
    private const float RumpRadius = 24, TipRadius = 11, TuftLength = 110, TuftWidest = 30;

    public static Body Make(byte[] data, out string note)
    {
        var body = Body.Read(data, 2);
        note = "";
        if (body.Bones.Count <= TailLast || body.Bones[TailFirst].Count != 1)
        {
            note = "not the game's cow (or its tail made already)";
            return body;
        }
        body.Lit = true;
        var world = body.World();
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        bool Tail(int p) => BoneOf(p) is >= TailFirst and <= TailLast;
        var lines = body.Lines.Where(l => Tail(l.A) || Tail(l.B)).ToList();
        var spheres = body.Spheres.Where(s => Tail(s.Point)).ToList();
        // (its colours: the lines' for the tube, the tuft's spheres' for the tuft)
        var hair = lines.Count > 0 ? lines[0].Colour : 31;
        var tuft = spheres.Count > 0 ? spheres[0].Colour : hair;
        body.Lines.RemoveAll(l => Tail(l.A) || Tail(l.B));
        body.Spheres.RemoveAll(s => Tail(s.Point));
        // each bone's segment, from its pivot (the joint it turns about) to its own point, on that bone
        var segments = TailLast - TailFirst;
        for (var b = TailFirst; b < TailLast; b++)
        {
            var from = world[body.Bones[b].Pivot];
            var to = world[body.Bones[b].Start];
            var len = Vector3.Distance(from, to);
            if (len < 1) continue;
            var axis = Vector3.Normalize(to - from);
            var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
            var w = Vector3.Cross(axis, u);
            float t0 = (b - TailFirst) / (float)segments, t1 = (b - TailFirst + 1) / (float)segments;
            float r0 = RumpRadius + (TipRadius - RumpRadius) * t0, r1 = RumpRadius + (TipRadius - RumpRadius) * t1;
            var bone = b;
            GolumProps.AddPart(body, bone, m => HotelKit.Lathe(m, from - axis * (r0 * 0.6f), axis, u, w,
                new[] { (0f, 0f), (r0 * 0.8f, r0 * 0.2f), (r0, r0 * 0.6f), (r1, len), (r1 * 0.8f, len + r1 * 0.4f), (0f, len + r1 * 0.6f) }, Sides, _ => new Finish(hair, 0.6f)));
            world = body.World();
        }
        // the tuft: from the last joint out along the tail, swelling and coming to a point, on the last bone
        {
            var from = world[body.Bones[TailLast].Pivot];
            var before = world[body.Bones[TailLast - 1].Pivot];
            var axis = Vector3.Normalize(from - before);
            var u = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitY));
            var w = Vector3.Cross(axis, u);
            GolumProps.AddPart(body, TailLast, m => HotelKit.Lathe(m, from - axis * 6, axis, u, w,
                new[] { (0f, 0f), (TipRadius, 4f), (TuftWidest, TuftLength * 0.4f), (TuftWidest * 0.8f, TuftLength * 0.75f), (0f, TuftLength) }, Sides, _ => new Finish(tuft, 0.5f)));
        }
        note = $"{lines.Count} lines and {spheres.Count} spheres made a tube of {Sides} sides and a tuft (colours {hair}, {tuft})";
        return body;
    }

    public const int WizardBody = 111;
    private const float RodRoot = 10, RodTip = 4;

    // A body's line primitives as thin rods tapering from the end nearer the root of the bones to the other, each on the bone of that other
    // end (the one that turns it). Once: a body with no lines is left as it is.
    public static Body MakeRods(byte[] data, out string note)
    {
        var body = Body.Read(data, 2);
        if (body.Lines.Count == 0) { note = "no lines (made already)"; return body; }
        body.Lit = true;
        var world = body.World();
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        bool Under(int b, int a) { for (; b >= 0; b = body.Bones[b].Parent) if (b == a) return true; return false; }
        // (worked out before any rod goes on: each one moves the points after its bone's along)
        var rods = body.Lines.Select(l =>
        {
            int ba = BoneOf(l.A), bb = BoneOf(l.B);
            var on = Under(bb, ba) ? bb : Under(ba, bb) ? ba : bb;
            return (Bone: on, From: on == bb ? world[l.A] : world[l.B], To: on == bb ? world[l.B] : world[l.A], l.Colour);
        }).ToList();
        body.Lines.Clear();
        foreach (var (bone, from, to, colour) in rods)
        {
            var len = Vector3.Distance(from, to);
            if (len < 1) continue;
            var axis = Vector3.Normalize(to - from);
            var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
            var w = Vector3.Cross(axis, u);
            GolumProps.AddPart(body, bone, m => HotelKit.Lathe(m, from, axis, u, w,
                new[] { (0f, 0f), (RodRoot, RodRoot * 0.3f), (RodTip, len), (0f, len + RodTip) }, 5, _ => new Finish(colour, 0.6f)));
        }
        note = $"{rods.Count} line{(rods.Count == 1 ? "" : "s")} made rods (bones {string.Join(", ", rods.Select(r => r.Bone).Distinct())})";
        return body;
    }

    // Into the game folder: BODY.HQR's cow and Wizard, replaced in place -- before the Wizard and Rosa's pair is made from them
    // (RaceTrackStory's CitadelLighthouse.Install after this). Lines for the build's log.
    public static List<string> Install(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, "BODY.HQR");
        var log = new List<string>();
        var body = Make(HqrArchive.Open(path).Read(CowBody), out var note);
        if (!note.Contains("made a tube")) log.Add($"Rosa's tail: left as it is -- {note}");
        else
        {
            HqrWriter.ReplaceInFile(path, CowBody, body.Write());
            log.Add($"Rosa's tail: {note} (BODY.HQR {CowBody})");
        }
        var wizard = MakeRods(HqrArchive.Open(path).Read(WizardBody), out var rods);
        if (!rods.Contains("made rods")) log.Add($"the Wizard's lines: left as they are -- {rods}");
        else
        {
            HqrWriter.ReplaceInFile(path, WizardBody, wizard.Write());
            log.Add($"the Wizard's lines: {rods} (BODY.HQR {WizardBody})");
        }
        return log;
    }
}
