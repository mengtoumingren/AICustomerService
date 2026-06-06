import { type ReactNode } from "react";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";

const components = {
  p: ({ children }: { children?: ReactNode }) => <p className="mb-2 last:mb-0">{children}</p>,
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
  h1: ({ children }: { children?: ReactNode }) => <h1 className="mb-2 text-[16px] font-bold">{children}</h1>,
  h2: ({ children }: { children?: ReactNode }) => <h2 className="mb-2 text-[15px] font-bold">{children}</h2>,
  h3: ({ children }: { children?: ReactNode }) => <h3 className="mb-2 text-[14px] font-bold">{children}</h3>,
  table: ({ children }: { children?: ReactNode }) => <table className="mb-2 w-full border-collapse text-[13px]">{children}</table>,
  th: ({ children }: { children?: ReactNode }) => <th className="border border-border-default px-2 py-1 font-semibold">{children}</th>,
  td: ({ children }: { children?: ReactNode }) => <td className="border border-border-default px-2 py-1">{children}</td>,
};

export function MarkdownContent({ content }: { content: string | null | undefined }) {
  if (!content) return null;

  return (
    <ReactMarkdown components={components} remarkPlugins={[remarkGfm]}>
      {content}
    </ReactMarkdown>
  );
}
