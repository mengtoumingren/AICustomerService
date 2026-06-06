import { authenticatedRequestJson } from "../../lib/http";

export type KnowledgeIndexStatus = 1 | 2 | 3 | 4;

export type PagedResultDto<T> = {
  totalCount: number;
  items: T[];
};

export type BatchOperationResultDto<T> = {
  successItems: T[];
  failedKeys: string[];
};

export type KnowledgeCategoryDto = {
  id: string;
  appId: string;
  code: string;
  name: string;
  hierarchyCode: string;
  parentHierarchyCode?: string | null;
  description?: string | null;
  updatedAt: string;
};

export type KnowledgeCategoryTreeDto = KnowledgeCategoryDto & {
  children: KnowledgeCategoryTreeDto[];
};

export type KnowledgeEntryDto = {
  id: string;
  appId: string;
  categoryId: string;
  categoryCode: string;
  title: string;
  content: string;
  remark?: string | null;
  tags: string[];
  indexStatus: KnowledgeIndexStatus;
  indexErrorMessage?: string | null;
  segmentBuilderType?: string | null;
  updatedAt: string;
};

export type KnowledgeSearchPayload = {
  appId: string;
  categoryCode?: string;
  query: string;
  tags: string[];
  top: number;
};

export type KnowledgeSearchResultDto = {
  entryId: string;
  appId: string;
  categoryCode: string;
  title: string;
  remark?: string | null;
  tags: string[];
  snippet: string;
  score: number;
  indexStatus: KnowledgeIndexStatus;
  updatedAt: string;
  startLine?: number;
  endLine?: number;
};

export type CreateKnowledgeCategoryPayload = {
  appId: string;
  name: string;
  description?: string;
  parentCode?: string;
};

export type UpdateKnowledgeCategoryPayload = {
  appId: string;
  name: string;
  description?: string;
};

export type CreateKnowledgeEntryPayload = {
  categoryCode: string;
  title: string;
  content: string;
  remark?: string;
  tags: string[];
  segmentBuilderType?: string;
};

export type UpdateKnowledgeEntryPayload = {
  appId: string;
  title: string;
  content: string;
  remark?: string;
  tags: string[];
  segmentBuilderType?: string;
};

export type DeleteKnowledgeEntriesPayload = {
  appId: string;
  entryIds: string[];
};

export type RebuildKnowledgeIndexPayload = {
  appId: string;
  categoryCode?: string;
  entryIds: string[];
};

export type SegmentBuilderDescriptor = {
  type: string;
  name: string;
  description: string;
};

export async function getKnowledgeCategoryTree(appId: string) {
  return authenticatedRequestJson<KnowledgeCategoryTreeDto[]>(
    `/knowledgebase-service/api/KnowledgeCategories/tree?appId=${encodeURIComponent(appId)}`,
  );
}

export async function createKnowledgeCategory(payload: CreateKnowledgeCategoryPayload) {
  return authenticatedRequestJson<KnowledgeCategoryDto>("/knowledgebase-service/api/KnowledgeCategories", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function updateKnowledgeCategory(categoryId: string, payload: UpdateKnowledgeCategoryPayload) {
  return authenticatedRequestJson<KnowledgeCategoryDto>(
    `/knowledgebase-service/api/KnowledgeCategories/${encodeURIComponent(categoryId)}`,
    {
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

export async function deleteKnowledgeCategory(categoryId: string, appId: string) {
  return authenticatedRequestJson<void>(
    `/knowledgebase-service/api/KnowledgeCategories/${encodeURIComponent(categoryId)}?appId=${encodeURIComponent(appId)}`,
    {
      method: "DELETE",
    },
  );
}

export async function getKnowledgeEntries(
  appId: string,
  categoryCode?: string,
  page = 1,
  pageSize = 10,
) {
  const params = new URLSearchParams({
    appId,
    page: String(page),
    pageSize: String(pageSize),
  });

  if (categoryCode) {
    params.set("categoryCode", categoryCode);
  }

  return authenticatedRequestJson<PagedResultDto<KnowledgeEntryDto>>(
    `/knowledgebase-service/api/KnowledgeBases?${params.toString()}`,
  );
}

export async function getKnowledgeEntry(appId: string, entryId: string) {
  return authenticatedRequestJson<KnowledgeEntryDto>(
    `/knowledgebase-service/api/KnowledgeBases/${encodeURIComponent(entryId)}?appId=${encodeURIComponent(appId)}`,
  );
}

export async function getKnowledgeTags(appId: string, categoryCode?: string) {
  const params = new URLSearchParams({ appId });

  if (categoryCode) {
    params.set("categoryCode", categoryCode);
  }

  return authenticatedRequestJson<string[]>(`/knowledgebase-service/api/KnowledgeBases/tags?${params.toString()}`);
}

export async function searchKnowledge(payload: KnowledgeSearchPayload) {
  return authenticatedRequestJson<KnowledgeSearchResultDto[]>("/knowledgebase-service/api/KnowledgeBases/search", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function createKnowledgeEntry(appId: string, payload: CreateKnowledgeEntryPayload) {
  return authenticatedRequestJson<BatchOperationResultDto<KnowledgeEntryDto>>(
    "/knowledgebase-service/api/KnowledgeBases/batch",
    {
      method: "POST",
      body: JSON.stringify({
        appId,
        items: [payload],
      }),
    },
  );
}

export async function updateKnowledgeEntry(entryId: string, payload: UpdateKnowledgeEntryPayload) {
  return authenticatedRequestJson<KnowledgeEntryDto>(
    `/knowledgebase-service/api/KnowledgeBases/${encodeURIComponent(entryId)}`,
    {
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

export async function deleteKnowledgeEntries(payload: DeleteKnowledgeEntriesPayload) {
  return authenticatedRequestJson<BatchOperationResultDto<string>>(
    "/knowledgebase-service/api/KnowledgeBases",
    {
      method: "DELETE",
      body: JSON.stringify(payload),
    },
  );
}

export async function rebuildKnowledgeIndex(payload: RebuildKnowledgeIndexPayload) {
  return authenticatedRequestJson<number>("/knowledgebase-service/api/KnowledgeBases/rebuild-index", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function getSegmentBuilders() {
  return authenticatedRequestJson<SegmentBuilderDescriptor[]>(
    "/knowledgebase-service/api/KnowledgeBases/segment-builders",
  );
}

export function formatKnowledgeIndexStatus(status: KnowledgeIndexStatus) {
  if (status === 1) {
    return "待重建";
  }

  if (status === 2) {
    return "重建中";
  }

  if (status === 3) {
    return "已完成";
  }

  return "失败";
}

export function knowledgeIndexStatusTone(status: KnowledgeIndexStatus): "warning" | "info" | "success" | "danger" {
  if (status === 1) {
    return "warning";
  }

  if (status === 2) {
    return "info";
  }

  if (status === 3) {
    return "success";
  }

  return "danger";
}