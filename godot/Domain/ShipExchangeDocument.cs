namespace AstralForge.Domain;

/// <summary>
/// Engine-independent representation of a ship prepared for transfer to another application.
/// This is an exchange contract, not the editable native project format.
/// </summary>
public sealed class ShipExchangeDocument
{
    public string Format { get; set; } = "astral-ship";
    public int FormatVersion { get; set; } = 1;
    public string Name { get; set; } = "Unnamed ship";
    public DateTime ExportedUtc { get; set; } = DateTime.UtcNow;
    public string LinearUnit { get; set; } = "metre";
    public string CoordinateSystem { get; set; } = "right-handed-y-up";
    public string ForwardAxis { get; set; } = "-Z";
    public List<ShipExchangePart> Parts { get; set; } = [];
}

public sealed class ShipExchangePart
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string DefinitionId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public Vector3Data Position { get; set; } = new(0, 0, 0);
    public Vector3Data RotationDegrees { get; set; } = new(0, 0, 0);
    public Vector3Data Scale { get; set; } = Vector3Data.One;
    public string GeometryKind { get; set; } = "parametric";
    public Vector3Data GeometrySize { get; set; } = new(1, 1, 1);
    public List<string> MaterialIds { get; set; } = [];
}
