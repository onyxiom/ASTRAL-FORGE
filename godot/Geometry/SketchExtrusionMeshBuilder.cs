using AstralForge.Domain;
using Godot;

namespace AstralForge.Geometry;

/// <summary>Viewport tessellation for one simple polygon extrusion; not an exact CAD solid.</summary>
public static class SketchExtrusionMeshBuilder
{
    private const double Epsilon = 1e-9;
    public static ArrayMesh Build(Sketch2D sketch, SketchProfile profile, ExtrusionFeature feature)
    {
        if (profile.Points.Count < 3) throw new InvalidDataException("An extrusion profile needs at least three points.");
        var points = profile.Points.ToList();
        if (SignedArea(points) < 0) points.Reverse();
        var triangles = Triangulate(points);
        var origin = ToVector3(sketch.PlaneOrigin);
        var u = ToVector3(sketch.AxisU);
        var v = ToVector3(sketch.AxisV);
        var direction = u.Cross(v).Normalized() * (float)(feature.ReverseDirection ? -feature.Distance : feature.Distance);
        Vector3 At(int index, bool top) { var p = points[index]; var q = origin + u * (float)p.X + v * (float)p.Y; return top ? q + direction : q; }
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var t in triangles)
        {
            if (feature.ReverseDirection)
            {
                Add(surface, At(t.A, false), At(t.B, false), At(t.C, false));
                Add(surface, At(t.A, true), At(t.C, true), At(t.B, true));
            }
            else
            {
                Add(surface, At(t.A, false), At(t.C, false), At(t.B, false));
                Add(surface, At(t.A, true), At(t.B, true), At(t.C, true));
            }
        }
        for (var i = 0; i < points.Count; i++)
        {
            var j = (i + 1) % points.Count;
            var a = At(i, false); var b = At(j, false); var c = At(j, true); var d = At(i, true);
            if (feature.ReverseDirection)
            {
                Add(surface, a, c, b);
                Add(surface, a, d, c);
            }
            else
            {
                Add(surface, a, b, c);
                Add(surface, a, c, d);
            }
        }
        surface.GenerateNormals();
        return surface.Commit();
    }
    private static void Add(SurfaceTool s, Vector3 a, Vector3 b, Vector3 c) { s.AddVertex(a); s.AddVertex(b); s.AddVertex(c); }
    private static List<(int A, int B, int C)> Triangulate(IReadOnlyList<Vector2Data> p)
    {
        var left = Enumerable.Range(0, p.Count).ToList(); var result = new List<(int, int, int)>(p.Count - 2); var guard = p.Count * p.Count;
        while (left.Count > 3 && guard-- > 0) { var found = false; for (var i = 0; i < left.Count; i++) { var a = left[(i - 1 + left.Count) % left.Count]; var b = left[i]; var c = left[(i + 1) % left.Count]; if (Cross(p[a], p[b], p[c]) <= Epsilon) continue; if (left.Any(k => k != a && k != b && k != c && Inside(p[k], p[a], p[b], p[c]))) continue; result.Add((a, b, c)); left.RemoveAt(i); found = true; break; } if (!found) throw new InvalidDataException("The profile could not be triangulated."); }
        if (left.Count != 3) throw new InvalidDataException("The profile triangulation did not converge."); result.Add((left[0], left[1], left[2])); return result;
    }
    private static bool Inside(Vector2Data p, Vector2Data a, Vector2Data b, Vector2Data c) => Cross(a,b,p) >= -Epsilon && Cross(b,c,p) >= -Epsilon && Cross(c,a,p) >= -Epsilon;
    private static double Cross(Vector2Data a, Vector2Data b, Vector2Data c) => (b.X-a.X)*(c.Y-a.Y)-(b.Y-a.Y)*(c.X-a.X);
    private static double SignedArea(IReadOnlyList<Vector2Data> p) { var area=0.0; for(var i=0;i<p.Count;i++){var j=(i+1)%p.Count; area+=p[i].X*p[j].Y-p[j].X*p[i].Y;} return area*0.5; }
    private static Vector3 ToVector3(Vector3Data v) => new((float)v.X,(float)v.Y,(float)v.Z);
}
