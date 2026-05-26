import type { MidiDeviceInfo } from "../midi/webMidi";

interface Props {
  devices: MidiDeviceInfo[];
  onSelect: (deviceId: string) => void;
}

export function DevicePicker({ devices, onSelect }: Props) {
  if (devices.length === 0) {
    return (
      <div className="app-center">
        <div>
          <h2>No MIDI Devices Found</h2>
          <p>Connect a MIDI keyboard via USB or Bluetooth, then refresh the page.</p>
        </div>
      </div>
    );
  }

  return (
    <div className="app-center">
      <div>
        <h2>Select MIDI Input</h2>
        {devices.map((d) => (
          <button key={d.id} onClick={() => onSelect(d.id)}>
            {d.name}
          </button>
        ))}
      </div>
    </div>
  );
}
