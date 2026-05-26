export type Pitch = number;

export enum SessionStatus {
  Idle = "Idle",
  WaitingInput = "WaitingInput",
  ErrorFrozen = "ErrorFrozen",
  DevicePaused = "DevicePaused",
}

export interface Group {
  pitches: Pitch[];
}

export interface Score {
  id: string;
  title?: string;
  groups: Group[];
}

export interface ScoreJson {
  meta: {
    source: string;
    type: string;
  };
  hand_shapes: string[][];
}

export interface SessionView {
  status: SessionStatus;
  exerciseId: string | null;
  exerciseTitle: string | null;
  currentGroupIndex: number | null;
  totalGroups: number | null;
  expectedPitches: Pitch[];
  heldPitches: Pitch[];
  nextExpectedPitches: Pitch[];
  lastError: { expected: Pitch[]; actual: Pitch[] } | null;
  elapsedSeconds: number | null;
  previousElapsedSeconds: number | null;
}
