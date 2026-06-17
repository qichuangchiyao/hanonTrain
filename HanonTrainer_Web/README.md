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
npm run dev      # 开发模式
npm run build    # 生产构建 → dist/
```

## Caddy 部署

生产构建后使用 [Caddy](https://caddyserver.com/) 部署，支持 LAN 内 HTTPS 访问。

### Caddyfile 示例

将 `<project-root>` 替换为实际项目路径，`192.168.x.x` 替换为服务器 LAN IP：

```
https://localhost:8443, https://192.168.x.x:8443 {
    tls internal
    root * <project-root>\HanonTrainer_Web\dist
    file_server {
        index index.html
    }
    try_files {path} /index.html
}
```

> `tls internal` 生成自签名证书，浏览器首次访问需信任该证书。
> `try_files` 确保 SPA 路由回退到 `index.html`。

启动 Caddy（Windows）：

```powershell
cd D:\ProgramFiles\caddy
.\caddy.exe run
```

或作为后台服务：

```powershell
.\caddy.exe start
```

之后可通过 `https://<LAN-IP>:8443` 从局域网内其他设备（平板、手机）访问。

## 与原项目的关系

- 原 .NET 项目 `HanonTrain.slnx` 保持不变，独立维护
- 本目录为 Web 版本，与 .NET 版本共享逻辑设计但不共享代码
