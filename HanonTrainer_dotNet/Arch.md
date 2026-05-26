# HanonTrainer Architecture

## 1. 核心范围

- 将 `scores/<id>.mid` 转换为 `scores/<id>.json`
- 基于 `scores/<id>.json` 的目标音组进行实时 MIDI 判定

## 2. 运行项目

- `HanonTrainer.App`: 命令入口与终端交互
- `HanonTrainer.Core`: 曲谱读取/转换、判定引擎
- `HanonTrainer.Midi`: MIDI 设备适配（midi-dot-net2）
- `MidiTypeDump`: 独立工具（不进主链路）

## 3. 数据契约

运行时 `scores/<id>.json` 统一格式：

```json
{
  "meta": {
    "source": "hanon_no1.mid",
    "type": "hanon_parallel_hands"
  },
  "hand_shapes": [
    ["C3", "C4"],
    ["D3", "D4"]
  ]
}
```

- `hand_shapes` 每项表示一个目标集合
- 音名采用 Scientific Pitch Notation（`C4=60`, `A4=69`）
- 不支持旧 `groups/index/notes/pitch` 契约

## 4. 数据流

```mermaid
flowchart LR
  sourceMid[scores_id_mid] --> converter[MidiToNotesConverter]
  converter --> notesJson[scores_id_json_meta_hand_shapes]
  notesJson --> repo[ScoreRepository]
  repo --> groups[PitchSetGroups]
  groups --> engine[SessionEngineMatcher]
  engine --> feedback[TerminalFeedback]
```

## 5. 判定语义

- 当 `held-set == target-set` 时启动短暂确认计时（默认 30ms）
- 计时结束仍保持匹配则通过并前进到下一音组
- 错误后冻结，后续按键使集合恢复匹配时自动解冻并前进
