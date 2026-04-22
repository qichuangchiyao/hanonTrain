namespace HanonTrainer.Core;

internal static class PitchNaming
{
    private static readonly Dictionary<string, int> NameToSemitone = new(StringComparer.OrdinalIgnoreCase)
    {
        ["C"] = 0,
        ["B#"] = 0,
        ["C#"] = 1,
        ["Db"] = 1,
        ["D"] = 2,
        ["D#"] = 3,
        ["Eb"] = 3,
        ["E"] = 4,
        ["Fb"] = 4,
        ["E#"] = 5,
        ["F"] = 5,
        ["F#"] = 6,
        ["Gb"] = 6,
        ["G"] = 7,
        ["G#"] = 8,
        ["Ab"] = 8,
        ["A"] = 9,
        ["A#"] = 10,
        ["Bb"] = 10,
        ["B"] = 11,
        ["Cb"] = 11
    };

    private static readonly string[] SemitoneToSharpName = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];

    public static int ParseScientificPitch(string noteText)
    {
        var text = noteText.Trim();
        if (text.Length < 2)
            throw new InvalidDataException($"非法音名: '{noteText}'");

        var splitAt = 1;
        if (text.Length >= 3 && (text[1] == '#' || text[1] == 'b'))
            splitAt = 2;

        var name = text[..splitAt];
        var octaveText = text[splitAt..];
        if (!NameToSemitone.TryGetValue(name, out var semitone))
            throw new InvalidDataException($"非法音名: '{noteText}'");
        if (!int.TryParse(octaveText, out var octave))
            throw new InvalidDataException($"非法音名(八度): '{noteText}'");

        var midi = (octave + 1) * 12 + semitone;
        if (midi < 0 || midi > 127)
            throw new InvalidDataException($"音名超出MIDI范围(0-127): '{noteText}'");
        return midi;
    }

    public static string ToScientificPitch(int midi)
    {
        if (midi < 0 || midi > 127)
            throw new ArgumentOutOfRangeException(nameof(midi), "MIDI pitch must be between 0 and 127.");

        var octave = midi / 12 - 1;
        var semitone = midi % 12;
        return $"{SemitoneToSharpName[semitone]}{octave}";
    }
}
