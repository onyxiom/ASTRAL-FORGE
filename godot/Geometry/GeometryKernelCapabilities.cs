namespace AstralForge.Geometry;

public sealed record GeometryKernelCapabilities(
    bool SupportsBoundaryRepresentation,
    bool SupportsSketchExtrusion,
    bool SupportsBooleanOperations,
    bool SupportsFilletAndChamfer,
    bool SupportsStepImport,
    bool SupportsStepExport);
