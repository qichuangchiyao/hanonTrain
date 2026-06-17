import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import { VitePWA } from "vite-plugin-pwa";
import { readdirSync, writeFileSync } from "fs";
import { resolve } from "path";

function scoresIndexPlugin() {
  return {
    name: "scores-index",
    buildStart() {
      const scoresDir = resolve(__dirname, "public/scores");
      const ids = readdirSync(scoresDir)
        .filter((f) => f.endsWith(".json") && f !== "index.json")
        .map((f) => f.replace(/\.json$/, ""))
        .sort((a, b) => a.localeCompare(b, undefined, { numeric: true }));
      writeFileSync(resolve(scoresDir, "index.json"), JSON.stringify(ids));
    },
  };
}

export default defineConfig({
  plugins: [
    scoresIndexPlugin(),
    react(),
    VitePWA({
      registerType: "autoUpdate",
      workbox: {
        globPatterns: ["**/*.{js,css,html,json,svg}"],
      },
      manifest: {
        name: "HanonTrainer",
        short_name: "Hanon",
        start_url: "/",
        display: "standalone",
        background_color: "#1a1a2e",
        theme_color: "#1a1a2e",
        icons: [
          {
            src: "/icon.svg",
            sizes: "192x192",
            type: "image/svg+xml",
          },
        ],
      },
    }),
  ],
});
