export type PluginLoadResult = {
  success: boolean;
  pluginId: string;
  error?: string;
};

/**
 * 加载一组 JS 插件源码。
 * 每个源码必须是 IIFE 格式，内部调用 window.__registerPlugin() 自注册。
 */
export function loadPluginSources(
  sources: { id: string; sourceCode: string }[],
): Promise<PluginLoadResult[]> {
  return Promise.all(
    sources.map(async (item) => {
      try {
        return await loadSingleSource(item.id, item.sourceCode);
      } catch (err) {
        return { success: false, pluginId: item.id, error: String(err) };
      }
    }),
  );
}

function loadSingleSource(
  pluginId: string,
  sourceCode: string,
): Promise<PluginLoadResult> {
  return new Promise((resolve) => {
    try {
      const blob = new Blob([sourceCode], { type: "application/javascript" });
      const blobUrl = URL.createObjectURL(blob);

      const script = document.createElement("script");
      script.src = blobUrl;
      script.onload = () => {
        URL.revokeObjectURL(blobUrl);
        resolve({ success: true, pluginId });
      };
      script.onerror = () => {
        URL.revokeObjectURL(blobUrl);
        resolve({ success: false, pluginId, error: "脚本加载失败" });
      };
      document.body.appendChild(script);
    } catch (error) {
      resolve({ success: false, pluginId, error: String(error) });
    }
  });
}
