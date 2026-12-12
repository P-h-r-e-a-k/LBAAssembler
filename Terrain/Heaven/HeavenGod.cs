using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.DairyAnt;

namespace LBAAssembler.Terrain.Heaven;

// God, sat on his throne at the head of the cloud's golden path (HeavenIsland): an entity of his own, his body and his one animation
// made here; where he sits -- X and Z in the cube's cells, Y in units (his origin: the ground under his seat, as an actor's is) --
// facing south down the path.
// Who he is: a kindly, slightly weary old man, a little larger than life (sat, his head 1,400 up; standing he would be some 1,550 to
// Twinsen's 1,240). Long white hair and a long white beard to his belt, bushy white brows, a white moustache; a flowing pearl-white
// robe -- its skirt draped over his knees and down to his feet, wide bell sleeves -- trimmed with gold: a sash, a band down its front,
// its hem, its collar and its cuffs; sandals, his feet on a blue velvet footstool; a gold halo ring floating over his head.
// His bones: the lap, legs and footstool (0, the root: he never gets up), the chest (1, turning at his waist), the head (2) and on it
// the beard (3, hung from his chin) and the halo (8, floating: it tips and turns on its own); his arms, upper and fore each (4-5 his
// right, -x; 6-7 his left), laid along the throne's arms (HeavenProps.Throne: its seat and arms' heights are his).
// His animation (Sat, the one he is always in -- his script only speaks): he breathes, his head nods and turns a little as if
// talking, his beard swaying after it, the halo tipping slowly round; now and then his left hand comes up from the throne's arm, open,
// as he makes a point, his right lifting a little with it, and back down.
// His front is +z. (A finish's colour runs up its ramp by light x 9 steps: (colour % 16) + light x 9 within 15.)
internal static class HeavenGod
{
    public sealed record Made(List<string> Log, int Entity, int Body, int Anim, double X, int Y, double Z);

    public const int BodyGeneric = 0, Sat = 0;
    private const int Root = 0, Chest = 1, Head = 2, Beard = 3, RightUpper = 4, RightFore = 5, LeftUpper = 6, LeftFore = 7, Halo = 8, Bones = 9;
    private static readonly int[] Parents = { -1, 0, 1, 2, 1, 4, 1, 6, 2 };
    // (an animated body's header: the errands' and the salesman's donor)
    private const int HeaderDonor = 30;
    // his box: square, his lap and chest (lower than the camera's search: HeavenProps.Box)
    private static readonly short[] BoxOf = { -300, 0, -300, 300, 900, 420 };

    private static readonly Finish Skin = new(2 * 16 + 5, 1f), SkinShade = new(2 * 16 + 4, 1f), Robe = new(HeavenPalette.Pearl + 6, 1f), RobeFold = new(HeavenPalette.Pearl + 5, 1f),
        Hair = new(HeavenPalette.Cloud + 7, 0.85f), HairShade = new(HeavenPalette.Cloud + 6, 0.85f), Gold = new(HeavenPalette.Gold + 5, 1f), GoldPale = new(HeavenPalette.Gold + 6, 1f),
        Eye = new(3 * 16 + 1, 0.3f), Leather = new(1 * 16 + 5, 0.9f), Velvet = new(HeavenPalette.SkyBlue + 1, 0.8f);

    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    public static Body Build(byte[] header)
    {
        var m = new CarMesh("God", Parents) { Limit = Body.RacingLimit };

        // ---- the root: his footstool, his feet, his robe's skirt over his lap and down
        Ellipsoid(m, Root, V(0, 46, 510), X * 250, Y * 46, Z * 185, 10, 4, k => k == 1 ? Gold.Colour : Velvet.Colour, Velvet.Light);
        foreach (var s in new[] { -1f, 1f })
        {
            Ellipsoid(m, Root, V(s * 108, 98, 520), X * 60, Y * 10, Z * 118, 6, 2, _ => Leather.Colour, Leather.Light);
            Ellipsoid(m, Root, V(s * 108, 134, 520), X * 50, Z * 108, Y * 34, 6, 5, k => k == 2 ? Leather.Colour : Skin.Colour, Skin.Light);
        }
        // (stations along the lap and down the drop: y, z, half across, half thick -- a ring each, square to the way it runs)
        var skirt = new (float Y, float Z, float A, float B)[]
        {
            (590, -200, 235, 120), (612, -40, 268, 150), (628, 150, 262, 142), (620, 300, 252, 134), (545, 392, 250, 122), (400, 418, 254, 118), (240, 432, 272, 128),
            (150, 442, 292, 138), (112, 446, 300, 142),
        };
        m.Light = Robe.Light;
        var skirtRings = new int[skirt.Length][];
        for (var i = 0; i < skirt.Length; i++)
        {
            var before = skirt[Math.Max(i - 1, 0)]; var after = skirt[Math.Min(i + 1, skirt.Length - 1)];
            var t = Vector3.Normalize(V(0, after.Y - before.Y, after.Z - before.Z));
            skirtRings[i] = m.Loop(Root, V(0, skirt[i].Y, skirt[i].Z), X * skirt[i].A, V(0, t.Z, -t.Y) * skirt[i].B, 16, 0.5f);
        }
        for (var i = 0; i + 1 < skirt.Length; i++)
        {
            var hem = i == skirt.Length - 2;
            // (panel 3 is the middle of its top and front: the gold band; the folds either side a shade deeper, every other panel)
            m.Skin(skirtRings[i], skirtRings[i + 1], k => hem || k == 3 ? Gold.Colour : k % 2 == 0 ? RobeFold.Colour : Robe.Colour,
                V(0, (skirt[i].Y + skirt[i + 1].Y) / 2, (skirt[i].Z + skirt[i + 1].Z) / 2));
        }
        m.Cap(skirtRings[0], m.P(Root, V(0, 590, -230)), Robe.Colour, V(0, 590, -100));

        // ---- the chest (bone 1), turning at his waist: the sash, the robe up to its collar, his neck
        var waist = V(0, 620, -50);
        m.Pivot(Chest, m.P(Root, waist));
        var chest = new (float Y, float Z, float A, float B)[]
        {
            (600, -50, 228, 152), (660, -44, 238, 166), (740, -40, 246, 174), (850, -46, 246, 170), (950, -56, 240, 152), (1020, -62, 232, 132), (1062, -62, 165, 104), (1086, -56, 82, 76),
        };
        m.Light = Robe.Light;
        var chestRings = chest.Select(c => m.Loop(Chest, V(0, c.Y, c.Z), X * c.A, Z * c.B, 16, 0.5f)).ToArray();
        for (var i = 0; i + 1 < chest.Length; i++)
            m.Skin(chestRings[i], chestRings[i + 1], k => i == 0 || i == chest.Length - 2 || k == 3 ? Gold.Colour : k % 2 == 0 && i < 4 ? RobeFold.Colour : Robe.Colour,
                V(0, (chest[i].Y + chest[i + 1].Y) / 2, chest[i].Z));
        Tube(m, Chest, new[] { V(0, 1080, -54), V(0, 1135, -48) }, new[] { 60f, 56f }, 8, _ => Skin.Colour, Skin.Light, -1, -1);

        // ---- the head (bone 2): his face, his hair over it and down his back, his brows and moustache
        var neck = V(0, 1105, -50);
        m.Pivot(Head, m.P(Chest, neck));
        var face = V(0, 1228, -30);
        Ellipsoid(m, Head, face, X * 125, Y * 150, Z * 138, 10, 6, _ => Skin.Colour, Skin.Light);
        // (the hair: a bigger round set back and up -- his face stands out of its front -- and its length down his back, a lock
        // before each ear)
        Ellipsoid(m, Head, V(0, 1262, -70), X * 140, Y * 150, Z * 132, 10, 6, k => k % 2 == 0 ? Hair.Colour : HairShade.Colour, Hair.Light);
        Ellipsoid(m, Head, V(0, 1085, -168), X * 158, Y * 185, Z * 74, 8, 5, k => k % 2 == 0 ? Hair.Colour : HairShade.Colour, Hair.Light);
        foreach (var s in new[] { -1f, 1f })
        {
            Ellipsoid(m, Head, V(s * 128, 1150, -36), X * 42, Y * 128, Z * 72, 6, 4, _ => HairShade.Colour, Hair.Light);
            // an eye under a bushy brow
            Ellipsoid(m, Head, V(s * 50, 1246, 92), X * 17, Y * 14, Z * 12, 6, 2, _ => Eye.Colour, Eye.Light);
            Ellipsoid(m, Head, V(s * 52, 1276, 94), V(34, s * -8, 0), V(s * 3, 12, 0), Z * 18, 6, 3, _ => Hair.Colour, Hair.Light);
            // his moustache: a lobe either side, drooping out and down
            Ellipsoid(m, Head, V(s * 44, 1176, 104), V(46, s * -16, -8), V(s * 6, 19, 0), Z * 24, 6, 3, _ => Hair.Colour, Hair.Light);
        }
        Ellipsoid(m, Head, V(0, 1212, 108), X * 24, Y * 34, Z * 30, 6, 3, _ => SkinShade.Colour, Skin.Light);

        // ---- the beard (bone 3), hung from his chin: long, to his belt, in locks
        m.Pivot(Beard, m.P(Head, V(0, 1165, 60)));
        var beard = new (float Y, float Z, float A, float B)[] { (1185, 52, 120, 74), (1110, 96, 128, 84), (1010, 126, 108, 76), (910, 148, 82, 60), (830, 160, 48, 40) };
        m.Light = Hair.Light;
        var beardRings = beard.Select(b => m.Loop(Beard, V(0, b.Y, b.Z), X * b.A, Z * b.B, 10, 0.5f)).ToArray();
        for (var i = 0; i + 1 < beard.Length; i++)
            m.Skin(beardRings[i], beardRings[i + 1], k => k % 2 == 0 ? Hair.Colour : HairShade.Colour, V(0, (beard[i].Y + beard[i + 1].Y) / 2, (beard[i].Z + beard[i + 1].Z) / 2));
        m.Cap(beardRings[0], m.P(Beard, V(0, 1200, 40)), Hair.Colour, V(0, 1150, 70));
        m.Cap(beardRings[^1], m.P(Beard, V(0, 772, 166)), Hair.Colour, V(0, 850, 155));

        // ---- his arms, laid along the throne's arms: the sleeve from the shoulder to the elbow; from the elbow forward, widening to
        // its gold cuff, his hand out of it, open on the arm's end
        foreach (var (upper, fore, s) in new[] { (RightUpper, RightFore, -1f), (LeftUpper, LeftFore, 1f) })
        {
            var shoulder = V(s * 232, 1030, -58);
            var elbow = V(s * 338, 800, 10);
            var wrist = V(s * 342, 792, 300);
            m.Pivot(upper, m.P(Chest, shoulder));
            Tube(m, upper, new[] { shoulder + V(s * -20, 20, 0), Vector3.Lerp(shoulder, elbow, 0.45f) + V(s * 14, 0, -8), elbow + V(0, -6, -30) }, new[] { 92f, 90f, 86f }, 8,
                _ => Robe.Colour, Robe.Light, 30, 40);
            m.Pivot(fore, m.P(upper, elbow));
            Tube(m, fore, new[] { elbow + V(0, 0, -40), Vector3.Lerp(elbow, wrist, 0.5f), wrist, wrist + V(0, 0, 34) }, new[] { 84f, 92f, 108f, 110f }, 8,
                k => k == 2 ? Gold.Colour : Robe.Colour, Robe.Light, 40, -1);
            // (the cuff's dark inside, his hand)
            Ellipsoid(m, fore, wrist + V(0, -6, 30), X * 80, Z * 12, Y * 80, 8, 2, _ => RobeFold.Colour - 3, 0.4f);
            Ellipsoid(m, fore, wrist + V(0, -14, 98), X * 60, Y * 34, Z * 86, 8, 4, _ => Skin.Colour, Skin.Light);
            Ellipsoid(m, fore, wrist + V(s * -54, -10, 84), X * 22, Y * 20, Z * 50, 5, 3, _ => Skin.Colour, Skin.Light);
        }

        // ---- the halo (bone 8): a gold ring floating over his head, tipped back a little
        var over = V(0, 1420, -34);
        m.Pivot(Halo, m.P(Head, over));
        var centre = V(0, 1500, -34);
        const int Round = 12;
        m.Light = GoldPale.Light;
        var halo = Enumerable.Range(0, Round).Select(j =>
        {
            var a = j * MathF.Tau / Round;
            var outward = V(MathF.Cos(a), 0.18f * MathF.Sin(a), MathF.Sin(a));
            var at = centre + outward * 158;
            var flat = Vector3.Normalize(V(outward.X, 0, outward.Z));
            return new[] { m.P(Halo, at + flat * 22), m.P(Halo, at + Y * 15), m.P(Halo, at - flat * 22), m.P(Halo, at - Y * 15) };
        }).ToArray();
        for (var j = 0; j < Round; j++)
            for (var q = 0; q < 4; q++)
            {
                var hs = new[] { halo[j][q], halo[(j + 1) % Round][q], halo[(j + 1) % Round][(q + 1) % 4], halo[j][(q + 1) % 4] };
                var mid = hs.Aggregate(Vector3.Zero, (t, h) => t + m.At(h)) / 4;
                var ringAt = (halo[j].Aggregate(Vector3.Zero, (t, h) => t + m.At(h)) + halo[(j + 1) % Round].Aggregate(Vector3.Zero, (t, h) => t + m.At(h))) / 8;
                m.Out(hs, q == 0 || q == 1 ? GoldPale.Colour : Gold.Colour, ringAt);
            }
        return m.ToBody(header);
    }

    // ---- his animation: Sat. Twenty-four beats of 280 ms.
    private static CharacterAnim.Key Pose(int ms, Dictionary<int, Vector3> turns)
    {
        var k = new CharacterAnim.Key { Milliseconds = ms, Step = Vector3.Zero, Bones = Enumerable.Range(0, Bones).Select(_ => (0, Vector3.Zero)).ToList() };
        foreach (var (b, v) in turns) k.Bones[b] = (0, v);
        return k;
    }

    public static CharacterAnim SatAnim()
    {
        var anim = new CharacterAnim { Generic = Sat, Name = "sat", LoopFrame = 0 };
        const int Beats = 24;
        // (how far his hand is up, a beat each: a point made from beat 13 to 19)
        float[] point = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.45f, 0.9f, 1, 0.8f, 1, 0.75f, 0.3f, 0, 0, 0, 0 };
        for (var k = 0; k < Beats; k++)
        {
            var f = k * MathF.Tau / Beats;
            var p = point[k];
            var d = new Dictionary<int, Vector3>
            {
                // breathing: his chest leaning a little, and towards his hand as it rises
                [Chest] = V(1.6f * MathF.Sin(2 * f) + 2 * p, 3 * p, 0.8f * MathF.Sin(f)),
                // his head: nodding as he talks, turning from side to side; a tilt with the point he makes
                [Head] = V(3.2f * MathF.Sin(4 * f) - 1.6f * MathF.Sin(2 * f) - 3 * p, 7 * MathF.Sin(f) + 6 * p, 2 * MathF.Sin(2 * f + 1) + 3 * p),
                // his beard after it
                [Beard] = V(2.6f * MathF.Sin(4 * f - 1.2f) + 2 * p, 0, 2.4f * MathF.Sin(f - 0.9f)),
                // the halo, tipping round
                [Halo] = V(5 * MathF.Sin(f), 15 * k, 5 * MathF.Cos(f)),
                // his left arm: the hand up and out, open; his right a little
                [LeftUpper] = V(-10 * p, 0, -7 * p),
                [LeftFore] = V(-48 * p, -14 * p, -30 * p),
                [RightUpper] = V(-3 * p, 0, 2 * p),
                [RightFore] = V(-12 * p + 1.5f * MathF.Sin(2 * f), 0, 0),
            };
            anim.Keys.Add(Pose(280, d));
        }
        return anim;
    }

    // His entity in a built game folder, known by his body's bytes; -1 when this build hasn't made him (the race file's opener_quiet=:
    // RaceTrackStory.OpenerQuietKeys)
    public static int Find(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(ressPath)) return -1;
        var bodies = HqrArchive.Open(bodyPath);
        var bodyCount = HqrArchive.CountEntries(bodyPath);
        var bytes = Build(Body.Read(bodies.Read(HeaderDonor), 2).Header).Write();
        foreach (var e in Lba2EntityTable.Parse(HqrArchive.Open(ressPath).Read(44)).Entities)
            if (e.Bodies.FirstOrDefault(b => b.Generic == BodyGeneric) is { } first && first.Body < bodyCount && bodies.Read(first.Body).AsSpan().SequenceEqual(bytes))
                return e.Id;
        return -1;
    }

    // ---- into the game folder: his body, his animation and his entity -- or the one this build made already, known by his body's bytes
    public static Made Install(string gameDirectory)
    {
        double x = HeavenDesign.Throne.X, z = HeavenDesign.Throne.Z;
        var y = (int)HeavenDesign.Floor;
        Made None(string why) => new(new List<string> { $"God: {why} -- the monkey monster stands in" }, 275, 0, 0, x, y, z + 1);
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(animPath) || !File.Exists(ressPath)) return None("no BODY.HQR, ANIM.HQR or RESS.HQR");
        var header = Body.Read(HqrArchive.Open(bodyPath).Read(HeaderDonor), 2).Header;
        var built = Build(header);
        var bytes = built.Write();
        var table = HqrArchive.Open(ressPath).Read(44);
        var bodies = HqrArchive.Open(bodyPath);
        var bodyCount = HqrArchive.CountEntries(bodyPath);
        foreach (var e in Lba2EntityTable.Parse(table).Entities)
            if (e.Bodies.FirstOrDefault(b => b.Generic == BodyGeneric) is { } first && first.Body < bodyCount && bodies.Read(first.Body).AsSpan().SequenceEqual(bytes))
                return new(new List<string> { $"God: entity {e.Id} (this build's already)" }, e.Id, BodyGeneric, Sat, x, y, z);
        (table, var entity) = WithNewEntity(table);
        File.WriteAllBytes(bodyPath, HqrWriter.AppendEntry(File.ReadAllBytes(bodyPath), HqrWriter.StoredEntry(bytes)));
        table = Citadel.CitadelProps.WithBodyBox(table, entity, BodyGeneric, bodyCount, BoxOf);
        var animIndex = HqrArchive.CountEntries(animPath);
        File.WriteAllBytes(animPath, HqrWriter.AppendEntry(File.ReadAllBytes(animPath), HqrWriter.StoredEntry(SatAnim().Write(Bones))));
        table = RaceTrackJumpAnim.WithAnim(table, entity, Sat, animIndex);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        File.WriteAllText(Path.Combine(gameDirectory, HqdWriter.SidecarName("BODY.HQR")),
            HqdWriter.Describe(gameDirectory, "BODY.HQR", LBAAssembler.Scenes.SceneGame.Lba2, bodyCount, "God, sat (the cloud over the Elevator Platform)"), System.Text.Encoding.Latin1);
        return new(new List<string> { $"God: entity {entity}, his body BODY.HQR {bodyCount} ({built.Vertices.Count} points, {built.Faces.Count} polygons, {Bones} bones), sat: ANIM.HQR {animIndex} (animation {Sat})" },
            entity, BodyGeneric, Sat, x, y, z);
    }

    // The entity table with a new entity at its end, no records yet (as the dairy ant's)
    private static (byte[] Table, int Entity) WithNewEntity(byte[] table)
    {
        var count = BinaryPrimitives.ReadInt32LittleEndian(table) / 4 - 1;
        var offsets = Enumerable.Range(0, count + 1).Select(i => BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(i * 4))).ToArray();
        var data = table.AsSpan(offsets[0], offsets[count] - offsets[0]).ToArray();
        var result = new byte[(count + 2) * 4 + data.Length + 1];
        for (var i = 0; i <= count; i++) BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(i * 4), offsets[i] + 4);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan((count + 1) * 4), offsets[count] + 4 + 1);
        data.CopyTo(result.AsSpan((count + 2) * 4));
        result[^1] = 255;
        return (result, count);
    }
}
