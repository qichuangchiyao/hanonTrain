using System.Text.Json.Serialization;

namespace HanonTrainer.Core;

internal sealed class NotesJsonRoot
{
    [JsonPropertyName("meta")]
    public NotesJsonMeta? Meta { get; set; }

    [JsonPropertyName("hand_shapes")]
    public List<List<string>>? HandShapes { get; set; }
}

internal sealed class NotesJsonMeta
{
    [JsonPropertyName("source")]
    public string? Source { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }
}
