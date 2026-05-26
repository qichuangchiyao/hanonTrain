export interface MidiDeviceInfo {
  id: string;
  name: string;
}

export type MidiMessageHandler = (type: "noteOn" | "noteOff", pitch: number) => void;

type DisconnectHandler = () => void;

/**
 * Start monitoring MIDI device connections. Calls onDevicesChanged whenever
 * the list of MIDI input devices changes. Returns initial device list and a
 * cleanup function.
 */
export async function monitorMidiDevices(
  onDevicesChanged: (devices: MidiDeviceInfo[]) => void,
): Promise<{ available: boolean; devices: MidiDeviceInfo[]; cleanup: () => void }> {
  if (!navigator.requestMIDIAccess) {
    return { available: false, devices: [], cleanup: () => {} };
  }

  try {
    const access = await navigator.requestMIDIAccess();

    const getDevices = () =>
      Array.from(access.inputs.values()).map((input) => ({
        id: input.id,
        name: input.name ?? input.id,
      }));

    access.onstatechange = () => {
      onDevicesChanged(getDevices());
    };

    return {
      available: true,
      devices: getDevices(),
      cleanup: () => {
        access.onstatechange = null;
      },
    };
  } catch {
    return { available: false, devices: [], cleanup: () => {} };
  }
}

/**
 * Connect to a specific MIDI input device and listen for note messages.
 * Returns a disconnect function.
 */
export async function connectMidiDevice(
  deviceId: string,
  onMessage: MidiMessageHandler,
  onDisconnect: DisconnectHandler,
): Promise<() => void> {
  const access = await navigator.requestMIDIAccess();
  const input = access.inputs.get(deviceId);
  if (!input) {
    throw new Error(`MIDI device ${deviceId} not found`);
  }

  input.onmidimessage = (event: MIDIMessageEvent) => {
    const data = event.data;
    if (!data || data.length < 3) return;

    const command = data[0] & 0xf0;
    const note = data[1];
    const velocity = data[2];

    if (command === 0x90 && velocity > 0) {
      onMessage("noteOn", note);
    } else if (command === 0x80 || (command === 0x90 && velocity === 0)) {
      onMessage("noteOff", note);
    }
  };

  // Use per-port onstatechange to avoid conflicting with global monitoring
  input.onstatechange = () => {
    if (input.state === "disconnected") {
      onDisconnect();
    }
  };

  return () => {
    if (input.onmidimessage) input.onmidimessage = null;
    input.onstatechange = null;
  };
}
