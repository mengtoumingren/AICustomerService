import type { ReactNode } from "react";
import type { PluginEventBus } from "./plugin-event-bus";

export interface IMessagePlugin {
  readonly id: string;
  readonly name: string;
  readonly messageTypes: string[];
  render(message: RenderableMessage, context: RenderContext): ReactNode | string;
  handleAction?(action: string, data: unknown): void;
}

export type RenderableMessage = {
  id: number;
  type: string;
  content: unknown;
  rawContent?: string;
};

export type RenderContext = {
  onAction: (action: string, data: unknown) => void;
  eventBus?: PluginEventBus;
};

/** 外部 JS 插件通过 window.__registerPlugin 传入的原始格式 */
export type ScriptPluginData = {
  id: string;
  name: string;
  messageTypes: string[];
  render: (message: RenderableMessage, context?: RenderContext) => ReactNode | string;
};
