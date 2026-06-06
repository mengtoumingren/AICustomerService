import path from "node:path";
import { fileURLToPath } from "node:url";

import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

const fromRoot = (relativePath: string) =>
  fileURLToPath(new URL(relativePath, import.meta.url));

const gatewayTarget = process.env.VITE_GATEWAY_PROXY_TARGET ?? "http://localhost:5233";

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
    port: 5173,
    proxy: {
      "/identity-service": {
        target: gatewayTarget,
        changeOrigin: true,
      },
      "/teams-service": {
        target: gatewayTarget,
        changeOrigin: true,
      },
      "/applications-service": {
        target: gatewayTarget,
        changeOrigin: true,
      },
      "/agents-service": {
        target: gatewayTarget,
        changeOrigin: true,
      },
      "/knowledgebase-service": {
        target: gatewayTarget,
        changeOrigin: true,
      },
      "/conversation-service": {
        target: gatewayTarget,
        changeOrigin: true,
      },
      "/auditlog-service": {
        target: gatewayTarget,
        changeOrigin: true,
      },
      "/ticket-service": {
        target: gatewayTarget,
        changeOrigin: true,
      },
    },
  },
});
