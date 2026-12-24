namespace AstralForge.Geometry;

/// <summary>Controls display-mesh generation. It does not change exact CAD geometry.</summary>
public sealed record TessellationSettings(
    double LinearDeflection = 0.05,
    double AngularDeflectionDegrees = 15,
    bool GenerateNormals = true)
{
    public void Validate()
    {
        if (!double.IsFinite(LinearDeflection) || LinearDeflection <= 0)
            throw new ArgumentOutOfRangeException(nameof(LinearDeflection));
        if (!double.IsFinite(AngularDeflectionDegrees)
            || AngularDeflectionDegrees <= 0 || AngularDeflectionDegrees >= 180)
            throw new ArgumentOutOfRangeException(nameof(AngularDeflectionDegrees));
    }
}
