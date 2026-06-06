import type { IMessagePlugin, RenderableMessage, RenderContext, ScriptPluginData } from "./plugin-interface";

export class PluginManager {
  private plugins = new Map<string, IMessagePlugin>();
  private typeToPlugin = new Map<string, string>();

  register(plugin: IMessagePlugin): void {
    if (this.plugins.has(plugin.id)) {
      return;
    }

    this.plugins.set(plugin.id, plugin);
    for (const messageType of plugin.messageTypes) {
      this.typeToPlugin.set(messageType, plugin.id);
    }
  }

  /** 注册由外部 JS 脚本通过 __registerPlugin() 传入的插件 */
  registerFromScript(data: ScriptPluginData): void {
    if (this.plugins.has(data.id)) {
      return;
    }

    const plugin: IMessagePlugin = {
      id: data.id,
      name: data.name,
      messageTypes: data.messageTypes,
      render(message: RenderableMessage, _context: RenderContext) {
        return data.render(message, _context);
      },
    };

    this.register(plugin);
  }

  getRenderer(messageType: string): IMessagePlugin | null {
    const pluginId = this.typeToPlugin.get(messageType);
    if (!pluginId) {
      return null;
    }
    return this.plugins.get(pluginId) ?? null;
  }

  /** 返回所有已注册的插件 ID 列表 */
  listPlugins(): string[] {
    return Array.from(this.plugins.keys());
  }
}
