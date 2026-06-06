export type DocCategory = "user-guide" | "tech" | "news" | "contact";

export interface DocSection {
  id: string;
  label: string;
  pages: DocPageEntry[];
}

export interface DocPageEntry {
  id: string;
  label: string;
  content: DocPageContent;
}

export interface DocPageContent {
  title: string;
  description?: string;
  blocks: DocContentBlock[];
}

export type DocContentBlock =
  | { type: "paragraph"; content: string }
  | { type: "heading"; content: string; level: 2 | 3 }
  | { type: "code"; content: string; language?: string }
  | { type: "list"; items: string[]; ordered?: boolean }
  | { type: "note"; content: string; variant: "info" | "warning" | "tip" }
  | { type: "divider" }
  | { type: "download"; url: string; label: string; description?: string };
