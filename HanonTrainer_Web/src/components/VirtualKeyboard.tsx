import type { Pitch } from "../types/index";

interface Props {
  expected: Pitch[];
  held: Pitch[];
  nextExpected: Pitch[];
}

const LOWEST = 21;  // A0
const HIGHEST = 108; // C8 (88-key standard)

function isBlack(midi: number): boolean {
  const s = midi % 12;
  return s === 1 || s === 3 || s === 6 || s === 8 || s === 10;
}

// Build white key lookup: MIDI → white key index (0-based among white keys in range)
const whiteIndexMap = new Map<number, number>();
const whiteKeys: number[] = [];
let wi = 0;
for (let m = LOWEST; m <= HIGHEST; m++) {
  if (!isBlack(m)) {
    whiteIndexMap.set(m, wi++);
    whiteKeys.push(m);
  }
}
const TOTAL_WHITE = whiteKeys.length; // 52 (88-key piano)

/** Returns the white key MIDI immediately below this black key */
function naturalBelow(midi: number): number {
  let prev = midi - 1;
  while (prev >= LOWEST && isBlack(prev)) prev--;
  return prev;
}

export function VirtualKeyboard({ expected, held, nextExpected }: Props) {
  const expectedSet = new Set(expected);
  const heldSet = new Set(held);
  const nextSet = new Set(nextExpected);

  const wkPct = 100 / TOTAL_WHITE; // white key width as % of container
  const bkPct = wkPct * 0.7; // black key width = 70% of white key
  const bkHalf = bkPct / 2;

  return (
    <div className="vkeyboard">
      {/* White keys */}
      {whiteKeys.map((m, idx) => {
        const isExp = expectedSet.has(m);
        const isHeld = heldSet.has(m);
        const isNext = nextSet.has(m);
        let cls = "vk-white";
        if (isHeld) cls += isExp ? " vk-held-ok" : " vk-held-err";
        else if (isExp) cls += " vk-expected";
        if (isNext && !isExp && !isHeld) cls += " vk-next";
        return (
          <div
            key={m}
            className={cls}
            style={{
              left: `${idx * wkPct}%`,
              width: `${wkPct}%`,
            }}
          />
        );
      })}

      {/* Black keys */}
      {Array.from({ length: HIGHEST - LOWEST + 1 }, (_, i) => LOWEST + i)
        .filter(isBlack)
        .map((m) => {
          const isExp = expectedSet.has(m);
          const isHeld = heldSet.has(m);
          const isNext = nextSet.has(m);
          let cls = "vk-black";
          if (isHeld) cls += isExp ? " vk-held-ok" : " vk-held-err";
          else if (isExp) cls += " vk-expected";
          if (isNext && !isExp && !isHeld) cls += " vk-next";
          const below = naturalBelow(m);
          const belowIdx = whiteIndexMap.get(below)!;
          return (
            <div
              key={m}
              className={cls}
              style={{
                left: `calc(${(belowIdx + 1) * wkPct}% - ${bkHalf}%)`,
                width: `${bkPct}%`,
              }}
            />
          );
        })}
    </div>
  );
}
