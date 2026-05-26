/**
 * Convert Scientific Pitch Notation (e.g. "C4", "A3") to MIDI note number.
 * Formula: MIDI = (octave + 1) * 12 + semitone
 *   C=0, D=2, E=4, F=5, G=7, A=9, B=11
 */
const NOTE_SEMITONES: Record<string, number> = {
  C: 0,
  D: 2,
  E: 4,
  F: 5,
  G: 7,
  A: 9,
  B: 11,
};

const SEMITONE_NAMES = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];

export function parsePitch(name: string): number {
  const match = /^([A-G])(\d+)$/.exec(name);
  if (!match) {
    throw new Error(`Invalid pitch name: "${name}"`);
  }
  const note = match[1];
  const octave = parseInt(match[2], 10);
  return (octave + 1) * 12 + NOTE_SEMITONES[note];
}

export function pitchName(midi: number): string {
  const octave = Math.floor(midi / 12) - 1;
  const semitone = midi % 12;
  const name = SEMITONE_NAMES[semitone];
  if (!name) {
    throw new Error(`No natural note name for MIDI ${midi} (semitone ${semitone})`);
  }
  return `${name}${octave}`;
}
