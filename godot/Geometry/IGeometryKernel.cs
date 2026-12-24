using AstralForge.Domain;

namespace AstralForge.Geometry;

/// <summary>
/// Boundary between ASTRAL FORGE's engine-independent design model and a real CAD kernel.
/// Implementations must preserve exact solids internally; tessellation is only for display/export.
/// </summary>
public interface IGeometryKernel
{
    string KernelId { get; }
    string DisplayName { get; }
    GeometryKernelCapabilities Capabilities { get; }

    KernelShape CreateExtrusion(Sketch2D sketch, ExtrusionFeature feature);
    TessellatedMesh Tessellate(KernelShape shape, TessellationSettings settings);
    void ExportStep(KernelShape shape, string filePath);
    KernelShape ImportStep(string filePath);
}
