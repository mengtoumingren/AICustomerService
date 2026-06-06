import path from "node:path";
import { fileURLToPath } from "node:url";

import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

const fromRoot = (relativePath: string) =>
  fileURLToPath(new URL(relativePath, import.meta.url));

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      "@aiservice/tokens": path.resolve(fromRoot("../../packages/tokens/src/index.ts")),
      "@aiservice/ui": path.resolve(fromRoot("../../packages/ui/src/index.ts")),
      "@aiservice/utils": path.resolve(fromRoot("../../packages/utils/src/index.ts")),
    },
  },
  server: {
    host: "0.0.0.0",
    port: 5174,
    proxy: {
      "/portal-api": {
        target: "http://localhost:5195",
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/portal-api/, ""),
      },
    },
  },
});
