# HanonTrainer

基于 MIDI 键盘输入的哈农练习实时反馈工具，拆分为两个独立的子项目。

## 子项目概览

| | HanonTrainer_dotNet | HanonTrainer_Web |
|---|---|---|
| **类型** | CLI 终端应用 | 浏览器 Web 应用 |
| **技术栈** | .NET 10 + C# | Vite + React 19 + TypeScript |
| **运行环境** | Windows | 任何支持 Chrome 的平台 |
| **MIDI 接入** | Windows MIDI API | Web MIDI API |
| **界面** | 纯文本终端 | 图形界面（虚拟键盘、计时器、主题切换） |
| **部署方式** | 本地运行 | Caddy 部署，LAN 内 HTTPS 访问 |
| **离线支持** | — | PWA（Service Worker 缓存） |

## 功能对比

### 共有的功能

- **曲谱格式**：相同的 JSON 格式（`hand_shapes` + Scientific Pitch Notation）
- **判定引擎**：相同的状态机逻辑（Idle → WaitingInput → ErrorFrozen），错误冻结、纠正后恢复
- **MIDI 输入**：实时接收 MIDI 键盘输入并匹配目标音组
- **曲谱数据**：共享 hanon1~hanon11 的 JSON/MID 文件

### dotNet 特有

- MIDI → JSON 转换（`--convert`）：将 `.mid` 曲谱文件转换为 `.json`
- 自检模式（`--selftest`）：无设备时验证判定逻辑
- 终端命令交互：数字切换条目、r 重置、q 退出

### Web 特有

- 88 键虚拟键盘：可视化显示目标按键、当前按下、下一组提示
- 计时器：当前轮计时 + 上一轮成绩
- 深色/浅色/跟随系统主题
- 可折叠曲谱侧边栏
- PWA 安装：Android Chrome 可添加到主屏幕离线使用
- LAN 部署：通过 Caddy 在局域网内供平板/手机访问

## 曲谱转换流程

```
scores/*.mid  ──(dotNet --convert)──>  scores/*.json
                                          │
                          ┌───────────────┴───────────────┐
                          ▼                               ▼
                  HanonTrainer_dotNet            HanonTrainer_Web
                  (直接读取 scores/)           (复制到 public/scores/)
```

## 项目结构

```
hanonTrain/
├── README.md                    # 本文件
├── scores/                      # 共享曲谱（MIDI + JSON）
├── HanonTrainer_dotNet/         # .NET CLI 项目
│   ├── HanonTrain.slnx
│   ├── HanonTrainer.App/
│   ├── HanonTrainer.Core/
│   ├── HanonTrainer.Midi/
│   ├── MidiTypeDump/
│   └── scores/                  # dotNet 曲谱副本（开发使用）
└── HanonTrainer_Web/            # Web 项目
    ├── package.json
    ├── vite.config.ts
    ├── public/scores/           # Web 曲谱副本（构建打包）
    └── src/
        ├── engine/              # 判定引擎（TS 重写）
        ├── midi/                # Web MIDI API 封装
        ├── components/          # React UI 组件
        ├── theme/               # 主题系统
        └── types/               # 类型定义
```

## 快速开始

```bash
# dotNet 版本
cd HanonTrainer_dotNet
dotnet build HanonTrain.slnx
dotnet run --project HanonTrainer.App --selftest

# Web 版本
cd HanonTrainer_Web
npm install
npm run dev
```
