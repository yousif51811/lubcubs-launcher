namespace LubcubsLauncher.Core;

/// <summary>Bundled editorial metadata, independent of the refreshable MediaFire listing.</summary>
public sealed record MapPresentation
{
    public string MapId { get; init; } = "";
    public string Title { get; init; } = "";
    public string Summary { get; init; } = "";
    public string Description { get; init; } = "";
    public string DescriptionBasis { get; init; } = "Archive title and contents";
    public string? DescriptionSource { get; init; }
    public string ContentKind { get; init; } = "World";
    public string[] Tags { get; init; } = [];
    public MapPlayers? Players { get; init; }
    public int ModCount { get; init; }
    public string[] WorldNames { get; init; } = [];
    public MapMedia[] Media { get; init; } = [];
    public bool IsResourcePack => ContentKind == "Resource pack";
}

public sealed record MapMedia
{
    public int Width { get; init; }
    public int Height { get; init; }
    public string Asset { get; init; } = "";
    public string Kind { get; init; } = "World preview";
    public string Attribution { get; init; } = "";
    public string SourceUrl { get; init; } = "";
    public string? ArchivePath { get; init; }
}

public static class PresentationCatalog
{
    public static async Task<IReadOnlyDictionary<string, MapPresentation>> Load() =>
        (await JsonStore.Resource<List<MapPresentation>>("presentation.json")).Select(m => m with { Media = m.Media.OrderByDescending(i => (long)i.Width * i.Height).ToArray() }).ToDictionary(m => m.MapId);
}
