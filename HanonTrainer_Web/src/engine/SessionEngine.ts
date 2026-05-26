import { type Score, type SessionView, SessionStatus } from "../types/index";

interface LastError {
  expected: number[];
  actual: number[];
}

export class SessionEngine {
  private readonly _matchHoldDurationMs: number;
  private _score: Score | null = null;
  private _currentGroupIndex = 0;
  private _status: SessionStatus = SessionStatus.Idle;
  private _target = new Set<number>();
  private _held = new Set<number>();
  private _frozenOnError = false;
  private _matchHoldTimerId: ReturnType<typeof setTimeout> | null = null;
  private _roundStartedAt: number | null = null;
  private _lastRoundElapsedSeconds: number | null = null;
  private _lastError: LastError | null = null;

  private _onViewChanged: ((view: SessionView) => void) | null = null;

  constructor(matchHoldDurationMs = 30) {
    this._matchHoldDurationMs = matchHoldDurationMs;
  }

  get onViewChanged(): ((view: SessionView) => void) | null {
    return this._onViewChanged;
  }

  set onViewChanged(cb: ((view: SessionView) => void) | null) {
    this._onViewChanged = cb;
  }

  getView(): SessionView {
    return this.buildView();
  }

  // ── public controls ──

  start(score: Score): void {
    this._score = score;
    this._currentGroupIndex = 0;
    this._status = SessionStatus.WaitingInput;
    this._roundStartedAt = null;
    this._lastRoundElapsedSeconds = null;
    this._lastError = null;
    this.startGroup(this.getTargetPitches(score, 0));
    this.emit();
  }

  switchScore(score: Score): void {
    this.start(score);
  }

  resetToFirstGroup(): void {
    if (!this._score) return;
    this._currentGroupIndex = 0;
    this._status = SessionStatus.WaitingInput;
    this._roundStartedAt = null;
    this._lastRoundElapsedSeconds = null;
    this._lastError = null;
    this.startGroup(this.getTargetPitches(this._score, 0));
    this.emit();
  }

  // ── input events ──

  noteOn(pitch: number): void {
    if (this._status === SessionStatus.DevicePaused || !this._score) return;
    this._held.add(pitch);
    this.evaluateHeldState();
    this.emit();
  }

  noteOff(pitch: number): void {
    if (this._status === SessionStatus.DevicePaused || !this._score) return;
    this._held.delete(pitch);
    this.evaluateHeldState();
    this.emit();
  }

  deviceDisconnected(): void {
    this._status = SessionStatus.DevicePaused;
    this.cancelMatchHoldTimer();
    this._held.clear();
    this._frozenOnError = false;
    this._lastError = null;
    this.emit();
  }

  deviceReconnected(): void {
    if (!this._score) return;
    this._status = SessionStatus.WaitingInput;
    this.startGroup(this.getTargetPitches(this._score, this._currentGroupIndex));
    this.emit();
  }

  // ── internal helpers ──

  private getTargetPitches(score: Score, groupIndex: number): number[] {
    return [...new Set(score.groups[groupIndex].pitches)];
  }

  private startGroup(targetPitches: number[]): void {
    this.cancelMatchHoldTimer();
    this._target = new Set(targetPitches);
    this._held.clear();
    this._frozenOnError = false;
    this._lastError = null;
  }

  private evaluateHeldState(): void {
    if (this._frozenOnError) {
      if (this.setsEqual(this._held, this._target)) {
        this.advanceAfterMatch();
      }
      return;
    }

    if (this.containsWrongHeld()) {
      this.enterErrorFrozen();
      return;
    }

    if (this.setsEqual(this._held, this._target)) {
      this.ensureMatchHoldTimer();
      return;
    }

    this.cancelMatchHoldTimer();
  }

  private containsWrongHeld(): boolean {
    for (const pitch of this._held) {
      if (!this._target.has(pitch)) return true;
    }
    return false;
  }

  private ensureMatchHoldTimer(): void {
    if (this._matchHoldTimerId !== null) return;

    this._matchHoldTimerId = setTimeout(() => {
      this._matchHoldTimerId = null;
      if (this._status === SessionStatus.DevicePaused || !this._score || this._frozenOnError) return;
      if (!this.setsEqual(this._held, this._target)) return;
      this.advanceAfterMatch();
      this.emit();
    }, this._matchHoldDurationMs);
  }

  private cancelMatchHoldTimer(): void {
    if (this._matchHoldTimerId !== null) {
      clearTimeout(this._matchHoldTimerId);
      this._matchHoldTimerId = null;
    }
  }

  private enterErrorFrozen(): void {
    this.cancelMatchHoldTimer();
    this._frozenOnError = true;
    this._status = SessionStatus.ErrorFrozen;
    this._lastError = {
      expected: [...this._target].sort((a, b) => a - b),
      actual: [...this._held].sort((a, b) => a - b),
    };
  }

  private advanceAfterMatch(): void {
    if (!this._score) return;

    if (this._currentGroupIndex === 0) {
      this._roundStartedAt = Date.now();
    }

    const completedCurrentRound = this._currentGroupIndex === this._score.groups.length - 1;
    if (completedCurrentRound && this._roundStartedAt !== null) {
      this._lastRoundElapsedSeconds = Math.max(
        0,
        Math.floor((Date.now() - this._roundStartedAt) / 1000),
      );
      this._roundStartedAt = null;
    }

    this._currentGroupIndex = (this._currentGroupIndex + 1) % this._score.groups.length;
    this.startGroup(this.getTargetPitches(this._score, this._currentGroupIndex));
    this._status = SessionStatus.WaitingInput;
  }

  private setsEqual(a: Set<number>, b: Set<number>): boolean {
    if (a.size !== b.size) return false;
    for (const x of a) {
      if (!b.has(x)) return false;
    }
    return true;
  }

  private buildView(): SessionView {
    if (!this._score) {
      return {
        status: SessionStatus.Idle,
        exerciseId: null,
        exerciseTitle: null,
        currentGroupIndex: null,
        totalGroups: null,
        expectedPitches: [],
        heldPitches: [],
        nextExpectedPitches: [],
        lastError: null,
        elapsedSeconds: null,
        previousElapsedSeconds: null,
      };
    }

    return {
      status: this._status,
      exerciseId: this._score.id,
      exerciseTitle: this._score.title ?? null,
      currentGroupIndex: this._currentGroupIndex,
      totalGroups: this._score.groups.length,
      expectedPitches: [...this._target].sort((a, b) => a - b),
      heldPitches: [...this._held].sort((a, b) => a - b),
      nextExpectedPitches: this.getTargetPitches(
        this._score,
        (this._currentGroupIndex + 1) % this._score.groups.length,
      ).sort((a, b) => a - b),
      lastError: this._status === SessionStatus.ErrorFrozen ? this._lastError : null,
      elapsedSeconds: this.resolveElapsedSeconds(),
      previousElapsedSeconds: this._lastRoundElapsedSeconds,
    };
  }

  private resolveElapsedSeconds(): number | null {
    if (this._roundStartedAt === null) return null;
    return Math.max(0, Math.floor((Date.now() - this._roundStartedAt) / 1000));
  }

  private emit(): void {
    this._onViewChanged?.(this.buildView());
  }
}
