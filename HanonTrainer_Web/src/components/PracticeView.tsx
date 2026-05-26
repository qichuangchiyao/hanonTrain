import { SessionStatus, type SessionView } from "../types/index";
import { pitchName } from "../engine/pitchNaming";
import { VirtualKeyboard } from "./VirtualKeyboard";
import { useTheme } from "../theme/ThemeContext";

interface Props {
  view: SessionView;
  onReset: () => void;
  midiAvailable: boolean | null;
  midiDeviceName: string | null;
}

function midiStatusText(available: boolean | null, deviceName: string | null): string {
  if (available === null) return "checking...";
  if (!available) return "unavailable";
  if (deviceName === null) return "no device";
  return deviceName;
}

function midiStatusColor(available: boolean | null, deviceName: string | null): string {
  if (available === null) return "#888";
  if (!available) return "#e44";
  if (deviceName === null) return "#e84";
  return "#4a4";
}

function formatTime(seconds: number | null): string {
  if (seconds === null) return "--:--";
  const m = Math.floor(seconds / 60);
  const s = seconds % 60;
  return `${m}:${s.toString().padStart(2, "0")}`;
}

function statusLabel(status: SessionStatus): string {
  switch (status) {
    case SessionStatus.Idle:
      return "Select a score to begin";
    case SessionStatus.WaitingInput:
      return "Playing";
    case SessionStatus.ErrorFrozen:
      return "Wrong notes!";
    case SessionStatus.DevicePaused:
      return "Device disconnected";
  }
}

function statusColor(status: SessionStatus): string {
  switch (status) {
    case SessionStatus.ErrorFrozen:
      return "#e44";
    case SessionStatus.DevicePaused:
      return "#e84";
    default:
      return "#4a4";
  }
}

export function PracticeView({ view, onReset, midiAvailable, midiDeviceName }: Props) {
  const isActive = view.status !== SessionStatus.Idle;
  const { theme, setTheme } = useTheme();

  function cycleTheme() {
    if (theme === "dark") setTheme("light");
    else if (theme === "light") setTheme("system");
    else setTheme("dark");
  }

  const themeIcon = theme === "dark" ? "\u263E" : theme === "light" ? "\u2600" : "\u25D0";

  return (
    <main className="practice-view">
      {/* Status bar */}
      <div className="status-bar">
        <span style={{ color: statusColor(view.status), fontWeight: "bold", fontSize: 18 }}>
          {statusLabel(view.status)}
        </span>
        <div style={{ display: "flex", gap: 12, alignItems: "center" }}>
          {/* MIDI indicator */}
          <span className="midi-indicator">
            <span
              className="midi-dot"
              style={{ background: midiStatusColor(midiAvailable, midiDeviceName) }}
            />
            MIDI: {midiStatusText(midiAvailable, midiDeviceName)}
          </span>
          <button className="theme-toggle" onClick={cycleTheme} title={`Theme: ${theme}`}>
            {themeIcon}
          </button>
          {isActive && (
            <button onClick={onReset} style={{ padding: "4px 12px" }}>
              Reset
            </button>
          )}
        </div>
      </div>

      {isActive && (
        <>
          {/* Timer (prominent) */}
          <div className="timer-display">
            <div className="timer-current">{formatTime(view.elapsedSeconds)}</div>
            {view.previousElapsedSeconds !== null && (
              <div className="timer-last">Last round: {formatTime(view.previousElapsedSeconds)}</div>
            )}
          </div>

          {/* Progress */}
          <div className="text-secondary" style={{ marginBottom: 16 }}>
            Group {view.currentGroupIndex! + 1} / {view.totalGroups}
          </div>

          {/* Current notes */}
          <div className="note-section">
            <div className="note-label">Expected</div>
            <div className="note-value">
              {view.expectedPitches.map(p => pitchName(p)).join(" + ") || "\u2014"}
            </div>
            <div className="note-debug">MIDI: [{view.expectedPitches.join(", ")}]</div>
          </div>

          <div className="note-section">
            <div className="note-label">Held</div>
            <div className="note-value">
              {view.heldPitches.map(pitchName).join(" + ") || "\u2014"}
            </div>
            <div className="note-debug">MIDI: [{view.heldPitches.join(", ")}]</div>
          </div>

          {/* Virtual keyboard */}
          <VirtualKeyboard
            expected={view.expectedPitches}
            held={view.heldPitches}
            nextExpected={view.nextExpectedPitches}
          />

          {/* Legend */}
          <div className="keyboard-legend">
            <span className="legend-item"><span className="legend-swatch" style={{ background: "#4af" }} />Expected</span>
            <span className="legend-item"><span className="legend-swatch" style={{ background: "#4a4" }} />Held</span>
            <span className="legend-item"><span className="legend-swatch legend-swatch-next" />Next</span>
          </div>

          {/* Error detail */}
          {view.status === SessionStatus.ErrorFrozen && view.lastError && (
            <div className="error-box">
              <div style={{ color: "#e88", marginBottom: 8, fontWeight: "bold" }}>
                Expected vs Actual
              </div>
              <div style={{ display: "flex", gap: 24 }}>
                <div>
                  <div className="text-muted" style={{ fontSize: 12 }}>Expected</div>
                  <div style={{ fontFamily: "monospace", color: "#4a4" }}>
                    {view.lastError.expected.map(p => pitchName(p)).join(" + ")}
                  </div>
                </div>
                <div>
                  <div className="text-muted" style={{ fontSize: 12 }}>Actual</div>
                  <div style={{ fontFamily: "monospace", color: "#e44" }}>
                    {view.lastError.actual.map(pitchName).join(" + ")}
                  </div>
                </div>
              </div>
            </div>
          )}
        </>
      )}
    </main>
  );
}
