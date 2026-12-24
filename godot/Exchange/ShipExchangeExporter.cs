using System.Text.Json;
using System.Text.Json.Serialization;
using AstralForge.Domain;

namespace AstralForge.Exchange;

/// <summary>
/// Converts the current editable project model to the versioned, engine-independent
/// ship exchange contract. Geometry is still parametric at this stage; mesh/STEP
/// tessellation will be added when the geometry kernel is integrated.
/// </summary>
public static class ShipExchangeExporter
{
    public const int CurrentFormatVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static ShipExchangeDocument CreateDocument(ProjectDocument project)
    {
        ArgumentNullException.ThrowIfNull(project);

        var document = new ShipExchangeDocument
        {
            FormatVersion = CurrentFormatVersion,
            Name = string.IsNullOrWhiteSpace(project.Name) ? "Unnamed ship" : project.Name.Trim(),
            ExportedUtc = DateTime.UtcNow,
            Parts = project.Parts.Select(part => new ShipExchangePart
            {
                Id = part.Id,
                DefinitionId = part.DefinitionId,
                DisplayName = part.DisplayName,
                Position = part.Position,
                RotationDegrees = part.RotationDegrees,
                Scale = part.Scale,
                GeometrySize = part.GeometrySize
            }).ToList()
        };

        Validate(document);
        return document;
    }

    public static string Serialize(ProjectDocument project) =>
        JsonSerializer.Serialize(CreateDocument(project), JsonOptions);

    public static void ExportJson(ProjectDocument project, string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("An export path is required.", nameof(filePath));

        var json = Serialize(project);
        var fullPath = Path.GetFullPath(filePath);
        var directory = Path.GetDirectoryName(fullPath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(fullPath, json);
    }

    public static ShipExchangeDocument Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidDataException("The exchange document is empty.");

        var document = JsonSerializer.Deserialize<ShipExchangeDocument>(json, JsonOptions)
            ?? throw new InvalidDataException("The exchange document could not be read.");

        Validate(document);
        return document;
    }

    private static void Validate(ShipExchangeDocument document)
    {
        if (!string.Equals(document.Format, "astral-ship", StringComparison.Ordinal))
            throw new InvalidDataException("Unsupported exchange format.");

        if (document.FormatVersion != CurrentFormatVersion)
            throw new InvalidDataException(
                $"Unsupported ASTRAL ship format version: {document.FormatVersion}.");

        if (!string.Equals(document.LinearUnit, "metre", StringComparison.Ordinal))
            throw new InvalidDataException("Exchange documents must use metres.");

        if (!string.Equals(document.CoordinateSystem, "right-handed-y-up", StringComparison.Ordinal)
            || !string.Equals(document.ForwardAxis, "-Z", StringComparison.Ordinal))
            throw new InvalidDataException("Unsupported coordinate convention.");

        var ids = new HashSet<Guid>();
        foreach (var part in document.Parts)
        {
            if (part.Id == Guid.Empty || !ids.Add(part.Id))
                throw new InvalidDataException("Every part must have a unique, non-empty ID.");

            if (string.IsNullOrWhiteSpace(part.DefinitionId))
                throw new InvalidDataException($"Part {part.Id} has no geometry definition.");

            if (!IsFinite(part.Position) || !IsFinite(part.RotationDegrees)
                || !IsFinite(part.Scale) || !IsFinite(part.GeometrySize))
                throw new InvalidDataException($"Part {part.Id} contains a non-finite numeric value.");
        }
    }

    private static bool IsFinite(Vector3Data value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
