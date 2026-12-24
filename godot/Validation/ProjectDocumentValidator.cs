using AstralForge.Domain;

namespace AstralForge.Validation;

/// <summary>Validates the editable document before it is accepted by the editor.</summary>
public static class ProjectDocumentValidator
{
    public static void Validate(ProjectDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.SchemaVersion != 1)
            throw new InvalidDataException($"Unsupported project schema version: {document.SchemaVersion}.");

        if (string.IsNullOrWhiteSpace(document.Name))
            throw new InvalidDataException("The project must have a name.");

        var parts = new Dictionary<Guid, PartInstance>();
        foreach (var part in document.Parts)
        {
            if (part.Id == Guid.Empty || !parts.TryAdd(part.Id, part))
                throw new InvalidDataException("Every part must have a unique, non-empty ID.");

            if (string.IsNullOrWhiteSpace(part.DefinitionId) || string.IsNullOrWhiteSpace(part.DisplayName))
                throw new InvalidDataException($"Part {part.Id} is missing its definition or name.");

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
            if (part.ParentId is Guid parentId && !parts.ContainsKey(parentId))
                throw new InvalidDataException($"Part {part.Id} references a parent that does not exist.");
        }

        var completed = new HashSet<Guid>();
        foreach (var startId in parts.Keys)
        {
            var path = new HashSet<Guid>();
            var currentId = startId;
            while (true)
            {
                if (completed.Contains(currentId)) break;
                if (!path.Add(currentId))
                    throw new InvalidDataException("The part hierarchy contains a parent cycle.");

                var parentId = parts[currentId].ParentId;
                if (parentId is not Guid next) break;
                currentId = next;
            }
            completed.UnionWith(path);
        }
    }

    private static bool IsFinite(Vector3Data value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
