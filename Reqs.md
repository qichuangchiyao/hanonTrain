# HanonTrainer Requirements

## 1. 目标

系统只做两件事：

1. `mid -> notes.json`
2. 实时 MIDI 输入正确性判定

## 2. 功能需求

### 2.1 转换命令

- 支持 `--convert <scoreId>`（单条转换）
- 支持 `--convert`（扫描并转换所有存在 `source.mid` 的条目）
- 输出文件固定为 `scores/<id>/notes.json`

### 2.2 实时判定

- 仅判定音高（pitch），忽略力度/通道/BPM
- 输入窗口：100ms
- 匹配条件：`held-set == target-set`
- 不匹配：进入冻结态并显示 expected/actual
- 恢复条件：held-set 恢复为 target-set 后自动继续

## 3. 数据格式（运行时唯一格式）

`notes.json` 必须是以下结构：

```json
{
  "meta": {
    "source": "hanon_no1.mid",
    "type": "hanon_parallel_hands"
  },
  "hand_shapes": [
    ["C3", "C4"],
    ["D3", "D4"],
    ["E3", "E4"]
  ]
}
```

约束：

- 仅支持 `meta + hand_shapes`
- 不再支持旧格式 `groups/index/notes/pitch`
- `hand_shapes` 元素为音名字符串，使用 Scientific Pitch Notation

## 4. 交互需求

- 启动后列出可用条目
- 用户可选择 MIDI 输入设备
- 运行中支持：
  - `数字 + Enter`：切换条目
  - `r + Enter`：重置
  - `q`：退出

## 5. 非功能需求

- 平台：Windows
- 运行时：.NET 10
- 项目结构：`App + Core + Midi`（`MidiTypeDump` 独立工具）