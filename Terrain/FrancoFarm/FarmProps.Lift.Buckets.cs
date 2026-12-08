using System.Numerics;
using LbaBodyStudio;
using P = LBAAssembler.Terrain.FrancoFarm.FarmProps.LiftPlan;

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift's buckets: a galvanised tub, oval (longer between the chains than across), its sides flaring a little to a rolled rim, a
// hoop pressed round its middle, its bottom rounded; a lug at each end up to the pin it hangs on, the pin out to the chain (its origin: the
// pivot, between the pins). Full: a heap of the ants' muck over the rim, lumps and straw in it. Empty: its inside dark, a smear of muck at
// the bottom. Tipping (the tripper at the head has turned it over on its pins, its mouth east and down): the muck sliding out over the lip
// and falling in a stream into the head's hopper below.
internal static partial class FarmProps
{
    public enum LiftBucketLook { Full, Empty, Tipping }

    internal static partial class LiftKit
    {
    public static Body Bucket(byte[] header, LiftBucketLook look)
    {
        var name = $"the manure lift's bucket ({look})";
        var m = Mesh(name);
        const float rx = P.BucketRx, rz = P.BucketRz, rim = P.BucketRim, bottom = P.BucketBottom;
        // ---- the tub: its outside up to the rim, the rim rolled, its inside down to the bottom (the inside's faces face in: seen through
        // the mouth). Profile: (scale of the rim's oval, height)
        var profile = new (float R, float Y)[]
        {
            (0, bottom), (0.6f, bottom), (0.74f, bottom + 12), (0.82f, bottom + 40), (0.9f, -290), (0.92f, -250), (0.98f, -246), (0.98f, -204),
            (0.94f, -200), (0.98f, -110), (1.0f, rim - 20), (1.09f, rim - 16), (1.09f, rim + 4), (1.0f, rim + 6), (0.95f, rim - 20),
            (0.86f, -220), (0.72f, bottom + 50), (0, bottom + 40),
        };
        Finish Band(int k) => k switch
        {
            >= 14 => GalvInside,
            >= 10 and <= 13 => new Finish(11 * 16 + 5, 1.0f),   // the rim, bright where it rolls over
            5 or 6 or 7 => new Finish(11 * 16 + 3, 1.0f),        // the hoop
            _ => Galv,
        };
        HotelKit.Lathe(m, Vector3.Zero, Y, X * rx, Z * rz, profile, 10, Band, 0.5f);
        // ---- the lugs at its ends, up to the pins; the pins out to the chains, a washer and a split pin's head on each
        foreach (var s in new[] { -1f, 1f })
        {
            Bevel(m, new Vector3(-55, -170, s * (rz + 4) - 14), new Vector3(55, 40, s * (rz + 4) + 14), 10, GalvDark);
            Stud(m, new Vector3(-30, -130, s * (rz + 18)), s * Z, 13, GalvDark);
            Stud(m, new Vector3(30, -130, s * (rz + 18)), s * Z, 13, GalvDark);
            Rod(m, new Vector3(0, 0, s * (rz - 10)), new Vector3(0, 0, s * (P.ChainZ + 26)), 24, IronBright, 6);
            Lathe(m, new Vector3(0, 0, s * (rz + 20)), s * Z, new[] { (0f, 0f), (46f, 0f), (46f, 12f), (0f, 12f) }, 8, Iron);
        }

        if (look == LiftBucketLook.Full)
        {
            // the heap: over the rim, its top off the middle, a hollow where the last shovelful slumped; lumps, wet, and straw
            HotelKit.Lathe(m, new Vector3(0, rim - 8, 0), Y, X * rx, Z * rz, new (float, float)[] { (1.0f, 0), (0.93f, 40), (0.75f, 86), (0.48f, 118), (0.2f, 134), (0, 136) }, 10, _ => Muck);
            Orb(m, new Vector3(70, rim + 92, -70), 62, MuckWet, 6, 3, 0.75f);
            Orb(m, new Vector3(-95, rim + 64, 95), 58, MuckDry, 6, 3, 0.7f);
            Orb(m, new Vector3(20, rim + 118, 40), 48, MuckWet, 5, 3, 0.8f);
            Orb(m, new Vector3(-40, rim + 100, -130), 44, Muck, 5, 3, 0.8f);
            Rod(m, new Vector3(-120, rim + 70, -40), new Vector3(60, rim + 110, 60), 9, Straw, 4);
            Rod(m, new Vector3(110, rim + 55, 80), new Vector3(10, rim + 120, -20), 8, Straw, 4);
            Rod(m, new Vector3(-30, rim + 125, -60), new Vector3(-150, rim + 60, 120), 8, Straw, 4);
        }
        else if (look == LiftBucketLook.Empty)
        {
            // what the tip left: a smear in the bottom, a dribble down the inside
            HotelKit.Lathe(m, new Vector3(-20, bottom + 44, 10), Y, X * rx, Z * rz, new (float, float)[] { (0.62f, 0), (0.4f, 14), (0, 18) }, 8, _ => Muck);
            Orb(m, new Vector3(60, bottom + 60, -60), 40, MuckWet, 5, 3, 0.6f);
        }
        else
        {
            // turned over on its pins (about z, through the pivot): its mouth east and a little down
            var turn = Quaternion.CreateFromAxisAngle(Z, -110 * MathF.PI / 180);
            m.MoveFrom(0, p => Vector3.Transform(p, turn));
            // the muck sliding over the lip and falling: a slab of it on the lip, the stream (narrowing as it falls), lumps breaking off
            var lip = Vector3.Transform(new Vector3(rx * 0.9f, rim, 0), turn);
            Orb(m, lip + new Vector3(40, 10, 0), 110, Muck, 7, 3, 0.55f);
            Orb(m, lip + new Vector3(-60, 60, 60), 80, MuckWet, 6, 3, 0.6f);
            Tube(m, new[] { lip + new Vector3(70, -30, 0), lip + new Vector3(120, -110, 10), lip + new Vector3(150, -230, -10), lip + new Vector3(160, -380, 0), lip + new Vector3(158, -520, 10) }, 95, 45, Muck, 6);
            Orb(m, lip + new Vector3(110, -440, 90), 40, MuckWet, 5, 3);
            Orb(m, lip + new Vector3(200, -330, -80), 34, MuckDry, 5, 3);
            Orb(m, lip + new Vector3(140, -600, -30), 38, Muck, 5, 3);
            Rod(m, lip + new Vector3(60, -150, -70), lip + new Vector3(140, -230, 60), 8, Straw, 4);
        }
        return Done(m, Vector3.Zero, header, name);
    }
}
}
