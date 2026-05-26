# HanonTrainer

两个基于 MIDI 输入的哈农练习反馈工具（Windows + .NET 10，C# / Chrome + React）。

当前聚焦两个核心能力：

1. 将 `scores/*.mid` 转换为同名 `scores/*.json`
2. 基于 MIDI 输入进行实时正确性判定（错误冻结/纠正后恢复）

## 项目结构

- `HanonTrainer.App`：CLI 入口、运行流程、终端反馈
- `HanonTrainer.Core`：曲谱解析/转换、判定状态机与核心模型
- `HanonTrainer.Midi`：MIDI 设备枚举、连接和事件适配
- `MidiTypeDump`：独立诊断工具
- `scores/`：本地曲谱目录（资产平铺，使用同名 `.mid/.json`）

## 环境要求

- Windows
- .NET SDK 10.0.x
- 可用 MIDI 输入设备（真实运行时）

## 快速开始

### 1) 构建

```bash
dotnet build HanonTrain.slnx
```

### 2) 运行自检（不需要设备）

```bash
dotnet run --project HanonTrainer.App/HanonTrainer.App.csproj --selftest
```

### 3) 转换曲谱（mid -> 同名 json）

```bash
dotnet run --project HanonTrainer.App/HanonTrainer.App.csproj --convert
dotnet run --project HanonTrainer.App/HanonTrainer.App.csproj --convert 001
```

### 4) 真实运行（需要 MIDI 设备）

```bash
dotnet run --project HanonTrainer.App/HanonTrainer.App.csproj
```

## 曲谱 json 格式（仅支持此格式）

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

说明：

- `hand_shapes` 的每一项表示一个目标音组（集合）
- 音名使用 Scientific Pitch Notation（如 `C4 = MIDI 60`, `A4 = MIDI 69`）

## 终端命令

- `数字 + Enter`：切换练习条目
- `r + Enter`：重置到当前条目第 1 音组
- `q`：退出
