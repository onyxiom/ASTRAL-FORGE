namespace AstralForge.Domain;

public sealed class PartInstance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ParentId { get; set; }
    public Guid? FeatureId { get; set; }
    public string DefinitionId { get; set; } = "primitive.box";
    public string DisplayName { get; set; } = "Bloc";
    public Vector3Data Position { get; set; } = new(0, 0.6, 0);
    public Vector3Data RotationDegrees { get; set; } = new(0, 0, 0);
    public Vector3Data Scale { get; set; } = Vector3Data.One;
    public Vector3Data GeometrySize { get; set; } = new(1.5, 1.2, 1.5);
}
