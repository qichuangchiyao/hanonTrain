import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { SessionEngine } from "./SessionEngine";
import { SessionStatus, type Score } from "../types";

function makeScore(overrides: Partial<Score> = {}): Score {
  return {
    id: "test1",
    title: "Test Score",
    groups: [
      { pitches: [60, 67] },   // C4, G4
      { pitches: [62, 69] },   // D4, A4
      { pitches: [64, 71] },   // E4, B4
    ],
    ...overrides,
  };
}

describe("SessionEngine", () => {
  let engine: SessionEngine;

  beforeEach(() => {
    vi.useFakeTimers();
    engine = new SessionEngine(30);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("initial view is Idle", () => {
    const view = engine.getView();
    expect(view.status).toBe(SessionStatus.Idle);
    expect(view.exerciseId).toBeNull();
  });

  it("start transitions to WaitingInput", () => {
    const score = makeScore();
    engine.start(score);
    const view = engine.getView();
    expect(view.status).toBe(SessionStatus.WaitingInput);
    expect(view.exerciseId).toBe("test1");
    expect(view.currentGroupIndex).toBe(0);
    expect(view.totalGroups).toBe(3);
    expect(view.expectedPitches).toEqual([60, 67]);
  });

  it("advances after holding correct notes for 30ms", () => {
    const score = makeScore();
    engine.start(score);

    engine.noteOn(60);
    engine.noteOn(67);

    // timer not fired yet
    expect(engine.getView().currentGroupIndex).toBe(0);

    vi.advanceTimersByTime(30);

    expect(engine.getView().currentGroupIndex).toBe(1);
    expect(engine.getView().expectedPitches).toEqual([62, 69]);
    expect(engine.getView().status).toBe(SessionStatus.WaitingInput);
  });

  it("enters ErrorFrozen on wrong note", () => {
    const score = makeScore();
    engine.start(score);

    engine.noteOn(60);
    engine.noteOn(99); // wrong note

    const view = engine.getView();
    expect(view.status).toBe(SessionStatus.ErrorFrozen);
    expect(view.lastError).toEqual({
      expected: [60, 67],
      actual: [60, 99],
    });
  });

  it("recovers from ErrorFrozen when wrong note released and correct notes held", () => {
    const score = makeScore();
    engine.start(score);

    // press wrong note
    engine.noteOn(60);
    engine.noteOn(99);
    expect(engine.getView().status).toBe(SessionStatus.ErrorFrozen);

    // release wrong note, correct notes still held
    engine.noteOff(99);
    // still frozen because held != target (only 60, missing 67)
    expect(engine.getView().status).toBe(SessionStatus.ErrorFrozen);
    expect(engine.getView().currentGroupIndex).toBe(0);

    // press the correct remaining note → recovery + advance
    engine.noteOn(67);
    expect(engine.getView().currentGroupIndex).toBe(1);
    expect(engine.getView().status).toBe(SessionStatus.WaitingInput);
  });

  it("stays in ErrorFrozen if wrong note still held", () => {
    const score = makeScore();
    engine.start(score);

    engine.noteOn(60);
    engine.noteOn(99);
    expect(engine.getView().status).toBe(SessionStatus.ErrorFrozen);

    engine.noteOn(67); // correct note added but wrong note still held
    expect(engine.getView().status).toBe(SessionStatus.ErrorFrozen);
    expect(engine.getView().currentGroupIndex).toBe(0);
  });

  it("cancels match timer if held changes before 30ms", () => {
    const score = makeScore();
    engine.start(score);

    engine.noteOn(60);
    engine.noteOn(67);
    // release one key before timer fires
    engine.noteOff(60);

    vi.advanceTimersByTime(30);
    // should NOT have advanced
    expect(engine.getView().currentGroupIndex).toBe(0);
  });

  it("does not re-arm timer on repeated noteOn of same pitch", () => {
    const score = makeScore();
    engine.start(score);

    engine.noteOn(60);
    engine.noteOn(67);
    // duplicate noteOn (should be a no-op for timer)
    engine.noteOn(60);

    vi.advanceTimersByTime(30);
    expect(engine.getView().currentGroupIndex).toBe(1);
  });

  it("deviceDisconnected enters DevicePaused and clears held", () => {
    const score = makeScore();
    engine.start(score);

    engine.noteOn(60);
    engine.deviceDisconnected();

    const view = engine.getView();
    expect(view.status).toBe(SessionStatus.DevicePaused);
    expect(view.heldPitches).toEqual([]);
  });

  it("deviceReconnected restores WaitingInput", () => {
    const score = makeScore();
    engine.start(score);

    engine.deviceDisconnected();
    engine.deviceReconnected();

    const view = engine.getView();
    expect(view.status).toBe(SessionStatus.WaitingInput);
    expect(view.heldPitches).toEqual([]);
    expect(view.expectedPitches).toEqual([60, 67]);
  });

  it("ignores noteOn/noteOff while DevicePaused", () => {
    const score = makeScore();
    engine.start(score);

    engine.deviceDisconnected();
    engine.noteOn(60);
    engine.noteOn(67);
    vi.advanceTimersByTime(30);

    expect(engine.getView().status).toBe(SessionStatus.DevicePaused);
    expect(engine.getView().currentGroupIndex).toBe(0);
  });

  it("emits view via onViewChanged callback", () => {
    const score = makeScore();
    const views: string[] = [];

    engine.onViewChanged = (v) => views.push(v.status);

    engine.start(score);
    engine.noteOn(60);
    engine.noteOn(67);
    vi.advanceTimersByTime(30);

    expect(views).toEqual([
      SessionStatus.WaitingInput,  // start
      SessionStatus.WaitingInput,  // noteOn 60 (not matched)
      SessionStatus.WaitingInput,  // noteOn 67 (timer started)
      SessionStatus.WaitingInput,  // timer fired → advance
    ]);
  });

  it("resets to first group", () => {
    const score = makeScore();
    engine.start(score);

    // advance to group 2
    engine.noteOn(60);
    engine.noteOn(67);
    vi.advanceTimersByTime(30);
    engine.noteOn(62);
    engine.noteOn(69);
    vi.advanceTimersByTime(30);
    expect(engine.getView().currentGroupIndex).toBe(2);

    engine.resetToFirstGroup();
    expect(engine.getView().currentGroupIndex).toBe(0);
    expect(engine.getView().expectedPitches).toEqual([60, 67]);
    expect(engine.getView().status).toBe(SessionStatus.WaitingInput);
  });

  it("tracks round elapsed time", () => {
    const score = makeScore();
    engine.start(score);

    // complete group 0 → _roundStartedAt is set here
    engine.noteOn(60);
    engine.noteOn(67);
    vi.advanceTimersByTime(30);
    expect(engine.getView().currentGroupIndex).toBe(1);
    // elapsed starts from when group 0 was just completed, so ~0
    expect(engine.getView().elapsedSeconds).toBe(0);

    // wait 5s, then complete group 1
    vi.advanceTimersByTime(5000);
    engine.noteOn(62);
    engine.noteOn(69);
    vi.advanceTimersByTime(30);
    expect(engine.getView().currentGroupIndex).toBe(2);
    expect(engine.getView().elapsedSeconds).toBe(5);

    // wait 3s, then complete group 2 (last group → wraps to 0)
    vi.advanceTimersByTime(3000);
    engine.noteOn(64);
    engine.noteOn(71);
    vi.advanceTimersByTime(30);
    expect(engine.getView().currentGroupIndex).toBe(0);
    expect(engine.getView().previousElapsedSeconds).toBe(8);
  });

  it("switchScore resets to new score", () => {
    const score1 = makeScore();
    const score2 = makeScore({
      id: "test2",
      groups: [{ pitches: [48] }],
    });

    engine.start(score1);
    engine.switchScore(score2);

    const view = engine.getView();
    expect(view.exerciseId).toBe("test2");
    expect(view.totalGroups).toBe(1);
    expect(view.currentGroupIndex).toBe(0);
    expect(view.expectedPitches).toEqual([48]);
  });

  it("advances immediately from ErrorFrozen when correct after wrong release", () => {
    const score = makeScore();
    engine.start(score);

    // enter error frozen with wrong key
    engine.noteOn(99);
    expect(engine.getView().status).toBe(SessionStatus.ErrorFrozen);

    // release wrong key and press correct ones
    engine.noteOff(99);
    engine.noteOn(60);
    engine.noteOn(67);

    // advances immediately (no 30ms wait from error recovery)
    expect(engine.getView().currentGroupIndex).toBe(1);
    expect(engine.getView().status).toBe(SessionStatus.WaitingInput);
  });
});
