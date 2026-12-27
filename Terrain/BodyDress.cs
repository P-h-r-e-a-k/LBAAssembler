using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// A game body given something more to wear or hold on one of its bones (Mr. Kurtz's nurse's pram: NursePram).
internal static class BodyDress
{
    // What `make` builds -- a CarMesh in the body's rest pose (World) -- added to bone `bone`, after its own points (every later point moved
    // along), its faces as made (lit or not), the light its points take as the mesh's
    internal static Body Dress(Body body, int bone, Action<CarMesh, Vector3[]> make)
    {
        var world = body.World();
        var m = new CarMesh("a skeleton's dress", new[] { -1 }) { Limit = 1100 };
        make(m, world);
        var add = m.ToBody(body.Header);
        var addWorld = add.World();
        var owner = body.Bones[bone];
        var at = owner.Start + owner.Count;
        var k = addWorld.Length;
        int Moved(int p) => p >= at ? p + k : p;
        var all = world.ToList();
        all.InsertRange(at, addWorld);
        for (var b = 0; b < body.Bones.Count; b++)
        {
            var bn = body.Bones[b];
            if (b == bone) body.Bones[b] = bn with { Count = bn.Count + k, Pivot = Moved(bn.Pivot) };
            else if (bn.Start >= at) body.Bones[b] = bn with { Start = bn.Start + k, Pivot = Moved(bn.Pivot) };
            else body.Bones[b] = bn with { Pivot = Moved(bn.Pivot) };
        }
        for (var i = 0; i < body.Faces.Count; i++) body.Faces[i] = body.Faces[i] with { Points = body.Faces[i].Points.Select(Moved).ToArray(), PointNormals = null };
        for (var i = 0; i < body.Lines.Count; i++) body.Lines[i] = body.Lines[i] with { A = Moved(body.Lines[i].A), B = Moved(body.Lines[i].B) };
        for (var i = 0; i < body.Spheres.Count; i++) body.Spheres[i] = body.Spheres[i] with { Point = Moved(body.Spheres[i].Point) };
        foreach (var f in add.Faces) body.Faces.Add(new Face(f.Points.Select(p => p + at).ToArray(), f.Colour, Material: f.Material));
        var scales = body.LightScale ?? Enumerable.Repeat(1f, world.Length).ToArray();
        var addScales = add.LightScale ?? Enumerable.Repeat(1f, k).ToArray();
        body.LightScale = scales.Take(at).Concat(addScales).Concat(scales.Skip(at)).ToArray();
        body.Vertices = Enumerable.Repeat(Vector3.Zero, all.Count).ToList();
        body.SetWorld(all.ToArray());
        body.LimitOverride = 1100;
        return body;
    }
}
