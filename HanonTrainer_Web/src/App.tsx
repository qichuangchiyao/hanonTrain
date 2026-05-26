import { useCallback, useEffect, useRef, useState } from "react";
import { SessionEngine } from "./engine/SessionEngine";
import { listScores, loadScore, type ScoreSummary } from "./engine/ScoreRepository";
import { connectMidiDevice, monitorMidiDevices, type MidiDeviceInfo } from "./midi/webMidi";
import type { SessionView } from "./types/index";
import { ScoreList } from "./components/ScoreList";
import { PracticeView } from "./components/PracticeView";

export default function App() {
  const [scores, setScores] = useState<ScoreSummary[]>([]);
  const [selectedScoreId, setSelectedScoreId] = useState<string | null>(null);
  const [view, setView] = useState<SessionView>(() => new SessionEngine().getView());
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);

  // MIDI state
  const [midiAvailable, setMidiAvailable] = useState<boolean | null>(null);
  const [midiDeviceName, setMidiDeviceName] = useState<string | null>(null);

  const engineRef = useRef(new SessionEngine(30));
  const disconnectRef = useRef<(() => void) | null>(null);
  const connectedIdRef = useRef<string | null>(null);

  // Sync engine view changes to React state
  useEffect(() => {
    engineRef.current.onViewChanged = setView;
  }, []);

  // Load scores on mount
  useEffect(() => {
    listScores().then(setScores);
  }, []);

  // Auto-connect helper
  const connectToDevice = useCallback(async (device: MidiDeviceInfo) => {
    disconnectRef.current?.();
    const disconnect = await connectMidiDevice(
      device.id,
      (type, pitch) => {
        const engine = engineRef.current;
        if (type === "noteOn") engine.noteOn(pitch - 12);
        else engine.noteOff(pitch - 12);
      },
      () => {
        engineRef.current.deviceDisconnected();
        setMidiDeviceName(null);
        connectedIdRef.current = null;
        disconnectRef.current = null;
      },
    );
    disconnectRef.current = disconnect;
    connectedIdRef.current = device.id;
    setMidiDeviceName(device.name);
  }, []);

  // Monitor MIDI devices and auto-connect
  useEffect(() => {
    let cleanup: (() => void) | null = null;

    monitorMidiDevices((devices) => {
      // If still connected to a device that remains in the list, do nothing
      if (disconnectRef.current && devices.some((d) => d.id === connectedIdRef.current)) {
        return;
      }
      // Auto-connect to first available device if not connected
      if (!disconnectRef.current && devices.length > 0) {
        connectToDevice(devices[0]);
      }
    }).then((result) => {
      setMidiAvailable(result.available);
      cleanup = result.cleanup;

      if (result.available && result.devices.length > 0 && !disconnectRef.current) {
        connectToDevice(result.devices[0]);
      } else if (result.available) {
        setMidiDeviceName(null);
      }
    });

    return () => {
      cleanup?.();
    };
  }, [connectToDevice]);

  const handleScoreSelect = useCallback(async (id: string) => {
    const score = await loadScore(id);
    engineRef.current.start(score);
    setSelectedScoreId(id);
  }, []);

  const handleReset = useCallback(() => {
    engineRef.current.resetToFirstGroup();
  }, []);

  return (
    <div className="app-layout">
      <ScoreList
        scores={scores}
        selectedId={selectedScoreId}
        onSelect={handleScoreSelect}
        collapsed={sidebarCollapsed}
        onToggle={() => setSidebarCollapsed((c) => !c)}
      />
      <PracticeView
        view={view}
        onReset={handleReset}
        midiAvailable={midiAvailable}
        midiDeviceName={midiDeviceName}
      />
    </div>
  );
}
