import { SeoHead } from "../components/SeoHead";
import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { cn } from "@aiservice/utils";

import { caseStudies } from "../data/homepage-content";
import { DocContent } from "../components/docs/DocContent";

const extensionColors: Record<string, string> = {
  知识库: "bg-[#dbeafe] text-[#2563eb]",
  工具: "bg-[#d1fae5] text-[#059669]",
  技能: "bg-[#fef3c7] text-[#d97706]",
  消息插件: "bg-[#ede9fe] text-[#7c3aed]",
  门户嵌入: "bg-[#fce7f3] text-[#db2777]",
};

const extIcons: Record<string, string> = {
  知识库: "📚",
  工具: "🔧",
  技能: "⚙️",
  消息插件: "💬",
  门户嵌入: "🌐",
};

export function CaseStudiesPage() {
  const navigate = useNavigate();
  const [activeIdx, setActiveIdx] = useState(0);
  const [sidebarOpen, setSidebarOpen] = useState(false);

  const study = caseStudies[activeIdx];

  return (
    <div className="mx-auto flex min-h-[calc(100vh-64px)] max-w-[1200px]">
      <SeoHead
        title={`${study.title} - 案例中心`}
        description={study.scene}
        image={study.screenshots[0]?.url ? undefined : "/logo.png"}
        url={`/cases`}
      />
      {/* Mobile sidebar toggle */}
      <button
        className="fixed bottom-4 right-4 z-30 flex h-10 w-10 items-center justify-center rounded-full border border-[#d0d7de] bg-white shadow-lg lg:hidden"
        onClick={() => setSidebarOpen(!sidebarOpen)}
      >
        <svg className="h-5 w-5 text-[#656d76]" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 6h16M4 12h16M4 18h16" />
        </svg>
      </button>

      {/* Desktop sidebar */}
      <div className="hidden w-64 shrink-0 border-r border-[#d0d7de] bg-white lg:block">
        <nav className="sticky top-14">
          {/* Category title */}
          <div className="border-b border-[#d0d7de] px-4 py-3">
            <h3 className="text-[12px] font-semibold uppercase tracking-[0.05em] text-[#8b949e]">
              案例中心
            </h3>
          </div>

          {/* Case study list */}
          <div className="py-2">
            {caseStudies.map((item, idx) => (
              <button
                key={item.id}
                className={cn(
                  "block w-full border-l px-4 py-2.5 text-left text-[13px] transition-colors",
                  idx === activeIdx
                    ? "border-[#0969da] bg-[#ddf4ff] font-semibold text-[#0969da]"
                    : "border-transparent text-[#656d76] hover:text-[#1f2328]",
                )}
                onClick={() => {
                  setActiveIdx(idx);
                  setSidebarOpen(false);
                }}
              >
                <span className="text-[11px] font-normal text-[#8b949e]">
                  案例 {idx + 1}
                </span>
                <span className="block">{item.title}</span>
              </button>
            ))}
          </div>
        </nav>
      </div>

      {/* Mobile sidebar overlay */}
      {sidebarOpen && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <div className="absolute inset-0 bg-black/30" onClick={() => setSidebarOpen(false)} />
          <div className="absolute left-0 top-0 h-full w-72 bg-white shadow-lg">
            <div className="flex items-center justify-between border-b border-[#d0d7de] px-4 py-3">
              <h3 className="text-[12px] font-semibold uppercase tracking-[0.05em] text-[#8b949e]">
                案例中心
              </h3>
              <button className="text-[#656d76] hover:text-[#1f2328]" onClick={() => setSidebarOpen(false)}>
                <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>
            <div className="py-2">
              {caseStudies.map((item, idx) => (
                <button
                  key={item.id}
                  className={cn(
                    "block w-full border-l px-4 py-2.5 text-left text-[13px] transition-colors",
                    idx === activeIdx
                      ? "border-[#0969da] bg-[#ddf4ff] font-semibold text-[#0969da]"
                      : "border-transparent text-[#656d76] hover:text-[#1f2328]",
                  )}
                  onClick={() => {
                    setActiveIdx(idx);
                    setSidebarOpen(false);
                  }}
                >
                  <span className="text-[11px] font-normal text-[#8b949e]">
                    案例 {idx + 1}
                  </span>
                  <span className="block">{item.title}</span>
                </button>
              ))}
            </div>
          </div>
        </div>
      )}

      {/* Main content */}
      <article className="min-w-0 flex-1 px-6 py-8 lg:px-12 lg:py-10">
        {/* Breadcrumb */}
        <nav className="mb-6 flex items-center gap-2 text-[13px] text-[#656d76]">
          <button
            className="hover:text-[#0969da] transition-colors"
            onClick={() => navigate("/")}
          >
            首页
          </button>
          <span>/</span>
          <span className="font-semibold text-[#1f2328]">案例中心</span>
          <span>/</span>
          <span className="text-[#1f2328]">{study.title}</span>
        </nav>

        {/* Title */}
        <h1 className="mb-2 text-[28px] font-bold tracking-[-0.02em] text-[#1f2328] lg:text-[32px]">
          {study.title}
        </h1>

        {/* Extension tags */}
        <div className="mb-6 flex flex-wrap items-center gap-2">
          {study.extensions.map((ext) => (
            <span
              key={ext}
              className={cn(
                "inline-flex items-center gap-1 rounded-full px-3 py-1 text-[12px] font-medium",
                extensionColors[ext] ?? "bg-gray-100 text-gray-600",
              )}
            >
              <span>{extIcons[ext] ?? "•"}</span>
              {ext}
            </span>
          ))}
        </div>

        {/* Meta info: Scene + Goal */}
        <div className="mb-8 rounded-xl border border-[#d0d7de] bg-[#f6f8fa] p-5">
          <div className="mb-3">
            <span className="text-[11px] font-semibold uppercase tracking-[0.06em] text-[#8b949e]">
              场景
            </span>
            <p className="mt-1 text-[14px] leading-7 text-[#1f2328]">{study.scene}</p>
          </div>
          <div>
            <span className="text-[11px] font-semibold uppercase tracking-[0.06em] text-[#8b949e]">
              目标
            </span>
            <p className="mt-1 text-[14px] leading-7 text-[#1f2328]">{study.goal}</p>
          </div>
        </div>

        {/* Screenshots gallery */}
        <div className="mb-8">
          <h3 className="mb-3 text-[12px] font-semibold uppercase tracking-[0.06em] text-[#8b949e]">
            效果示意
          </h3>
          <div className="space-y-6">
            {study.screenshots.map((shot, i) => (
              <div
                key={i}
                className="overflow-hidden rounded-xl border border-[#d0d7de]"
              >
                <div className="flex aspect-[16/8] items-center justify-center bg-[#f6f8fa]">
                  {shot.url ? (
                    <img
                      src={shot.url}
                      alt={shot.description}
                      className="h-full w-full object-contain"
                    />
                  ) : (
                    <div className="flex flex-col items-center gap-2">
                      <div className="flex h-12 w-12 items-center justify-center rounded-lg bg-white shadow-sm">
                        <span className="text-[22px]">🖼️</span>
                      </div>
                      <span className="text-[12px] font-medium text-[#8b949e]">
                        截图 {i + 1}
                      </span>
                    </div>
                  )}
                </div>
                <div className="border-t border-[#d0d7de] bg-white px-5 py-3.5">
                  <p className="text-[14px] leading-6 text-[#656d76]">{shot.description}</p>
                </div>
              </div>
            ))}
          </div>
        </div>

        {/* DocContent blocks */}
        <DocContent blocks={study.content} />

        {/* Highlights */}
        <div className="mt-8 mb-8 rounded-xl border border-[#d0d7de] bg-white p-5">
          <h3 className="mb-3 text-[12px] font-semibold uppercase tracking-[0.06em] text-[#8b949e]">
            方案亮点
          </h3>
          <ul className="space-y-3">
            {study.highlights.map((h, i) => (
              <li key={i} className="flex items-start gap-3">
                <span className="mt-[3px] flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-[#ddf4ff] text-[11px] font-bold text-[#0969da]">
                  {i + 1}
                </span>
                <span className="text-[14px] leading-6 text-[#1f2328]">{h}</span>
              </li>
            ))}
          </ul>
        </div>

        {/* Prev/Next navigation */}
        <nav className="mt-12 flex items-center justify-between border-t border-[#d0d7de] pt-6">
          <div>
            {activeIdx > 0 && (
              <button
                className="flex h-auto flex-col items-start gap-0.5 py-2 text-left hover:text-[#0969da]"
                onClick={() => setActiveIdx(activeIdx - 1)}
              >
                <span className="text-[11px] font-normal text-[#8b949e]">
                  上一个案例
                </span>
                <span className="text-[13px] font-medium text-[#1f2328]">
                  {caseStudies[activeIdx - 1].title}
                </span>
              </button>
            )}
          </div>
          <div>
            {activeIdx < caseStudies.length - 1 && (
              <button
                className="flex h-auto flex-col items-end gap-0.5 py-2 text-right hover:text-[#0969da]"
                onClick={() => setActiveIdx(activeIdx + 1)}
              >
                <span className="text-[11px] font-normal text-[#8b949e]">
                  下一个案例
                </span>
                <span className="text-[13px] font-medium text-[#1f2328]">
                  {caseStudies[activeIdx + 1].title}
                </span>
              </button>
            )}
          </div>
        </nav>
      </article>
    </div>
  );
}
