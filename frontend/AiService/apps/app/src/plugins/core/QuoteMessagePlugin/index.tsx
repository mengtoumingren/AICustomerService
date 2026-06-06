import { useState } from "react";
import type { IMessagePlugin, RenderableMessage, RenderContext } from "../../plugin-interface";

type QuoteItem = {
  role: string;
  content: string;
};

type QuoteMessageContent = {
  input?: string;
  quotes?: QuoteItem[];
};

function QuotePreview({ quotes }: { quotes: QuoteItem[] }) {
  const [expanded, setExpanded] = useState(false);

  const fullText = quotes.map((q) => `${q.role}：${q.content}`).join("\n\n");
  const truncated = fullText.length > 120;
  const previewText = truncated ? fullText.slice(0, 120) + "…" : fullText;

  return (
    <div className="mt-2 rounded-sm bg-black/[0.04] border border-border-default overflow-hidden">
      <div className="px-2.5 py-1.5">
        <div className="text-[11px] text-fg-muted mb-1">引用对话内容</div>
        <div className="text-[12px] leading-5 text-fg-muted whitespace-pre-wrap break-all">
          {expanded || !truncated ? fullText : previewText}
        </div>
        {truncated ? (
          <button
            className="mt-1 text-[11px] text-accent hover:underline cursor-pointer"
            onClick={() => setExpanded((prev) => !prev)}
            type="button"
          >
            {expanded ? "收起" : "展开全部"}
          </button>
        ) : null}
      </div>
    </div>
  );
}

export const quoteMessagePlugin: IMessagePlugin = {
  id: "plugin.quote-message",
  name: "引用消息插件",
  messageTypes: ["quote-message"],
  render(message: RenderableMessage, _context: RenderContext) {
    const data = message.content as QuoteMessageContent | undefined;
    if (!data) return null;

    return (
      <div>
        {data.input ? (
          <div className="text-[13px] leading-6 text-fg-default">
            {data.input}
          </div>
        ) : null}
        {data.quotes && data.quotes.length > 0 ? (
          <QuotePreview quotes={data.quotes} />
        ) : null}
      </div>
    );
  },
};
