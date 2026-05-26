# HanonTrainer Web

基于方案（Vite + React + TypeScript + Web MIDI API）重写哈农练习项目。

## 目标

- 迁移 `HanonTrainer.Core` 判定逻辑至 TypeScript
- 通过 Web MIDI API 接收 MIDI 键盘输入
- PWA 支持，PC Chrome 和 Android Chrome 均可运行
- 复用现有 `scores/*.json` 曲谱数据

## 技术栈

| 层 | 技术 |
|---|------|
| 脚手架 | Vite |
| UI 框架 | React 19 |
| 类型系统 | TypeScript |
| MIDI 接入 | Web MIDI API (浏览器原生) |
| PWA 离线 | vite-plugin-pwa |
| 样式 | 待定 |

## 项目结构（规划）

```
HanonTrainer_Web/
├── index.html
├── package.json
├── tsconfig.json
├── vite.config.ts
├── public/
│   └── scores/           # 曲谱 json 文件
├── src/
│   ├── main.tsx
│   ├── App.tsx
│   ├── engine/
│   │   └── SessionEngine.ts   # 判定状态机（Core 迁移）
│   ├── midi/
│   │   └── webMidi.ts         # Web MIDI API 封装
│   ├── components/
│   │   ├── ScoreList.tsx       # 选曲界面
│   │   ├── PracticeView.tsx    # 练习主界面
│   │   └── DevicePicker.tsx    # MIDI 设备选择
│   └── types/
│       └── index.ts            # 类型定义
└── README.md
```

## 平台支持

| 平台 | 浏览器 | MIDI |
|------|--------|------|
| Windows | Chrome | USB / BLE |
| Android | Chrome 86+ | USB / BLE |
| macOS | Chrome | USB / BLE |

## 快速开始

```bash
npm install
npm run dev
```

## 与原项目的关系

- 原 .NET 项目 `HanonTrain.slnx` 保持不变，独立维护
- 本目录为 Web 版本，与 .NET 版本共享逻辑设计但不共享代码
