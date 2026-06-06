import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";

import { Button, Card, PageHeader, SkeletonListRows, SkeletonTextBlock } from "@aiservice/ui";

import {
  getKnowledgeCategoryTree,
  getKnowledgeEntry,
  getKnowledgeTags,
  searchKnowledge,
  type KnowledgeCategoryTreeDto,
  type KnowledgeEntryDto,
  type KnowledgeSearchResultDto,
} from "../../features/knowledge/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard } from "../shared/PageBlocks";

function formatDate(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

function findCategoryName(nodes: KnowledgeCategoryTreeDto[], code: string): string {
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

const markdownComponents = {
  h1: ({ children }: { children?: React.ReactNode }) => <h1 className="mt-6 text-[28px] font-semibold tracking-[-0.02em] text-fg-default first:mt-0">{children}</h1>,
  h2: ({ children }: { children?: React.ReactNode }) => <h2 className="mt-6 text-[22px] font-semibold tracking-[-0.02em] text-fg-default first:mt-0">{children}</h2>,
  h3: ({ children }: { children?: React.ReactNode }) => <h3 className="mt-5 text-[18px] font-semibold text-fg-default first:mt-0">{children}</h3>,
  p: ({ children }: { children?: React.ReactNode }) => <p className="mt-3 text-[14px] leading-8 text-fg-default first:mt-0">{children}</p>,
  ul: ({ children }: { children?: React.ReactNode }) => <ul className="mt-3 list-disc space-y-2 pl-6 text-[14px] leading-7 text-fg-default">{children}</ul>,
  ol: ({ children }: { children?: React.ReactNode }) => <ol className="mt-3 list-decimal space-y-2 pl-6 text-[14px] leading-7 text-fg-default">{children}</ol>,
  li: ({ children }: { children?: React.ReactNode }) => <li>{children}</li>,
  blockquote: ({ children }: { children?: React.ReactNode }) => <blockquote className="mt-4 border-l-4 border-border-default bg-canvas-subtle px-4 py-3 text-[14px] leading-7 text-fg-muted">{children}</blockquote>,
  code: ({ children, className }: { children?: React.ReactNode; className?: string }) =>
    className ? (
      <code className={className}>{children}</code>
    ) : (
      <code className="rounded-sm bg-canvas-subtle px-1.5 py-0.5 text-[13px] text-fg-default">{children}</code>
    ),
  pre: ({ children }: { children?: React.ReactNode }) => <pre className="mt-4 overflow-x-auto rounded-sm bg-[#0f172a] px-4 py-4 text-[13px] leading-6 text-white">{children}</pre>,
  table: ({ children }: { children?: React.ReactNode }) => (
    <div className="mt-4 overflow-x-auto rounded-sm border border-border-default">
      <table className="min-w-full border-collapse bg-canvas-default text-left text-[13px] text-fg-default">{children}</table>
    </div>
  ),
  thead: ({ children }: { children?: React.ReactNode }) => <thead className="bg-canvas-subtle">{children}</thead>,
  th: ({ children }: { children?: React.ReactNode }) => <th className="border-b border-border-default px-3 py-2 font-semibold">{children}</th>,
  td: ({ children }: { children?: React.ReactNode }) => <td className="border-b border-border-muted px-3 py-2 align-top">{children}</td>,
  a: ({ children, href }: { children?: React.ReactNode; href?: string }) => <a className="text-accent underline underline-offset-2" href={href} rel="noreferrer" target="_blank">{children}</a>,
  hr: () => <hr className="my-6 border-border-default" />,
};

const defaultTop = 20;

export function ApplicationKnowledgeSearchPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const appId = application.appId;
  const [categories, setCategories] = useState<KnowledgeCategoryTreeDto[]>([]);
  const [tags, setTags] = useState<string[]>([]);
  const [query, setQuery] = useState("");
  const [selectedTags, setSelectedTags] = useState<string[]>([]);
  const [results, setResults] = useState<KnowledgeSearchResultDto[]>([]);
  const [detail, setDetail] = useState<KnowledgeEntryDto | null>(null);
  const [highlightLines, setHighlightLines] = useState<{ start: number; end: number } | null>(null);
  const [categoriesLoading, setCategoriesLoading] = useState(true);
  const [tagsLoading, setTagsLoading] = useState(false);
  const [searching, setSearching] = useState(false);
  const [detailLoading, setDetailLoading] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    async function loadCategories() {
      setCategoriesLoading(true);

      try {
        const result = await getKnowledgeCategoryTree(appId);
        if (!cancelled) {
          setCategories(result);
        }
      } catch (error) {
        if (!cancelled) {
          setErrorMessage(resolveErrorMessage(error, "知识分类加载失败，请稍后重试。"));
        }
      } finally {
        if (!cancelled) {
          setCategoriesLoading(false);
        }
      }
    }

    void loadCategories();

    return () => {
      cancelled = true;
    };
  }, [appId]);

  useEffect(() => {
    let cancelled = false;

    async function loadTags() {
      setTagsLoading(true);

      try {
        const result = await getKnowledgeTags(appId);
        if (!cancelled) {
          setTags(result);
          setSelectedTags((current) => current.filter((tag) => result.includes(tag)));
        }
      } catch (error) {
        if (!cancelled) {
          setErrorMessage(resolveErrorMessage(error, "知识标签加载失败，请稍后重试。"));
        }
      } finally {
        if (!cancelled) {
          setTagsLoading(false);
        }
      }
    }

    void loadTags();

    return () => {
      cancelled = true;
    };
  }, [appId]);

  function toggleTag(tag: string) {
    setSelectedTags((current) =>
      current.includes(tag) ? current.filter((item) => item !== tag) : [...current, tag],
    );
  }

  async function handleSearch() {
    setSearching(true);
    setErrorMessage(null);
    setSuccessMessage(null);
    setDetail(null);

    try {
      const result = await searchKnowledge({
        appId,
        query,
        tags: selectedTags,
        top: defaultTop,
      });

      setResults(result);
      setSuccessMessage(result.length === 0 ? "未检索到匹配知识。" : `共返回 ${result.length} 条检索结果。`);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "知识检索失败，请稍后重试。"));
    } finally {
      setSearching(false);
    }
  }

  async function handleViewOriginal(entryId: string, startLine?: number, endLine?: number) {
    setDetailLoading(true);
    setErrorMessage(null);
    setHighlightLines(startLine !== undefined && endLine !== undefined ? { start: startLine, end: endLine } : null);

    try {
      const result = await getKnowledgeEntry(appId, entryId);
      setDetail(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "知识原文加载失败，请稍后重试。"));
    } finally {
      setDetailLoading(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 知识检索`}
        description="按分类、关键词和标签组合检索知识，命中后可直接查看原文。"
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
      <SectionCard description="按查询内容与标签组合检索知识。" title="检索条件">
        <div className="space-y-4 px-4 py-4">
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-4">
            <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-search-query">
              查询内容
            </label>
            <textarea
              className="min-h-32 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
              id="knowledge-search-query"
              onChange={(event) => setQuery(event.target.value)}
              placeholder="输入检索问题、关键词或描述，例如：退款流程、客户登录异常、工单升级规则。"
              value={query}
            />
            <div className="mt-4 border-t border-border-default pt-4">
              <div className="flex items-center justify-between gap-3">
                <div>
                  <h3 className="text-[13px] font-semibold text-fg-default">标签列表</h3>
                  <p className="mt-1 text-[12px] text-fg-muted">直接选择需要参与检索的标签，不选时默认按全部标签范围检索。</p>
                </div>
                <Button disabled={selectedTags.length === 0} onClick={() => setSelectedTags([])} variant="ghost">
                  清空标签
                </Button>
              </div>
              <div className="mt-3">
                {tagsLoading ? (
                  <SkeletonTextBlock lines={2} />
                ) : tags.length === 0 ? (
                  <div className="rounded-sm border border-border-default bg-canvas-default px-4 py-6 text-[13px] text-fg-muted">当前暂无可选标签。</div>
                ) : (
                  <div className="flex flex-wrap gap-3">
                    {tags.map((tag) => {
                      const checked = selectedTags.includes(tag);

                      return (
                        <button
                          aria-pressed={checked}
                          className={[
                            "rounded-full border px-3 py-1.5 text-[12px] font-semibold transition",
                            checked
                              ? "border-accent bg-[rgba(9,105,218,0.12)] text-accent"
                              : "border-border-default bg-canvas-default text-fg-muted hover:border-accent hover:text-fg-default",
                          ].join(" ")}
                          key={tag}
                          onClick={() => toggleTag(tag)}
                          type="button"
                        >
                          {tag}
                        </button>
                      );
                    })}
                  </div>
                )}
              </div>
            </div>
          </div>
          <div className="flex justify-end">
            <Button disabled={searching || categoriesLoading} onClick={() => void handleSearch()} variant="primary">
              {searching ? "检索中..." : "搜索"}
            </Button>
          </div>
        </div>
      </SectionCard>
      <SectionCard description="检索结果按卡片展示，可直接打开知识原文查看。" title="检索结果">
        {searching ? (
          <SkeletonListRows rows={3} />
        ) : results.length === 0 ? (
          <div className="px-4 py-8 text-[13px] text-fg-muted">还没有检索结果，设置条件后点击上方“搜索”。</div>
        ) : (
          <div className="grid gap-4 px-4 py-4">
            {results.map((result) => (
              <Card className="p-4" key={result.entryId}>
                <div className="min-w-0">
                  <h3 className="text-[16px] font-semibold text-fg-default">{result.title}</h3>
                  <p className="mt-1 text-[12px] text-fg-muted">
                    分类 {findCategoryName(categories, result.categoryCode)} · 更新时间 {formatDate(result.updatedAt)}
                  </p>
                </div>
                <p className="mt-4 line-clamp-5 whitespace-pre-wrap text-[13px] leading-6 text-fg-default">{result.snippet || result.remark || "暂无摘要"}</p>
                {result.tags.length > 0 ? (
                  <div className="mt-4 flex flex-wrap items-center gap-2">
                    {result.tags.map((tag) => (
                      <span className="rounded-full bg-canvas-subtle px-2 py-1 text-[11px] text-fg-muted" key={tag}>
                        {tag}
                      </span>
                    ))}
                  </div>
                ) : null}
                <div className="mt-4 flex items-center justify-between gap-3">
                  <p className="text-[12px] text-fg-muted">相似度分数 {result.score > 0 ? result.score.toFixed(4) : "关键词匹配"}</p>
                  <Button onClick={() => void handleViewOriginal(result.entryId, result.startLine, result.endLine)} variant="secondary">
                    查看原文
                  </Button>
                </div>
              </Card>
            ))}
          </div>
        )}
      </SectionCard>
      {detail || detailLoading ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="flex max-h-[90vh] w-full max-w-5xl flex-col overflow-hidden rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default bg-canvas-default px-5 py-4">
              <div>
                <h2 className="text-[18px] font-semibold text-fg-default">知识原文</h2>
                <p className="mt-1 text-[12px] text-fg-muted">查看知识详情，正文按富文本格式渲染。</p>
              </div>
              <Button onClick={() => { setDetail(null); setHighlightLines(null); }} variant="ghost">
                关闭
              </Button>
            </div>
            {detailLoading || !detail ? (
              <SkeletonTextBlock lines={6} />
            ) : (
              <div className="flex-1 overflow-auto px-5 py-5">
                <div className="space-y-5">
                  <div className="rounded-sm border border-border-default bg-canvas-subtle p-5">
                    <div className="min-w-0">
                      <p className="text-[12px] font-semibold uppercase tracking-[0.08em] text-fg-muted">知识标题</p>
                      <h3 className="mt-2 text-[24px] font-semibold tracking-[-0.02em] text-fg-default">{detail.title}</h3>
                      <div className="mt-3 flex flex-wrap items-center gap-x-4 gap-y-2 text-[13px] text-fg-muted">
                        <span>分类 {findCategoryName(categories, detail.categoryCode)}</span>
                        <span>更新时间 {formatDate(detail.updatedAt)}</span>
                      </div>
                    </div>
                    {detail.tags.length > 0 ? (
                      <div className="mt-4 border-t border-border-default pt-4">
                        <p className="text-[11px] font-semibold uppercase tracking-[0.08em] text-fg-muted">标签</p>
                        <div className="mt-3 flex flex-wrap gap-2">
                          {detail.tags.map((tag) => (
                            <span className="rounded-full bg-canvas-default px-2.5 py-1 text-[11px] text-fg-muted" key={tag}>
                              {tag}
                            </span>
                          ))}
                        </div>
                      </div>
                    ) : null}
                  </div>
                  {detail.remark ? (
                    <div className="rounded-sm border border-border-default bg-canvas-subtle p-4">
                      <p className="text-[12px] font-semibold uppercase tracking-[0.08em] text-fg-muted">备注</p>
                      <div className="mt-3 text-[13px] leading-7 text-fg-default">{detail.remark}</div>
                    </div>
                  ) : null}
                  <div className="rounded-sm border border-border-default bg-canvas-default">
                    <div className="border-b border-border-default px-4 py-3">
                      <p className="text-[12px] font-semibold uppercase tracking-[0.08em] text-fg-muted">知识内容</p>
                    </div>
                    <div className="px-5 py-5">
                      {highlightLines ? (
                        <div className="overflow-x-auto text-[13px] leading-8 font-mono">
                          {detail.content.split('\n').map((line, i) => (
                            <div
                              key={i}
                              className={`${i >= highlightLines.start && i <= highlightLines.end ? 'bg-yellow-100 -mx-4 px-4' : ''}`}
                            >
                              {line || ' '}
                            </div>
                          ))}
                        </div>
                      ) : (
                        <div className="markdown-body overflow-x-auto">
                          <ReactMarkdown components={markdownComponents} remarkPlugins={[remarkGfm]}>
                            {detail.content}
                          </ReactMarkdown>
                        </div>
                      )}
                    </div>
                  </div>
                </div>
              </div>
            )}
          </div>
        </div>
      ) : null}
    </div>
  );
}