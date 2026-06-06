import type { DocCategory, DocSection } from "./docs-types";
import { userGuideSections } from "./docs-user-guide";
import { techDocSections } from "./docs-tech";
import { newsSections } from "./docs-news";
import { contactSections } from "./docs-contact";

export const docRegistry: Record<
  DocCategory,
  { title: string; sections: DocSection[] }
> = {
  "user-guide": {
    title: "使用文档",
    sections: userGuideSections,
  },
  tech: {
    title: "技术文档",
    sections: techDocSections,
  },
  news: {
    title: "产品动态",
    sections: newsSections,
  },
  contact: {
    title: "联系我们",
    sections: contactSections,
  },
};

export function getDocCategory(category: string) {
  return docRegistry[category as DocCategory] ?? null;
}

export function getDocPage(
  category: string,
  sectionId: string,
  pageId: string,
) {
  const cat = getDocCategory(category);
  if (!cat) return null;

  const section = cat.sections.find((s) => s.id === sectionId);
  if (!section) return null;

  const page = section.pages.find((p) => p.id === pageId);
  return page ?? null;
}

export function getFirstPage(category: string) {
  const cat = getDocCategory(category);
  if (!cat || cat.sections.length === 0) return null;

  const firstSection = cat.sections[0];
  if (firstSection.pages.length === 0) return null;

  return {
    section: firstSection.id,
    page: firstSection.pages[0].id,
  };
}
