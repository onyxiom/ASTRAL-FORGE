using System.Text.Json;
using System.Text.Json.Serialization;
using AstralForge.Domain;
using AstralForge.Validation;

namespace AstralForge.Exchange;

/// <summary>
/// Converts the editable project model to the versioned, engine-independent ship
/// exchange contract. Geometry is still parametric at this stage; mesh/STEP
/// tessellation will be added when a CAD geometry kernel is integrated.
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
        ProjectDocumentValidator.Validate(project);

        if (project.Sketches.Count > 0 || project.Extrusions.Count > 0)
            throw new NotSupportedException(
                "Sketch and extrusion features cannot be exported yet because no CAD kernel has evaluated them into final geometry.");

        var document = new ShipExchangeDocument
        {
            FormatVersion = CurrentFormatVersion,
            Name = string.IsNullOrWhiteSpace(project.Name) ? "Unnamed ship" : project.Name.Trim(),
            ExportedUtc = DateTime.UtcNow,
            Parts = project.Parts.Select(part => new ShipExchangePart
            {
                Id = part.Id,
                ParentId = part.ParentId,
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

        var partsById = new Dictionary<Guid, ShipExchangePart>();
        foreach (var part in document.Parts)
        {
            if (part.Id == Guid.Empty || !partsById.TryAdd(part.Id, part))
                throw new InvalidDataException("Every part must have a unique, non-empty ID.");

            if (string.IsNullOrWhiteSpace(part.DefinitionId))
                throw new InvalidDataException($"Part {part.Id} has no geometry definition.");

            if (string.IsNullOrWhiteSpace(part.DisplayName))
                throw new InvalidDataException($"Part {part.Id} has no display name.");

            if (!IsFinite(part.Position) || !IsFinite(part.RotationDegrees)
                || !IsFinite(part.Scale) || !IsFinite(part.GeometrySize))
                throw new InvalidDataException($"Part {part.Id} contains a non-finite numeric value.");

            if (part.Scale.X <= 0 || part.Scale.Y <= 0 || part.Scale.Z <= 0)
                throw new InvalidDataException($"Part {part.Id} must have a strictly positive scale.");

            if (part.GeometrySize.X <= 0 || part.GeometrySize.Y <= 0 || part.GeometrySize.Z <= 0)
                throw new InvalidDataException($"Part {part.Id} must have strictly positive geometry dimensions.");
        }

        foreach (var part in document.Parts)
        {
            if (part.ParentId is Guid parentId && !partsById.ContainsKey(parentId))
                throw new InvalidDataException($"Part {part.Id} references a parent that does not exist.");

            if (part.ParentId == part.Id)
                throw new InvalidDataException($"Part {part.Id} cannot be its own parent.");
        }

        ValidateHierarchyAcyclic(partsById);
    }

    private static void ValidateHierarchyAcyclic(IReadOnlyDictionary<Guid, ShipExchangePart> parts)
    {
        var completed = new HashSet<Guid>();

        foreach (var startId in parts.Keys)
        {
            var path = new HashSet<Guid>();
            var currentId = startId;

            while (true)
            {
                if (completed.Contains(currentId))
                    break;

                if (!path.Add(currentId))
                    throw new InvalidDataException("The part hierarchy contains a parent cycle.");

                var current = parts[currentId];
                if (current.ParentId is not Guid parentId)
                    break;

                currentId = parentId;
            }

            completed.UnionWith(path);
        }
    }

    private static bool IsFinite(Vector3Data value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
