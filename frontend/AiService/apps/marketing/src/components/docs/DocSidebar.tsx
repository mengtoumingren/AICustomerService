import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { cn } from "@aiservice/utils";

import type { DocSection } from "../../data/docs-types";

type DocSidebarProps = {
  category: string;
  sections: DocSection[];
  activeSection: string;
  activePage: string;
  categoryTitle: string;
  onClose?: () => void;
};

export function DocSidebar({
  category,
  sections,
  activeSection,
  activePage,
  categoryTitle,
  onClose,
}: DocSidebarProps) {
  const navigate = useNavigate();
  const [expandedSections, setExpandedSections] = useState<Set<string>>(
    () => new Set([activeSection]),
  );

  const toggleSection = (id: string) => {
    setExpandedSections((prev) => {
      const next = new Set(prev);
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  };

  const navigateTo = (sectionId: string, pageId: string) => {
    navigate(`/docs/${category}/${sectionId}/${pageId}`);
    onClose?.();
  };

  return (
    <nav className="w-64 shrink-0 overflow-y-auto border-r border-border-default bg-canvas-default">
      {/* Category title */}
      <div className="border-b border-border-default px-4 py-3">
        <h3 className="text-[12px] font-semibold uppercase tracking-[0.05em] text-fg-muted">
          {categoryTitle}
        </h3>
      </div>

      {/* Sections */}
      <div className="py-2">
        {sections.map((section) => {
          const isExpanded = expandedSections.has(section.id);
          const isActive = section.id === activeSection;

          return (
            <div key={section.id}>
              {/* Section toggle */}
              <button
                className={cn(
                  "flex w-full items-center justify-between px-4 py-2 text-left text-[13px] font-medium transition-colors",
                  isActive
                    ? "text-fg-default"
                    : "text-fg-muted hover:text-fg-default",
                )}
                onClick={() => toggleSection(section.id)}
              >
                <span>{section.label}</span>
                <svg
                  className={cn(
                    "h-3.5 w-3.5 transition-transform",
                    isExpanded && "rotate-90",
                  )}
                  fill="none"
                  stroke="currentColor"
                  viewBox="0 0 24 24"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M9 5l7 7-7 7"
                  />
                </svg>
              </button>

              {/* Page links */}
              {isExpanded && (
                <div className="border-l border-border-muted ml-4">
                  {section.pages.map((page) => {
                    const isPageActive =
                      section.id === activeSection && page.id === activePage;
                    return (
                      <button
                        key={page.id}
                        className={cn(
                          "block w-full border-l px-4 py-1.5 text-left text-[13px] transition-colors",
                          isPageActive
                            ? "border-accent bg-accent-muted text-accent font-semibold"
                            : "border-transparent text-fg-muted hover:text-fg-default",
                        )}
                        onClick={() => navigateTo(section.id, page.id)}
                      >
                        {page.label}
                      </button>
                    );
                  })}
                </div>
              )}
            </div>
          );
        })}
      </div>
    </nav>
  );
}
