using System.IO;
using System.Numerics;
using LBAAssembler.Terrain.FrancoFarm;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The hair dryer salesman, modelled (2026-12-09, the quality sweep: LBA1's own 150 points -- boxes for his limbs, a box for his head, the
// engine's spheres for his shoulders and his hair, lines for his eyes -- were far under the retail game's people). The same man on the
// same bones: LBA1's eighteen, each with its parent and its pivot where LBA1 has it, so LBA1's four animations move him as they did; as
// tall and as wide, in the same grey suit with the same blue case and shoes. Round where he is round (his limbs, his trunk, his head:
// rings that share their points, lit smoothly), hard where he is hard (his lapels, his shirt front and tie, his case's flap):
//   - the jacket in three parts as the bones are (chest, waist, skirt), its shoulders balls of its cloth, lapels over a white shirt's V and
//     a red tie with its knot, two buttons, a handkerchief in the breast pocket, the shirt's collar round his neck;
//   - trousers a shade darker, their hems a little wide over round-toed blue shoes;
//   - sleeves with the shirt's cuffs showing, his right hand open at his side with its thumb, his left a fist round the case's handle;
//   - the case: a blue leather case with rounded edges, a flap on its outer side with a brass lock, two brass clasps by its handle;
//   - his head: an egg of a head, a nose, ears, dark eyes under brows, a mouth; brown hair over its top and back and the quetch's knot of
//     it behind in two balls, as LBA1 has it.
// No lines or spheres of the engine's (they are drawn through a body under OpenGL).
internal static partial class HairDryerSalesman
{
    private static readonly Finish Suit = new(3 * 16 + 2, 0.8f), Trousers = new(3 * 16 + 1, 0.8f), Lapel = new(3 * 16 + 3, 0.8f), Shirt = new(3 * 16 + 11, 0.4f), Tie = new(4 * 16 + 4, 0.7f),
        Skin = new(2 * 16 + 3, 0.8f), Hair = new(6 * 16 + 2, 0.6f), HairKnot = new(6 * 16 + 3, 0.6f), Shoe = new(12 * 16 + 1, 0.6f), Case = new(12 * 16 + 2, 0.8f), CaseFlap = new(12 * 16 + 1, 0.7f),
        Brass = new(6 * 16 + 6, 0.8f), Dark = new(3 * 16 + 0, 0.3f), Button = new(3 * 16 + 0, 0.5f), Mouth = new(4 * 16 + 2, 0.4f);

    // the bones LBA1's body must have for the model to sit on them: each one's parent and where its pivot is as he stands
    private static readonly (int Parent, Vector3 Pivot)[] Rig =
    {
        (-1, new(0, 0, 0)), (0, new(0, 100, 0)), (1, new(0, 766, 0)), (2, new(0, 700, 0)), (3, new(-100, 667, 0)), (4, new(-67, 401, 66)), (5, new(-67, 68, -34)),
        (3, new(100, 667, 0)), (7, new(67, 401, 66)), (8, new(67, 68, -34)), (2, new(0, 832, 0)), (10, new(-200, 1032, 0)), (11, new(-200, 832, 0)), (12, new(-220, 632, 20)),
        (10, new(200, 1032, 0)), (14, new(200, 832, 0)), (15, new(220, 632, 20)), (10, new(0, 1132, 0)),
    };

    // LBA1's body is the one the model was made on: its bones' parents and pivots (to a unit or two)
    internal static bool SameRig(Body lba1)
    {
        if (lba1.Bones.Count != Rig.Length) return false;
        var world = lba1.World();
        for (var b = 0; b < Rig.Length; b++)
            if (lba1.Bones[b].Parent != Rig[b].Parent || (b > 0 && Vector3.Distance(world[lba1.Bones[b].Pivot], Rig[b].Pivot) > 3)) return false;
        return true;
    }

    internal static Body Modelled(byte[] header)
    {
        var m = new CarMesh("the hair dryer salesman", Rig.Select(r => r.Parent).ToArray()) { Limit = 1100 };
        Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
        // the bones' own points: the root's two, and each bone's pivot on its parent
        m.Light = 1;
        m.P(0, Vector3.Zero);
        for (var b = 1; b < Rig.Length; b++) m.Pivot(b, m.P(Rig[b].Parent, Rig[b].Pivot));
        m.P(1, new Vector3(0, 766, 0));
        // (a ring round a middle, across x and z; a hard face on a bone)
        int[] Ring(int bone, Vector3 c, float rx, float rz, int n, Finish f) { m.Light = f.Light; return m.Loop(bone, c, X * rx, Z * rz, n, 0.5f); }
        void Wrap(int[] a, int[] b, Finish f, Vector3 inside) => m.Skin(a, b, _ => f.Colour, inside);
        void Face(int bone, Finish f, Vector3 normal, params Vector3[] corners)
        {
            m.Light = f.Light;
            var hs = corners.Select(c => m.P(bone, c)).ToArray();
            m.In(hs, f.Colour, corners.Aggregate(Vector3.Zero, (s, c) => s + c) / corners.Length + normal * 1000);
        }
        int Point(int bone, Vector3 at, Finish f) { m.Light = f.Light; return m.P(bone, at); }
        // (an egg of rings round the y axis, its points shared: half sizes `half` round `c`)
        void Ellipsoid(int bone, Vector3 c, Vector3 half, int n, int rings, Finish f)
        {
            m.Light = f.Light;
            int bottom = m.P(bone, c - Y * half.Y), top = m.P(bone, c + Y * half.Y);
            var r = Enumerable.Range(1, rings - 1).Select(k =>
            {
                var t = -MathF.PI / 2 + MathF.PI * k / rings;
                return m.Loop(bone, c + Y * half.Y * MathF.Sin(t), X * half.X * MathF.Cos(t), Z * half.Z * MathF.Cos(t), n, 0.5f);
            }).ToArray();
            m.Cap(r[0], bottom, f.Colour, c);
            for (var k = 0; k + 1 < r.Length; k++) m.Skin(r[k], r[k + 1], _ => f.Colour, c);
            m.Cap(r[^1], top, f.Colour, c);
        }

        // ---- the jacket's skirt over the hips (bone 3), the seat of the trousers under it
        {
            var a = Ring(3, new Vector3(0, 754, 0), 150, 104, 10, Suit);
            var b = Ring(3, new Vector3(0, 690, 0), 164, 112, 10, Suit);
            var c = Ring(3, new Vector3(0, 634, 0), 170, 116, 10, Suit);
            Wrap(a, b, Suit, new Vector3(0, 720, 0));
            Wrap(b, c, Suit, new Vector3(0, 660, 0));
            var hem = Ring(3, new Vector3(0, 636, 0), 164, 110, 10, Trousers);
            m.Cap(hem, Point(3, new Vector3(0, 650, 0), Trousers), Trousers.Colour, new Vector3(0, 700, 0));
        }
        // ---- the waist (bone 2)
        {
            var a = Ring(2, new Vector3(0, 738, 0), 148, 103, 10, Suit);
            var b = Ring(2, new Vector3(0, 814, 0), 147, 102, 10, Suit);
            Wrap(a, b, Suit, new Vector3(0, 776, 0));
        }
        // ---- the chest (bone 10): the jacket up to its collar, the neck, the shoulders (the jacket's own shoulder line out over the arms'
        // heads and sloping up to the collar: in the game a chest that narrowed under them left the balls standing beside it like a doll's joints)
        (float Y, float Rx, float Rz)[] chest = { (796, 150, 104), (900, 162, 108), (1000, 178, 106), (1052, 206, 98), (1084, 198, 90), (1108, 120, 76), (1128, 56, 54) };
        {
            var rings = chest.Select(c => Ring(10, new Vector3(0, c.Y, 0), c.Rx, c.Rz, 10, Suit)).ToArray();
            for (var k = 0; k + 1 < rings.Length; k++) Wrap(rings[k], rings[k + 1], Suit, new Vector3(0, (chest[k].Y + chest[k + 1].Y) / 2, 0));
            // (the shirt's collar round the neck, the neck up into the head)
            var collar = Ring(10, new Vector3(0, 1128, 0), 56, 54, 10, Shirt);
            var fold = Ring(10, new Vector3(0, 1146, 0), 44, 44, 10, Shirt);
            Wrap(collar, fold, Shirt, new Vector3(0, 1130, 0));
            var n0 = Ring(10, new Vector3(0, 1140, 0), 37, 37, 6, Skin);
            var n1 = Ring(10, new Vector3(0, 1192, 0), 35, 35, 6, Skin);
            Wrap(n0, n1, Skin, new Vector3(0, 1165, 0));
            foreach (var s in new[] { -1f, 1f }) EggKit.Orb(m, 10, new Vector3(s * 198, 1034, 0), 42, Suit, 6, 4);
        }
        // (the jacket's front where the shirt, the tie and the lapels lie on it: how far forward at x and y, and `proud` of it)
        Vector3 Front(float x, float y, float proud)
        {
            var k = 0;
            while (k + 2 < chest.Length && y > chest[k + 1].Y) k++;
            var t = Math.Clamp((y - chest[k].Y) / (chest[k + 1].Y - chest[k].Y), 0, 1);
            float rx = chest[k].Rx + (chest[k + 1].Rx - chest[k].Rx) * t, rz = chest[k].Rz + (chest[k + 1].Rz - chest[k].Rz) * t;
            return new Vector3(x, y, rz * (1 - 0.191f * MathF.Min(1, MathF.Abs(x) / (0.588f * rx))) + proud);
        }
        {
            var up = new Vector3(0, 0.3f, 1);
            // the shirt's V and the tie: its knot, its blade down to a point
            Face(10, Shirt, up, Front(-42, 1124, 4), Front(42, 1124, 4), Front(0, 948, 4));
            Face(10, Tie, up, Front(-15, 1120, 10), Front(15, 1120, 10), Front(10, 1094, 10), Front(-10, 1094, 10));
            Face(10, Tie, up, Front(-10, 1094, 8), Front(10, 1094, 8), Front(16, 990, 8), Front(-16, 990, 8));
            Face(10, Tie, up, Front(-16, 990, 8), Front(16, 990, 8), Front(0, 958, 8));
            // the lapels either side of the V, a lighter fold of the cloth
            foreach (var s in new[] { -1f, 1f })
            {
                Face(10, Lapel, up + X * s * 0.4f, Front(s * 42, 1126, 6), Front(s * 80, 1108, 6), Front(s * 86, 1036, 6), Front(s * 4, 944, 6));
                // a handkerchief's corner in the breast pocket on his left
                if (s > 0) Face(10, Shirt, up, Front(96, 1004, 5), Front(132, 1000, 5), Front(126, 1026, 5), Front(104, 1022, 5));
            }
            // two buttons under the V
            foreach (var y in new[] { 912f, 862f }) EggKit.Rivet(m, 10, Front(0, y, 2), Z, 10, Button, 5);
        }
        // ---- the legs: a thigh (bones 4, 7), a shin (5, 8), a shoe (6, 9)
        foreach (var (s, thigh, shin, foot) in new[] { (-1f, 4, 5, 6), (1f, 7, 8, 9) })
        {
            var x = s * 84;
            var t0 = Ring(thigh, new Vector3(x, 654, 0), 52, 68, 8, Trousers);
            var t1 = Ring(thigh, new Vector3(x, 520, 0), 50, 64, 8, Trousers);
            var t2 = Ring(thigh, new Vector3(x, 404, 0), 46, 60, 8, Trousers);
            Wrap(t0, t1, Trousers, new Vector3(x, 590, 0));
            Wrap(t1, t2, Trousers, new Vector3(x, 460, 0));
            m.Cap(t0, Point(thigh, new Vector3(x, 668, 0), Trousers), Trousers.Colour, new Vector3(x, 600, 0));
            m.Cap(t2, Point(thigh, new Vector3(x, 388, 0), Trousers), Trousers.Colour, new Vector3(x, 450, 0));
            var s0 = Ring(shin, new Vector3(x, 410, 0), 45, 58, 8, Trousers);
            var s1 = Ring(shin, new Vector3(s * 76, 240, -8), 41, 53, 8, Trousers);
            var s2 = Ring(shin, new Vector3(s * 67, 86, -17), 44, 55, 8, Trousers);
            Wrap(s0, s1, Trousers, new Vector3(s * 80, 320, -4));
            Wrap(s1, s2, Trousers, new Vector3(s * 72, 160, -12));
            m.Cap(s0, Point(shin, new Vector3(x, 424, 0), Trousers), Trousers.Colour, new Vector3(x, 360, 0));
            m.Cap(s2, Point(shin, new Vector3(s * 67, 92, -17), Dark), Dark.Colour, new Vector3(s * 67, 140, -17));
            // the shoe: from its heel to its round toe, turned out a little
            var path = new[] { new Vector3(s * 67, 37, -90), new Vector3(s * 70, 41, -36), new Vector3(s * 77, 37, 62), new Vector3(s * 83, 25, 146) };
            var across = new (float U, float V)[] { (33, 33), (40, 39), (46, 31), (34, 21) };
            ModelKit.Tube(m, path, i => across[i].U, 6, _ => Shoe, true, true, X, i => across[i], foot);
        }
        // ---- the arms: an upper arm (bones 11, 14), a forearm with the shirt's cuff (12, 15)
        foreach (var (s, upper, fore) in new[] { (-1f, 11, 12), (1f, 14, 15) })
        {
            ModelKit.Tube(m, new[] { new Vector3(s * 200, 1040, 0), new Vector3(s * 200, 830, 0) }, i => i == 0 ? 40 : 36, 7, _ => Suit, true, true, bone: upper);
            ModelKit.Tube(m, new[] { new Vector3(s * 200, 840, 0), new Vector3(s * 213, 664, 14), new Vector3(s * 215, 652, 15), new Vector3(s * 219, 630, 19) },
                i => i switch { 0 => 36, 1 => 30, 2 => 27, _ => 25 }, 7, i => i < 1 ? Suit : i < 2 ? Dark : Shirt, true, true, bone: fore);
        }
        // ---- his right hand (bone 16): open at his side, the thumb forward
        ModelKit.Tube(m, new[] { new Vector3(219, 634, 20), new Vector3(217, 588, 30), new Vector3(212, 532, 44), new Vector3(208, 504, 52) }, i => 0, 6, _ => Skin, true, true, X,
            i => new (float, float)[] { (16, 24), (19, 36), (15, 30), (9, 17) }[i], 16);
        EggKit.Orb(m, 16, new Vector3(214, 574, 62), 13, Skin, 5, 3, 1.5f, new Vector3(0, -1, 0.5f));
        // ---- his left hand (bone 13): a fist round the case's handle; the case
        {
            ModelKit.Tube(m, new[] { new Vector3(-220, 634, 21), new Vector3(-226, 586, 40), new Vector3(-232, 538, 62), new Vector3(-233, 512, 66) }, i => 0, 6, _ => Skin, true, true, X,
                i => new (float, float)[] { (16, 24), (19, 33), (25, 36), (20, 28) }[i], 13);
            // the handle: an arch over the case's top
            ModelKit.Tube(m, new[] { new Vector3(-233, 468, 14), new Vector3(-233, 506, 22), new Vector3(-233, 523, 44), new Vector3(-233, 525, 66), new Vector3(-233, 523, 88), new Vector3(-233, 506, 110),
                new Vector3(-233, 468, 118) }, 9, 5, Dark, false, false, 13);
            // the case: leather, its edges rounded -- its section (thick and tall) pushed along its length
            const float T = 33, H = 100, R = 12;
            var outline = new[] { new Vector2(-T + R, -H), new Vector2(T - R, -H), new Vector2(T, -H + R), new Vector2(T, H - R), new Vector2(T - R, H), new Vector2(-T + R, H), new Vector2(-T, H - R), new Vector2(-T, -H + R) };
            ModelKit.Plate(m, outline, new Vector3(-233, 366, 66.5f), X, Y, -166.5f, 166.5f, 12, Case, Case, smooth: true, back: true, backBevel: true, backFace: Case, bone: 13);
            // its flap on the outer side, a brass lock at the flap's point; two brass clasps on its top by the handle
            Face(13, CaseFlap, -X, new Vector3(-268, 452, -110), new Vector3(-268, 452, 243), new Vector3(-268, 384, 243), new Vector3(-268, 384, -110));
            Face(13, CaseFlap, -X, new Vector3(-268, 384, -110), new Vector3(-268, 384, 243), new Vector3(-268, 356, 66));
            EggKit.Rivet(m, 13, new Vector3(-269, 372, 66), -X, 13, Brass, 4);
            foreach (var z in new[] { -30f, 163f }) EggKit.Rivet(m, 13, new Vector3(-233, 466, z), Y, 13, Brass, 4);
        }
        // ---- his head (bone 17)
        {
            var c = new Vector3(0, 1250, 2);
            Ellipsoid(17, c, new Vector3(70, 82, 72), 8, 6, Skin);
            // (the head's skin at x and y, and `proud` of it)
            Vector3 On(float x, float y, float proud) => new(x, y, c.Z + 72 * MathF.Sqrt(MathF.Max(0, 1 - x * x / (70f * 70) - (y - c.Y) * (y - c.Y) / (82f * 82))) + proud);
            // his hair over the top and the back, and the quetch's knot of it behind
            Ellipsoid(17, new Vector3(0, 1278, -16), new Vector3(73, 58, 72), 8, 4, Hair);
            EggKit.Orb(m, 17, new Vector3(0, 1298, -100), 44, HairKnot, 6, 4);
            EggKit.Orb(m, 17, new Vector3(0, 1232, -133), 33, Hair, 6, 3);
            // nose, ears
            EggKit.Orb(m, 17, new Vector3(0, 1236, 76), 15, Skin, 5, 3, 1.25f);
            foreach (var s in new[] { -1f, 1f }) EggKit.Orb(m, 17, new Vector3(s * 71, 1246, 0), 16, Skin, 5, 3, 1.3f);
            // eyes under brows, a mouth
            foreach (var s in new[] { -1f, 1f })
            {
                // (an eye: its white either side of a dark pupil, three strips side by side -- nothing lies on another to be sorted wrongly;
                // one dark bar from corner to corner read as dark glasses)
                foreach (var (x0, x1, f) in new[] { (18f, 27f, Shirt), (27f, 38f, Dark), (38f, 46f, Shirt) })
                    Face(17, f, Z + X * s * 0.4f, On(s * x0, 1258, 3), On(s * x1, 1258, 3), On(s * x1, 1271, 3), On(s * x0, 1271, 3));
                Face(17, Hair, Z + X * s * 0.4f, On(s * 14, 1281, 4), On(s * 50, 1278, 4), On(s * 50, 1287, 4), On(s * 14, 1291, 4));
                Face(17, Mouth, Z + X * s * 0.2f, On(0, 1203, 3), On(s * 22, 1206, 3), On(s * 22, 1212, 3), On(0, 1210, 3));
            }
        }
        return m.ToBody(header);
    }
}
