using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Zoe singing in the shower, seen through the bathroom's window from the yard (the user, 2026-12-20: "When we added in the bathroom we
// removed a window that still exists on the outside of the house, let's add the window into the bathroom, I think it'll sit between the
// shower and the toilet. Let's have the window slightly ajar and add an Easter egg to allow Twinsen to peak in from outside, if he does so
// he'll see Zoe in the shower singing and steam coming up. We should add a sound effect of Zoe singing also"). Her body in the shower
// (ZoeShowerBody, her entity's) is her own everyday one undressed -- her outfit and her shoes her skin, plain as a mannequin's -- with her
// pregnancy bump, her hair in its own bun (the user, 2026-12-20, of the first one, in a towel: "The modelling work looks very flat. Zoe's
// body looks grey. We need to make sure we model in her pregnancy bumb. Let's add some soap bubbles for her modesty, or potentially have the
// middle section of the shower opaque so we can see her legs, shoulders and head"; of the soap suds that followed: "The soap suds look
// ridiculous they're not natural at all, let's have her totally [nude] instead"; and of the shower cap: "Let's remove her shower cap").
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
            return $"Zoe in the shower: her body {ZoeShowerBody} (her bump) as BODY.HQR {had} again";
        }
        var entry = HqrArchive.CountEntries(bodyPath);
        HqrWriter.AppendToFile(bodyPath, bytes);
        table = RaceTrackBaldinoCar.WithBodyLike(table, ZoeEntity, ZoeShowerBody, entry, 0);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return $"Zoe in the shower: her body {ZoeShowerBody} (her bump) as BODY.HQR {entry}, entity {ZoeEntity}";
    }
    // her colours (BODY.HQR 26): the dress, her skin, her shoes; her bones: hips, chest, head; her bun's three spheres hang off the head
    private const int Dress = 64, Skin = 32, Shoes = 128;
    private const int Hips = 2, Chest = 3, Head = 12, Shins0 = 9, Shins1 = 11, Foot0 = 19, Foot1 = 20;
    // her knees (her outfit's: bones 8 and 10, 132 across and 200 deep -- its hem's width) drawn in to a leg's, round each one's middle
    private const int Thigh0 = 8, Thigh1 = 10;
    private const float KneeWide = 0.72f, KneeDeep = 0.6f;
    // her bump: a dome out of her belly's front (+z) over her hips' bone -- its middle, its half width and height, its rim inside her, its
    // front (her outfit's own front there 179, her chest's 79-99; her sides at her waist +-100)
    private const float BumpY = 665, BumpHalfWide = 88, BumpHalfHigh = 150, BumpRimZ = 40, BumpFrontZ = 215;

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

        body.Lit = true;
        body.LimitOverride = Body.RacingLimit;
        return body.Write();
    }
}
