import type { ScoreSummary } from "../engine/ScoreRepository";

interface Props {
  scores: ScoreSummary[];
  selectedId: string | null;
  onSelect: (id: string) => void;
  collapsed: boolean;
  onToggle: () => void;
}

export function ScoreList({ scores, selectedId, onSelect, collapsed, onToggle }: Props) {
  return (
    <nav className={`score-list${collapsed ? " collapsed" : ""}`}>
      <button className="score-toggle" onClick={onToggle} title={collapsed ? "Show scores" : "Hide scores"}>
        {collapsed ? "\u25B6" : "\u25C0"}
      </button>
      {!collapsed && (
        <>
          <h3>Scores</h3>
          <ul>
            {scores.map((s) => (
              <li key={s.id}>
                <button
                  className={s.id === selectedId ? "active" : ""}
                  onClick={() => onSelect(s.id)}
                >
                  {s.title}
                </button>
              </li>
            ))}
          </ul>
        </>
      )}
    </nav>
  );
}
