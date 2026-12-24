namespace AstralForge.Domain;

public sealed class ProjectDocument
{
    public int SchemaVersion { get; set; } = 1;
    public string Name { get; set; } = "Nouveau vaisseau";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedUtc { get; set; } = DateTime.UtcNow;
    public List<PartInstance> Parts { get; set; } = [];
    public List<Sketch2D> Sketches { get; set; } = [];
    public List<ExtrusionFeature> Extrusions { get; set; } = [];
}
