using System.Text.Json;
using AstralForge.Domain;

namespace AstralForge.Persistence;

public static class ProjectSerializer
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    public static string Serialize(ProjectDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        document.ModifiedUtc = DateTime.UtcNow;
        return JsonSerializer.Serialize(document, Options);
    }
    public static ProjectDocument Deserialize(string json)
    {
        var document = JsonSerializer.Deserialize<ProjectDocument>(json, Options)
            ?? throw new InvalidDataException("The project file is empty or invalid.");
        if (document.SchemaVersion != 1)
            throw new NotSupportedException($"Unsupported project schema: {document.SchemaVersion}.");
        return document;
    }
}
