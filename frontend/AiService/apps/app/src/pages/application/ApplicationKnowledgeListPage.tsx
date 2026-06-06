import { type FormEvent, useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, StatusBadge, SkeletonListRows } from "@aiservice/ui";

import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import {
  createKnowledgeEntry,
  deleteKnowledgeEntries,
  formatKnowledgeIndexStatus,
  getKnowledgeCategoryTree,
  getKnowledgeEntries,
  getSegmentBuilders,
  knowledgeIndexStatusTone,
  rebuildKnowledgeIndex,
  type KnowledgeCategoryTreeDto,
  type KnowledgeEntryDto,
  type SegmentBuilderDescriptor,
} from "../../features/knowledge/api";
import { KnowledgeEntryDetailCard } from "./KnowledgeEntryDetailWindow";
import { ListRow, SectionCard } from "../shared/PageBlocks";

function formatDate(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

function normalizeTags(value: string) {
  return value
    .split(/[，,\n]/)
    .map((item) => item.trim())
    .filter(Boolean);
}

function flattenCategories(nodes: KnowledgeCategoryTreeDto[], depth = 0): Array<KnowledgeCategoryTreeDto & { depth: number }> {
  return nodes.flatMap((node) => [
    { ...node, depth },
    ...flattenCategories(node.children, depth + 1),
  ]);
}

function findCategoryName(nodes: KnowledgeCategoryTreeDto[], code: string): string | undefined {
  for (const node of nodes) {
    if (node.code === code) {
      return node.name;
    }

    const childName = findCategoryName(node.children, code);
    if (childName) {
      return childName;
    }
  }

  return code;
}

const pageSize = 10;

export function ApplicationKnowledgeListPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const appId = application.appId;
  const [categories, setCategories] = useState<KnowledgeCategoryTreeDto[]>([]);
  const [entries, setEntries] = useState<KnowledgeEntryDto[]>([]);
  const [categoriesLoading, setCategoriesLoading] = useState(true);
  const [entriesLoading, setEntriesLoading] = useState(true);
  const [submittingEntry, setSubmittingEntry] = useState(false);
  const [processingEntryId, setProcessingEntryId] = useState<string | null>(null);
  const [rebuildingCategory, setRebuildingCategory] = useState(false);
  const [selectedCategoryCode, setSelectedCategoryCode] = useState<string>("");
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [detailEntryId, setDetailEntryId] = useState<string | null>(null);
  const [entryModalOpen, setEntryModalOpen] = useState(false);
  const [entryTitle, setEntryTitle] = useState("");
  const [entryCategoryCode, setEntryCategoryCode] = useState("");
  const [entryRemark, setEntryRemark] = useState("");
  const [entryTags, setEntryTags] = useState("");
  const [entryContent, setEntryContent] = useState("");
  const [entrySegmentBuilderType, setEntrySegmentBuilderType] = useState("");
  const [segmentBuilders, setSegmentBuilders] = useState<SegmentBuilderDescriptor[]>([]);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const flattenedCategories = flattenCategories(categories);
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  async function loadCategories() {
    setCategoriesLoading(true);

    try {
      const result = await getKnowledgeCategoryTree(appId);
      setCategories(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "知识分类加载失败，请稍后重试。"));
    } finally {
      setCategoriesLoading(false);
    }
  }

  async function loadEntries(nextPage = page, categoryCode = selectedCategoryCode) {
    setEntriesLoading(true);

    try {
      const result = await getKnowledgeEntries(appId, categoryCode || undefined, nextPage, pageSize);
      setEntries(result.items);
      setTotalCount(result.totalCount);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "知识列表加载失败，请稍后重试。"));
    } finally {
      setEntriesLoading(false);
    }
  }

  useEffect(() => {
    void loadCategories();
    void getSegmentBuilders().then(setSegmentBuilders).catch(() => {});
  }, [appId]);

  useEffect(() => {
    void loadEntries(page, selectedCategoryCode);
  }, [appId, page, selectedCategoryCode]);

  function closeEntryModal() {
    setEntryModalOpen(false);
    setEntryTitle("");
    setEntryRemark("");
    setEntryTags("");
    setEntryContent("");
    setEntrySegmentBuilderType("");
  }

  function openEntryModal() {
    setEntryModalOpen(true);
    setEntryTitle("");
    setEntryRemark("");
    setEntryTags("");
    setEntryContent("");
    setEntrySegmentBuilderType("");
    setEntryCategoryCode(selectedCategoryCode || flattenedCategories[0]?.code || "");
  }

  async function handleSubmitEntry(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSubmittingEntry(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const result = await createKnowledgeEntry(appId, {
        categoryCode: entryCategoryCode,
        title: entryTitle,
        content: entryContent,
        remark: entryRemark,
        tags: normalizeTags(entryTags),
        segmentBuilderType: entrySegmentBuilderType || undefined,
      });

      if (result.failedKeys.length > 0) {
        setErrorMessage(`以下知识添加失败：${result.failedKeys.join("、")}`);
      } else {
        setSuccessMessage("知识已新增。")
        closeEntryModal();
      }

      setPage(1);
      await loadEntries(1, selectedCategoryCode);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "新增知识失败，请稍后重试。"));
    } finally {
      setSubmittingEntry(false);
    }
  }

  async function handleDeleteEntry(entry: KnowledgeEntryDto) {
    const confirmed = window.confirm(`确认删除知识“${entry.title}”吗？`);
    if (!confirmed) {
      return;
    }

    setProcessingEntryId(entry.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const result = await deleteKnowledgeEntries({
        appId,
        entryIds: [entry.id],
      });

      if (result.failedKeys.length > 0) {
        setErrorMessage("删除知识失败，请稍后重试。")
      } else {
        setSuccessMessage("知识已删除。")
      }

      await loadEntries(page, selectedCategoryCode);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "删除知识失败，请稍后重试。"));
    } finally {
      setProcessingEntryId(null);
    }
  }

  async function handleRebuildEntry(entry: KnowledgeEntryDto) {
    setProcessingEntryId(entry.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await rebuildKnowledgeIndex({
        appId,
        entryIds: [entry.id],
      });
      setSuccessMessage("当前知识已提交重建索引。")
      await loadEntries(page, selectedCategoryCode);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "重建知识索引失败，请稍后重试。"));
    } finally {
      setProcessingEntryId(null);
    }
  }

  async function handleRebuildSelectedCategory() {
    if (!selectedCategoryCode) {
      return;
    }

    setRebuildingCategory(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const affectedCount = await rebuildKnowledgeIndex({
        appId,
        categoryCode: selectedCategoryCode,
        entryIds: [],
      });
      setSuccessMessage(`已提交 ${affectedCount} 条知识的重建任务。`)
      await loadEntries(page, selectedCategoryCode);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "按分类重建索引失败，请稍后重试。"));
    } finally {
      setRebuildingCategory(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 知识列表`}
        description={detailEntryId ? "查看知识详情并编辑内容。" : "按分类筛选并查看知识条目。"}
        actions={
          detailEntryId ? (
            <div className="flex flex-wrap items-end gap-2">
              <Button onClick={() => void Promise.all([loadCategories(), loadEntries(page, selectedCategoryCode)])} variant="secondary">
                刷新数据
              </Button>
            </div>
          ) : (
            <div className="flex flex-wrap items-end gap-2">
              <div>
                <label className="mb-1 block text-[12px] font-semibold text-fg-muted" htmlFor="knowledge-list-category-select">
                  分类筛选
                </label>
                <select
                  className="h-8 min-w-48 rounded-sm border border-border-default bg-canvas-default px-3 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="knowledge-list-category-select"
                  onChange={(event) => {
                    setSelectedCategoryCode(event.target.value);
                    setPage(1);
                  }}
                  value={selectedCategoryCode}
                >
                  <option value="">全部分类</option>
                  {flattenedCategories.map((category) => (
                    <option key={category.id} value={category.code}>
                      {`${"-".repeat(category.depth)} ${category.name}`.trim()}
                    </option>
                  ))}
                </select>
              </div>
              <Button onClick={() => void Promise.all([loadCategories(), loadEntries(page, selectedCategoryCode)])} variant="secondary">
                刷新数据
              </Button>
              <Button disabled={categoriesLoading || flattenedCategories.length === 0} onClick={openEntryModal} variant="primary">
                新增知识
              </Button>
            </div>
          )
        }
      />
      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      {successMessage ? (
        <div className="rounded-sm border border-[rgba(26,127,55,0.24)] bg-[rgba(26,127,55,0.08)] px-3 py-2 text-[12px] leading-5 text-success">
          {successMessage}
        </div>
      ) : null}
      {detailEntryId ? (
        <KnowledgeEntryDetailCard
          appId={appId}
          entryId={detailEntryId}
          onBack={() => setDetailEntryId(null)}
          onSaved={() => void loadEntries(page, selectedCategoryCode)}
        />
      ) : (
        <SectionCard
          description={selectedCategoryCode ? `当前筛选分类：${findCategoryName(categories, selectedCategoryCode)}` : "当前显示全部知识。"}
          title="知识列表"
          actions={
            <Button disabled={!selectedCategoryCode || rebuildingCategory} onClick={() => void handleRebuildSelectedCategory()} variant="secondary">
              {rebuildingCategory ? "提交中..." : "重建当前分类索引"}
            </Button>
          }
        >
          {entriesLoading ? (
            <SkeletonListRows rows={5} />
          ) : entries.length === 0 ? (
            <div className="px-4 py-6 text-[13px] text-fg-muted">当前筛选条件下暂无知识。</div>
          ) : (
            entries.map((entry) => (
              <ListRow
                action={
                  <div className="flex flex-wrap gap-2">
                    <Button onClick={() => setDetailEntryId(entry.id)} variant="ghost">
                      查看详情
                    </Button>
                      <Button
                      disabled={processingEntryId === entry.id}
                      onClick={() => void handleDeleteEntry(entry)}
                      variant="ghost"
                    >
                      删除
                    </Button>
                    <Button
                      disabled={processingEntryId === entry.id}
                      onClick={() => void handleRebuildEntry(entry)}
                      variant="secondary"
                    >
                      {processingEntryId === entry.id ? "提交中..." : "重建索引"}
                    </Button>
                  
                  </div>
                }
                detail={
                  <StatusBadge tone={knowledgeIndexStatusTone(entry.indexStatus)}>
                    {formatKnowledgeIndexStatus(entry.indexStatus)}
                  </StatusBadge>
                }
                key={entry.id}
                meta={`分类 ${findCategoryName(categories, entry.categoryCode)} · 标签 ${entry.tags.join("、") || "无"} · 分块 ${segmentBuilders.find((b) => b.type === entry.segmentBuilderType)?.name || "默认"} · 更新时间 ${formatDate(entry.updatedAt)}`}
                title={entry.title}
                tone={knowledgeIndexStatusTone(entry.indexStatus)}
              />
            ))
          )}
          <div className="flex flex-wrap items-center justify-between border-t border-border-default px-4 py-3 text-[12px] text-fg-muted">
            <div>
              共 {totalCount} 条知识，当前第 {page} / {totalPages} 页。
            </div>
            <div className="flex gap-2">
              <Button disabled={page <= 1 || entriesLoading} onClick={() => setPage((current) => Math.max(1, current - 1))} variant="secondary">
                上一页
              </Button>
              <Button disabled={page >= totalPages || entriesLoading} onClick={() => setPage((current) => Math.min(totalPages, current + 1))} variant="secondary">
                下一页
              </Button>
            </div>
          </div>
        </SectionCard>
      )}
      {entryModalOpen ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="w-full max-w-2xl rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <div>
                <h2 className="text-[16px] font-semibold text-fg-default">新增知识</h2>
                <p className="mt-1 text-[12px] text-fg-muted">创建后可在独立详情页继续编辑内容和标签。</p>
              </div>
              <Button onClick={closeEntryModal} variant="ghost">
                关闭
              </Button>
            </div>
            <form className="space-y-4 px-4 py-4" onSubmit={handleSubmitEntry}>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-entry-category">
                  所属分类
                </label>
                <select
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="knowledge-entry-category"
                  onChange={(event) => setEntryCategoryCode(event.target.value)}
                  required
                  value={entryCategoryCode}
                >
                  <option value="" disabled>
                    请选择分类
                  </option>
                  {flattenedCategories.map((category) => (
                    <option key={category.id} value={category.code}>
                      {`${"-".repeat(category.depth)} ${category.name}`.trim()}
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-entry-title">
                  标题
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="knowledge-entry-title"
                  onChange={(event) => setEntryTitle(event.target.value)}
                  required
                  value={entryTitle}
                />
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-entry-tags">
                  标签
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="knowledge-entry-tags"
                  onChange={(event) => setEntryTags(event.target.value)}
                  placeholder="多个标签用逗号分隔"
                  value={entryTags}
                />
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-entry-remark">
                  备注
                </label>
                <textarea
                  className="min-h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="knowledge-entry-remark"
                  onChange={(event) => setEntryRemark(event.target.value)}
                  value={entryRemark}
                />
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-entry-segment-builder">
                  分块方案
                </label>
                <select
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="knowledge-entry-segment-builder"
                  onChange={(event) => setEntrySegmentBuilderType(event.target.value)}
                  value={entrySegmentBuilderType}
                >
                  <option value="">默认（文本拆分）</option>
                  {segmentBuilders.map((builder) => (
                    <option key={builder.type} value={builder.type}>
                      {builder.name}
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-entry-content">
                  知识内容
                </label>
                <textarea
                  className="min-h-48 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="knowledge-entry-content"
                  onChange={(event) => setEntryContent(event.target.value)}
                  required
                  value={entryContent}
                />
              </div>
              <div className="flex justify-end gap-2">
                <Button onClick={closeEntryModal} variant="ghost">
                  取消
                </Button>
                <Button disabled={submittingEntry} type="submit" variant="primary">
                  {submittingEntry ? "提交中..." : "创建知识"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      ) : null}
    </div>
  );
}