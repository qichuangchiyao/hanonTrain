using HanonTrainer.App;
using HanonTrainer.Core;
using HanonTrainer.Midi;

if (Environment.GetCommandLineArgs().Any(a => string.Equals(a, "--selftest", StringComparison.OrdinalIgnoreCase)))
{
    RunSelfTest();
    return;
}

if (TryRunConvert(Environment.GetCommandLineArgs().Skip(1).ToArray()))
    return;
if (TryRunValidate(Environment.GetCommandLineArgs().Skip(1).ToArray()))
    return;

RunInteractive();

static void RunInteractive()
{
Console.OutputEncoding = System.Text.Encoding.UTF8;
var scoresRoot = ResolveScoresRoot();
var repo = new ScoreRepository(scoresRoot);
var scores = repo.ListScores();
if (scores.Count == 0)
{
    Console.WriteLine($"未找到可用条目：{scoresRoot}");
    Console.WriteLine("可运行 `--convert <id>` 将 scores/<id>.mid 转换为 scores/<id>.json。");
    return;
}

Console.WriteLine("可用练习条目：");
for (var i = 0; i < scores.Count; i++)
{
    var s = scores[i];
    Console.WriteLine($"{i + 1}) {s.Id}{(string.IsNullOrWhiteSpace(s.Title) ? "" : $" - {s.Title}")}");
}

Console.Write("输入条目标识（可输入序号或 id）：");
var selectedScore = TryLoadScoreFromInput(scores, repo, Console.ReadLine()?.Trim() ?? "", "条目序号无效。", "加载条目失败");
if (selectedScore is null)
    return;

var midiManager = new MidiDotNet2DeviceManager();
var devices = midiManager.ListInputDevices();
if (devices.Count == 0)
{
    Console.WriteLine("未检测到 MIDI 输入设备。请先连接电子琴并确保系统可识别 MIDI。");
    return;
}

MidiDeviceInfo selectedDevice;
if (devices.Count == 1)
{
    selectedDevice = devices[0];
}
else
{
    Console.WriteLine("可用 MIDI 输入设备：");
    for (var i = 0; i < devices.Count; i++)
        Console.WriteLine($"{i + 1}) {devices[i].Name} (Id={devices[i].Id})");

    Console.Write("输入设备序号：");
    if (!int.TryParse(Console.ReadLine()?.Trim(), out var devIdx) || devIdx < 1 || devIdx > devices.Count)
    {
        Console.WriteLine("设备选择无效。");
        return;
    }
    selectedDevice = devices[devIdx - 1];
}

    RunInteractiveSession(scores, repo, selectedScore, midiManager, selectedDevice);
}

static void RunInteractiveSession(
    IReadOnlyList<ScoreSummary> scores,
    ScoreRepository repo,
    Score selectedScore,
    IMidiDeviceManager midiManager,
    MidiDeviceInfo selectedDevice)
{
var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
var engine = new SessionEngine(TimeSpan.FromMilliseconds(30));
var presentation = new TerminalPresentation();
presentation.Initialize();
var renderLock = new object();
var inputBuffer = "";

engine.SessionViewChanged += view => { lock (renderLock) presentation.Render(view, inputBuffer); };
engine.Start(selectedScore);
using var midiStream = midiManager.Connect(selectedDevice.Id);
midiStream.NoteOn += n => engine.HandleNoteOn(n.Pitch);
midiStream.NoteOff += n => engine.HandleNoteOff(n.Pitch);
midiStream.DeviceDisconnected += d => engine.HandleDeviceDisconnected(d.DeviceId);
midiStream.DeviceReconnected += d => engine.HandleDeviceReconnected(d.DeviceId);
lock (renderLock) presentation.Render(engine.CurrentView, inputBuffer);

while (!cts.IsCancellationRequested)
{
    if (!Console.KeyAvailable)
    {
        Thread.Sleep(30);
        continue;
    }

    var key = Console.ReadKey(intercept: true);
    if (key.Key == ConsoleKey.Q)
        break;

    if (key.Key == ConsoleKey.Enter)
    {
        var cmd = inputBuffer.Trim();
        if (cmd.Length > 0)
        {
            if (string.Equals(cmd, "r", StringComparison.OrdinalIgnoreCase))
                engine.ResetToFirstGroup();
            else
                TryLoadAndSwitchScore(scores, repo, cmd, engine, "条目标识序号无效。", "切换条目失败");
        }

        inputBuffer = "";
        lock (renderLock) presentation.Render(engine.CurrentView, inputBuffer);
        continue;
    }

    if (key.Key == ConsoleKey.Backspace)
    {
        if (inputBuffer.Length > 0)
            inputBuffer = inputBuffer[..^1];
        lock (renderLock) presentation.Render(engine.CurrentView, inputBuffer);
        continue;
    }

    var ch = key.KeyChar;
    if (char.IsDigit(ch) || ch == 'r' || ch == 'q' || ch == '-')
    {
        if (inputBuffer.Length < 16)
            inputBuffer += ch;
        lock (renderLock) presentation.Render(engine.CurrentView, inputBuffer);
    }
}
}

static bool TryRunConvert(string[] args)
{
    if (args.Length == 0 || !string.Equals(args[0], "--convert", StringComparison.OrdinalIgnoreCase))
        return false;

    var scoresRoot = ResolveScoresRoot();
    var converter = new MidiToNotesConverter();
    if (args.Length >= 2)
    {
        ConvertSingle(args[1], scoresRoot, converter);
    }
    else
    {
        var converted = 0;
        foreach (var midPath in Directory.GetFiles(scoresRoot, "*.mid", SearchOption.TopDirectoryOnly))
        {
            var id = Path.GetFileNameWithoutExtension(midPath);
            if (!string.IsNullOrWhiteSpace(id))
                converted += ConvertSingle(id, scoresRoot, converter) ? 1 : 0;
        }
        Console.WriteLine($"转换完成，总计写入 {converted} 个 json 文件。");
    }
    return true;
}

static bool ConvertSingle(string scoreId, string scoresRoot, MidiToNotesConverter converter)
{
    var sourcePath = ResolveSourceMidiPath(scoresRoot, scoreId);
    if (sourcePath is null)
        return false;

    var outputPath = Path.Combine(scoresRoot, $"{scoreId}.json");
    var score = converter.ConvertMidiToScore(scoreId, sourcePath);
    converter.SaveNotesJson(score, outputPath, Path.GetFileName(sourcePath));
    Console.WriteLine($"[Converted] {scoreId}: {sourcePath} -> {outputPath}");
    return true;
}

static bool TryRunValidate(string[] args)
{
    if (args.Length < 2 || !string.Equals(args[0], "--validate", StringComparison.OrdinalIgnoreCase))
        return false;

    var scoreId = args[1];
    var sampleCount = 32;
    if (args.Length >= 3 && int.TryParse(args[2], out var parsed) && parsed > 0)
        sampleCount = parsed;

    var scoresRoot = ResolveScoresRoot();
    var repo = new ScoreRepository(scoresRoot);
    var converter = new MidiToNotesConverter();
    var sourcePath = ResolveSourceMidiPath(scoresRoot, scoreId);
    if (sourcePath is null)
    {
        Console.WriteLine($"未找到可用 MIDI 文件：{Path.Combine(scoresRoot, $"{scoreId}.mid")}");
        return true;
    }

    var midiScore = converter.ConvertMidiToScore(scoreId, sourcePath);
    var notesScore = repo.LoadScore(scoreId);
    var n = Math.Min(sampleCount, Math.Min(midiScore.Groups.Count, notesScore.Groups.Count));
    var pass = 0;
    for (var i = 0; i < n; i++)
    {
        var midiSet = midiScore.Groups[i].Pitches.OrderBy(x => x).ToArray();
        var notesSet = notesScore.Groups[i].Pitches.OrderBy(x => x).ToArray();
        var same = midiSet.SequenceEqual(notesSet);
        if (same) pass++;
        Console.WriteLine(
            $"[{i + 1:00}] {(same ? "PASS" : "FAIL")} midi=[{string.Join(",", midiSet)}] notes=[{string.Join(",", notesSet)}]");
    }

    Console.WriteLine($"Validation: pass {pass}/{n}, midiGroups={midiScore.Groups.Count}, notesGroups={notesScore.Groups.Count}");
    if (midiScore.Groups.Count != notesScore.Groups.Count)
        Console.WriteLine("警告：总组数不一致，可能存在多轨重复或分组差异。");
    return true;
}

static string? ResolveSourceMidiPath(string scoresRoot, string scoreId)
{
    // New layout: scores/<id>.mid
    var flatPath = Path.Combine(scoresRoot, $"{scoreId}.mid");
    if (File.Exists(flatPath))
        return flatPath;

    // Compatibility with legacy layout: scores/<id>/source.mid
    var legacyDir = Path.Combine(scoresRoot, scoreId);
    var legacySourcePath = Path.Combine(legacyDir, "source.mid");
    if (File.Exists(legacySourcePath))
        return legacySourcePath;

    var legacyMidiFiles = Directory.Exists(legacyDir)
        ? Directory.GetFiles(legacyDir, "*.mid", SearchOption.TopDirectoryOnly)
        : [];
    if (legacyMidiFiles.Length == 1)
        return legacyMidiFiles[0];

    if (legacyMidiFiles.Length > 1)
    {
        Console.WriteLine($"检测到多个 MIDI 文件，请保留 {scoreId}.mid 或仅保留一个 .mid：{scoresRoot}");
        foreach (var file in legacyMidiFiles)
            Console.WriteLine($"  - {Path.GetFileName(file)}");
    }

    return null;
}

static string ResolveScoresRoot()
{
    var cwd = Path.Combine(Directory.GetCurrentDirectory(), "scores");
    if (Directory.Exists(cwd))
        return cwd;
    return Path.Combine(AppContext.BaseDirectory, "scores");
}

static ScoreSummary? FindByIndex(IReadOnlyList<ScoreSummary> list, int idx)
{
    if (idx <= 0 || idx > list.Count)
        return null;
    return list[idx - 1];
}

static Score? TryLoadScoreFromInput(
    IReadOnlyList<ScoreSummary> scores,
    ScoreRepository repo,
    string input,
    string invalidIndexMessage,
    string failurePrefix)
{
    if (string.IsNullOrWhiteSpace(input))
        return null;

    try
    {
        var id = TryResolveScoreId(scores, input, invalidIndexMessage);
        return id is null ? null : repo.LoadScore(id);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{failurePrefix}：{ex.Message}");
        return null;
    }
}

static bool TryLoadAndSwitchScore(
    IReadOnlyList<ScoreSummary> scores,
    ScoreRepository repo,
    string cmd,
    SessionEngine engine,
    string invalidIndexMessage,
    string failurePrefix)
{
    try
    {
        var id = TryResolveScoreId(scores, cmd, invalidIndexMessage);
        if (id is null)
            return false;
        engine.SwitchScore(repo.LoadScore(id));
        return true;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{failurePrefix}：{ex.Message}");
        return false;
    }
}

static string? TryResolveScoreId(IReadOnlyList<ScoreSummary> scores, string input, string invalidIndexMessage)
{
    if (!int.TryParse(input, out var idx))
        return input;

    var summary = FindByIndex(scores, idx);
    if (summary is null)
    {
        Console.WriteLine(invalidIndexMessage);
        return null;
    }
    return summary.Id;
}

static void RunSelfTest()
{
    var score = new Score
    {
        Id = "selftest",
        Title = "SelfTest",
        Groups =
        [
            new Group { Pitches = [60, 64] },
            new Group { Pitches = [62] }
        ]
    };

    var engine = new SessionEngine(TimeSpan.FromMilliseconds(30));
    engine.Start(score);
    engine.HandleNoteOn(60);
    engine.HandleNoteOn(64);
    Thread.Sleep(140);
    var v0 = engine.CurrentView;
    Console.WriteLine($"[SelfTest] After correct group0: Status={v0.Status}, GroupIndex={v0.CurrentGroupIndex}");
    if (v0.Status != SessionStatus.WaitingInput || v0.CurrentGroupIndex != 1)
        throw new Exception("SelfTest failed: group0 should match and advance to group1.");

    engine.HandleNoteOn(60);
    Thread.Sleep(140);
    var v1 = engine.CurrentView;
    Console.WriteLine($"[SelfTest] After wrong group1 window: Status={v1.Status}, LastError={(v1.LastError is null ? "null" : "set")}");
    if (v1.Status != SessionStatus.ErrorFrozen)
        throw new Exception("SelfTest failed: group1 should freeze on wrong input.");

    engine.HandleNoteOff(60);
    engine.HandleNoteOn(62);
    Thread.Sleep(30);
    var v2 = engine.CurrentView;
    Console.WriteLine($"[SelfTest] After recovery group1: Status={v2.Status}, GroupIndex={v2.CurrentGroupIndex}");
    if (v2.Status != SessionStatus.WaitingInput)
        throw new Exception("SelfTest failed: should recover and continue waitingInput.");

    Console.WriteLine("[SelfTest] PASS");
}
