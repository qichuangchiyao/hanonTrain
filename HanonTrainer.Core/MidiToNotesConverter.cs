using System.Text.Json;
using NAudio.Midi;

namespace HanonTrainer.Core;

public sealed class MidiToNotesConverter
{
    private const int DeviceLowestPitch = 36; // C2
    private const int OctaveSemitones = 12;

    public Score ConvertMidiToScore(string scoreId, string midiPath, string? title = null)
    {
        var midiFile = new MidiFile(midiPath, false);
        var groups = new List<Group>();
        var groupedByTime = midiFile.Events
            .SelectMany(track => track)
            .OfType<NoteOnEvent>()
            .Where(e => e.Velocity > 0)
            .GroupBy(e => e.AbsoluteTime)
            .OrderBy(g => g.Key);

        foreach (var chord in groupedByTime)
        {
            var pitches = chord.Select(c => c.NoteNumber).Distinct().OrderBy(x => x).ToList();
            if (pitches.Count == 0)
                continue;

            groups.Add(new Group
            {
                Pitches = pitches
            });
        }

        if (groups.Count == 0)
            throw new InvalidDataException($"未在 mid 中解析到有效音组：{midiPath}");

        // If any note is below device range (C2), shift the full score up one octave.
        var shouldTransposeUpOctave = groups
            .SelectMany(g => g.Pitches)
            .Any(p => p < DeviceLowestPitch);
        if (shouldTransposeUpOctave)
        {
            Console.WriteLine(
                $"[Transpose] Detected note below C2({DeviceLowestPitch}) in {Path.GetFileName(midiPath)}, transposed score by +{OctaveSemitones} semitones.");
            foreach (var group in groups)
                for (var i = 0; i < group.Pitches.Count; i++)
                    group.Pitches[i] += OctaveSemitones;
        }

        return new Score
        {
            Id = scoreId,
            Title = title,
            Groups = groups
        };
    }

    public void SaveNotesJson(Score score, string outputPath, string? sourceFileName = null)
    {
        var root = new NotesJsonRoot
        {
            Meta = new NotesJsonMeta
            {
                Source = string.IsNullOrWhiteSpace(sourceFileName) ? $"{score.Id}.mid" : sourceFileName,
                Type = score.Title ?? "hanon_parallel_hands"
            },
            HandShapes = score.Groups.Select(g =>
                g.Pitches
                    .Select(PitchNaming.ToScientificPitch)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList())
                .ToList()
        };

        var json = JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath, json);
    }
}
