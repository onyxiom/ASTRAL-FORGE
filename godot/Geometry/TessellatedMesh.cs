using AstralForge.Domain;

namespace AstralForge.Geometry;

/// <summary>
/// A render-only triangle mesh produced from an exact kernel shape.
/// This data is disposable and must never become the native CAD source of truth.
/// </summary>
public sealed record TessellatedMesh(
    IReadOnlyList<Vector3Data> Vertices,
    IReadOnlyList<int> TriangleIndices,
    IReadOnlyList<Vector3Data>? Normals = null)
{
    public void Validate()
    {
        if (Vertices.Count == 0 || TriangleIndices.Count == 0 || TriangleIndices.Count % 3 != 0)
            throw new InvalidDataException("A tessellated solid must contain vertices and triangle indices.");

        if (TriangleIndices.Any(index => index < 0 || index >= Vertices.Count))
            throw new InvalidDataException("The tessellated mesh contains an out-of-range vertex index.");

        if (Vertices.Any(vertex => !double.IsFinite(vertex.X)
            || !double.IsFinite(vertex.Y) || !double.IsFinite(vertex.Z)))
            throw new InvalidDataException("The tessellated mesh contains non-finite vertex coordinates.");

        if (Normals is not null && (Normals.Count != Vertices.Count
            || Normals.Any(normal => !double.IsFinite(normal.X)
                || !double.IsFinite(normal.Y) || !double.IsFinite(normal.Z))))
            throw new InvalidDataException("The tessellated mesh contains invalid normals.");
    }
}
