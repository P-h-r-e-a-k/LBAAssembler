using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// De La Fontaine's tanker airship with a car deck (the user, 2026-12-27: "The large boat from the island of the Franco's we need to adopt it
// to allow Twinsen and his car to be transported to the elevator platform"): the game's own -- BODY.HQR 370, entity 257's, two gasbags with
// red fins over a train of cargo pods, the one that stands at the Francos' dock and by the Elevator Platform's lift -- read from the game
// folder and altered:
//   - its two middle pods taken out and a steel car deck put in their place, the cabin and the pod behind it pushed that much forward, the
//     tail that much back;
//   - the car ferry's hinged ramps along the deck's two open sides (bones 1, 2 the +x side's halves, 3, 4 the -x side's: RACEMOD.CPP car_ferry=);
//   - its gasbags hung BagLift higher, so that the car, Twinsen and the camera behind him are under them: on tubes and cables of the ship's
//     own from the pods' roofs. A little smaller (Bag) for the berth at the Elevator Platform, their fins clear of the tower's road;
//   - its two propellers on bones of their own (5 the +x bag's, 6 the -x bag's) at the bags' noses, turned by the engine (ferry_props=).
// The body's z along the ship (its nose +z), x across it; the deck's top Deck over its origin. RaceTrackStory.GasShip flies it.
internal static class GasShip
{
    public const int Ship = 1;
    public const int Deck = 500, DeckHalfWide = 1500, DeckHalfLong = 1000, Ramp = 1200;
    // the first of the propellers' two bones
    public const int Propellers = 5;
    // where the loadmaster stands: on the roof of the pod before the deck, by its rail
    public const int MateX = 820, MateY = PodRoof, MateZ = DeckGap + 330;

    private const int Retail = 370, GondolaBone = 11, PodRoof = 1110;
    private static readonly int[] PlusBag = { 3, 4, 5 }, MinusBag = { 7, 8, 9 };
    private const int PlusPropeller = 6, MinusPropeller = 10;
    // the pods kept: from PodFrom outwards; half the gap left for the deck; the pods' width made the deck's
    private const int PodFrom = 888, DeckGap = 1050;
    private const float PodWider = DeckHalfWide / 1333f;
    private const float Bag = 0.9f, BagLift = 2300;
    private const float BagMiddleX = 1777 * Bag, BagMiddleY = 2888 * Bag + BagLift, BagRadius = 889 * Bag;

    // (the palette's ramps, lit: greys, yellow, and the retail ship's own browns)
    private static readonly Finish Steel = new(3 * 16 + 4, 0.8f), SteelDark = new(3 * 16 + 1, 0.6f), Tube = new(3 * 16 + 5, 0.9f), Yellow = new(6 * 16 + 6, 0.8f),
        Black = new(3 * 16 + 0, 0.3f), Plank = new(16 + 4, 0.7f);
    private const int Cable = 3 * 16 + 2;

    private const string What = "De La Fontaine's airship with a car deck";
    public static (int Entity, string Log) Install(string gameDirectory, bool lookOnly = false) =>
        Citadel.CitadelProps.InstallOwn(gameDirectory, What, new (int, string, Func<byte[], Body>, short[]?)[] { (Ship, "the airship", h => Build(h, gameDirectory), new short[] { -1, 0, -1, 1, 1, 1 }) }, lookOnly);

    public static Body Build(byte[] header, string gameDirectory)
    {
        var m = new CarMesh("De La Fontaine's airship", new[] { -1, 0, 1, 0, 3, 0, 0 }) { Limit = 1700, Rounded = true };
        var retail = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(Retail), 2, allowStatic: true);
        var world = retail.World();
        int BoneOf(int point) => retail.Bones.FindIndex(b => point >= b.Start && point < b.Start + b.Count);
        static Vector3 OfBag(Vector3 p) => new(p.X * Bag, p.Y * Bag + BagLift, p.Z * Bag);

        // ---- the ship's own polygons: the bags and fins, the propellers, the pods kept -- their corners shared as in the game's body, so
        // they are lit as smoothly
        var made = new Dictionary<int, int>();
        int Point(int bone, int i, Vector3 at) => made.TryGetValue(i, out var h) ? h : made[i] = m.P(bone, at);
        m.Pivot(Propellers, m.P(0, OfBag(world[retail.Bones[PlusPropeller].Pivot])));
        m.Pivot(Propellers + 1, m.P(0, OfBag(world[retail.Bones[MinusPropeller].Pivot])));
        m.Light = 1;
        foreach (var f in retail.Faces)
        {
            var from = BoneOf(f.Points[0]);
            int[]? hs = null;
            if (PlusBag.Contains(from) || MinusBag.Contains(from)) hs = f.Points.Select(i => Point(0, i, OfBag(world[i]))).ToArray();
            else if (from is PlusPropeller or MinusPropeller) hs = f.Points.Select(i => Point(from == PlusPropeller ? Propellers : Propellers + 1, i, OfBag(world[i]))).ToArray();
            else if (from == GondolaBone)
            {
                float z0 = f.Points.Min(i => world[i].Z), z1 = f.Points.Max(i => world[i].Z);
                var push = z0 >= PodFrom ? DeckGap - PodFrom : z1 <= -PodFrom ? PodFrom - DeckGap : 0;
                if (push != 0) hs = f.Points.Select(i => Point(0, i, new Vector3(world[i].X * PodWider, world[i].Y, world[i].Z + push))).ToArray();
            }
            if (hs is null) continue;
            m.Raw(hs, f.Colour, f.Material == 0 ? 0 : -1);
        }

        // ---- the deck: a steel frame between the pods, tread plates on it, the car's way across it between two kerbs, its edges marked
        const float wide = DeckHalfWide, along = DeckGap;
        HotelKit.HardBox(m, new Vector3(0, Deck - 70, 0), new Vector3(wide * 2, 130, along * 2), SteelDark, bottom: true);
        HotelKit.Tiles(m, Steel, Vector3.UnitY, new Vector3(-wide + 130, Deck, -along), new Vector3(wide - 130, Deck, -along), new Vector3(wide - 130, Deck, along), new Vector3(-wide + 130, Deck, along),
            8, 5, (i, j) => Steel.Colour + ((i + j) & 1));
        foreach (var x in new[] { -1100f, 0, 1100 }) HotelKit.HardBox(m, new Vector3(x, Deck - 230, 0), new Vector3(150, 200, along * 2), SteelDark);
        foreach (var z in new[] { -720f, 720 }) HotelKit.HardBox(m, new Vector3(0, Deck - 190, z), new Vector3(wide * 2 - 60, 120, 120), SteelDark);
        foreach (var side in new[] { 1, -1 })
        {
            // (black and yellow along each open edge)
            for (var k = 0; k < 14; k++)
            {
                float z0 = -along + k * (along * 2 / 14), z1 = z0 + along * 2 / 14, x0 = side * (wide - 130), x1 = side * wide;
                HotelKit.Face(m, (k & 1) == 0 ? Yellow : Black, Vector3.UnitY, new(x0, Deck, z0), new(x1, Deck, z0), new(x1, Deck, z1), new(x0, Deck, z1));
            }
            // (the kerbs the car stands between, a lamp's post at each corner, eyes to lash it down)
            HotelKit.BevelBox(m, new Vector3(0, Deck + 40, side * (along - 90)), new Vector3(wide * 2 - 320, 80, 90), 16, Yellow);
            for (var k = -1; k <= 1; k += 2)
            {
                var post = new Vector3(k * (wide - 70), Deck, side * (along - 60));
                HotelKit.Turned(m, post, new[] { (46f, 0f), (26f, 44f), (26f, 440f), (0f, 480f) }, 6, Tube);
                m.Light = 1;
                HotelKit.Orb(m, post + new Vector3(0, 520, 0), 52, new Finish(4 * 16 + 9, 0.8f), 6, 3);
            }
        }

        // ---- the ramps: as the car ferry's, a plate out from each open side at the deck's height, in two halves hinged along the side
        m.Rounded = false;
        foreach (var side in new[] { 1, -1 })
        {
            int inner = side > 0 ? 1 : 3, outer = inner + 1;
            float y = Deck - 20, half = Ramp / 2f, length = along * 2 - 90;
            m.Light = Steel.Light;
            m.Pivot(inner, m.P(0, new Vector3(side * wide, y, 0)));
            m.Box(inner, new Vector3(side * (wide + half / 2), y, 0), new Vector3(half, 40, length), Steel.Colour);
            m.Pivot(outer, m.P(inner, new Vector3(side * (wide + half), y, 0)));
            m.Box(outer, new Vector3(side * (wide + half * 1.5f), y, 0), new Vector3(half, 40, length), Steel.Colour);
            // (battens for the wheels, the lip yellow)
            m.Light = SteelDark.Light;
            foreach (var (bone, at) in new[] { (inner, 0.3f), (inner, 0.7f), (outer, 1.2f), (outer, 1.55f) })
                m.Box(bone, new Vector3(side * (wide + half * at), y + 24, 0), new Vector3(50, 14, length - 40), SteelDark.Colour);
            m.Light = Yellow.Light;
            m.Box(outer, new Vector3(side * (wide + Ramp - 40), y + 6, 0), new Vector3(80, 44, length), Yellow.Colour);
        }
        m.Rounded = true;

        // ---- what holds the bags: three tubes across between them, props up to the outer two from the pods' roofs, cables from the pods'
        // corners up round each bag's belly
        void Bar(Vector3 a, Vector3 b, float thick, Finish f) { m.Light = f.Light; m.Strut(0, a, b, thick, f.Colour); }
        const float front = 1650, inside = BagMiddleX - BagRadius * 0.92f;
        foreach (var z in new[] { -front, 0, front }) Bar(new Vector3(-inside, BagMiddleY, z), new Vector3(inside, BagMiddleY, z), 124, Tube);
        Bar(new Vector3(0, BagMiddleY, -front - 260), new Vector3(0, BagMiddleY, front + 260), 148, Tube);
        foreach (var z in new[] { -1f, 1 })
            foreach (var x in new[] { -1f, 1 })
            {
                Bar(new Vector3(x * 620, PodRoof - 20, z * (DeckGap + 440)), new Vector3(x * 40, BagMiddleY, z * front), 88, Tube);
                foreach (var (dz, up) in new[] { (DeckGap + 120f, 700f), (DeckGap + 1750f, 2500f) })
                {
                    var foot = new Vector3(x * (DeckHalfWide - 190), PodRoof - 10, z * dz);
                    m.Light = 0.7f;
                    m.SolidLine(m.P(0, foot), m.P(0, new Vector3(x * (BagMiddleX + BagRadius * 0.35f), BagMiddleY - BagRadius * 0.9f, z * up)), 24, Cable);
                    m.SolidLine(m.P(0, foot), m.P(0, new Vector3(x * (BagMiddleX - BagRadius * 0.6f), BagMiddleY - BagRadius * 0.75f, z * up)), 24, Cable);
                }
            }
        // (the loadmaster's rail round the roof of the pod before the deck)
        {
            float z0 = DeckGap + 60, z1 = DeckGap + 830, x = DeckHalfWide - 90, up = 430;
            var corners = new[] { new Vector3(-x, PodRoof, z1), new(-x, PodRoof, z0), new(x, PodRoof, z0), new(x, PodRoof, z1) };
            foreach (var c in corners.Append(new Vector3(0, PodRoof, z0))) Bar(c - new Vector3(0, 30, 0), c + new Vector3(0, up, 0), 40, Tube);
            for (var k = 0; k < 3; k++)
                foreach (var h in new[] { up * 0.55f, up }) Bar(corners[k] + new Vector3(0, h, 0), corners[k + 1] + new Vector3(0, h, 0), 32, Tube);
        }
        return m.ToBody(header);
    }
}
