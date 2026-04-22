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
        foreach (var dir in Directory.GetDirectories(_scoresRoot))
        {
            var id = Path.GetFileName(dir);
            if (string.IsNullOrWhiteSpace(id))
                continue;

            var notesPath = Path.Combine(dir, "notes.json");
            if (!File.Exists(notesPath))
                continue;

            result.Add(new ScoreSummary(id, TryReadTitle(dir)));
        }

        result.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return result;
    }

    public Score LoadScore(string id)
    {
        var dir = Path.Combine(_scoresRoot, id);
        var notesPath = Path.Combine(dir, "notes.json");
        if (!File.Exists(notesPath))
        {
            var sourceMidPath = Path.Combine(dir, "source.mid");
            if (File.Exists(sourceMidPath))
                throw new NotSupportedException($"缺少 {id}/notes.json。请先运行转换命令生成。");
            throw new FileNotFoundException($"未找到条目 {id} 的 notes.json：{notesPath}");
        }

        return ParseNotesJson(id, notesPath);
    }

    public string ResolveScoreDir(string id) => Path.Combine(_scoresRoot, id);

    private static Score ParseNotesJson(string fallbackId, string notesPath)
    {
        var root = JsonSerializer.Deserialize<NotesJsonRoot>(File.ReadAllText(notesPath), new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        if (root is null)
            throw new InvalidDataException($"notes.json 解析失败：{notesPath}");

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
            throw new InvalidDataException($"notes.json 中未找到任何音组：{notesPath}");

        return new Score
        {
            Id = fallbackId,
            Title = root.Meta?.Type ?? TryReadTitle(Path.GetDirectoryName(notesPath)!) ?? fallbackId,
            Groups = groups
        };
    }

    private static string? TryReadTitle(string scoreDir)
    {
        var metaPath = Path.Combine(scoreDir, "metadata.json");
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
}
