namespace AstralForge.Domain;

public sealed class PartInstance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DefinitionId { get; set; } = "primitive.box";
    public string DisplayName { get; set; } = "Part";
    public Vector3Data Position { get; set; } = Vector3Data.Zero;
    public Vector3Data RotationDegrees { get; set; } = Vector3Data.Zero;
    public Vector3Data Scale { get; set; } = Vector3Data.One;
}

public readonly record struct Vector3Data(double X, double Y, double Z)
{
    public static Vector3Data Zero => new(0, 0, 0);
    public static Vector3Data One => new(1, 1, 1);
}
