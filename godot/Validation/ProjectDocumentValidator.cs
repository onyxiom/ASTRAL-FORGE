using AstralForge.Domain;

namespace AstralForge.Validation;

/// <summary>Validates native design data before it is loaded or exported.</summary>
public static class ProjectDocumentValidator
{
    private const double Epsilon = 1e-8;

    public static void Validate(ProjectDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.SchemaVersion != 1)
            throw new InvalidDataException($"Unsupported project schema version: {document.SchemaVersion}.");

        if (string.IsNullOrWhiteSpace(document.Name))
            throw new InvalidDataException("The project must have a name.");

        ValidateParts(document);
        ValidateSketches(document);
        ValidateExtrusions(document);
    }

    private static void ValidateParts(ProjectDocument document)
    {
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

        ValidateAcyclic(parts.ToDictionary(pair => pair.Key, pair => pair.Value.ParentId));
        var featureIds = document.Extrusions.Select(feature => feature.Id).ToHashSet();
        foreach (var part in document.Parts)
        {
            if (part.FeatureId is Guid featureId && !featureIds.Contains(featureId))
                throw new InvalidDataException($"Part {part.Id} references an extrusion feature that does not exist.");
        }
    }

    private static void ValidateSketches(ProjectDocument document)
    {
        var sketchIds = new HashSet<Guid>();
        foreach (var sketch in document.Sketches)
        {
            if (sketch.Id == Guid.Empty || !sketchIds.Add(sketch.Id))
                throw new InvalidDataException("Every sketch must have a unique, non-empty ID.");

            if (string.IsNullOrWhiteSpace(sketch.Name))
                throw new InvalidDataException($"Sketch {sketch.Id} must have a name.");

            if (!IsFinite(sketch.PlaneOrigin) || !IsFinite(sketch.AxisU) || !IsFinite(sketch.AxisV))
                throw new InvalidDataException($"Sketch {sketch.Id} contains non-finite plane data.");

            var u = sketch.AxisU;
            var v = sketch.AxisV;
            if (Math.Abs(Length(u) - 1) > 1e-5 || Math.Abs(Length(v) - 1) > 1e-5
                || Math.Abs(Dot(u, v)) > 1e-5)
                throw new InvalidDataException($"Sketch {sketch.Id} plane axes must be unit length and perpendicular.");

            var profileIds = new HashSet<Guid>();
            foreach (var profile in sketch.Profiles)
            {
                if (profile.Id == Guid.Empty || !profileIds.Add(profile.Id))
                    throw new InvalidDataException($"Sketch {sketch.Id} contains a duplicate or empty profile ID.");

                if (string.IsNullOrWhiteSpace(profile.Name) || profile.Points.Count < 3)
                    throw new InvalidDataException($"Profile {profile.Id} needs a name and at least three points.");

                if (profile.Points.Any(point => !IsFinite(point)))
                    throw new InvalidDataException($"Profile {profile.Id} contains non-finite coordinates.");

                ValidatePolygon(profile);
            }
        }
    }

    private static void ValidateExtrusions(ProjectDocument document)
    {
        var sketchIds = document.Sketches.Select(sketch => sketch.Id).ToHashSet();
        var featureIds = new HashSet<Guid>();
        foreach (var feature in document.Extrusions)
        {
            if (feature.Id == Guid.Empty || !featureIds.Add(feature.Id))
                throw new InvalidDataException("Every extrusion must have a unique, non-empty ID.");

            if (string.IsNullOrWhiteSpace(feature.Name))
                throw new InvalidDataException($"Extrusion {feature.Id} must have a name.");

            if (!sketchIds.Contains(feature.SketchId))
                throw new InvalidDataException($"Extrusion {feature.Id} references a sketch that does not exist.");

            if (!double.IsFinite(feature.Distance) || feature.Distance <= Epsilon)
                throw new InvalidDataException($"Extrusion {feature.Id} must have a finite positive distance.");
        }
    }

    private static void ValidatePolygon(SketchProfile profile)
    {
        var points = profile.Points;
        for (var i = 0; i < points.Count; i++)
        {
            var next = (i + 1) % points.Count;
            if (DistanceSquared(points[i], points[next]) <= Epsilon * Epsilon)
                throw new InvalidDataException($"Profile {profile.Id} has a zero-length edge.");
        }

        if (Math.Abs(SignedArea(points)) <= Epsilon)
            throw new InvalidDataException($"Profile {profile.Id} has zero area.");

        for (var i = 0; i < points.Count; i++)
        {
            var iNext = (i + 1) % points.Count;
            for (var j = i + 1; j < points.Count; j++)
            {
                var jNext = (j + 1) % points.Count;
                if (i == j || iNext == j || jNext == i)
                    continue;

                if (SegmentsIntersect(points[i], points[iNext], points[j], points[jNext]))
                    throw new InvalidDataException($"Profile {profile.Id} self-intersects.");
            }
        }
    }

    private static bool SegmentsIntersect(Vector2Data a, Vector2Data b, Vector2Data c, Vector2Data d)
    {
        var abC = Orientation(a, b, c);
        var abD = Orientation(a, b, d);
        var cdA = Orientation(c, d, a);
        var cdB = Orientation(c, d, b);

        if (((abC > Epsilon && abD < -Epsilon) || (abC < -Epsilon && abD > Epsilon))
            && ((cdA > Epsilon && cdB < -Epsilon) || (cdA < -Epsilon && cdB > Epsilon)))
            return true;

        return (Math.Abs(abC) <= Epsilon && OnSegment(a, b, c))
            || (Math.Abs(abD) <= Epsilon && OnSegment(a, b, d))
            || (Math.Abs(cdA) <= Epsilon && OnSegment(c, d, a))
            || (Math.Abs(cdB) <= Epsilon && OnSegment(c, d, b));
    }

    private static double Orientation(Vector2Data a, Vector2Data b, Vector2Data c) =>
        (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

    private static bool OnSegment(Vector2Data a, Vector2Data b, Vector2Data p) =>
        p.X >= Math.Min(a.X, b.X) - Epsilon && p.X <= Math.Max(a.X, b.X) + Epsilon
        && p.Y >= Math.Min(a.Y, b.Y) - Epsilon && p.Y <= Math.Max(a.Y, b.Y) + Epsilon;

    private static double SignedArea(IReadOnlyList<Vector2Data> points)
    {
        var area = 0.0;
        for (var i = 0; i < points.Count; i++)
        {
            var next = (i + 1) % points.Count;
            area += points[i].X * points[next].Y - points[next].X * points[i].Y;
        }
        return area * 0.5;
    }

    private static void ValidateAcyclic(IReadOnlyDictionary<Guid, Guid?> parentById)
    {
        var completed = new HashSet<Guid>();
        foreach (var startId in parentById.Keys)
        {
            var path = new HashSet<Guid>();
            var currentId = startId;
            while (true)
            {
                if (completed.Contains(currentId)) break;
                if (!path.Add(currentId))
                    throw new InvalidDataException("The part hierarchy contains a parent cycle.");
                if (parentById[currentId] is not Guid parentId) break;
                currentId = parentId;
            }
            completed.UnionWith(path);
        }
    }

    private static double Length(Vector3Data value) => Math.Sqrt(Dot(value, value));
    private static double Dot(Vector3Data a, Vector3Data b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    private static double DistanceSquared(Vector2Data a, Vector2Data b) =>
        (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);

    private static bool IsFinite(Vector2Data value) => double.IsFinite(value.X) && double.IsFinite(value.Y);
    private static bool IsFinite(Vector3Data value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
