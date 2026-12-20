using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Zoe singing in the shower, seen through the bathroom's window from the yard (the user, 2026-12-20: "When we added in the bathroom we
// removed a window that still exists on the outside of the house, let's add the window into the bathroom, I think it'll sit between the
// shower and the toilet. Let's have the window slightly ajar and add an Easter egg to allow Twinsen to peak in from outside, if he does so
// he'll see Zoe in the shower singing and steam coming up. We should add a sound effect of Zoe singing also"). Her body in the shower
// (ZoeShowerBody, her entity's) is her own everyday one, kept decent the cartoon way: her long red outfit a white bath towel wrapped from
// under her arms to her knees -- her shoulders and her legs below it bare, her shoes off -- her hair tucked into a frilled pink shower cap. The story's peek
// (RaceTrackStory.Eggs.Bathroom) shows her in it, behind the shower's glass.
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
            return $"Zoe in the shower: her body {ZoeShowerBody} (a towel, a shower cap) as BODY.HQR {had} again";
        }
        var entry = HqrArchive.CountEntries(bodyPath);
        HqrWriter.AppendToFile(bodyPath, bytes);
        table = RaceTrackBaldinoCar.WithBodyLike(table, ZoeEntity, ZoeShowerBody, entry, 0);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return $"Zoe in the shower: her body {ZoeShowerBody} (a towel, a shower cap) as BODY.HQR {entry}, entity {ZoeEntity}";
    }
    // her colours (BODY.HQR 26): the dress, her skin, her shoes; her bones: hips, chest, head; her bun's three spheres hang off the head
    private const int Dress = 64, Skin = 32, Shoes = 128;
    private const int Hips = 2, Chest = 3, Head = 12, Shins0 = 9, Shins1 = 11, Foot0 = 19, Foot1 = 20;
    // the towel: the greys' ramp high, white in the bathroom's light (the ramp's 5, the hotel pyjamas', came out a dark olive in the
    // shower -- 2026-12-20); the cap the reds' ramp high, lit up into its pinks, its
    // frill a shade lighter (her own colours are each at their ramp's foot: the light climbs the whole of it)
    private const int Towel = 3 * 16 + 9, Cap = 4 * 16 + 9, CapFrill = 4 * 16 + 10;
    // (the towel's edges, by a polygon's middle over her feet: its top straight across under her arms, its hem at her knees -- her outfit
    // runs from her shoulders to her ankles)
    private const float TowelTop = 905, TowelHem = 250;

    internal static byte[] ZoeInShower(byte[] herBody)
    {
        var body = Body.Read(herBody, 2);
        var world = body.World().ToList();
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        var skinMaterial = body.Faces.FirstOrDefault(f => f.Colour == Skin && BoneOf(f.Points[0]) == Head)?.Material ?? -1;
        for (var i = 0; i < body.Faces.Count; i++)
        {
            var f = body.Faces[i];
            var bone = BoneOf(f.Points[0]);
            if (f.Colour != Shoes && (f.Colour != Dress || bone == Head)) continue;
            // (her feet bare, her shins under the towel's hem, her shoulders over its top)
            var y = f.Points.Average(p => world[p].Y);
            body.Faces[i] = f.Colour == Shoes || bone is Shins0 or Shins1 or Foot0 or Foot1 || y < TowelHem || y > TowelTop
                ? f with { Colour = Skin, Material = skinMaterial, Texture = null }
                : f with { Colour = Towel, Material = -1, Texture = null };
        }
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
        return body.Write();
    }
}
