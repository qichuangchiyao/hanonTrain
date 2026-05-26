namespace HanonTrainer.Core;

public sealed class SessionEngine
{
    private readonly object _sync = new();
    private Score? _score;
    private int _currentGroupIndex;
    private SessionView _view = new() { Status = SessionStatus.Idle };
    private SessionStatus _status = SessionStatus.Idle;
    private readonly TimeSpan _matchHoldDuration;
    private HashSet<int> _target = [];
    private HashSet<int> _held = [];
    private bool _frozenOnError;
    private Timer? _matchHoldTimer;
    private DateTimeOffset? _roundStartedAt;
    private int? _lastRoundElapsedSeconds;
    private LastError? _lastError;

    public SessionEngine(TimeSpan matchHoldDuration)
    {
        _matchHoldDuration = matchHoldDuration;
    }

    public event Action<SessionView>? SessionViewChanged;
    public SessionView CurrentView { get { lock (_sync) return _view; } }

    public void Start(Score score)
    {
        lock (_sync)
        {
            _score = score;
            _currentGroupIndex = 0;
            _status = SessionStatus.WaitingInput;
            _roundStartedAt = null;
            _lastRoundElapsedSeconds = null;
            _lastError = null;
            StartGroupLocked(GetTargetPitches(score, 0));
            _view = BuildView();
        }
        Emit();
    }

    public void SwitchScore(Score score) => Start(score);

    public void ResetToFirstGroup()
    {
        lock (_sync)
        {
            if (_score is null) return;
            _currentGroupIndex = 0;
            _status = SessionStatus.WaitingInput;
            _roundStartedAt = null;
            _lastRoundElapsedSeconds = null;
            _lastError = null;
            StartGroupLocked(GetTargetPitches(_score, _currentGroupIndex));
            _view = BuildView();
        }
        Emit();
    }

    public void HandleNoteOn(int pitch)
    {
        lock (_sync)
        {
            if (_status == SessionStatus.DevicePaused || _score is null) return;
            _held.Add(pitch);
            EvaluateHeldStateLocked();
            _view = BuildView();
        }
        Emit();
    }

    public void HandleNoteOff(int pitch)
    {
        lock (_sync)
        {
            if (_status == SessionStatus.DevicePaused || _score is null) return;
            _held.Remove(pitch);
            EvaluateHeldStateLocked();
            _view = BuildView();
        }
        Emit();
    }

    public void HandleDeviceDisconnected(string _)
    {
        lock (_sync)
        {
            _status = SessionStatus.DevicePaused;
            _matchHoldTimer?.Dispose();
            _matchHoldTimer = null;
            _held.Clear();
            _frozenOnError = false;
            _lastError = null;
            _view = BuildView();
        }
        Emit();
    }

    public void HandleDeviceReconnected(string _)
    {
        lock (_sync)
        {
            if (_score is null) return;
            _status = SessionStatus.WaitingInput;
            StartGroupLocked(GetTargetPitches(_score, _currentGroupIndex));
            _view = BuildView();
        }
        Emit();
    }

    private static IReadOnlyList<int> GetTargetPitches(Score score, int groupIndex) =>
        score.Groups[groupIndex].Pitches.Distinct().ToList();

    private void AdvanceAfterMatchLocked()
    {
        if (_score is null)
            return;
        if (_currentGroupIndex == 0)
            _roundStartedAt = DateTimeOffset.UtcNow;

        var completedCurrentRound = _currentGroupIndex == _score.Groups.Count - 1;
        if (completedCurrentRound && _roundStartedAt is not null)
        {
            _lastRoundElapsedSeconds = (int)Math.Max(0, Math.Floor((DateTimeOffset.UtcNow - _roundStartedAt.Value).TotalSeconds));
            _roundStartedAt = null;
        }

        _currentGroupIndex = (_currentGroupIndex + 1) % _score.Groups.Count;
        StartGroupLocked(GetTargetPitches(_score, _currentGroupIndex));
        _status = SessionStatus.WaitingInput;
    }

    private void StartGroupLocked(IEnumerable<int> targetPitches)
    {
        _matchHoldTimer?.Dispose();
        _matchHoldTimer = null;
        _target = targetPitches.ToHashSet();
        _held.Clear();
        _frozenOnError = false;
        _lastError = null;
    }

    private void EvaluateHeldStateLocked()
    {
        if (_frozenOnError)
        {
            if (SetEquals(_held, _target))
                AdvanceAfterMatchLocked();
            return;
        }

        if (ContainsWrongHeld())
        {
            EnterErrorFrozenLocked();
            return;
        }

        if (SetEquals(_held, _target))
        {
            EnsureMatchHoldTimerLocked();
            return;
        }

        _matchHoldTimer?.Dispose();
        _matchHoldTimer = null;
    }

    private bool ContainsWrongHeld()
    {
        foreach (var pitch in _held)
            if (!_target.Contains(pitch))
                return true;
        return false;
    }

    private void EnsureMatchHoldTimerLocked()
    {
        if (_matchHoldTimer is not null)
            return;

        _matchHoldTimer = new Timer(_ =>
        {
            lock (_sync)
            {
                _matchHoldTimer?.Dispose();
                _matchHoldTimer = null;
                if (_status == SessionStatus.DevicePaused || _score is null || _frozenOnError)
                    return;
                if (!SetEquals(_held, _target))
                    return;
                AdvanceAfterMatchLocked();
                _view = BuildView();
            }
            Emit();
        }, null, _matchHoldDuration, Timeout.InfiniteTimeSpan);
    }

    private void EnterErrorFrozenLocked()
    {
        _matchHoldTimer?.Dispose();
        _matchHoldTimer = null;
        _frozenOnError = true;
        _status = SessionStatus.ErrorFrozen;
        _lastError = new LastError
        {
            Expected = _target.OrderBy(p => p).ToList(),
            Actual = _held.OrderBy(p => p).ToList()
        };
    }

    private static bool SetEquals(HashSet<int> a, HashSet<int> b)
    {
        if (a.Count != b.Count) return false;
        foreach (var x in a)
            if (!b.Contains(x))
                return false;
        return true;
    }

    private SessionView BuildView()
    {
        if (_score is null) return new SessionView { Status = SessionStatus.Idle };
        return new SessionView
        {
            Status = _status,
            ExerciseId = _score.Id,
            ExerciseTitle = _score.Title,
            CurrentGroupIndex = _currentGroupIndex,
            TotalGroups = _score.Groups.Count,
            ExpectedPitches = _target.OrderBy(p => p).ToList(),
            HeldPitches = _held.OrderBy(p => p).ToList(),
            LastError = _status == SessionStatus.ErrorFrozen ? _lastError : null,
            ElapsedSeconds = ResolveElapsedSeconds(),
            PreviousElapsedSeconds = _lastRoundElapsedSeconds
        };
    }

    private int? ResolveElapsedSeconds()
    {
        if (_roundStartedAt is null)
            return null;
        return (int)Math.Max(0, Math.Floor((DateTimeOffset.UtcNow - _roundStartedAt.Value).TotalSeconds));
    }

    private void Emit() => SessionViewChanged?.Invoke(CurrentView);
}
