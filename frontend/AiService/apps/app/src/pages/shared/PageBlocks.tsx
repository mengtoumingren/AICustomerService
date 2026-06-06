import type { PropsWithChildren, ReactNode } from "react";

import { Card, StatusBadge } from "@aiservice/ui";

export function MetricGrid({
  items,
}: {
  items: ReadonlyArray<{ label: string; value: string; hint: string }>;
}) {
  return (
    <section className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
      {items.map((metric) => (
        <Card className="p-4" key={metric.label}>
          <p className="text-[12px] font-semibold text-fg-muted">{metric.label}</p>
          <div className="mt-2 flex items-end justify-between gap-3">
            <strong className="text-[24px] font-semibold tracking-[-0.02em] text-fg-default">
              {metric.value}
            </strong>
            <span className="text-[12px] text-fg-muted">{metric.hint}</span>
          </div>
        </Card>
      ))}
    </section>
  );
}

export function SectionCard({
  actions,
  children,
  description,
  title,
}: PropsWithChildren<{
  actions?: ReactNode;
  description: string;
  title: ReactNode;
}>) {
  return (
    <Card>
      <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
        <div>
          <h2 className="text-[16px] font-semibold text-fg-default">{title}</h2>
          <p className="mt-1 text-[12px] text-fg-muted">{description}</p>
        </div>
        {actions}
      </div>
      <div>{children}</div>
    </Card>
  );
}

export function ListRow({
  action,
  detail,
  extra,
  meta,
  title,
  tone,
}: {
  action?: ReactNode;
  detail?: ReactNode;
  extra?: ReactNode;
  meta?: string;
  title: string;
  tone?: "neutral" | "success" | "warning" | "danger" | "info";
}) {
  return (
    <div className="grid grid-cols-[minmax(0,1fr)_auto] gap-4 border-b border-border-muted px-4 py-3 last:border-b-0 hover:bg-canvas-subtle">
      <div className="min-w-0">
        <div className="flex items-center gap-2">
          <span className="font-semibold text-fg-default">{title}</span>
          {tone ? <StatusBadge tone={tone}>{detail}</StatusBadge> : null}
        </div>
        {meta ? <p className="mt-1 text-[12px] text-fg-muted">{meta}</p> : null}
        {extra}
      </div>
      {action}
    </div>
  );
}

export function SurfaceCard({ children, title, description }: PropsWithChildren<{ title: string; description: string }>) {
  return (
    <Card className="p-4">
      <h2 className="text-[16px] font-semibold text-fg-default">{title}</h2>
      <p className="mt-2 text-[12px] leading-5 text-fg-muted">{description}</p>
      {children}
    </Card>
  );
}
