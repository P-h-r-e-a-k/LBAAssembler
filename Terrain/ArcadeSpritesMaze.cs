using System.IO;
using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain.Palace;
using static LBAAssembler.Terrain.ArcadeSprites;

namespace LBAAssembler.Terrain;

// The maze game's sprites (MAZE.SPR, Kash Gobbler): the sphero who eats kashes (a sphero, Raph's friend: BODY.HQR 41, entity 28), the School
// of Magic's ghost (BODY.HQR 125, entity 78) once in its own blue for the game to recolour for each ghost, the game's kash and magic balls
// (SPRIRAW.HQR 18, 8-11), the clover leaf for the lives (SPRIRAW.HQR 7), the sparkle (SPRIRAW.HQR 21) and the bonus treasures from the
// game's own objects.
//
// The sphero is drawn round: its legs and arms shortened (in the ball's own frame, so the walk still swings them) so the ball fills the
// sprite, and its teal two steps lighter to stand out on the maze's floor. It eats with its mouth: the lower front of its ball below the
// snout drops and the polygons round the snout's tip are left out, opening the face onto the ball's dark inside. Every pose is drawn with the
// mouth shut and open, side by side; the game finds the mouth where the two differ and paints it, dark with a red floor. Seen
// three-quarters from above: right and left turned 50 degrees from the front, down from the front, up from the back -- all in one group,
// so every view is to one scale.
internal static class ArcadeSpritesMaze
{
    private const int Sphero = 41, SpheroStand = 297, SpheroWalk = 299, SpheroFall = 301, Ghost = 125, GhostFloat = 660;
    private const float Pitch = 25, Side = 50, MouthOpen = 95;
    private static readonly int[] WalkKeys = { 0, 1, 2, 3, 4, 5, 6 };

    public static IEnumerable<Sheet> Sheets => new[]
    {
        new Sheet("MAZE.SPR", "MAZE",
        [
            new Group("sphero", 24, 24, [.. Eats("right", Side), .. Eats("left", -Side), .. Eats("down", 0), .. Walks("up", 180), .. Spins()]),
            new Group("fall", 24, 24, new[] { 0, 1, 2, 3 }.Select(k => SpheroFrame($"k{k}", 20, SpheroFall, k, 0)).ToArray()),
            new Group("big", 40, 40, [SpheroFrame("stand", 25, SpheroStand, 0, 0), .. new[] { 0, 2, 4, 5 }.SelectMany(k => new[] { 0f, MouthOpen }.Select(m => SpheroFrame($"k{k}m{(m > 0 ? 1 : 0)}", Side, SpheroWalk, k, m)))]),
            new Group("ghost", 22, 22, new[] { -35, 0, 35 }.SelectMany(y => new[] { 0, 1, 2, 3 }.Select(k => new Frame($"{(y < 0 ? "l" : y > 0 ? "r" : "c")}{k}", Body(Ghost), Yaw: y, Pitch: 20, Anim: GhostFloat, Key: k))).ToArray()),
            new Group("ghostbig", 36, 36, new[] { 0, 1, 2, 3 }.Select(k => new Frame($"k{k}", Body(Ghost), Yaw: 0, Pitch: 20, Anim: GhostFloat, Key: k)).ToArray()),
            new Group("kash", 5, 5, [new Frame("dot", RawPicture(18))], Outline: false),
            new Group("kashbig", 11, 11, [new Frame("coin", RawPicture(18))], Outline: false),
            // (the magic ball as Twinsen's grows with his magic: yellow, green, red, fire)
            new Group("ball", 11, 11, new[] { 8, 9, 10, 11 }.Select(r => new Frame($"m{r}", RawPicture(r))).ToArray(), Outline: false),
            new Group("clover", 10, 10, [new Frame("leaf", RawPicture(7))], Outline: false),
            new Group("spark", 9, 9, [new Frame("small", RawPicture(21))], Outline: false),
            new Group("sparkbig", 15, 15, [new Frame("big", RawPicture(21))], Outline: false),
            // the bonus treasures, one a level (each its own group, so each fills its square)
            Treasure("mushroom", Obl("BODY.HQR", 171), 30, 25),
            Treasure("pizza", Obl("OBJFIX.HQR", 25), 20, 45),
            Treasure("flask", Obl("OBJFIX.HQR", 17), 20, 20),
            Treasure("balloons", Body(249), 20, 15),
            Treasure("radio", Obl("OBJFIX.HQR", 45), 30, 30),
            Treasure("cog", Obl("OBJFIX.HQR", 24), 20, 35),
            Treasure("penguin", Body(25), -45, 15),
            Treasure("icecream", Obl("OBJFIX.HQR", 16), 20, 20),
        ]),
    };

    private static Group Treasure(string name, Source from, float yaw, float pitch) => new(name, 20, 20, [new Frame("f", from, Yaw: yaw, Pitch: pitch)]);

    // the walk, every keyframe with its mouth shut and open
    private static IEnumerable<Frame> Eats(string dir, float yaw) =>
        WalkKeys.SelectMany(k => new[] { 0f, MouthOpen }.Select(m => SpheroFrame($"{dir}{k}{(m > 0 ? "o" : "s")}", yaw, SpheroWalk, k, m)));

    private static IEnumerable<Frame> Walks(string dir, float yaw) => WalkKeys.Select(k => SpheroFrame($"{dir}{k}", yaw, SpheroWalk, k, 0));

    // standing, turned round in eighths (the sphero dizzy when he's caught)
    private static IEnumerable<Frame> Spins() => Enumerable.Range(0, 8).Select(i => SpheroFrame($"spin{i}", i * 45, SpheroStand, 0, 0));

    private static Frame SpheroFrame(string name, float yaw, int anim, int key, float mouth) =>
        new(name, Body(Sphero), Yaw: yaw, Pitch: Pitch, Anim: anim, Key: key, Shape: Round(anim, key, mouth), Hide: mouth > 0 ? new[] { Snout } : null,
            Recolour: SpheroColours);

    // his teal two steps lighter, his face (the browns past the eyes' dark ones) moved up to the light tans
    private static int SpheroColours(int i) => (i >> 4) == 11 ? Math.Min(i + 2, 191) : i is >= 26 and <= 31 ? i + 9 : i;

    // ---- the sphero made round, its mouth opened: worked in the ball's own frame (bone 2), as it stands ---------------------------
    private const int Ball = 2, Snout = 19;   // (point 19: the snout's tip, below the eyes; its polygons are the lower face)
    private static readonly Vector3 BallMiddle = new(0, 585, 0);

    private static string GameDir => Environment.GetCommandLineArgs()[2];   // (arcadesprites <game folder> ...)
    private static LbaBodyStudio.Body? sphero;
    private static LbaBodyStudio.Body SpheroBody => sphero ??= LbaBodyStudio.Body.Read(HqrArchive.Open(Path.Combine(GameDir, "BODY.HQR")).Read(Sphero), 2);

    private static Func<Vector3, Vector3> Round(int anim, int key, float mouth)
    {
        var (toRest, fromRest) = BallFrame(anim, key);
        return p =>
        {
            var r = toRest(p);
            var fromMiddle = r - BallMiddle;
            if (fromMiddle.Length() <= 290)
            {
                // the lower front of the ball, below the snout, drops (the jaw), more the lower it is
                if (mouth > 0 && r.Z > 40 && r.Y < 530) r += new Vector3(0, -mouth, mouth * 0.25f) * Math.Clamp((530 - r.Y) / 90f, 0, 1);
                return fromRest(r);
            }
            // the arms (out at the sides) half as long from the shoulder; the legs (below the ball) shorter from the ball's foot
            if (MathF.Abs(r.X) > 240 && r.Y > 150)
            {
                var shoulder = new Vector3(MathF.Sign(r.X) * 228, 628, 0);
                return fromRest(shoulder + (r - shoulder) * 0.55f);
            }
            if (r.Y < 343) r.Y = 343 - (343 - r.Y) * 0.6f;
            return fromRest(r);
        };
    }

    // The ball's frame in a keyframe: from a posed point to where it is on the sphero as he stands, and back
    private static (Func<Vector3, Vector3> ToRest, Func<Vector3, Vector3> FromRest) BallFrame(int anim, int key)
    {
        var body = SpheroBody;
        var frames = PalaceTorturers.ReadFrames(HqrArchive.Open(Path.Combine(GameDir, "ANIM.HQR")).Read(anim), body.Bones.Count);
        var v = frames[Math.Clamp(key, 0, frames.Count - 1)].Bones;
        var (posed, m) = PalaceTorturers.Posed(body, v);
        var rest = body.World();
        var bone = body.Bones[Ball];
        var mm = m[Ball];
        var origin = posed[bone.Pivot];
        var t = v[Ball].Type == 1 ? new Vector3((float)v[Ball].A, (float)v[Ball].B, (float)v[Ball].C) : Vector3.Zero;
        var restPivot = rest[bone.Pivot];
        Vector3 ToRest(Vector3 p)
        {
            var d = p - origin;
            var l = new Vector3((float)(mm[0] * d.X + mm[3] * d.Y + mm[6] * d.Z), (float)(mm[1] * d.X + mm[4] * d.Y + mm[7] * d.Z), (float)(mm[2] * d.X + mm[5] * d.Y + mm[8] * d.Z));
            return l - t + restPivot;
        }
        Vector3 FromRest(Vector3 r)
        {
            var l = r - restPivot + t;
            return new Vector3((float)(mm[0] * l.X + mm[1] * l.Y + mm[2] * l.Z), (float)(mm[3] * l.X + mm[4] * l.Y + mm[5] * l.Z), (float)(mm[6] * l.X + mm[7] * l.Y + mm[8] * l.Z)) + origin;
        }
        var off = Enumerable.Range(bone.Start, bone.Count).Max(i => (ToRest(posed[i]) - rest[i]).Length());
        if (off > 2) throw new InvalidDataException($"sphero pose {anim}/{key}: the ball's frame is {off:0} off");
        return (ToRest, FromRest);
    }
}
