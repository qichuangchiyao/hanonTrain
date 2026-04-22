using HanonTrainer.Core;
using System.Text;

namespace HanonTrainer.App;

public sealed class TerminalPresentation
{
    private const int KeyboardKeyCount = 61;
    private const int KeyboardFirstPitch = 36;
    private const int KeyboardRow = 5;
    private const int InputRow = 8;
    private readonly bool _showKeyboard;
    private static readonly string[] PitchNamesSharps = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];
    private static readonly HashSet<int> BlackKeySemitones = [1, 3, 6, 8, 10];

    public TerminalPresentation(bool showKeyboard = true)
    {
        _showKeyboard = showKeyboard;
    }

    public void Initialize()
    {
        Console.CursorVisible = false;
        Console.Clear();
        Console.OutputEncoding = Encoding.UTF8;
    }

    public void Render(SessionView view, string inputBuffer)
    {
        WriteAt(0, 0, $"Status: {StatusToString(view.Status)} | Exercise: {view.ExerciseTitle ?? "N/A"}");
        WriteAt(0, 1, view.CurrentGroupIndex is null || view.TotalGroups is null ? "Progress: -" : $"Progress: Group {view.CurrentGroupIndex + 1}/{view.TotalGroups}");
        WriteAt(0, 2, $"Timer: {(view.ElapsedSeconds is null ? "-" : $"{view.ElapsedSeconds}s")} | Prev: {(view.PreviousElapsedSeconds is null ? "-" : $"{view.PreviousElapsedSeconds}s")}");
        WriteAt(0, 3, $"Expected: {FormatPitchSet(view.ExpectedPitches ?? [])} | Held: {FormatPitchSet(view.HeldPitches ?? [])}");
        WriteAt(0, 4, view.LastError is null ? " " : $"Error: expected {FormatPitchSet(view.LastError.Expected)} != actual {FormatPitchSet(view.LastError.Actual)}");
        if (_showKeyboard)
            RenderKeyboard(view);
        WriteAt(0, InputRow, $"Cmd: {inputBuffer}");
    }

    private static void WriteAt(int left, int top, string text)
    {
        Console.SetCursorPosition(left, top);
        Console.Write(text.PadRight(Math.Max(Console.WindowWidth - left, 1)));
    }

    private static string StatusToString(SessionStatus status) => status switch
    {
        SessionStatus.Idle => "IDLE",
        SessionStatus.Correct => "CORRECT",
        SessionStatus.WaitingInput => "WAITING",
        SessionStatus.ErrorFrozen => "ERROR(FROZEN)",
        SessionStatus.DevicePaused => "DEVICE_PAUSED",
        _ => status.ToString()
    };

    private static string FormatPitchSet(IEnumerable<int> pitches) =>
        string.Join("+", pitches.OrderBy(p => p).Select(PitchToText));

    private static string PitchToText(int pitch)
    {
        var octave = pitch / 12 - 1;
        return $"{PitchNamesSharps[pitch % 12]}{octave}({pitch})";
    }

    private static void RenderKeyboard(SessionView view)
    {
        var expected = new HashSet<int>(view.ExpectedPitches ?? []);
        var held = new HashSet<int>(view.HeldPitches ?? []);

        Console.SetCursorPosition(0, KeyboardRow);
        for (int i = 0; i < KeyboardKeyCount; i++)
        {
            var pitch = KeyboardFirstPitch + i;
            if (pitch % 12 == 0)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write('|');
            }

            var color = ConsoleColor.DarkGray;
            if (held.Contains(pitch))
                color = expected.Contains(pitch) ? ConsoleColor.Green : ConsoleColor.Red;
            else if (expected.Contains(pitch))
                color = ConsoleColor.Yellow;
            Console.ForegroundColor = color;
            Console.Write(BlackKeySemitones.Contains(pitch % 12) ? '*' : '#');
            Console.Write(' ');
        }
        Console.ResetColor();
    }
}
