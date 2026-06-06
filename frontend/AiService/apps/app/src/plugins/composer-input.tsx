import { forwardRef, useCallback, useEffect, useImperativeHandle, useRef, useState } from "react";
import type { PluginManager } from "./plugin-manager";
import type { RenderableMessage } from "./plugin-interface";
import { parseMixedContent } from "./mixed-content-renderer";

// --- Block types ---

type TextBlock = {
  id: string;
  type: "text";
  content: string;
};

type PluginBlock = {
  id: string;
  type: "plugin";
  messageType: string;
  content: unknown;
  rawContent: string;
};

type InputBlock = TextBlock | PluginBlock;

let idCounter = 0;
function genId(): string {
  return `cb-${++idCounter}`;
}

// --- Props ---

type ComposerInputProps = {
  placeholder?: string;
  pluginManager: PluginManager;
  pluginsLoading?: boolean;
  disabled?: boolean;
  noBorder?: boolean;
  onEmptyChange?: (empty: boolean) => void;
  onSubmit?: (text: string) => void;
};

export type ComposerInputHandle = {
  getValue(): string;
  clear(): void;
  setContent(text: string): void;
};

// --- Component ---

export const ComposerInput = forwardRef<ComposerInputHandle, ComposerInputProps>(function ComposerInput(
  { placeholder = "输入消息", pluginManager, pluginsLoading = false, disabled = false, noBorder = false, onEmptyChange, onSubmit },
  ref,
) {
  const [blocks, setBlocks] = useState<InputBlock[]>([{ id: genId(), type: "text", content: "" }]);
  const blocksRef = useRef(blocks);
  blocksRef.current = blocks;

  const textareaRefs = useRef<Map<string, HTMLTextAreaElement>>(new Map());
  const containerRef = useRef<HTMLDivElement>(null);

  // --- Auto-resize ---

  const resizeTextarea = useCallback((id: string) => {
    const el = textareaRefs.current.get(id);
    if (!el) return;
    el.style.height = "auto";
    el.style.height = el.scrollHeight + "px";
  }, []);

  // Resize all textareas when blocks change (e.g., after split)
  useEffect(() => {
    blocks.forEach((b) => {
      if (b.type === "text") resizeTextarea(b.id);
    });
  }, [blocks, resizeTextarea]);

  // --- Focus management ---

  useEffect(() => {
    // Focus the newly created empty text block after a split
    const lastText = [...blocks].reverse().find((b) => b.type === "text");
    if (lastText && lastText.content === "") {
      const el = textareaRefs.current.get(lastText.id);
      if (el && document.activeElement !== el) {
        el.focus();
      }
    }
  }, [blocks]);

  // --- Text change handler (with plugin detection) ---

  const handleTextChange = useCallback(
    (blockId: string, newText: string) => {
      if (disabled) return;

      const segments = parseMixedContent(newText);
      const hasPlugin = segments.some((s) => s.type === "plugin");

      if (hasPlugin) {
        setBlocks((prev) => {
          const idx = prev.findIndex((b) => b.id === blockId);
          if (idx === -1) return prev;

          const newBlocks: InputBlock[] = [];
          for (const seg of segments) {
            if (seg.type === "text") {
              if (!seg.content) continue;
              newBlocks.push({ id: genId(), type: "text", content: seg.content });
            } else {
              newBlocks.push({
                id: genId(),
                type: "plugin",
                messageType: seg.messageType,
                content: seg.content,
                rawContent: seg.rawContent,
              });
            }
          }

          // Ensure last block is text for continued typing
          if (newBlocks.length === 0 || newBlocks[newBlocks.length - 1].type !== "text") {
            newBlocks.push({ id: genId(), type: "text", content: "" });
          }

          const result = [...prev];
          result.splice(idx, 1, ...newBlocks);
          return result;
        });
      } else {
        setBlocks((prev) =>
          prev.map((b) => (b.id === blockId && b.type === "text" ? { ...b, content: newText } : b)),
        );
      }

      requestAnimationFrame(() => resizeTextarea(blockId));
    },
    [disabled, resizeTextarea],
  );

  // --- Delete plugin block ---

  const handleDeletePlugin = useCallback((blockId: string) => {
    setBlocks((prev) => {
      const idx = prev.findIndex((b) => b.id === blockId);
      if (idx === -1) return prev;

      const result = prev.filter((b) => b.id !== blockId);

      // Merge adjacent text blocks after removal
      const mergeIdx = Math.min(idx, result.length - 1);
      if (
        mergeIdx > 0 &&
        result[mergeIdx - 1]?.type === "text" &&
        result[mergeIdx]?.type === "text"
      ) {
        const merged: TextBlock = {
          id: genId(),
          type: "text",
          content: result[mergeIdx - 1].content + result[mergeIdx].content,
        };
        result.splice(mergeIdx - 1, 2, merged);
      }

      // Ensure at least one text block exists
      if (result.length === 0 || !result.some((b) => b.type === "text")) {
        result.push({ id: genId(), type: "text", content: "" });
      }

      return result;
    });
  }, []);

  // --- Track empty state ---

  useEffect(() => {
    const empty =
      !blocks.some((b) => (b.type === "text" ? b.content.trim() !== "" : true));
    onEmptyChange?.(empty);
  }, [blocks, onEmptyChange]);

  // --- Exposed handle ---

  useImperativeHandle(
    ref,
    () => ({
      getValue(): string {
        return blocksRef.current
          .filter((b) => (b.type === "text" ? b.content.trim() !== "" : true))
          .map((b) => (b.type === "text" ? b.content : b.rawContent))
          .join("");
      },
      clear(): void {
        setBlocks([{ id: genId(), type: "text", content: "" }]);
      },
      setContent(text: string): void {
        const segments = parseMixedContent(text);
        const hasPlugin = segments.some((s) => s.type === "plugin");

        if (hasPlugin) {
          const newBlocks: InputBlock[] = [];
          for (const seg of segments) {
            if (seg.type === "text") {
              if (!seg.content) continue;
              newBlocks.push({ id: genId(), type: "text", content: seg.content });
            } else {
              newBlocks.push({
                id: genId(),
                type: "plugin",
                messageType: seg.messageType,
                content: seg.content,
                rawContent: seg.rawContent,
              });
            }
          }
          if (newBlocks.length === 0 || newBlocks[newBlocks.length - 1].type !== "text") {
            newBlocks.push({ id: genId(), type: "text", content: "" });
          }
          setBlocks(newBlocks);
        } else {
          setBlocks([{ id: genId(), type: "text", content: text }]);
        }
      },
    }),
    [],
  );

  const trySubmit = useCallback((): string | null => {
    const text = blocksRef.current
      .filter((b) => (b.type === "text" ? b.content.trim() !== "" : true))
      .map((b) => (b.type === "text" ? b.content : b.rawContent))
      .join("");
    if (!text.trim()) return null;
    return text;
  }, []);

  // --- Keyboard ---

  const handleTextKeyDown = useCallback(
    (e: React.KeyboardEvent<HTMLTextAreaElement>) => {
      // Enter → submit (Shift+Enter for newline)
      if (e.key === "Enter" && !e.shiftKey && !(e.ctrlKey || e.metaKey)) {
        e.preventDefault();
        const text = trySubmit();
        if (text && onSubmit) {
          onSubmit(text);
        }
        return;
      }

      // Backspace on empty text block → remove it (unless it's the only text block)
      if (e.key === "Backspace") {
        const el = e.currentTarget;
        if (el.selectionStart === 0 && el.selectionEnd === 0 && el.value === "") {
          const blockId = el.dataset.blockId;
          if (!blockId) return;

          const textBlocks = blocksRef.current.filter((b) => b.type === "text");
          if (textBlocks.length <= 1) return;

          e.preventDefault();
          setBlocks((prev) => {
            const idx = prev.findIndex((b) => b.id === blockId);
            if (idx <= 0) return prev;

            const result = prev.filter((_, i) => i !== idx);

            // Merge adjacent text blocks if needed
            if (
              idx - 1 < result.length &&
              result[idx - 1]?.type === "text" &&
              result[idx]?.type === "text"
            ) {
              const merged: TextBlock = {
                id: genId(),
                type: "text",
                content: result[idx - 1].content + result[idx].content,
              };
              result.splice(idx - 1, 2, merged);
            }

            return result;
          });
        }
      }
    },
    [trySubmit],
  );

  // --- Focus container when clicking empty area ---

  const handleContainerClick = useCallback((e: React.MouseEvent) => {
    // Only focus if clicking the container itself, not a textarea/button
    if (e.target === containerRef.current) {
      const lastText = [...blocksRef.current].reverse().find((b) => b.type === "text");
      if (lastText) {
        const el = textareaRefs.current.get(lastText.id);
        el?.focus();
      }
    }
  }, []);

  // --- Render ---

  const lastBlock = blocks[blocks.length - 1];

  return (
    <div
      ref={containerRef}
      className={`cursor-text bg-canvas-default px-3 pt-3 ${noBorder ? "" : "rounded-sm border border-border-default py-2 transition focus-within:border-accent focus-within:ring-4 focus-within:ring-[rgba(9,105,218,0.3)] min-h-[48px]"}`}
      onClick={handleContainerClick}
    >
      <div className="flex flex-col gap-2">
        {blocks.map((block) => {
          if (block.type === "text") {
            const isLast = block.id === lastBlock?.id;

            return (
              <textarea
                key={block.id}
                data-block-id={block.id}
                ref={(el) => {
                  if (el) textareaRefs.current.set(block.id, el);
                  else textareaRefs.current.delete(block.id);
                }}
                value={block.content}
                onChange={(e) => handleTextChange(block.id, e.target.value)}
                onKeyDown={handleTextKeyDown}
                placeholder={isLast ? placeholder : ""}
                disabled={disabled}
                rows={1}
                className="w-full resize-none overflow-hidden border-0 bg-transparent p-0 text-[14px] text-fg-default outline-none focus:ring-0 placeholder:text-fg-muted"
              />
            );
          }

          // --- Plugin block ---
          const plugin = pluginManager.getRenderer(block.messageType);
          let rendered: React.ReactNode = null;

          if (!plugin) {
            if (pluginsLoading) {
              rendered = <div className="text-[12px] text-fg-subtle">卡片加载中...</div>;
            } else {
              rendered = (
                <span className="whitespace-pre-wrap text-[13px]">{block.rawContent}</span>
              );
            }
          } else {
            const renderable: RenderableMessage = {
              id: 0,
              type: block.messageType,
              content: block.content,
              rawContent: block.rawContent,
            };
            const result = plugin.render(renderable, { onAction: () => {} });
            if (typeof result === "string") {
              rendered = <div dangerouslySetInnerHTML={{ __html: result }} />;
            } else {
              rendered = <>{result}</>;
            }
          }

          return (
            <div
              key={block.id}
              className="group relative rounded-sm border border-border-default bg-canvas-subtle p-2"
            >
              <div className="text-[13px] leading-6">{rendered}</div>
              <button
                type="button"
                onClick={() => handleDeletePlugin(block.id)}
                className="absolute -right-1.5 -top-1.5 flex h-5 w-5 items-center justify-center rounded-full border border-border-default bg-canvas-default text-[11px] text-fg-muted opacity-0 transition hover:bg-canvas-subtle hover:text-fg-default group-hover:opacity-100"
                title="删除"
              >
                ×
              </button>
            </div>
          );
        })}
      </div>
    </div>
  );
});
