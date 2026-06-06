import { useMemo, type ReactNode } from "react";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";

import type { PluginManager } from "./plugin-manager";
import { pluginEventBus } from "./plugin-event-bus";

type TextSegment = { type: "text"; content: string };
type PluginSegment = { type: "plugin"; messageType: string; content: unknown; rawContent: string };
type MixedSegment = TextSegment | PluginSegment;

const markdownComponents = {
  p: ({ children }: { children?: ReactNode }) => <p className="mb-2">{children}</p>,
  ul: ({ children }: { children?: ReactNode }) => <ul className="mb-2 list-disc pl-5">{children}</ul>,
  ol: ({ children }: { children?: ReactNode }) => <ol className="mb-2 list-decimal pl-5">{children}</ol>,
  li: ({ children }: { children?: ReactNode }) => <li className="mb-1">{children}</li>,
  strong: ({ children }: { children?: ReactNode }) => <strong className="font-semibold">{children}</strong>,
  em: ({ children }: { children?: ReactNode }) => <em className="italic">{children}</em>,
  code: ({ children, className }: { children?: ReactNode; className?: string }) => (
    <code className={`rounded-sm bg-black/10 px-1 py-0.5 font-mono text-[12px] ${className ?? ""}`.trim()}>{children}</code>
  ),
  pre: ({ children }: { children?: ReactNode }) => <pre className="mb-2 overflow-x-auto rounded-sm bg-black/10 p-2 font-mono text-[12px]">{children}</pre>,
  a: ({ children, href }: { children?: ReactNode; href?: string }) => (
    <a className="underline" href={href} rel="noreferrer" target="_blank">
      {children}
    </a>
  ),
  blockquote: ({ children }: { children?: ReactNode }) => (
    <blockquote className="mb-2 border-l-2 border-current/30 pl-3 opacity-90">{children}</blockquote>
  ),
};

/**
 * 从 text[startIndex] 的 '{' 开始，逐字符数花括号深度，提取完整 JSON 字符串。
 * 处理字符串内部的转义引号和嵌套花括号。
 */
function extractJsonString(text: string, startIndex: number): { json: string; endIndex: number } | null {
  if (text[startIndex] !== "{") return null;

  let depth = 0;
  let inString = false;

  for (let i = startIndex; i < text.length; i++) {
    const char = text[i];

    if (inString) {
      if (char === "\\") {
        i++;
        continue;
      }
      if (char === '"') {
        inString = false;
      }
    } else {
      if (char === '"') {
        inString = true;
      } else if (char === "{") {
        depth++;
      } else if (char === "}") {
        depth--;
        if (depth === 0) {
          return { json: text.slice(startIndex, i + 1), endIndex: i };
        }
      }
    }
  }

  return null;
}

/** 扫描文本，拆分为连续文本段和嵌入式插件 JSON 段 */
export function parseMixedContent(text: string): MixedSegment[] {
  const segments: MixedSegment[] = [];
  let lastEnd = 0;
  let i = 0;

  while (i < text.length) {
    if (text[i] === "{") {
      const result = extractJsonString(text, i);
      if (result) {
        try {
          const parsed = JSON.parse(result.json);
          const messageType = parsed?.type ?? parsed?.messageType;
          if (typeof messageType === "string" && messageType !== "text") {
            if (i > lastEnd) {
              segments.push({ type: "text", content: text.slice(lastEnd, i) });
            }
            segments.push({
              type: "plugin",
              messageType,
              content: parsed.content ?? parsed,
              rawContent: result.json,
            });
            lastEnd = result.endIndex + 1;
            i = result.endIndex + 1;
            continue;
          }
        } catch {
          // JSON 解析失败，当作普通文本，从当前 { 的下一位继续
        }
      }
    }
    i++;
  }

  if (lastEnd < text.length) {
    segments.push({ type: "text", content: text.slice(lastEnd) });
  }

  return segments;
}

/** 检查文本中是否包含插件格式的嵌入式 JSON */
export function messageContainsPlugin(text: string, excludeTypes?: string[]): boolean {
  for (let i = 0; i < text.length; i++) {
    if (text[i] === "{") {
      const result = extractJsonString(text, i);
      if (result) {
        try {
          const parsed = JSON.parse(result.json);
          const messageType = parsed?.type ?? parsed?.messageType;
          if (typeof messageType === "string" && messageType !== "text") {
            if (!excludeTypes || !excludeTypes.includes(messageType)) {
              return true;
            }
          }
        } catch {
          // continue
        }
      }
    }
  }
  return false;
}

type MixedContentRendererProps = {
  text: string;
  pluginManager: PluginManager;
  pluginsLoading?: boolean;
};

export function MixedContentRenderer({ text, pluginManager, pluginsLoading }: MixedContentRendererProps) {
  const segments = useMemo(() => parseMixedContent(text), [text]);

  return (
    <>
      {segments.map((segment, index) => {
        if (segment.type === "text") {
          return (
            <ReactMarkdown key={index} components={markdownComponents} remarkPlugins={[remarkGfm]}>
              {segment.content}
            </ReactMarkdown>
          );
        }

        const plugin = pluginManager.getRenderer(segment.messageType);
        if (!plugin) {
          if (pluginsLoading) {
            return (
              <div key={index} className="text-[12px] text-fg-subtle">
                卡片加载中...
              </div>
            );
          }
          return (
            <span key={index} className="whitespace-pre-wrap">
              {segment.rawContent}
            </span>
          );
        }

        const renderableMessage = {
          id: 0,
          type: segment.messageType,
          content: segment.content,
          rawContent: segment.rawContent,
        };
        const rendered = plugin.render(renderableMessage, { onAction: () => {}, eventBus: pluginEventBus });
        if (typeof rendered === "string") {
          return <div key={index} dangerouslySetInnerHTML={{ __html: rendered }} />;
        }
        return <div key={index}>{rendered}</div>;
      })}
    </>
  );
}
