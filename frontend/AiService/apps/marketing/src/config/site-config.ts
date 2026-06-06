import { getRuntimeConfig } from "./runtime";

const runtime = getRuntimeConfig();

export const SITE_CONFIG = {
  getStartedUrl: runtime.getStartedUrl ?? "/docs/user-guide/admin/overview",
};
