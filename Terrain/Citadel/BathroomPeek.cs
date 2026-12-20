using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Zoe singing in the shower, seen through the bathroom's window from the yard (the user, 2026-12-20: "When we added in the bathroom we
// removed a window that still exists on the outside of the house, let's add the window into the bathroom, I think it'll sit between the
// shower and the toilet. Let's have the window slightly ajar and add an Easter egg to allow Twinsen to peak in from outside, if he does so
// he'll see Zoe in the shower singing and steam coming up. We should add a sound effect of Zoe singing also"). Her body in the shower
// (ZoeShowerBody, her entity's) is her own everyday one undressed -- her outfit and her shoes her skin -- with her pregnancy bump, kept decent
// by soap suds over her chest and round her hips, her hair tucked into a frilled shower cap (the user, 2026-12-20, of the first one, in a
// towel: "The modelling work looks very flat. Zoe's body looks grey. We need to make sure we model in her pregnancy bumb. Let's add some
// soap bubbles for her modesty, or potentially have the middle section of the shower opaque so we can see her legs, shoulders and head").
// Written lit -- each point's normal, Gouraud polygons: read and written as it was, a body has none and every polygon is drawn flat in its
// one colour (the towel's flat grey). The story's peek (RaceTrackStory.Eggs.Bathroom) shows her in it, behind the shower's glass.
internal static class BathroomPeek
{
    public const int ZoeEntity = CitadelSpanking.ZoeEntity, ZoeShowerBody = 10;
    // (her everyday body, her entity's body 0 -- the build's own entry for it is looked up, RaceTrackGuards.BodyOf; this the retail one)
    public const int ZoeSourceBody = 26;
    // her song (sounds\House\zoeSinging.wav: RaceSounds.HouseSound) and where she stands: on the shower's tray (CitadelProps.ShowerTray)
    public const string SongRecording = "zoeSinging";
    public const int TrayTop = 72;

    // Her body in the shower appended to BODY.HQR (its entry again on a second pass) and her entity told of it as ZoeShowerBody, its
    // record her everyday body's (its box)
    public static string Install(string gameDirectory)
    {
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        if (!File.Exists(ressPath) || !File.Exists(bodyPath)) return "WARNING: Zoe in the shower: no RESS.HQR or BODY.HQR -- not made";
        var table = HqrArchive.Open(ressPath).Read(44);
        var zoe = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == ZoeEntity);
        if (zoe is null || zoe.Bodies.All(b => b.Generic != 0)) return $"WARNING: Zoe in the shower: no entity {ZoeEntity} with a body 0 -- not made";
        var bodies = HqrArchive.Open(bodyPath);
        var bytes = ZoeInShower(bodies.Read(RaceTrackGuards.BodyOf(table, ZoeEntity, 0) ?? ZoeSourceBody));
        if (RaceTrackGuards.BodyOf(table, ZoeEntity, ZoeShowerBody) is { } had)
        {
            HqrWriter.ReplaceInFile(bodyPath, had, bytes);
            return $"Zoe in the shower: her body {ZoeShowerBody} (soap suds, her bump, a shower cap) as BODY.HQR {had} again";
        }
        var entry = HqrArchive.CountEntries(bodyPath);
        HqrWriter.AppendToFile(bodyPath, bytes);
        table = RaceTrackBaldinoCar.WithBodyLike(table, ZoeEntity, ZoeShowerBody, entry, 0);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return $"Zoe in the shower: her body {ZoeShowerBody} (soap suds, her bump, a shower cap) as BODY.HQR {entry}, entity {ZoeEntity}";
    }
    // her colours (BODY.HQR 26): the dress, her skin, her shoes; her bones: hips, chest, head; her bun's three spheres hang off the head
    private const int Dress = 64, Skin = 32, Shoes = 128;
    private const int Hips = 2, Chest = 3, Head = 12, Shins0 = 9, Shins1 = 11, Foot0 = 19, Foot1 = 20;
    // lit, a polygon's colour climbs as many steps of its ramp as its points' light (up to 9 at a light scale of 1, 15 at 1.6): her own
    // colours at their ramps' feet take the whole of it; the cap the reds' ramp from a dark red up into its pinks, its frill a step lighter,
    // and the suds high in the greys' -- pale grey in their shade, white in the light (from the ramp's 6 they were stones) -- each held
    // inside its ramp: the cap to a light scale of 1, the suds to 0.75
    private const int Cap = 4 * 16 + 4, CapFrill = 4 * 16 + 5, Suds = 3 * 16 + 8;
    private const float MaxAddedLight = 1f, MaxSudsLight = 0.75f;
    // her knees (her outfit's: bones 8 and 10, 132 across and 200 deep -- its hem's width) drawn in to a leg's, round each one's middle
    private const int Thigh0 = 8, Thigh1 = 10;
    private const float KneeWide = 0.72f, KneeDeep = 0.6f;
    // her bump: a dome out of her belly's front (+z) over her hips' bone -- its middle, its half width and height, its rim inside her, its
    // front (her outfit's own front there 179, her chest's 79-99; her sides at her waist +-100)
    private const float BumpY = 665, BumpHalfWide = 88, BumpHalfHigh = 150, BumpRimZ = 40, BumpFrontZ = 215;
    // her chest's and her hips' girths (their points' spans at those heights): the suds round them
    private static readonly (float Y, float HalfWide, float Front, float Back, float MidZ) Bust = (890, 118, 95, 106, -7), Waist = (515, 166, 140, 133, 0);

    internal static byte[] ZoeInShower(byte[] herBody)
    {
        var body = Body.Read(herBody, 2);
        var world = body.World().ToList();
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        var skinMaterial = body.Faces.FirstOrDefault(f => f.Colour == Skin && BoneOf(f.Points[0]) == Head)?.Material ?? -1;
        for (var i = 0; i < body.Faces.Count; i++)
        {
            var f = body.Faces[i];
            // (her outfit -- all but its bits on her head -- and her shoes her skin, lit as her skin is)
            if (f.Colour == Shoes || (f.Colour == Dress && BoneOf(f.Points[0]) != Head))
                body.Faces[i] = f with { Colour = Skin, Material = -1, Texture = null };
        }
        // (her legs out of the gown's column: each knee's points drawn in round its middle)
        foreach (var thigh in new[] { Thigh0, Thigh1 })
        {
            var bn = body.Bones[thigh];
            var knee = Enumerable.Range(bn.Start, bn.Count).ToArray();
            float mx = knee.Average(p => world[p].X), mz = (knee.Min(p => world[p].Z) + knee.Max(p => world[p].Z)) / 2;
            foreach (var p in knee) world[p] = new Vector3(mx + (world[p].X - mx) * KneeWide, world[p].Y, mz + (world[p].Z - mz) * KneeDeep);
        }
        body.SetWorld(world.ToArray());
        // her bun tucked into the cap: its spheres gone (a sphere is drawn flat in its colour, no light: beside the lit cap it was a red blot)
        var head = body.Bones[Head];
        bool UnderHead(int b) { while (b > Head) b = body.Bones[b].Parent; return b == Head; }
        body.Spheres.RemoveAll(sp => BoneOf(sp.Point) is var bp && bp > Head && UnderHead(bp));
        // the cap: a dome over her head's top from her brow, rings of points round it, puffed; a frill round its edge, scalloped
        var own = world.Skip(head.Start).Take(head.Count).ToArray();
        var lo = new Vector3(own.Min(p => p.X), own.Min(p => p.Y), own.Min(p => p.Z));
        var hi = new Vector3(own.Max(p => p.X), own.Max(p => p.Y), own.Max(p => p.Z));
        float cx = (lo.X + hi.X) / 2, cz = (lo.Z + hi.Z) / 2 - 24, rx = (hi.X - lo.X) / 2 + 26, rz = (hi.Z - lo.Z) / 2 + 30;
        float brow = hi.Y - 22, top = hi.Y + 70;
        var cap = new List<Vector3>();
        var capFaces = new List<(int[] Points, int Colour)>();
        const int Round = 12, Rings = 4;
        var rings = new int[Rings + 1][];
        for (var r = 0; r <= Rings; r++)
        {
            // (from the brow (r 0) up over the crown: the dome's angle from its rim)
            var a = r / (float)(Rings + 1) * MathF.PI / 2;
            float spread = MathF.Cos(a), rise = MathF.Sin(a);
            rings[r] = new int[Round];
            for (var k = 0; k < Round; k++)
            {
                var t = k * MathF.Tau / Round;
                // (the back of the cap lower than its front, over the bun; puffed out a little between the gathers)
                var back = MathF.Max(0, -MathF.Cos(t));
                var puff = 1 + 0.06f * MathF.Cos(3 * t) * spread;
                cap.Add(new Vector3(cx + rx * puff * spread * MathF.Sin(t), brow - 160 * back * (1 - rise) + (top - brow) * rise, cz + rz * puff * spread * MathF.Cos(t)));
                rings[r][k] = cap.Count - 1;
            }
        }
        var crown = cap.Count; cap.Add(new Vector3(cx, top + 18, cz));
        var inside = new Vector3(cx, (brow + top) / 2, cz);
        for (var r = 0; r < Rings; r++)
            for (var k = 0; k < Round; k++)
                capFaces.Add((CitadelPyjamas.Outward(cap, new[] { rings[r][k], rings[r][(k + 1) % Round], rings[r + 1][(k + 1) % Round], rings[r + 1][k] }, inside), Cap));
        for (var k = 0; k < Round; k++)
            capFaces.Add((CitadelPyjamas.Outward(cap, new[] { rings[Rings][k], rings[Rings][(k + 1) % Round], crown }, inside), Cap));
        // (the frill: a band out and down from the rim, its lower edge scalloped -- every other point further out and lower)
        var frill = new int[Round * 2];
        for (var k = 0; k < Round * 2; k++)
        {
            var t = k * MathF.Tau / (Round * 2);
            var back = MathF.Max(0, -MathF.Cos(t));
            var out1 = k % 2 == 0 ? 30f : 16f;
            cap.Add(new Vector3(cx + (rx + out1) * MathF.Sin(t), brow - 160 * back - (k % 2 == 0 ? 20 : 10), cz + (rz + out1) * MathF.Cos(t)));
            frill[k] = cap.Count - 1;
        }
        for (var k = 0; k < Round; k++)
        {
            int a = rings[0][k], b = rings[0][(k + 1) % Round];
            int f0 = frill[2 * k], f1 = frill[2 * k + 1], f2 = frill[(2 * k + 2) % (Round * 2)];
            var mid = (cap[a] + cap[b]) / 2 + new Vector3(0, 40, 0);
            var shift = new Vector3(cx, brow + 40, cz);
            capFaces.Add((CitadelPyjamas.Outward(cap, new[] { a, f1, f0 }, shift), CapFrill));
            capFaces.Add((CitadelPyjamas.Outward(cap, new[] { a, b, f2, f1 }, shift), CapFrill));
        }
        body = CitadelPyjamas.AddToBone(body, world, Head, cap, capFaces);

        // her bump: rings of an ellipsoid's front half from its rim (inside her) to its front
        var bump = new List<Vector3>();
        var bumpFaces = new List<(int[] Points, int Colour)>();
        const int BumpRound = 16, BumpRings = 5;
        var bumpRings = new int[BumpRings][];
        for (var r = 0; r < BumpRings; r++)
        {
            var a = r / (float)BumpRings * MathF.PI / 2;
            bumpRings[r] = new int[BumpRound];
            for (var k = 0; k < BumpRound; k++)
            {
                var t = k * MathF.Tau / BumpRound;
                bump.Add(new Vector3(BumpHalfWide * MathF.Cos(a) * MathF.Sin(t), BumpY + BumpHalfHigh * MathF.Cos(a) * MathF.Cos(t), BumpRimZ + (BumpFrontZ - BumpRimZ) * MathF.Sin(a)));
                bumpRings[r][k] = bump.Count - 1;
            }
        }
        var bumpTip = bump.Count; bump.Add(new Vector3(0, BumpY, BumpFrontZ));
        var bumpInside = new Vector3(0, BumpY, BumpRimZ - 60);
        for (var r = 0; r < BumpRings - 1; r++)
            for (var k = 0; k < BumpRound; k++)
                bumpFaces.Add((CitadelPyjamas.Outward(bump, new[] { bumpRings[r][k], bumpRings[r][(k + 1) % BumpRound], bumpRings[r + 1][(k + 1) % BumpRound], bumpRings[r + 1][k] }, bumpInside), Skin));
        for (var k = 0; k < BumpRound; k++)
            bumpFaces.Add((CitadelPyjamas.Outward(bump, new[] { bumpRings[BumpRings - 1][k], bumpRings[BumpRings - 1][(k + 1) % BumpRound], bumpTip }, bumpInside), Skin));
        body = CitadelPyjamas.AddToBone(body, world, Hips, bump, bumpFaces);

        // the suds: blobs of foam -- a band over her chest, a second row under it and a smaller one over it (her shoulders bare above
        // them); a ring round her hips, under her bump, and more over her front below it
        var chestSuds = new List<Vector3>();
        var chestFaces = new List<(int[] Points, int Colour)>();
        foreach (var (deg, dy, r) in new (float, float, float)[] { (-80, 0, 36), (-52, 4, 42), (-26, -4, 40), (0, 2, 44), (26, -4, 40), (52, 4, 42), (80, 0, 36),
                                                                    (-38, -42, 32), (-12, -46, 30), (12, -46, 30), (38, -42, 32),
                                                                    (-45, 44, 28), (-15, 48, 26), (15, 48, 26), (45, 44, 28) })
            Blob(chestSuds, chestFaces, OnGirth(Bust, deg, dy, r), r);
        body = CitadelPyjamas.AddToBone(body, world, Chest, chestSuds, chestFaces);
        var hipSuds = new List<Vector3>();
        var hipFaces = new List<(int[] Points, int Colour)>();
        for (var k = 0; k < 10; k++) Blob(hipSuds, hipFaces, OnGirth(Waist, k * 36, k % 2 == 0 ? 0 : 10, k % 2 == 0 ? 48 : 42), k % 2 == 0 ? 48 : 42);
        foreach (var (deg, dy, r) in new (float, float, float)[] { (-30, -52, 40), (0, -58, 44), (30, -52, 40), (-14, -100, 32), (14, -100, 32), (-50, 40, 34), (50, 40, 34) })
            Blob(hipSuds, hipFaces, OnGirth(Waist with { HalfWide = Waist.HalfWide - 20, Front = Waist.Front - 14 }, deg, dy, r), r);
        body = CitadelPyjamas.AddToBone(body, world, Hips, hipSuds, hipFaces);

        // (the cap and the suds held to a light scale of 1, in their ramps; the rest -- her skin, her bump -- as her own)
        if (body.LightScale is { } scales)
        {
            var held = body.Faces.Where(f => f.Colour is Cap or CapFrill).SelectMany(f => f.Points).ToHashSet();
            var suds = body.Faces.Where(f => f.Colour == Suds).SelectMany(f => f.Points).ToHashSet();
            for (var p = 0; p < scales.Length; p++)
            {
                if (held.Contains(p) && scales[p] > MaxAddedLight) scales[p] = MaxAddedLight;
                if (suds.Contains(p) && scales[p] > MaxSudsLight) scales[p] = MaxSudsLight;
            }
        }
        body.Lit = true;
        body.LimitOverride = Body.RacingLimit;
        return body.Write();
    }

    // a point round a girth at `deg` from her front (+z) towards her left (+x), `dy` up from it, out of her by most of a blob's `r`
    private static Vector3 OnGirth((float Y, float HalfWide, float Front, float Back, float MidZ) g, float deg, float dy, float r)
    {
        var t = deg * MathF.PI / 180;
        float s = MathF.Sin(t), c = MathF.Cos(t);
        var depth = c >= 0 ? g.Front : g.Back;
        var surface = new Vector3(g.HalfWide * s, g.Y + dy, g.MidZ + depth * c);
        var outward = Vector3.Normalize(new Vector3(s / g.HalfWide, 0, c / depth));
        return surface + outward * r * 0.45f;
    }

    // a blob of foam round `c`, `r` across: a squashed ball of two rings of six and its two poles, lit (three rings, 36 polygons a blob,
    // had her at 1,595 polygons of the engine's 2,000)
    private static void Blob(List<Vector3> points, List<(int[] Points, int Colour)> faces, Vector3 c, float r)
    {
        const int Ring = 6, Rings = 2;
        var top = points.Count; points.Add(c + new Vector3(0, r * 0.85f, 0));
        var rings = new int[Rings][];
        for (var i = 0; i < Rings; i++)
        {
            var a = (i + 1) / (float)(Rings + 1) * MathF.PI;
            rings[i] = new int[Ring];
            for (var k = 0; k < Ring; k++)
            {
                // (each ring turned half a step from the last: rounder at a glance)
                var t = (k + (i % 2) * 0.5f) * MathF.Tau / Ring;
                points.Add(c + new Vector3(r * MathF.Sin(a) * MathF.Sin(t), r * 0.85f * MathF.Cos(a), r * MathF.Sin(a) * MathF.Cos(t)));
                rings[i][k] = points.Count - 1;
            }
        }
        var bottom = points.Count; points.Add(c - new Vector3(0, r * 0.85f, 0));
        for (var k = 0; k < Ring; k++)
        {
            faces.Add((CitadelPyjamas.Outward(points, new[] { top, rings[0][k], rings[0][(k + 1) % Ring] }, c), Suds));
            faces.Add((CitadelPyjamas.Outward(points, new[] { bottom, rings[Rings - 1][(k + 1) % Ring], rings[Rings - 1][k] }, c), Suds));
        }
        // (between turned rings: two triangles a step, each ring's point to the next ring's two either side of it)
        for (var i = 0; i < Rings - 1; i++)
            for (var k = 0; k < Ring; k++)
            {
                int a0 = rings[i][k], a1 = rings[i][(k + 1) % Ring];
                int b0 = i % 2 == 0 ? rings[i + 1][k] : rings[i + 1][(k + 1) % Ring];
                int b1 = i % 2 == 0 ? rings[i + 1][(k + Ring - 1) % Ring] : rings[i + 1][k];
                faces.Add((CitadelPyjamas.Outward(points, new[] { a0, a1, b0 }, c), Suds));
                faces.Add((CitadelPyjamas.Outward(points, new[] { a0, b0, b1 }, c), Suds));
            }
    }
}
