import { describe, expect, it } from "vitest";
import { parsePitch, pitchName } from "./pitchNaming";

describe("parsePitch", () => {
  it("converts C4 to MIDI 60", () => {
    expect(parsePitch("C4")).toBe(60);
  });

  it("converts A4 to MIDI 69", () => {
    expect(parsePitch("A4")).toBe(69);
  });

  it("converts C3 to MIDI 48", () => {
    expect(parsePitch("C3")).toBe(48);
  });

  it("converts B1 to MIDI 35", () => {
    expect(parsePitch("B1")).toBe(35);
  });

  it("converts G5 to MIDI 79", () => {
    expect(parsePitch("G5")).toBe(79);
  });

  it("throws on invalid pitch name", () => {
    expect(() => parsePitch("H4")).toThrow('Invalid pitch name: "H4"');
    expect(() => parsePitch("C#4")).toThrow('Invalid pitch name: "C#4"');
    expect(() => parsePitch("")).toThrow("Invalid pitch name");
  });
});

describe("pitchName", () => {
  it("converts MIDI 60 to C4", () => {
    expect(pitchName(60)).toBe("C4");
  });

  it("converts MIDI 69 to A4", () => {
    expect(pitchName(69)).toBe("A4");
  });

  it("converts MIDI 48 to C3", () => {
    expect(pitchName(48)).toBe("C3");
  });

  it("converts MIDI 35 to B1", () => {
    expect(pitchName(35)).toBe("B1");
  });

  it("round-trips all natural notes across octaves 1-5", () => {
    const notes = ["C", "D", "E", "F", "G", "A", "B"];
    for (let octave = 1; octave <= 5; octave++) {
      for (const note of notes) {
        const name = `${note}${octave}`;
        expect(pitchName(parsePitch(name))).toBe(name);
      }
    }
  });
});
