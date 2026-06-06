import { useMemo } from "react";
import { getDocCategory } from "../data/docs-registry";
import type { DocSection, DocPageEntry } from "../data/docs-types";

interface DocNavigationResult {
  categoryTitle: string;
  sections: DocSection[];
  currentPage: (DocPageEntry & { sectionId: string }) | null;
  prevPage: {
    category: string;
    section: string;
    page: string;
    label: string;
  } | null;
  nextPage: {
    category: string;
    section: string;
    page: string;
    label: string;
  } | null;
  breadcrumbs: { label: string; href?: string }[];
}

export function useDocData(
  category: string,
  sectionId?: string,
  pageId?: string,
): DocNavigationResult | null {
  return useMemo(() => {
    const cat = getDocCategory(category);
    if (!cat) return null;

    let currentPage: (DocPageEntry & { sectionId: string }) | null = null;
    let prevPage: DocNavigationResult["prevPage"] = null;
    let nextPage: DocNavigationResult["nextPage"] = null;

    const allPages: { sectionId: string; page: DocPageEntry }[] = [];
    for (const section of cat.sections) {
      for (const page of section.pages) {
        allPages.push({ sectionId: section.id, page });
      }
    }

    if (sectionId && pageId) {
      const section = cat.sections.find((s) => s.id === sectionId);
      if (section) {
        const page = section.pages.find((p) => p.id === pageId);
        if (page) {
          currentPage = { ...page, sectionId };
        }
      }

      const currentIndex = allPages.findIndex(
        (p) => p.sectionId === sectionId && p.page.id === pageId,
      );
      if (currentIndex > 0) {
        const prev = allPages[currentIndex - 1];
        prevPage = {
          category,
          section: prev.sectionId,
          page: prev.page.id,
          label: prev.page.label,
        };
      }
      if (currentIndex >= 0 && currentIndex < allPages.length - 1) {
        const next = allPages[currentIndex + 1];
        nextPage = {
          category,
          section: next.sectionId,
          page: next.page.id,
          label: next.page.label,
        };
      }
    }

    const breadcrumbs: { label: string; href?: string }[] = [
      { label: "文档", href: "/docs" },
      { label: cat.title, href: `/docs/${category}` },
    ];
    if (currentPage) {
      const section = cat.sections.find((s) => s.id === sectionId);
      if (section) {
        breadcrumbs.push({ label: section.label });
      }
    }

    return {
      categoryTitle: cat.title,
      sections: cat.sections,
      currentPage,
      prevPage,
      nextPage,
      breadcrumbs,
    };
  }, [category, sectionId, pageId]);
}
