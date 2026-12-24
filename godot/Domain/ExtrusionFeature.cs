namespace AstralForge.Domain;

/// <summary>
/// Parametric extrusion feature referencing a sketch. Distance is measured in metres.
/// This stores design intent; a CAD kernel must evaluate it into a boundary representation.
/// </summary>
public sealed class ExtrusionFeature
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Extrusion";
    public Guid SketchId { get; set; }
    public double Distance { get; set; } = 1.0;
    public bool ReverseDirection { get; set; }
}
