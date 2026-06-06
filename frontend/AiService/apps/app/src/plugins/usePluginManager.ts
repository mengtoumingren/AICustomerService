import { useEffect, useMemo, useState } from "react";

import { PluginManager } from "./plugin-manager";
import { loadPluginSources } from "./plugin-loader";
import { getConversationPluginSources, getConversationPluginSourcesByCustomer } from "../features/conversation/api";
import { quoteMessagePlugin } from "./core/QuoteMessagePlugin/index";

declare global {
  interface Window {
    __registerPlugin: (data: unknown) => void;
  }
}

type UsePluginManagerResult = {
  pluginManager: PluginManager;
  loading: boolean;
  error: string | null;
};

export function usePluginManager(appId?: string, customerAuth?: boolean): UsePluginManagerResult {
  console.log("[usePluginManager] Initializing plugin manager for appId:", appId);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const pluginManager = useMemo(() => {
    const manager = new PluginManager();

    // 注册内置插件（始终可用，不依赖后端动态加载）
    manager.register(quoteMessagePlugin);

    window.__registerPlugin = (data: unknown) => {
      manager.registerFromScript(data as any);
    };

    return manager;
  }, []);

  useEffect(() => {
    console.log("[usePluginManager] useEffect 触发, appId:", appId, "类型:", typeof appId, "长度:", appId?.length);
    if (!appId) {
      setLoading(false);
      return;
    }

    let disposed = false;
    const currentAppId = appId;
    setLoading(true);
    setError(null);

    async function load() {
      try {
        const fetchSources = customerAuth ? getConversationPluginSourcesByCustomer : getConversationPluginSources;
        const sources = await fetchSources(currentAppId);

        if (disposed) return;

        console.log(`[usePluginManager] 获取到 ${sources.length} 个插件`);
        if (sources.length > 0) {
          const results = await loadPluginSources(sources);
          if (disposed) return;

          const failed = results.filter((r) => !r.success);
          const succeeded = results.filter((r) => r.success);
          if (succeeded.length > 0) {
            console.log(`[usePluginManager] ${succeeded.length} 个插件加载成功:`, succeeded.map((r) => r.pluginId));
          }
          if (failed.length > 0) {
            console.warn(`[usePluginManager] ${failed.length} 个插件加载失败:`, failed);
          }
        }

        if (!disposed) {
          setLoading(false);
        }
      } catch (err) {
        console.error("[usePluginManager] 插件加载异常:", err);
        if (!disposed) {
          setError(String(err));
          setLoading(false);
        }
      }
    }
    console.log("[usePluginManager] 准备调用 load()");
    void load();

    return () => {
      console.log("[usePluginManager] useEffect 清理");
      disposed = true;
    };
  }, [appId]);

  return { pluginManager, loading, error };
}
