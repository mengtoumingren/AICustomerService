import { SeoHead } from "../components/SeoHead";
import { useState } from "react";
import { useParams, Navigate, useNavigate } from "react-router-dom";

import { Button } from "@aiservice/ui";

import { useDocData } from "../hooks/useDocData";
import { getFirstPage } from "../data/docs-registry";
import { DocSidebar } from "../components/docs/DocSidebar";
import { DocContent } from "../components/docs/DocContent";

export function DocPage() {
  const { category, section, page } = useParams<{
    category: string;
    section: string;
    page: string;
  }>();
  const navigate = useNavigate();
  const [sidebarOpen, setSidebarOpen] = useState(false);

  const docData = useDocData(category!, section!, page!);

  // Invalid category - redirect home
  if (!docData) {
    return <Navigate to="/" replace />;
  }

  // Invalid section/page - redirect to first page of this category
  if (!docData.currentPage) {
    const first = getFirstPage(category!);
    if (first) {
      return (
        <Navigate
          to={`/docs/${category}/${first.section}/${first.page}`}
          replace
        />
      );
    }
    return <Navigate to="/" replace />;
  }

  return (
    <div className="mx-auto flex min-h-[calc(100vh-64px)] max-w-[1200px]">
      <SeoHead
        title={docData.currentPage.content.title}
        description={docData.currentPage.content.description}
        url={`/docs/${category}/${section}/${page}`}
      />
      {/* Mobile sidebar toggle */}
      <button
        className="fixed bottom-4 right-4 z-30 flex h-10 w-10 items-center justify-center rounded-full border border-border-default bg-canvas-default shadow-floating lg:hidden"
        onClick={() => setSidebarOpen(!sidebarOpen)}
      >
        <svg
          className="h-5 w-5 text-fg-muted"
          fill="none"
          stroke="currentColor"
          viewBox="0 0 24 24"
        >
          <path
            strokeLinecap="round"
            strokeLinejoin="round"
            strokeWidth={2}
            d="M4 6h16M4 12h16M4 18h16"
          />
        </svg>
      </button>

      {/* Desktop sidebar */}
      <div className="hidden lg:block">
        <DocSidebar
          category={category!}
          sections={docData.sections}
          activeSection={section!}
          activePage={page!}
          categoryTitle={docData.categoryTitle}
        />
      </div>

      {/* Mobile sidebar overlay */}
      {sidebarOpen && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <div
            className="absolute inset-0 bg-black/30"
            onClick={() => setSidebarOpen(false)}
          />
          <div className="absolute left-0 top-0 h-full w-72 bg-canvas-default shadow-floating">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <h3 className="text-[12px] font-semibold uppercase tracking-[0.05em] text-fg-muted">
                导航
              </h3>
              <button
                className="text-fg-muted hover:text-fg-default"
                onClick={() => setSidebarOpen(false)}
              >
                <svg
                  className="h-5 w-5"
                  fill="none"
                  stroke="currentColor"
                  viewBox="0 0 24 24"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M6 18L18 6M6 6l12 12"
                  />
                </svg>
              </button>
            </div>
            <div className="overflow-y-auto">
              <DocSidebar
                category={category!}
                sections={docData.sections}
                activeSection={section!}
                activePage={page!}
                categoryTitle={docData.categoryTitle}
                onClose={() => setSidebarOpen(false)}
              />
            </div>
          </div>
        </div>
      )}

      {/* Content */}
      <article className="min-w-0 flex-1 px-6 py-8 lg:px-12 lg:py-10">
        {/* Breadcrumb */}
        <nav className="mb-6 flex items-center gap-2 text-[13px] text-fg-muted">
          {docData.breadcrumbs.map((crumb, i) => (
            <span key={i} className="flex items-center gap-2">
              {i > 0 && <span>/</span>}
              {crumb.href ? (
                <button
                  className="hover:text-accent transition-colors"
                  onClick={() => navigate(crumb.href!)}
                >
                  {crumb.label}
                </button>
              ) : (
                <span className="font-semibold text-fg-default">
                  {crumb.label}
                </span>
              )}
            </span>
          ))}
        </nav>

        {/* Title */}
        <h1 className="mb-2 text-[28px] font-bold tracking-[-0.02em] text-fg-default lg:text-[32px]">
          {docData.currentPage.content.title}
        </h1>
        {docData.currentPage.content.description && (
          <p className="mb-8 max-w-3xl text-[15px] leading-7 text-fg-muted">
            {docData.currentPage.content.description}
          </p>
        )}

        {/* Content blocks */}
        <DocContent blocks={docData.currentPage.content.blocks} />

        {/* Prev/Next navigation */}
        <nav className="mt-16 flex items-center justify-between border-t border-border-default pt-6">
          <div>
            {docData.prevPage && (
              <Button
                variant="ghost"
                className="h-auto flex-col items-start gap-0.5 py-2"
                onClick={() =>
                  navigate(
                    `/docs/${docData.prevPage!.category}/${docData.prevPage!.section}/${docData.prevPage!.page}`,
                  )
                }
              >
                <span className="text-[11px] font-normal text-fg-muted">
                  上一页
                </span>
                <span className="text-[13px]">{docData.prevPage.label}</span>
              </Button>
            )}
          </div>
          <div>
            {docData.nextPage && (
              <Button
                variant="ghost"
                className="h-auto flex-col items-end gap-0.5 py-2"
                onClick={() =>
                  navigate(
                    `/docs/${docData.nextPage!.category}/${docData.nextPage!.section}/${docData.nextPage!.page}`,
                  )
                }
              >
                <span className="text-[11px] font-normal text-fg-muted">
                  下一页
                </span>
                <span className="text-[13px]">{docData.nextPage.label}</span>
              </Button>
            )}
          </div>
        </nav>
      </article>
    </div>
  );
}
