import { getRuntimeConfig } from "./runtime";

const runtime = getRuntimeConfig();

export const CHAT_CONFIG = {
  appId: runtime.chatAppId ?? "app_a1042c6d0deb476abe891a914d1f38e2",
};
