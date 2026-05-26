# HanonTrainer Web — Plan

## 1. 项目目标

将哈农钢琴练习反馈工具从 Windows .NET 迁移为 Web 应用，使 PC Chrome 和 Android Chrome 均可使用，通过 USB/BLE MIDI 键盘进行实时按键正确性判定。

## 2. 核心概念

### 2.1 专有名词

| 术语 | 含义 |
|------|------|
| **Score** | 一个练习条目，对应 `scores/<id>.json`，由数个音组构成 |
| **Group（音组）** | 一组应同时按下的音高（pitch）集合。如 `[C3, C4]` 表示同时按下 C3 和 C4 |
| **held-set** | 当前用户正在按下的所有琴键音高集合 |
| **target-set** | 当前音组的目标音高集合 |
| **冻结态（ErrorFrozen）** | 按错后进入的状态，直到 held-set 恢复正确才自动解除 |
| **匹配确认计时** | held-set == target-set 后需保持 30ms，计时结束后判定为通过，前进到下一音组 |

### 2.2 判定状态机

```
                    ┌─────────┐
         启动 ────→ │WaitingInput│
                    └───┬─────┘
                        │ NoteOn/NoteOff
        ┌───────────────┼───────────────────┐
        ▼               ▼                   ▼
 held==target?   含错误键?            其他（不完整）
        │               │                   │
        ▼               ▼                   ▼
 启动30ms计时     进入ErrorFrozen      取消计时
        │         （冻结）            （继续等待）
        ▼               │
  计时结束？             │ held变为==target？
        │               │
        ▼               ▼
  Advance →         自动恢复
 下一音组 →     WaitingInput
  最后一个音组后
  回到第一音组
```

### 2.3 输入窗口

与原设计不同，当前代码**不再是"空集合变非空时启动 100ms 窗口"**。现在的逻辑是：

- 每次 NoteOn / NoteOff 立即触发 `EvaluateHeldStateLocked()`
- 当 `held-set == target-set` 时启动 30ms 一次性计时器
- 计时器触发时若仍匹配则通过并前进

## 3. 数据格式

### 3.1 Score JSON（`scores/<id>.json`）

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

运行时加载后转换为内部模型：

```typescript
interface Score {
  id: string;           // 文件名（不含扩展名）
  title?: string;       // meta.source 或自定义
  groups: Group[];
}

interface Group {
  pitches: number[];    // MIDI note number，如 C4=60, A4=69
}
```

### 3.2 音名映射（Scientific Pitch Notation → MIDI Note Number）

| 音名 | MIDI | 音名 | MIDI |
|------|------|------|------|
| C3 | 48 | C4 | 60 |
| D3 | 50 | D4 | 62 |
| E3 | 52 | E4 | 64 |
| F3 | 53 | F4 | 65 |
| G3 | 55 | G4 | 67 |
| A3 | 57 | A4 | 69 |
| B3 | 59 | B4 | 71 |

公式：`MIDI = (octave + 1) * 12 + semitone`，其中 `C=0, D=2, E=4, F=5, G=7, A=9, B=11`

## 4. 组件树

```
App
├── DevicePicker        # 首次：选择 MIDI 输入设备
│   └── 设备列表
│       └── 选择 + 确认按钮
│
└── MainLayout          # 选好设备后
    ├── ScoreList        # 左侧：曲目列表
    │   └── 条目项 × N（高亮当前选中）
    │
    └── PracticeView     # 右侧：练习主界面
        ├── 状态栏：Status + 计时
        ├── 音组进度：当前组 / 总组数
        ├── 期望音显示：Expected（pitch 列表或音名）
        ├── 当前按键显示：Held（pitch 列表或音名）
        └── 错误提示：Expected vs Actual（仅冻结态）
```

### 4.1 状态展示

| SessionStatus | 显示效果 |
|---------------|---------|
| Idle | 初始待命 |
| WaitingInput | 正常弹奏中，显示当前目标音组 |
| ErrorFrozen | 红色高亮，显示 expected/actual 差异 |
| DevicePaused | MIDI 设备断开，暂停判定 |

### 4.2 交互

| 操作 | 原 CLI | Web 对应 |
|------|--------|----------|
| 切换曲目 | `数字 + Enter` | 点击 ScoreList 中的条目 |
| 重置 | `r + Enter` | 点击 Reset 按钮 |
| 退出 | `q` | （不需要，关标签页即可） |

## 5. SessionEngine 移植细节

### 5.1 从 C# 到 TypeScript 的映射

| C# | TypeScript | 说明 |
|----|------------|------|
| `lock (_sync) { }` | 删除 | JS 单线程，无需锁 |
| `Timer(_ => ..., null, duration, Infinite)` | `setTimeout(() => {...}, duration)` | 一次性计时器 |
| `HashSet<int>` | `Set<number>` | 集合操作 |
| `event Action<T>` | 回调函数或 EventEmitter | 状态变更通知 |
| `DateTimeOffset.UtcNow` | `Date.now()` | 计时用（毫秒精度） |
| `Thread.Sleep(140)`（自检中） | `await delay(140)` | 异步等待 |

### 5.2 SessionEngine 接口

```typescript
class SessionEngine {
  constructor(matchHoldDurationMs: number);  // 默认 30

  // 输入事件
  noteOn(pitch: number): void;
  noteOff(pitch: number): void;
  deviceDisconnected(): void;
  deviceReconnected(): void;

  // 控制
  start(score: Score): void;
  switchScore(score: Score): void;
  resetToFirstGroup(): void;

  // 状态读取
  getView(): SessionView;  // 当前完整状态快照
  onViewChanged: (view: SessionView) => void;  // 状态变化回调
}
```

### 5.3 SessionView 结构

```typescript
interface SessionView {
  status: SessionStatus;
  exerciseId: string | null;
  exerciseTitle: string | null;
  currentGroupIndex: number | null;
  totalGroups: number | null;
  expectedPitches: number[];
  heldPitches: number[];
  lastError: { expected: number[]; actual: number[] } | null;
  elapsedSeconds: number | null;
  previousElapsedSeconds: number | null;
}

enum SessionStatus {
  Idle = "Idle",
  WaitingInput = "WaitingInput",
  ErrorFrozen = "ErrorFrozen",
  DevicePaused = "DevicePaused",
}
```

### 5.4 判定核心逻辑

```typescript
private evaluateHeldState(): void {
  if (this.frozenOnError) {
    // 已冻结：检查是否恢复正确
    if (this.setsEqual(this.held, this.target)) {
      this.advanceAfterMatch();  // 恢复 → 前进
    }
    return;
  }

  if (this.containsWrongHeld()) {
    this.enterErrorFrozen();  // 按了目标外键 → 冻结
    return;
  }

  if (this.setsEqual(this.held, this.target)) {
    this.ensureMatchHoldTimer();  // 全部正确 → 启动 30ms 确认计时
    return;
  }

  // 不完整：取消计时器
  this.cancelMatchHoldTimer();
}
```

### 5.5 计轮逻辑

- `currentGroupIndex` 从 0 重新开始时记录轮次起始时间
- 完成最后一个音组时计算本轮耗时（`elapsedSeconds`），存入 `previousElapsedSeconds`
- `currentGroupIndex` 取模回到 0，开始新一轮

## 6. MIDI 接入

### 6.1 Web MIDI API 使用

```typescript
async function connectMidi(): Promise<MIDIInput> {
  const access = await navigator.requestMIDIAccess();
  const inputs = Array.from(access.inputs.values());
  // 用户选择一个 input...
  return selectedInput;
}
```

### 6.2 MIDI 事件处理

```typescript
input.onmidimessage = (event: MIDIMessageEvent) => {
  const [status, note, velocity] = event.data;  // Uint8Array
  const channel = status & 0x0f;
  const command = status & 0xf0;

  if (command === 0x90 && velocity > 0) {
    engine.noteOn(note);       // Note On
  } else if (command === 0x80 || (command === 0x90 && velocity === 0)) {
    engine.noteOff(note);      // Note Off（含 Note On velocity=0 的情况）
  }
};
```

### 6.3 设备断连检测

Web MIDI API 提供 `statechange` 事件：

```typescript
access.onstatechange = (event) => {
  if (event.port.type === "input" && event.port.state === "disconnected") {
    engine.deviceDisconnected();
  } else if (event.port.type === "input" && event.port.state === "connected") {
    engine.deviceReconnected();
  }
};
```

## 7. 样式方案

使用 **Tailwind CSS** 或 **CSS Modules**。两者对比：

| | Tailwind CSS | CSS Modules |
|---|---|---|
| 学习成本 | 需要记 class 名 | 写原生 CSS |
| 响应式 | 内建 | 需手写 media query |
| 适合场景 | 快速出 UI | 精细控制 |

推荐 Tailwind CSS（v4），与 Vite 集成简单，练习界面不需要复杂样式。

## 8. PWA 配置

### 8.1 manifest（关键字段）

```json
{
  "name": "HanonTrainer",
  "short_name": "Hanon",
  "start_url": "/",
  "display": "standalone",
  "background_color": "#1a1a2e",
  "theme_color": "#1a1a2e",
  "icons": [{ "src": "/icon-192.png", "sizes": "192x192", "type": "image/png" }]
}
```

### 8.2 Service Worker

使用 `vite-plugin-pwa` 的 `generateSW` 策略，自动预缓存所有静态资源。

## 9. 项目初始化命令

```bash
npm create vite@latest HanonTrainer_Web -- --template react-ts
cd HanonTrainer_Web
npm install
npm install @types/webmidi       # Web MIDI API 类型
npm install tailwindcss @tailwindcss/vite
npm install vite-plugin-pwa
```

## 10. 实施分阶段

### Phase 1：引擎核心
- [ ] 创建类型定义 (`types/index.ts`)
- [ ] 实现音名映射工具 (`engine/pitchNaming.ts`)
- [ ] 实现 SessionEngine
- [ ] 单元测试（自检逻辑）

### Phase 2：MIDI 接入
- [ ] 封装 Web MIDI API (`midi/webMidi.ts`)
- [ ] DevicePicker 组件
- [ ] 连接/断连处理

### Phase 3：UI 界面
- [ ] ScoreList 组件
- [ ] PracticeView 组件
- [ ] 状态展示（expected/held/error）
- [ ] 计时显示
- [ ] 重置按钮

### Phase 4：曲谱加载
- [ ] 复制 `scores/*.json` 到 `public/scores/`
- [ ] ScoreRepository（加载 + 列表）
- [ ] 音名 → pitch 转换

### Phase 5：PWA + 打磨
- [ ] vite-plugin-pwa 配置
- [ ] manifest.json
- [ ] 响应式布局（PC 横屏 + Android 横屏）
- [ ] 样式美化

## 11. 与原 .NET 项目的关系

- 本目录与父目录 `HanonTrain.slnx` 共享 `scores/` 数据但不共享代码
- 判定逻辑设计一致，实现各自维护
- `HanonTrainer.Core/SessionEngine.cs` 是本阶段唯一需要参考的源文件
