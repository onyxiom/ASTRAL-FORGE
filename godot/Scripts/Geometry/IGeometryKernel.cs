using AstralForge.Domain;

namespace AstralForge.Geometry;

/// <summary>Mesh-generation boundary. This is not a B-rep CAD kernel.</summary>
public interface IGeometryKernel
{
    GeometryMeshData BuildMesh(PartInstance part);
}

public sealed record GeometryMeshData(float[] Positions, float[] Normals, int[] Indices);
