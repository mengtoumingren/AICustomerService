type CachedPluginSource = {
  id: string;
  sourceCode: string;
};

type PluginCacheEntry = {
  sources: CachedPluginSource[];
  cachedAt: number;
};

const CACHE_PREFIX = "plugin_cache_";

export function getPluginCache(appId: string): CachedPluginSource[] | null {
  try {
    const raw = localStorage.getItem(CACHE_PREFIX + appId);
    if (!raw) return null;

    const entry = JSON.parse(raw) as PluginCacheEntry;
    if (!Array.isArray(entry.sources) || entry.sources.length === 0) {
      return null;
    }

    return entry.sources;
  } catch {
    return null;
  }
}

export function setPluginCache(appId: string, sources: CachedPluginSource[]): void {
  try {
    const entry: PluginCacheEntry = {
      sources,
      cachedAt: Date.now(),
    };
    localStorage.setItem(CACHE_PREFIX + appId, JSON.stringify(entry));
  } catch {
    // localStorage 不可用时静默失败
  }
}
