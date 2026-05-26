namespace HanonTrainer.Core;

public sealed class NoteOn(int pitch)
{
    public int Pitch { get; } = pitch;
}

public sealed class NoteOff(int pitch)
{
    public int Pitch { get; } = pitch;
}

public sealed class DeviceDisconnected(string deviceId)
{
    public string DeviceId { get; } = deviceId;
}

public sealed class DeviceReconnected(string deviceId)
{
    public string DeviceId { get; } = deviceId;
}

public sealed record ScoreSummary(string Id, string? Title);

public sealed class Group
{
    public required List<int> Pitches { get; set; }
}

public sealed class Score
{
    public required string Id { get; set; }
    public string? Title { get; set; }
    public required List<Group> Groups { get; set; }
}

public sealed class SessionView
{
    public required SessionStatus Status { get; set; }
    public string? ExerciseId { get; set; }
    public string? ExerciseTitle { get; set; }
    public int? CurrentGroupIndex { get; set; }
    public int? TotalGroups { get; set; }
    public IReadOnlyList<int>? ExpectedPitches { get; set; }
    public IReadOnlyList<int>? HeldPitches { get; set; }
    public LastError? LastError { get; set; }
    public int? ElapsedSeconds { get; set; }
    public int? PreviousElapsedSeconds { get; set; }
}

public enum SessionStatus
{
    Idle,
    Correct,
    WaitingInput,
    ErrorFrozen,
    DevicePaused
}

public sealed class LastError
{
    public required IReadOnlyList<int> Expected { get; set; }
    public required IReadOnlyList<int> Actual { get; set; }
}

public interface IScoreRepository
{
    IReadOnlyList<ScoreSummary> ListScores();
    Score LoadScore(string id);
}

public sealed record MidiDeviceInfo(string Id, string Name);

public interface IMidiEventStream : IDisposable
{
    event Action<NoteOn>? NoteOn;
    event Action<NoteOff>? NoteOff;
    event Action<DeviceDisconnected>? DeviceDisconnected;
    event Action<DeviceReconnected>? DeviceReconnected;
}

public interface IMidiDeviceManager
{
    IReadOnlyList<MidiDeviceInfo> ListInputDevices();
    IMidiEventStream Connect(string deviceId);
}
