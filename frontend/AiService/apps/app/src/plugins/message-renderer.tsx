import type { ReactNode } from "react";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";

import type { RenderableMessage, RenderContext } from "./plugin-interface";
import type { PluginManager } from "./plugin-manager";
import { pluginEventBus } from "./plugin-event-bus";

const markdownComponents = {
  p: ({ children }: { children?: ReactNode }) => <p className="mb-2 last:mb-0">{children}</p>,
  ul: ({ children }: { children?: ReactNode }) => <ul className="mb-2 list-disc pl-5 last:mb-0">{children}</ul>,
  ol: ({ children }: { children?: ReactNode }) => <ol className="mb-2 list-decimal pl-5 last:mb-0">{children}</ol>,
  li: ({ children }: { children?: ReactNode }) => <li className="mb-1 last:mb-0">{children}</li>,
  strong: ({ children }: { children?: ReactNode }) => <strong className="font-semibold">{children}</strong>,
  em: ({ children }: { children?: ReactNode }) => <em className="italic">{children}</em>,
  code: ({ children, className }: { children?: ReactNode; className?: string }) => (
    <code className={`rounded-sm bg-black/10 px-1 py-0.5 font-mono text-[12px] ${className ?? ""}`.trim()}>{children}</code>
  ),
  pre: ({ children }: { children?: ReactNode }) => <pre className="mb-2 overflow-x-auto rounded-sm bg-black/10 p-2 font-mono text-[12px] last:mb-0">{children}</pre>,
  a: ({ children, href }: { children?: ReactNode; href?: string }) => <a className="underline" href={href} rel="noreferrer" target="_blank">{children}</a>,
  blockquote: ({ children }: { children?: ReactNode }) => <blockquote className="mb-2 border-l-2 border-current/30 pl-3 opacity-90 last:mb-0">{children}</blockquote>,
};

type MessageRendererProps = {
  messageType: string;
  content: unknown;
  rawContent: string;
  pluginManager: PluginManager;
  pluginsLoading?: boolean;
};

export function PluginMessageContent({ messageType, content, rawContent, pluginManager, pluginsLoading }: MessageRendererProps) {
  if (messageType === "text") {
    const textContent = typeof content === "string" ? content : "";
    return (
      <ReactMarkdown components={markdownComponents} remarkPlugins={[remarkGfm]}>
        {textContent}
      </ReactMarkdown>
    );
  }

  const plugin = pluginManager.getRenderer(messageType);

  // 插件尚未加载完成时显示占位，避免先回退 markdown 再切换的闪烁
  if (!plugin) {
    if (pluginsLoading) {
      return <div className="text-[12px] text-fg-subtle">卡片加载中...</div>;
    }

    const fallbackText = typeof content === "string" ? content : rawContent;
    return (
      <ReactMarkdown components={markdownComponents} remarkPlugins={[remarkGfm]}>
        {fallbackText}
      </ReactMarkdown>
    );
  }

  const renderableMessage: RenderableMessage = {
    id: 0,
    type: messageType,
    content,
    rawContent,
  };

  const context: RenderContext = {
    onAction: (action, data) => {
      plugin.handleAction?.(action, data);
    },
    eventBus: pluginEventBus,
  };

  const rendered = plugin.render(renderableMessage, context);
  if (typeof rendered === "string") {
    return <div dangerouslySetInnerHTML={{ __html: rendered }} />;
  }
  return <>{rendered}</>;
}
