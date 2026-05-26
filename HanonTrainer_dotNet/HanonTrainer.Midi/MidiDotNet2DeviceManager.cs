using HanonTrainer.Core;
using System.Threading;

namespace HanonTrainer.Midi;

public sealed class MidiDotNet2DeviceManager : IMidiDeviceManager
{
    public IReadOnlyList<MidiDeviceInfo> ListInputDevices()
    {
        global::Midi.Devices.DeviceManager.UpdateInputDevices();
        var devices = global::Midi.Devices.DeviceManager.InputDevices;
        var result = new List<MidiDeviceInfo>();
        for (var i = 0; i < devices.Count; i++)
            result.Add(new MidiDeviceInfo(i.ToString(), devices[i].Name ?? $"MIDI-{i}"));
        return result;
    }

    public IMidiEventStream Connect(string deviceId)
    {
        if (!int.TryParse(deviceId, out var idx))
            throw new ArgumentException($"Invalid MIDI device id: {deviceId}", nameof(deviceId));

        global::Midi.Devices.DeviceManager.UpdateInputDevices();
        var devices = global::Midi.Devices.DeviceManager.InputDevices;
        if (idx < 0 || idx >= devices.Count)
            throw new ArgumentOutOfRangeException(nameof(deviceId), $"MIDI device index out of range: {idx}");

        var device = devices[idx];
        try
        {
            device.Open();
            var stream = new MidiEventStream(device, idx, deviceId, device.Name ?? $"MIDI-{idx}");
            device.StartReceiving(null);
            return stream;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[Midi] Failed to open device idx={idx}: {ex.Message}");
            try { device.Close(); } catch { }
            throw;
        }
    }
}

public sealed class MidiEventStream : IMidiEventStream
{
    private const int DeviceInputTransposeSemitones = -24;

    private global::Midi.Devices.IInputDevice? _device;
    private readonly int _deviceIndex;
    private readonly string _deviceId;
    private readonly string _deviceName;
    private readonly object _presenceSync = new();
    private bool _disposed;
    private bool _wasPresent;
    private Timer? _presenceTimer;

    public MidiEventStream(global::Midi.Devices.IInputDevice device, int deviceIndex, string deviceId, string deviceName)
    {
        _device = device;
        _deviceIndex = deviceIndex;
        _deviceId = deviceId;
        _deviceName = deviceName;
        _wasPresent = true;

        AttachDeviceHandlers(device);
        _presenceTimer = new Timer(_ => CheckPresence(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    public event Action<NoteOn>? NoteOn;
    public event Action<NoteOff>? NoteOff;
    public event Action<DeviceDisconnected>? DeviceDisconnected;
    public event Action<DeviceReconnected>? DeviceReconnected;

    private static int CalibrateDevicePitch(int pitch) => pitch + DeviceInputTransposeSemitones;

    private void OnNoteOn(global::Midi.Messages.NoteOnMessage msg)
    {
        var pitch = CalibrateDevicePitch((int)msg.Pitch);
        if (msg.Velocity == 0)
        {
            NoteOff?.Invoke(new NoteOff(pitch));
            return;
        }

        NoteOn?.Invoke(new NoteOn(pitch));
    }
    private void OnNoteOff(global::Midi.Messages.NoteOffMessage msg) => NoteOff?.Invoke(new NoteOff(CalibrateDevicePitch((int)msg.Pitch)));

    private void CheckPresence()
    {
        bool isPresent;
        try
        {
            global::Midi.Devices.DeviceManager.UpdateInputDevices();
            isPresent = global::Midi.Devices.DeviceManager.InputDevices.Any(d => string.Equals(d.Name, _deviceName, StringComparison.Ordinal));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[Midi] Presence check failed for {_deviceName}: {ex.Message}");
            return;
        }

        var shouldNotifyDisconnected = false;
        var shouldNotifyReconnected = false;
        lock (_presenceSync)
        {
            if (_disposed)
                return;

            if (!isPresent && _wasPresent)
            {
                _wasPresent = false;
                shouldNotifyDisconnected = true;
                DetachAndCloseDevice();
            }
            else if (isPresent && !_wasPresent)
            {
                if (TryReconnectDevice())
                {
                    _wasPresent = true;
                    shouldNotifyReconnected = true;
                }
            }
        }

        if (shouldNotifyDisconnected)
            DeviceDisconnected?.Invoke(new DeviceDisconnected(_deviceId));
        else if (shouldNotifyReconnected)
            DeviceReconnected?.Invoke(new DeviceReconnected(_deviceId));
    }

    public void Dispose()
    {
        lock (_presenceSync)
        {
            if (_disposed)
                return;
            _disposed = true;
        }
        try { _presenceTimer?.Dispose(); } catch { }
        DetachAndCloseDevice();
    }

    private void AttachDeviceHandlers(global::Midi.Devices.IInputDevice device)
    {
        device.NoteOn += OnNoteOn;
        device.NoteOff += OnNoteOff;
    }

    private void DetachDeviceHandlers(global::Midi.Devices.IInputDevice device)
    {
        try
        {
            device.NoteOn -= OnNoteOn;
            device.NoteOff -= OnNoteOff;
        }
        catch { }
    }

    private void DetachAndCloseDevice()
    {
        var current = _device;
        if (current is null)
            return;

        _device = null;
        DetachDeviceHandlers(current);
        try { current.StopReceiving(); } catch { }
        try { current.Close(); } catch { }
    }

    private bool TryReconnectDevice()
    {
        try
        {
            global::Midi.Devices.DeviceManager.UpdateInputDevices();
            var devices = global::Midi.Devices.DeviceManager.InputDevices;
            if (_deviceIndex < 0 || _deviceIndex >= devices.Count)
                return false;

            var replacement = devices[_deviceIndex];
            replacement.Open();
            AttachDeviceHandlers(replacement);
            replacement.StartReceiving(null);
            _device = replacement;
            Console.Error.WriteLine($"[Midi] Reconnected device {_deviceName} (idx={_deviceIndex}).");
            return true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[Midi] Reconnect failed for {_deviceName} (idx={_deviceIndex}): {ex.Message}");
            return false;
        }
    }
}
