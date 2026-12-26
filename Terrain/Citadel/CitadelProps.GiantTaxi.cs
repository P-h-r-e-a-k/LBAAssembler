using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The giant taxi (the user, 2026-12-01: Otringal's harbour boat, "a large boat stands there as scenery only" -> "a GIANT TAXI that carries
// both Twinsen AND his car: Otringal -> Celebration Island, and Celebration -> the Island of the Francos ... remodel it to look the part";
// 2026-12-02, of a first hull made up by hand: "It's not even the same shape as the reference image I asked you to copy, and the air
// balloon you've added to the top is facing the wrong direction. This is 3D in game, so hopefully you can establish its exact shape then
// add the side detailing. The base of the boat looks similar to the taxi in-game that has a yellow-green balloon above it").
//   - Its hull: the harbour boat itself -- OTRINGAL.OBL's body 64, on its stone plinth in scene 87 -- read from the game folder, every face
//     as it is (the dark decks and castles, the brown flanks, the red band, the band of windows: its texture, a 32 x 32 tile of Otringal's
//     object atlas, copied into the bodies' texture page, RESS.HQR 6, where no body reads), the cradle under it left out, scaled by
//     GiantTaxiScale so that its main deck -- the flat between the stern castle and the prow, open at the sides -- takes Twinsen's car across it.
//   - Over it: the harbour taxi's own balloon (entity 193's body 274: the yellow and green envelope, the tail fins, the propeller at its
//     nose) scaled to the hull as the taxi's is to its boat, pointing the same way -- the propeller over the prow (+z), the fins over the
//     stern -- on ropes down to the castles.
//   - The car ferry's hinged ramps (bones 1, 2 the +x side's halves, 3, 4 the -x side's) along the main deck's open sides: RACEMOD.CPP's
//     car_ferry= lets the quay's side down docked and raises both in flight.
// The body's z along the boat (the prow +z), x across it; its origin under the keel's middle, the main deck GiantTaxiDeck over it, its
// middle at z 0.
internal static partial class CitadelProps
{
    public const int GiantTaxi = 240;
    // the harbour boat (OTRINGAL.OBL 64): its keel's underside, its main deck's height, ends and half width, the first point of its cradle,
    // its band of windows' tile in Otringal's object atlas; scaled 5/4
    private const int PortBoat = 64, BoatKeel = 666, BoatDeck = 2000, BoatDeckFrom = -444, BoatDeckTo = 1111, BoatDeckHalf = 888, BoatCradle = 63,
        BoatTileX = 160, BoatTileY = 0, BoatMid = (BoatDeckFrom + BoatDeckTo) / 2;
    private const float GiantTaxiScale = 1.25f;
    public const int GiantTaxiDeck = (BoatDeck - BoatKeel) * 5 / 4, GiantTaxiHalfWide = BoatDeckHalf * 5 / 4, GiantTaxiDeckHalfLong = (BoatDeckTo - BoatDeckFrom) * 5 / 8,
        GiantTaxiRamp = 900;
    // (the window tile's place in RESS.HQR 6: a block no body's faces read -- ScriptRoundTrip texfree, 2026-12-02)
    private const int TaxiTileX = 32, TaxiTileY = 160, TileSize = 32;
    // the harbour taxi's body (entity 193: 274, its driver aboard) and its balloon's middle; the balloon scaled to the hull, its belly over
    // the stern castle's top
    private const int RetailTaxi = 274;
    private static readonly Vector3 RetailBalloonMiddle = new(0, 3000, 0);
    private const float BalloonScale = 2.0f, BalloonOver = 1500;
    private static readonly int[] BalloonColours = { 101, 128 }, PropellerColours = { 27, 214 };
    private static readonly Finish TaxiRampBoards = new(16 + 3, 0.7f);
    // the helm, on the stern castle's flat top (the boat's 2,666, z -1,888 to -3,000), 832 over the car deck and clear of the car: where its
    // pilot stands, facing the prow, a ship's wheel on its post before him (the user, 2026-12-26: "We need to add a taxi driver for the new
    // taxi we added to Otringal"). He is an actor, GiantTaxiPilot, kept at it by the engine (RACEMOD.CPP ferry_pilot=)
    public const int GiantTaxiHelmY = 2500, GiantTaxiHelmZ = -1900;
    private const int HelmWheelZ = GiantTaxiHelmZ + 270, HelmWheelUp = 400, HelmWheelRadius = 175;
    // the pilot: the harbour taxi's driver (entity 194, his body 0) in a red coat and cap -- the coat's ramp of colours, his and the pilot's
    public const int TaxiDriverEntity = 194, GiantTaxiPilot = 1;
    private const int DriverCoat = 176, PilotCoat = 64;

    public static short[]? GiantTaxiBox(int generic) => generic == GiantTaxi ? new short[] { -1, 0, -1, 1, 1, 1 } : null;

    public static Body BuildGiantTaxi(byte[] header, string gameDirectory)
    {
        var m = new CarMesh("the giant taxi", new[] { -1, 0, 1, 0, 3 }) { Limit = 1100 };
        m.Light = 0.8f;
        var boat = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "OTRINGAL.OBL")).Read(PortBoat), 2, allowStatic: true);
        var taxi = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(RetailTaxi), 2, allowStatic: true);
        PlaceWindowTile(gameDirectory);
        m.Textures = new[] { 0x1F1F0000u | (uint)(TaxiTileY * 256 + TaxiTileX) };

        // ---- the hull: the harbour boat's faces, each with corners of its own (lit as the planes they are), but its cradle's
        var hull = boat.World();
        Vector3 Hull(Vector3 p) => new(p.X * GiantTaxiScale, (p.Y - BoatKeel) * GiantTaxiScale, (p.Z - BoatMid) * GiantTaxiScale);
        foreach (var f in boat.Faces)
        {
            if (f.Points.Any(i => i >= BoatCradle)) continue;
            var hs = f.Points.Select(i => m.P(0, Hull(hull[i]))).ToArray();
            // (its plain faces -- the decks' and castles' dark tops, type 0 -- drawn in their colour as they are, as the boat's are; the
            // rest lit, each face's corners its own: flat as the boat's flat faces are, its flanks and band as Gouraud)
            if (f.Texture is { } t) m.Raw(hs, 0, -1, new FaceTexture(0, t.UV));
            else m.Raw(hs, f.Colour, f.Material == 0 ? 0 : -1);
        }
        var castleTop = boat.Vertices.Count > 0 ? hull.Take(BoatCradle).Max(p => (p.Y - BoatKeel) * GiantTaxiScale) : GiantTaxiDeck;

        // ---- the ramps: a plate out from each side of the main deck at its height, in two halves hinged along the side
        foreach (var side in new[] { 1, -1 })
        {
            int inner = side > 0 ? 1 : 3, outer = inner + 1;
            float y = GiantTaxiDeck - 20, half = GiantTaxiRamp / 2f, along = GiantTaxiDeckHalfLong * 2 - 80;
            m.Light = TaxiRampBoards.Light;
            m.Pivot(inner, m.P(0, new Vector3(side * GiantTaxiHalfWide, y, 0)));
            m.Box(inner, new Vector3(side * (GiantTaxiHalfWide + half / 2f), y, 0), new Vector3(half, 40, along), TaxiRampBoards.Colour);
            m.Pivot(outer, m.P(inner, new Vector3(side * (GiantTaxiHalfWide + half), y, 0)));
            m.Box(outer, new Vector3(side * (GiantTaxiHalfWide + half * 1.5f), y, 0), new Vector3(half, 40, along), TaxiRampBoards.Colour);
        }

        // ---- the balloon: the harbour taxi's envelope, fins and propeller, scaled and lifted over the hull, the way it points kept
        m.Light = 0.8f;
        var parts = taxi.World();
        var middle = new Vector3(0, castleTop + BalloonOver + 1000 * BalloonScale, 0);
        Vector3 Balloon(Vector3 p) => (p - RetailBalloonMiddle) * BalloonScale + middle;
        foreach (var f in taxi.Faces)
        {
            if (!BalloonColours.Contains(f.Colour) && !PropellerColours.Contains(f.Colour)) continue;
            var hs = f.Points.Select(i => m.P(0, Balloon(parts[i]))).ToArray();
            // (the fins are single planes: both sides)
            if (f.Material == 1) m.Both(hs, f.Colour);
            else m.Raw(hs, f.Colour, -1);
        }
        // ---- its ropes: from the castles' corners up to the envelope's belly, the taxi's own rope colour
        var rope = taxi.Lines.Count > 0 ? taxi.Lines[0].Colour : 31;
        var belly = middle.Y - 900 * BalloonScale;
        foreach (var (x, z) in new[] { (1f, -1.0f), (-1f, -1.0f), (1f, 1.0f), (-1f, 1.0f) })
        {
            // (the stern castle's corners aft, the prow's foot forward: clear of the ramps and the car)
            var foot = new Vector3(x * GiantTaxiHalfWide * 0.85f, castleTop - 300, z < 0 ? -GiantTaxiDeckHalfLong - 900 : GiantTaxiDeckHalfLong + 700);
            var head = new Vector3(x * 700 * BalloonScale, belly, z * 1400 * BalloonScale);
            m.SolidLine(m.P(0, foot), m.P(0, head), 24, rope);
        }
        // ---- the ship's wheel at the helm: its post, its rim in eight, four spokes across it, their ends the handles
        {
            const int wood = 27, post = 22;
            var hub = new Vector3(0, GiantTaxiHelmY + HelmWheelUp, HelmWheelZ);
            m.Light = 0.7f;
            m.Box(0, new Vector3(0, GiantTaxiHelmY + (HelmWheelUp + 40) / 2f, HelmWheelZ + 60), new Vector3(100, HelmWheelUp + 40, 70), post);
            m.Light = 0.9f;
            Vector3 On(int k, float r) => hub + new Vector3(MathF.Cos(k * MathF.PI / 4) * r, MathF.Sin(k * MathF.PI / 4) * r, 0);
            for (var k = 0; k < 8; k++) m.Strut(0, On(k, HelmWheelRadius), On(k + 1, HelmWheelRadius), 34, wood);
            for (var k = 0; k < 4; k++) m.Strut(0, On(k, HelmWheelRadius + 70), On(k + 4, HelmWheelRadius + 70), 24, wood);
        }
        return m.ToBody(header);
    }

    // The pilot's body: the harbour taxi's driver's with his coat and cap in PilotCoat's colours, put at the end of BODY.HQR and given to his
    // entity as body GiantTaxiPilot (its box his own body's). What the build's log says of it.
    public static string InstallGiantTaxiPilot(string gameDirectory)
    {
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        if (RaceTrackGuards.BodyOf(table, TaxiDriverEntity, 0) is not { } his) return $"WARNING: the giant taxi's pilot: no entity {TaxiDriverEntity} with a body 0 -- not made";
        var bytes = HqrArchive.Open(bodyPath).Read(his);
        var painted = CitadelOveralls.RecolourPolygons(bytes, DriverCoat, PilotCoat);
        if (painted <= 0) return $"WARNING: the giant taxi's pilot: nothing of colour {DriverCoat} on BODY.HQR {his} -- not made";
        if (RaceTrackGuards.BodyOf(table, TaxiDriverEntity, GiantTaxiPilot) is { } had)
        {
            HqrWriter.ReplaceInFile(bodyPath, had, bytes);
            return $"the giant taxi's pilot: BODY.HQR {had} again";
        }
        var entry = HqrArchive.CountEntries(bodyPath);
        HqrWriter.AppendToFile(bodyPath, bytes);
        HqrWriter.ReplaceInFile(ressPath, 44, RaceTrackBaldinoCar.WithBodyLike(table, TaxiDriverEntity, GiantTaxiPilot, entry, 0));
        return $"the giant taxi's pilot: the harbour taxi's driver (BODY.HQR {his}) in a red coat ({painted} faces), BODY.HQR {entry}, entity {TaxiDriverEntity}'s body {GiantTaxiPilot}";
    }

    // The harbour boat's band of windows (its 32 x 32 tile in Otringal's object atlas) into the bodies' texture page, RESS.HQR 6, at
    // (TaxiTileX, TaxiTileY): no body's faces read there (its colours the island palettes' own: the harbour boat is drawn in them too)
    private static void PlaceWindowTile(string gameDirectory)
    {
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var page = HqrArchive.Open(ressPath).Read(6);
        var atlas = IslandFile.Load(Path.Combine(gameDirectory, "OTRINGAL.ILE")).ObjectTexture;
        var changed = false;
        for (var y = 0; y < TileSize; y++)
            for (var x = 0; x < TileSize; x++)
            {
                var c = atlas[(BoatTileY + y) * 256 + BoatTileX + x];
                ref var at = ref page[(TaxiTileY + y) * 256 + TaxiTileX + x];
                if (at != c) { at = c; changed = true; }
            }
        if (changed) HqrWriter.ReplaceInFile(ressPath, 6, page);
    }
}
