using System.IO;
using System.Numerics;
using System.Text;
using LBAAssembler.Characters;
using LBAAssembler.Terrain.Ballroom;
using static LBAAssembler.Terrain.Ballroom.BallroomDancers;

namespace LBAAssembler.Terrain.Crowd;

// People on a stand, watching a race: townspeople of the game's own (BODY.HQR's, as they are, but for what they carried in their scenes),
// each sitting in a seat with three things to do -- sit (hands in the lap, on the knees or folded), cheer in the seat (clapping, both arms
// waving, a flag) and stand up in front of it, jumping -- made for each one's own bones, as the ballroom's people's are (BallroomDancers).
// They are no actors: the race-track mode draws them with the background (RACEMOD.CPP crowd=, DrawCrowd), so they are seen from every cube
// of the island and take none of a scene's places, and it is the one that has them turn their heads after the cars, cheer as one comes by and
// jump up for Twinsen's. Install makes them and the file it reads, a line for each seat taken.
internal static class Spectators
{
    // How someone sits when nothing goes by, and how they cheer
    public enum Rest { Lap, Knees, Folded }
    public enum Cheer { Clap, Wave, Flag }
    // Someone of the game's: a name, the BODY.HQR body, how they sit and cheer, the bones from which what they carried hangs (dropped), the
    // flag's two colours (the island's palette)
    public sealed record Fan(string Name, int Source, Rest Rest, Cheer Cheer, int[]? Drop = null, int FlagA = 0, int FlagB = 0);
    // The seats' shape, from the foot place of whoever sits in it, forwards +z: the pan's top, how far forward the back rest's face is, and
    // how far there is room for the feet of someone stood up in front of it (the next row's back rests, or a barrier)
    public sealed record Chair(float Top, float Back, float Room);
    // Someone in a seat: who (a place in the fans' list), where their feet's level's middle is (island units: the cube's times 32768, and the
    // place in it), the way they face (0 south, 1024 east, 2048 north, 3072 west); `when`: there while a game variable is within two values,
    // whether the race can be driven or not (the Moon's Gallery's, as the station comes on again)
    public sealed record Taken(int Fan, float X, float Y, float Z, int Beta, (int Var, int From, int To)? When = null);

    // Each one's animations: two sitting (the second half a turn on, for the second of the two who share a body), cheering, up
    public const int AnimsEach = 4;
    private const int SitKeys = 12, SitMs = 400, CheerKeys = 8, CheerMs = 170, UpKeys = 8, UpMs = 150;

    // Someone made: the body's bytes (null: the game's own body as it is), the head's bone (-1: it is the body itself, a Sphero's), the
    // animations
    internal sealed record Made(byte[]? Body, byte[] Shown, int Head, CharacterAnim[] Anims);

    internal static Made Make(HqrArchive bodies, Fan fan, Chair chair)
    {
        var who = new Who(fan.Name, fan.Source, new Look(Dress.TailCoat), fan.Drop);
        var (parts, r, bytes) = Source(bodies.Read(fan.Source), who);
        var k = new Skeleton(parts);
        var me = FrameOf(k, r);
        // (a Sphero is a ball with a face: no head to turn, its underside on the seat, not its thighs)
        var ball = r.Head == r.Hips;
        var hand = me.Arms && r.ArmR[2] >= 0 ? r.ArmR[2] : -1;
        var flag = fan.Cheer == Cheer.Flag && hand >= 0;

        // ---- sitting: on the pan, the back against the back rest
        var sit = Seated(k, r, me, chair.Top, ball);
        var trunk = new[] { r.Torso, r.Hips, r.Chest }.Where(b => b > 0).Distinct().ToArray();
        var posed = k.Pose(sit);
        var behind = trunk.SelectMany(k.PointsOf).Select(i => k.PointAt(posed, i)).Where(v => v.Y > chair.Top - 40).Select(v => v.Z).DefaultIfEmpty(0).Min();
        sit[r.Root] = (1, sit[r.Root].Value + new Vector3(0, 0, chair.Back - behind));
        posed = k.Pose(sit);
        // (their feet drawn in as far as their toes would be past the room there is)
        if (!ball && r.LegL[2] >= 0 && r.LegR[2] >= 0)
        {
            var past = k.All(posed).Where(v => v.Y < 200).Select(v => v.Z).DefaultIfEmpty(0).Max() - chair.Room;
            if (past > 0)
                foreach (var leg in new[] { r.LegL, r.LegR })
                    Leg(k, r, me, sit, leg, posed.Origin[leg[2]] - new Vector3(0, 0, past), 0, 0);
            posed = k.Pose(sit);
        }
        var root = sit[r.Root].Value;
        // (stood up: their toes, or a ball's front, as far as there is room)
        var stand = chair.Room - k.All(k.Pose(Zero(k))).Where(v => ball || v.Y < 200).Max(v => v.Z);
        var gripL = me.Arms ? Grip(k, r.ArmL) : Vector3.Zero;
        var gripR = me.Arms ? Grip(k, r.ArmR) : Vector3.Zero;
        var thigh = r.LegL[1] >= 0 ? Vector3.Distance(k.RestPivot(r.LegL[0]), k.RestPivot(r.LegL[1])) : 150;
        float reach = me.Reach, lapY = me.HipY + root.Y + 55, front = me.ChestFront;

        // The arms to two places given from the shoulders' (posed), the elbows out and down
        void Arms(List<(int Type, Vector3 Value)> bones, Func<Vector3, Vector3> left, Func<Vector3, Vector3> right, float down = -0.5f, float back = -0.6f)
        {
            if (!me.Arms) return;
            var s = k.Pose(bones);
            Reach(k, bones, r.ArmL[0], r.ArmL[1], gripL, left(s.Origin[r.ArmL[0]]), new Vector3(1, down, back));
            Reach(k, bones, r.ArmR[0], r.ArmR[1], gripR, right(s.Origin[r.ArmR[0]]), new Vector3(-1, down, back));
        }
        // (the flag's hand: turned as it is on the first key, sitting, so that the flag stands up from the fist whatever the arm does; and
        // from there to and fro, `sway` and `lean` degrees)
        double[]? held = null;
        void HoldFlag(List<(int Type, Vector3 Value)> bones, float sway, float lean)
        {
            if (!flag) return;
            var s = k.Pose(bones);
            held ??= (double[])s.M[hand].Clone();
            bones[hand] = k.Frame(s, hand, Times(Tilt(sway, lean), held));
        }

        CharacterAnim Sitting(float phase)
        {
            var anim = new CharacterAnim { Name = $"{fan.Name}, sitting", LoopFrame = 0 };
            for (var key = 0; key < SitKeys; key++)
            {
                var t = phase + key * MathF.Tau / SitKeys;
                var bones = sit.ToList();
                if (!ball)
                {
                    Turn(bones, r.Torso, new Vector3(1.5f * MathF.Sin(2 * t), 0, 1.3f * MathF.Sin(t)));
                    Turn(bones, r.Head, new Vector3(3 * MathF.Sin(2 * t + 1), 7 * MathF.Sin(t + 0.6f), 2 * MathF.Sin(t)));
                }
                var move = 10 * MathF.Sin(t);
                switch (ball ? Rest.Lap : fan.Rest)
                {
                    case Rest.Folded:
                        // (each hand at the other elbow, before the chest)
                        Arms(bones, sh => new Vector3(-sh.X * 0.45f, sh.Y - reach * 0.46f, sh.Z + front + 45 + move * 0.4f), sh => new Vector3(-sh.X * 0.45f, sh.Y - reach * 0.54f, sh.Z + front + 25 + move * 0.4f));
                        break;
                    case Rest.Knees:
                        Arms(bones, sh => new Vector3(sh.X * 0.85f, lapY + 25, posed.Origin[r.LegL[0]].Z + thigh * 0.85f + move * 0.4f), sh => new Vector3(sh.X * 0.85f, lapY + 25, posed.Origin[r.LegR[0]].Z + thigh * 0.85f - move * 0.4f));
                        break;
                    default:
                        Arms(bones, sh => new Vector3(sh.X * 0.42f, lapY, posed.Origin[r.LegL[0]].Z + thigh * 0.55f + move), sh => new Vector3(sh.X * (flag ? 0.8f : 0.42f), lapY + (flag ? 30 : 0), posed.Origin[r.LegR[0]].Z + thigh * 0.55f - move));
                        break;
                }
                HoldFlag(bones, 5 * MathF.Sin(t), 0);
                anim.Keys.Add(new CharacterAnim.Key { Milliseconds = SitMs, Bones = bones });
            }
            return anim;
        }

        CharacterAnim Cheering()
        {
            var anim = new CharacterAnim { Name = $"{fan.Name}, cheering", LoopFrame = 0 };
            for (var key = 0; key < CheerKeys; key++)
            {
                var t = key * MathF.Tau / CheerKeys;
                var bones = sit.ToList();
                if (!ball)
                {
                    Turn(bones, r.Torso, new Vector3(5 + 3 * MathF.Sin(2 * t), 0, 3.5f * MathF.Sin(t)));
                    Turn(bones, r.Head, new Vector3(-4 - 4 * MathF.Sin(2 * t), 0, 3 * MathF.Sin(t)));
                }
                CheerArms(bones, t, key, 0.62f);
                anim.Keys.Add(new CharacterAnim.Key { Milliseconds = CheerMs, Bones = bones });
            }
            return anim;
        }

        // The arms of a cheer, `high` (of the arm's reach) over the shoulders: clapping before the chest, both arms waving to and fro, or the
        // flag waved, the other fist up
        void CheerArms(List<(int Type, Vector3 Value)> bones, float t, int key, float high)
        {
            switch (fan.Cheer)
            {
                case Cheer.Clap when high < 0.7f:
                    var apart = key % 2 == 0 ? 14 : reach * 0.26f;
                    Arms(bones, sh => new Vector3(apart, sh.Y - reach * 0.18f, sh.Z + front + reach * 0.4f), sh => new Vector3(-apart, sh.Y - reach * 0.18f, sh.Z + front + reach * 0.4f), -0.8f, 0);
                    break;
                case Cheer.Flag when flag:
                    Arms(bones, sh => sh + new Vector3(reach * 0.28f, reach * (high - 0.25f + 0.12f * MathF.Sin(2 * t)), reach * 0.45f),
                        sh => sh + new Vector3(-reach * 0.3f + reach * 0.22f * MathF.Sin(t), reach * high, reach * 0.35f), -0.3f, -0.2f);
                    HoldFlag(bones, 26 * MathF.Sin(t), 0);
                    break;
                default:
                    // (the arms out to the sides of the head and up, swaying together; a jumping clapper's fists pumping)
                    var sway = fan.Cheer == Cheer.Wave ? reach * 0.24f * MathF.Sin(t) : 0;
                    var pump = fan.Cheer == Cheer.Wave ? 0 : reach * 0.16f * MathF.Sin(2 * t);
                    Arms(bones, sh => sh + new Vector3(reach * 0.42f + sway, reach * high + pump, reach * 0.2f), sh => sh + new Vector3(-reach * 0.42f + sway, reach * high + pump, reach * 0.2f), -0.3f, -0.2f);
                    break;
            }
        }

        CharacterAnim Up()
        {
            var anim = new CharacterAnim { Name = $"{fan.Name}, up and jumping", LoopFrame = 0 };
            for (var key = 0; key < UpKeys; key++)
            {
                var t = key * MathF.Tau / UpKeys;
                // (two jumps a turn: the knees bent, up on the toes, off the ground, down)
                var (hop, feet, heels) = (key % 4) switch { 0 => (-0.09f * me.HipY, 0f, 0f), 1 => (6f, 0f, 22f), 2 => (74f, 58f, 30f), _ => (4f, 0f, 14f) };
                var bones = Zero(k);
                bones[r.Root] = (1, new Vector3(0, hop, stand));
                if (!ball)
                {
                    Turn(bones, r.Torso, new Vector3(key % 4 == 0 ? 7 : 1, 0, 2.5f * MathF.Sin(t)));
                    Turn(bones, r.Head, new Vector3(-6, 0, 3 * MathF.Sin(t)));
                }
                var at = new Vector3(0, feet, stand);
                Leg(k, r, me, bones, r.LegL, me.AnkleL + at, heels, 0);
                Leg(k, r, me, bones, r.LegR, me.AnkleR + at, heels, 0);
                CheerArms(bones, t, key, 0.8f);
                anim.Keys.Add(new CharacterAnim.Key { Milliseconds = UpMs, Bones = bones });
            }
            return anim;
        }

        var anims = new[] { Sitting(0), Sitting(MathF.PI), Cheering(), Up() };
        var changed = fan.Drop is { Length: > 0 };
        if (flag)
        {
            var e = new GridGirl.Edit(parts);
            var s0 = k.Pose(anims[0].Keys[0].Bones);
            Flag(new Maker(e, k, s0), hand, k.Place(s0, hand, gripR), fan.FlagA, fan.FlagB);
            bytes = e.Finish();
            changed = true;
        }
        return new Made(changed ? bytes : null, bytes, ball ? -1 : r.Head, anims);
    }

    private static void Turn(List<(int Type, Vector3 Value)> bones, int bone, Vector3 v)
    {
        if (bone > 1 && bone < bones.Count) bones[bone] = (0, bones[bone].Value + v);
    }

    // A frame (row by row) leaning `sway` degrees to a side and `lean` forwards; and one after another
    private static double[] Tilt(float sway, float lean)
    {
        double c = Math.Cos(sway * Math.PI / 180), s = Math.Sin(sway * Math.PI / 180), cl = Math.Cos(lean * Math.PI / 180), sl = Math.Sin(lean * Math.PI / 180);
        return Times(new[] { c, -s, 0, s, c, 0, 0, 0, 1 }, new[] { 1, 0, 0, 0, cl, -sl, 0, sl, cl });
    }
    private static double[] Times(double[] a, double[] b)
    {
        var m = new double[9];
        for (var i = 0; i < 3; i++) for (var j = 0; j < 3; j++) m[i * 3 + j] = a[i * 3] * b[j] + a[i * 3 + 1] * b[3 + j] + a[i * 3 + 2] * b[6 + j];
        return m;
    }

    // A small flag on a stick, held in the hand at `grip`, up from it and a little out: its cloth out to the body's right, away from the
    // face, in a wave, in chequers of two colours, the same from both sides
    private static void Flag(Maker m, int bone, Vector3 grip, int a, int b)
    {
        var up = Vector3.Normalize(new Vector3(-0.14f, 1, 0.12f));
        var side = Vector3.Normalize(new Vector3(-1, -0.14f, 0.1f));
        var face = Vector3.Normalize(Vector3.Cross(side, up));
        const int Wood = 1 * 16 + 6, Across = 4, Down = 2;
        const float Long = 520, Below = 70, Wide = 330, High = 220;
        m.Stick(bone, grip - up * Below, grip + up * Long, 11, Wood, face);
        foreach (var way in new[] { 1f, -1f })
        {
            var points = new int[Down + 1, Across + 1];
            var facing = new Vector3[Across + 1];
            for (var i = 0; i <= Across; i++)
            {
                var u = i / (float)Across;
                facing[i] = Vector3.Normalize(face - side * (0.55f * MathF.Cos(u * 5.2f)));
                for (var j = 0; j <= Down; j++)
                    points[j, i] = m.Add(bone, new[] { grip + up * (Long - 8 - High * j / Down) + side * (Wide * u) + face * (34 * MathF.Sin(u * 5.2f) + way * 2) })[0];
            }
            for (var j = 0; j < Down; j++)
                for (var i = 0; i < Across; i++)
                    m.Face(new[] { points[j, i], points[j, i + 1], points[j + 1, i + 1], points[j + 1, i] }, (i + j) % 2 == 0 ? a : b, facing[i] * way, bone);
        }
    }

    // ---- into the game folder --------------------------------------------------------------------------------------------------------

    // The fans on an entity of their own at the entity table's end -- its bodies the game's own or, changed, at BODY.HQR's end, its
    // animations at ANIM.HQR's -- and `file`, read by the engine's crowd=: a spectator= line for each seat taken, and `more`
    public static List<string> Install(string gameDirectory, string what, string file, IReadOnlyList<Fan> fans, Chair chair, IReadOnlyList<Taken> taken, params string[] more)
    {
        var log = new List<string>();
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(animPath) || !File.Exists(ressPath)) { log.Add($"WARNING: {what}: no BODY.HQR, ANIM.HQR or RESS.HQR -- nobody there"); return log; }
        var bodies = HqrArchive.Open(bodyPath);
        var table = HqrArchive.Open(ressPath).Read(44);
        (table, var entity) = WithNewEntity(table);
        int nextBody = HqrArchive.CountEntries(bodyPath), nextAnim = HqrArchive.CountEntries(animPath), firstAnim = nextAnim, added = 0;
        var bodyFile = File.ReadAllBytes(bodyPath);
        var animFile = File.ReadAllBytes(animPath);
        var head = new int?[fans.Count];
        var names = new List<(int Entry, string Name)>();
        for (var f = 0; f < fans.Count; f++)
        {
            Made made;
            try { made = Make(bodies, fans[f], chair); }
            catch (InvalidDataException e) { log.Add($"WARNING: {what}: {fans[f].Name} (BODY {fans[f].Source}) left out: {e.Message}"); continue; }
            var index = fans[f].Source;
            if (made.Body is { } own)
            {
                bodyFile = HqrWriter.AppendEntry(bodyFile, HqrWriter.StoredEntry(own));
                index = nextBody++;
                added++;
                names.Add((index, $"{what}: {fans[f].Name}"));
            }
            table = Citadel.CitadelProps.WithBodyBox(table, entity, f, index, BoxOf(made.Shown, made.Anims[0].Keys[0].Bones));
            var bones = Palace.PalaceTorturers.Parts.Read(made.Shown).Bones.Count;
            for (var a = 0; a < AnimsEach; a++)
            {
                made.Anims[a].Generic = f * AnimsEach + a;
                animFile = HqrWriter.AppendEntry(animFile, HqrWriter.StoredEntry(made.Anims[a].Write(bones)));
                table = RaceTrackJumpAnim.WithAnim(table, entity, f * AnimsEach + a, nextAnim++);
            }
            head[f] = made.Head;
        }
        File.WriteAllBytes(bodyPath, bodyFile);
        File.WriteAllBytes(animPath, animFile);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        foreach (var (entry, name) in names)
            File.WriteAllText(Path.Combine(gameDirectory, HqdWriter.SidecarName("BODY.HQR")), HqdWriter.Describe(gameDirectory, "BODY.HQR", Scenes.SceneGame.Lba2, entry, name), Encoding.Latin1);
        var text = new StringBuilder($"# {what} (RACEMOD.CPP crowd=): spectator=<entity> <body> <sitting> <cheering> <up> <the head's bone, -1 none> <x> <y> <z> <turn> [<var> <from> <to>]\n");
        foreach (var line in more) text.Append(line).Append('\n');
        var seen = new int[fans.Count];
        var seats = 0;
        foreach (var t in taken)
        {
            if (head[t.Fan] is not { } bone) continue;
            var first = t.Fan * AnimsEach;
            text.Append($"spectator={entity} {t.Fan} {first + seen[t.Fan]++ % 2} {first + 2} {first + 3} {bone} {(int)MathF.Round(t.X)} {(int)MathF.Round(t.Y)} {(int)MathF.Round(t.Z)} {t.Beta}{(t.When is { } w ? $" {w.Var} {w.From} {w.To}" : "")}\n");
            seats++;
        }
        File.WriteAllText(Path.Combine(gameDirectory, file), text.ToString());
        log.Add($"{what}: {seats} people of {fans.Count(f => head[fans.ToList().IndexOf(f)] is not null)} bodies ({added} of them new) -- entity {entity}, ANIM.HQR {firstAnim}-{nextAnim - 1}, {file}");
        return log;
    }
}
