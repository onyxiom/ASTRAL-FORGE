namespace AstralForge.Domain;

/// <summary>
/// A persistent 2D sketch attached to a construction plane.
/// Profiles are closed polygon loops in sketch-local metres.
/// Curved entities will be added as explicit line/arc segments in a later schema revision.
/// </summary>
public sealed class Sketch2D
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Esquisse";
    public Vector3Data PlaneOrigin { get; set; } = new(0, 0, 0);
    public Vector3Data AxisU { get; set; } = new(1, 0, 0);
    public Vector3Data AxisV { get; set; } = new(0, 1, 0);
    public List<SketchProfile> Profiles { get; set; } = [];
}

/// <summary>A closed 2D polygon profile. The final point is implicitly connected to the first.</summary>
public sealed class SketchProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Profil";
    public List<Vector2Data> Points { get; set; } = [];
}

public record Vector2Data(double X, double Y);
