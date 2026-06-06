type EventHandler = (action: string, data: unknown) => void;

export class PluginEventBus {
  readonly debugId = Math.random().toString(36).slice(2, 6);
  private actionHandlers = new Map<string, Set<EventHandler>>();

  on(action: string, handler: EventHandler): void {
    if (!this.actionHandlers.has(action)) {
      this.actionHandlers.set(action, new Set());
    }
    this.actionHandlers.get(action)!.add(handler);
  }

  off(action: string, handler: EventHandler): void {
    this.actionHandlers.get(action)?.delete(handler);
  }

  emit(action: string, data: unknown): void {
    this.actionHandlers.get(action)?.forEach((handler) => {
      try {
        handler(action, data);
      } catch {
        // 单个处理器异常不影响其他处理器
      }
    });

    // 额外派发 DOM CustomEvent，作为脚本插件与 React 组件之间的桥接
    // 避免因 HMR 模块实例失配导致事件丢失
    if (typeof window !== "undefined") {
      try {
        window.dispatchEvent(
          new CustomEvent("__plugin_bus:" + action, { detail: { action, data } }),
        );
      } catch {
        // CustomEvent 派发失败不影响主流程
      }
    }
  }
}

function getInstance(): PluginEventBus {
  if (typeof window !== "undefined") {
    const existing = (window as unknown as Record<string, unknown>).__pluginEventBus;
    // 不依赖 instanceof（可能因打包多实例导致原型不同），用 duck type 检查
    if (existing && typeof (existing as PluginEventBus).on === "function" && typeof (existing as PluginEventBus).emit === "function") {
      console.log("[pluginEventBus] Reusing existing instance id=" + (existing as PluginEventBus).debugId + " from window.__pluginEventBus");
      return existing as PluginEventBus;
    }
  }
  const instance = new PluginEventBus();
  if (typeof window !== "undefined") {
    (window as unknown as Record<string, unknown>).__pluginEventBus = instance;
  }
  console.log("[pluginEventBus] Created new instance id=" + instance.debugId);
  return instance;
}

export const pluginEventBus = getInstance();
