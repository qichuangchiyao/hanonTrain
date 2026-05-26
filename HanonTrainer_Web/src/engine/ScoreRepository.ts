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
  // We know the score IDs from the files we copied.
  // In a real deployment you'd need a manifest or API endpoint.
  // For now, try known IDs and collect those that exist.
  const ids = ["hanon1", "hanon2", "hanon3", "hanon4", "hanon5", "hanon6"];

  const results: ScoreSummary[] = [];
  for (const id of ids) {
    try {
      await fetchJson<ScoreJson>(`${SCORES_BASE}/${id}.json`);
      results.push({
        id,
        title: formatScoreTitle(id),
      });
    } catch {
      // skip missing scores
    }
  }

  results.sort((a, b) => a.id.localeCompare(b.id));
  return results;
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
