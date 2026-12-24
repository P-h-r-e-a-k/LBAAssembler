using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.SkatePark;

// The park's light (2026-12-24: "a mine hall ... pools of light under the floodlights, lit walls, the lava's glow"). The engine has one
// light, the cube's sun, the same on every object and the same on all the ground: under it the park was evenly bright slabs in a black
// void. The hall's own lamps are worked out here instead, at every point of the ground and of every model, and baked in:
//   - the ground's, each vertex's light (its cube's Intensity, 0 to 15: 12 the texture as it is drawn);
//   - a model's, each point's normal: the engine's light at a point is its normal's dot with the sun's way, so a normal written along the
//     sun's way (turned back by the piece's own turn), as long as the light wanted, gives that light whatever the face's real slope
//     (Body.RawNormals) -- the faces' real normals go into working the light out.
// A floodlight: a point, its light falling off with the square of the distance past `Reach`, down a cone. A hanging lamp: its light
// straight under it on the floor it hangs over (`Reach` under it) is `Power`, less with the square of the distance, and its shade cuts
// it off to the sides -- a pool of light on the floor under each, seven cells or so across, the walls' tops left to the hall's own
// light. The hall's own light from above on everything (a skaters' hall is well lit: a floor between two lamps is still a shade under
// the texture as drawn, under a lamp two over it); the lava's glow on what looks at it from near.
// Places in the park's own units (x east from its west edge, z south, y up: a cell 512), levels in the engine's steps.
internal static class ParkLight
{
    // a lamp: where, how bright under it (steps), how far it reaches before it falls off, and for a floodlight where it points and how
    // wide (the cosine of its cone's half angle; 0: all round below it)
    public sealed record Lamp(Vector3 At, float Power, float Reach, Vector3 Aim = default, float Cone = 0, bool Hang = false);
    public static readonly List<Lamp> Lamps = new();
    // the lava: a glowing strip (cells: x0, z0, x1, z1) at the floor's height
    public static readonly List<(float X0, float Z0, float X1, float Z1)> Lava = new();

    static ParkLight()
    {
        // the pillars' floodlights (FloodHigh over the floor, out towards what they light) and the lamps hanging from the roof's beams
        foreach (var (x, z, ax, az) in ParkDesign.Pillars)
        {
            var aim = new Vector3((float)ax * 512, (float)ParkDesign.Floor, (float)az * 512);
            var at = new Vector3((float)x * 512, (float)ParkDesign.Floor + FloodHigh, (float)z * 512);
            var out_ = Vector3.Normalize(new Vector3(aim.X - at.X, 0, aim.Z - at.Z));
            Lamps.Add(new Lamp(at + out_ * 700, 11, 3200, aim, 0.3f));
        }
        foreach (var (x, z, y) in ParkDesign.HangLamps())
        {
            var floor = ParkDesign.OnUpperTier(x, z) ? ParkDesign.Upper : ParkDesign.Floor;
            Lamps.Add(new Lamp(new Vector3((float)x * 512, (float)y - 120, (float)z * 512), HangPower, (float)(y - 120 - floor), Hang: true));
        }
        foreach (var r in new[] { ParkDesign.LavaMoat, ParkDesign.LavaChannel }) Lava.Add(((float)r.X0, (float)r.Z0, (float)r.X1, (float)r.Z1));
    }

    // the hall's own light: what comes down from the roof on a face looking up, and on one looking sideways or down
    public const float FloodHigh = 4300;
    private const float AmbientUp = 6.8f, AmbientSide = 5.4f, LavaGlow = 6, LavaReach = 1800, Max = 15, ObjectMax = 14, HangPower = 4.6f;
    // (a lamp's shade: all its light within ShadeFull of straight down, none past ShadeNone -- the cosines of 38 and 63 degrees)
    private const float ShadeFull = 0.788f, ShadeNone = 0.454f;

    // (a calibration: PARK_LIGHT_FLAT=<level> lights everything alike)
    private static readonly float? Flat = float.TryParse(Environment.GetEnvironmentVariable("PARK_LIGHT_FLAT"), out var f) ? f : null;

    // The light at a point `p` on a face whose normal is `n` (unit), 0 to 15
    public static float Level(Vector3 p, Vector3 n)
    {
        if (Flat is { } flat) return flat;
        var level = AmbientSide + (AmbientUp - AmbientSide) * Math.Max(0, n.Y);
        foreach (var l in Lamps)
        {
            var to = l.At - p;
            var d2 = to.LengthSquared();
            if (d2 > l.Reach * l.Reach * 16) continue;
            var d = MathF.Sqrt(d2);
            var dir = to / MathF.Max(d, 1);
            if (l.Hang)
            {
                var shade = Math.Clamp((dir.Y - ShadeNone) / (ShadeFull - ShadeNone), 0, 1);
                if (shade <= 0) continue;
                shade = shade * shade * (3 - 2 * shade);
                level += l.Power * shade * (0.3f + 0.7f * Math.Max(0, Vector3.Dot(n, dir))) * MathF.Min(1.5f, l.Reach * l.Reach / MathF.Max(d2, 1));
                continue;
            }
            // (half of it whatever the face's slope: the light off the floor and the walls round it -- a face edge on to a lamp isn't black)
            var facing = 0.35f + 0.65f * Math.Max(0, Vector3.Dot(n, dir));
            var fall = 1 / (1 + d2 / (l.Reach * l.Reach));
            // (fades out to nothing at four times its reach)
            fall *= Math.Clamp(1.25f - d / (l.Reach * 3.2f), 0, 1);
            if (l.Cone > 0)
            {
                var along = Vector3.Dot(-dir, Vector3.Normalize(l.Aim - l.At));
                fall *= Math.Clamp((along - l.Cone) / (1 - l.Cone) * 2.2f, 0, 1);
            }
            level += l.Power * facing * fall;
        }
        foreach (var (x0, z0, x1, z1) in Lava)
        {
            // the nearest point of the strip, at the floor's height
            var q = new Vector3(Math.Clamp(p.X, x0 * 512, x1 * 512), (float)(ParkDesign.Floor - ParkDesign.LavaDrop), Math.Clamp(p.Z, z0 * 512, z1 * 512));
            var to = q - p;
            var d = to.Length();
            if (d > LavaReach * 2.5f) continue;
            var facing = d < 1 ? 1 : 0.3f + 0.7f * Math.Max(0, Vector3.Dot(n, to / d));
            level += LavaGlow * facing / (1 + d * d / (LavaReach * LavaReach)) * Math.Clamp(1.4f - d / (LavaReach * 2), 0, 1);
        }
        return Math.Clamp(level, 0, Max);
    }

    // The points of a body that glow (a neon tube, a lamp's glass): the brightest, wherever they are
    public static readonly Dictionary<Body, HashSet<int>> Glow = new(ReferenceEqualityComparer.Instance);

    // The sun's way as the engine has it (LIB386/3D/LIGHT.CPP SetLightVector: the third row of the matrix of its alpha and beta), unit
    public static Vector3 Sun(int alpha, int beta)
    {
        double a = alpha * Math.PI / 2048, b = beta * Math.PI / 2048;
        return new Vector3((float)(-Math.Cos(a) * Math.Sin(b)), (float)Math.Sin(a), (float)(Math.Cos(a) * Math.Cos(b)));
    }

    // A piece's points' normals for the park's light: its body at (x, y, z) in the park's units, turned `beta` (a decor's turn: its +z
    // towards (sin, cos) of it, its +x towards (cos, -sin)), under the cube's sun. The engine: light = dot(sun * 15360 / 65536, normal),
    // a step every 256.
    public static Vector3[] Normals(Body body, float x, float y, float z, int beta, Vector3 sun)
    {
        var a = beta * MathF.PI * 2 / 4096;
        float c = MathF.Cos(a), s = MathF.Sin(a);
        var own = body.VertexNormals();
        // (the sun's way in the body's own frame)
        var local = new Vector3(sun.X * c - sun.Z * s, sun.Y, sun.X * s + sun.Z * c);
        var raw = new Vector3[body.Vertices.Count];
        for (var i = 0; i < raw.Length; i++)
        {
            var v = body.Vertices[i];
            var world = new Vector3(x + v.X * c + v.Z * s, y + v.Y, z - v.X * s + v.Z * c);
            var n = own[i];
            var wn = new Vector3(n.X * c + n.Z * s, n.Y, -n.X * s + n.Z * c);
            var level = Level(world, wn);
            // (a model's light no higher than ObjectMax: at 15 the engine's sum ran past its light table's last row and the point was
            // drawn nearly black -- every lamp's glass and the sign's tubes, which are to be the brightest things in the hall)
            level = MathF.Min(level, ObjectMax);
            if (Glow.TryGetValue(body, out var glow) && glow.Contains(i)) level = ObjectMax;
            // (the middle of its step: 12.5 steps is the texture as it is, either side of it a shade)
            raw[i] = local * ((level * 256 + 128) * 65536f / 15360f);
        }
        return raw;
    }
}
