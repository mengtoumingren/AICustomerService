import type { ReactNode } from "react";
import type { DocContentBlock } from "../../data/docs-types";

type DocContentProps = {
  blocks: DocContentBlock[];
};

function renderInlineText(text: string): ReactNode {
  const parts = text.split(/(\*\*[^*]+\*\*)/g);
  return parts.map((part, i) => {
    if (part.startsWith("**") && part.endsWith("**")) {
      return <strong key={i}>{part.slice(2, -2)}</strong>;
    }
    return part;
  });
}

function renderBlock(block: DocContentBlock, index: number) {
  switch (block.type) {
    case "paragraph":
      return (
        <p key={index} className="mb-4 text-[15px] leading-7 text-fg-default">
          {renderInlineText(block.content)}
        </p>
      );

    case "heading":
      if (block.level === 2) {
        return (
          <h2
            key={index}
            className="mb-4 mt-10 text-[22px] font-semibold tracking-[-0.01em] text-fg-default"
          >
            {block.content}
          </h2>
        );
      }
      return (
        <h3
          key={index}
          className="mb-3 mt-6 text-[16px] font-semibold text-fg-default"
        >
          {block.content}
        </h3>
      );

    case "code":
      return (
        <pre
          key={index}
          className="mb-4 overflow-x-auto rounded-sm border border-border-default bg-canvas-subtle p-4 text-[13px] leading-6"
        >
          <code className="font-mono text-fg-default">{block.content}</code>
        </pre>
      );

    case "list":
      const ListTag = block.ordered ? "ol" : "ul";
      return (
        <ListTag
          key={index}
          className={cn(
            "mb-4 pl-6 text-[15px] leading-7 text-fg-default",
            block.ordered ? "list-decimal" : "list-disc",
          )}
        >
          {block.items.map((item, i) => (
            <li key={i}>{renderInlineText(item)}</li>
          ))}
        </ListTag>
      );

    case "note":
      const variantStyles = {
        info: "border-l-4 border-accent bg-accent-muted/30",
        warning:
          "border-l-4 border-warning bg-[rgba(154,103,0,0.08)]",
        tip: "border-l-4 border-success bg-[rgba(26,127,55,0.08)]",
      };
      const variantLabels = {
        info: "提示",
        warning: "注意",
        tip: "建议",
      };
      return (
        <div
          key={index}
          className={cn(
            "mb-4 rounded-sm px-4 py-3 text-[14px] leading-6 text-fg-default",
            variantStyles[block.variant],
          )}
        >
          <span className="mb-1 block text-[12px] font-semibold uppercase tracking-[0.05em] text-fg-muted">
            {variantLabels[block.variant]}
          </span>
          {renderInlineText(block.content)}
        </div>
      );

    case "divider":
      return (
        <hr key={index} className="my-8 border-border-muted" />
      );

    case "download":
      return (
        <div key={index} className="mb-4 rounded-sm border border-border-default bg-canvas-subtle p-4">
          <p className="text-[13px] leading-6 text-fg-muted">
            {block.description}
          </p>
          <a
            href={block.url}
            download
            className="mt-2 inline-flex items-center gap-2 rounded-md bg-[#0969da] px-4 py-2 text-[13px] font-semibold text-white transition hover:bg-[#0550ae]"
          >
            <svg className="h-4 w-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 10v6m0 0l-3-3m3 3l3-3m2 8H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
            </svg>
            {block.label}
          </a>
        </div>
      );

    default:
      return null;
  }
}

function cn(...classes: (string | boolean | undefined | null)[]) {
  return classes.filter(Boolean).join(" ");
}

export function DocContent({ blocks }: DocContentProps) {
  return <div className="max-w-[720px]">{blocks.map(renderBlock)}</div>;
}
