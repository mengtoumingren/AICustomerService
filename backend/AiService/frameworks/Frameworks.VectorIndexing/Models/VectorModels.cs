namespace Frameworks.VectorIndexing;

public class VectorPoint
{
    public string Id { get; set; } = string.Empty;

    public IReadOnlyList<float> Vector { get; set; } = Array.Empty<float>();

    public Dictionary<string, object?> Payload { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class VectorFilter
{
    public string? AppId { get; set; }

    public IReadOnlyCollection<string> CategoryCodes { get; set; } = Array.Empty<string>();

    public IReadOnlyCollection<string> Tags { get; set; } = Array.Empty<string>();
}

public class VectorSearchResult
{
    public string Id { get; set; } = string.Empty;

    public double Score { get; set; }

    public Dictionary<string, object?> Payload { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}