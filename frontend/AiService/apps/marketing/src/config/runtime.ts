declare global {
  interface Window {
    __RUNTIME_CONFIG__?: Partial<RuntimeConfig>;
  }
}

export interface RuntimeConfig {
  getStartedUrl: string;
  chatAppId: string;
}

const DEFAULT_CONFIG: RuntimeConfig = {
  getStartedUrl: "/docs/user-guide/admin/overview",
  chatAppId: "app_a1042c6d0deb476abe891a914d1f38e2",
};

export function getRuntimeConfig(): RuntimeConfig {
  if (typeof window === "undefined") {
    return DEFAULT_CONFIG;
  }

  return { ...DEFAULT_CONFIG, ...window.__RUNTIME_CONFIG__ };
}
