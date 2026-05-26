using System.Text.Json;

namespace HanonTrainer.Core;

public sealed class ScoreRepository(string scoresRoot) : IScoreRepository
{
    private readonly string _scoresRoot = scoresRoot;

    public IReadOnlyList<ScoreSummary> ListScores()
    {
        if (!Directory.Exists(_scoresRoot))
            return Array.Empty<ScoreSummary>();

        var result = new List<ScoreSummary>();
        foreach (var jsonPath in Directory.GetFiles(_scoresRoot, "*.json", SearchOption.TopDirectoryOnly))
        {
            if (!IsScoreJsonPath(jsonPath))
                continue;

            var id = Path.GetFileNameWithoutExtension(jsonPath);
            if (string.IsNullOrWhiteSpace(id))
                continue;

            result.Add(new ScoreSummary(id, TryReadTitle(_scoresRoot, id)));
        }

        result.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return result;
    }

    public Score LoadScore(string id)
    {
        var scorePath = Path.Combine(_scoresRoot, $"{id}.json");
        if (!File.Exists(scorePath))
        {
            var sourceMidPath = Path.Combine(_scoresRoot, $"{id}.mid");
            if (File.Exists(sourceMidPath))
                throw new NotSupportedException($"缺少 {id}.json。请先运行转换命令生成。");
            throw new FileNotFoundException($"未找到条目 {id} 的 json：{scorePath}");
        }

        return ParseNotesJson(id, scorePath, TryReadTitle(_scoresRoot, id));
    }

    public string ResolveScoreDir(string id) => Path.Combine(_scoresRoot, id);

    private static Score ParseNotesJson(string fallbackId, string scorePath, string? fallbackTitle)
    {
        var root = JsonSerializer.Deserialize<NotesJsonRoot>(File.ReadAllText(scorePath), new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        if (root is null)
            throw new InvalidDataException($"json 解析失败：{scorePath}");

        var groups = new List<Group>();
        foreach (var handShape in root.HandShapes ?? [])
        {
            if (handShape is null || handShape.Count == 0)
                continue;

            var pitches = handShape
                .Select(PitchNaming.ParseScientificPitch)
                .Distinct()
                .OrderBy(p => p)
                .ToList();

            if (pitches.Count == 0)
                continue;

            groups.Add(new Group
            {
                Pitches = pitches
            });
        }

        if (groups.Count == 0)
            throw new InvalidDataException($"json 中未找到任何音组：{scorePath}");

        return new Score
        {
            Id = fallbackId,
            Title = root.Meta?.Type ?? fallbackTitle ?? fallbackId,
            Groups = groups
        };
    }

    private static string? TryReadTitle(string scoresRoot, string id)
    {
        var metaPath = Path.Combine(scoresRoot, $"{id}.metadata.json");
        if (!File.Exists(metaPath))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(metaPath));
            return doc.RootElement.TryGetProperty("title", out var titleEl) ? titleEl.GetString() : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsScoreJsonPath(string jsonPath)
    {
        var fileName = Path.GetFileName(jsonPath);
        if (string.Equals(fileName, "metadata.json", StringComparison.OrdinalIgnoreCase))
            return false;
        return !fileName.EndsWith(".metadata.json", StringComparison.OrdinalIgnoreCase);
    }
}
