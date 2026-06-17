import { type Score, type ScoreJson, type Group } from "../types/index";
import { parsePitch } from "../engine/pitchNaming";

const SCORES_BASE = "/scores";

export interface ScoreSummary {
  id: string;
  title: string;
}

async function fetchJson<T>(url: string): Promise<T> {
  const res = await fetch(url);
  if (!res.ok) {
    throw new Error(`Failed to fetch ${url}: ${res.status}`);
  }
  return res.json();
}

function formatScoreTitle(id: string): string {
  // "hanon1" → "Hanon 1", "hanon12" → "Hanon 12"
  const m = /^hanon(\d+)$/i.exec(id);
  if (m) return `Hanon ${m[1]}`;
  return id;
}

export async function listScores(): Promise<ScoreSummary[]> {
  const ids = await fetchJson<string[]>(`${SCORES_BASE}/index.json`);
  return ids.map((id) => ({ id, title: formatScoreTitle(id) }));
}

export async function loadScore(id: string): Promise<Score> {
  const json = await fetchJson<ScoreJson>(`${SCORES_BASE}/${id}.json`);

  const groups: Group[] = [];
  for (const handShape of json.hand_shapes) {
    if (!handShape || handShape.length === 0) continue;

    const pitches = [...new Set(handShape.map(parsePitch))].sort((a, b) => a - b);
    if (pitches.length === 0) continue;

    groups.push({ pitches });
  }

  if (groups.length === 0) {
    throw new Error(`No groups found in ${id}.json`);
  }

  return {
    id,
    title: formatScoreTitle(id),
    groups,
  };
}
