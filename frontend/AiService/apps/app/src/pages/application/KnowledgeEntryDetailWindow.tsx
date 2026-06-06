import { type FormEvent, useEffect, useState } from "react";

import { Button, Card, StatusBadge, SkeletonDetail } from "@aiservice/ui";

import {
  formatKnowledgeIndexStatus,
  getKnowledgeEntry,
  getSegmentBuilders,
  knowledgeIndexStatusTone,
  rebuildKnowledgeIndex,
  updateKnowledgeEntry,
  type SegmentBuilderDescriptor,
} from "../../features/knowledge/api";
import { resolveErrorMessage } from "../../lib/error-message";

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

type KnowledgeEntryDetailCardProps = {
  appId: string;
  entryId: string;
  onBack: () => void;
  onSaved: () => void;
};

export function KnowledgeEntryDetailCard({ appId, entryId, onBack, onSaved }: KnowledgeEntryDetailCardProps) {
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [rebuilding, setRebuilding] = useState(false);
  const [title, setTitle] = useState("");
  const [content, setContent] = useState("");
  const [remark, setRemark] = useState("");
  const [tags, setTags] = useState("");
  const [categoryCode, setCategoryCode] = useState("");
  const [segmentBuilderType, setSegmentBuilderType] = useState("");
  const [segmentBuilders, setSegmentBuilders] = useState<SegmentBuilderDescriptor[]>([]);
  const [indexStatus, setIndexStatus] = useState<1 | 2 | 3 | 4>(1);
  const [updatedAt, setUpdatedAt] = useState("");
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    async function loadDetail() {
      setLoading(true);
      setErrorMessage(null);

      try {
        const detail = await getKnowledgeEntry(appId, entryId);

        if (cancelled) {
          return;
        }

        setTitle(detail.title);
        setContent(detail.content);
        setRemark(detail.remark ?? "");
        setTags(detail.tags.join(", "));
        setCategoryCode(detail.categoryCode);
        setSegmentBuilderType(detail.segmentBuilderType ?? "");
        setIndexStatus(detail.indexStatus);
        setUpdatedAt(detail.updatedAt);
      } catch (error) {
        if (!cancelled) {
          setErrorMessage(resolveErrorMessage(error, "知识详情加载失败，请稍后重试。"));
        }
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    }

    void loadDetail();
    getSegmentBuilders().then(setSegmentBuilders).catch(() => {});

    return () => {
      cancelled = true;
    };
  }, [appId, entryId]);

  async function handleSave(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const result = await updateKnowledgeEntry(entryId, {
        appId,
        title,
        content,
        remark,
        tags: normalizeTags(tags),
        segmentBuilderType: segmentBuilderType || undefined,
      });

      setIndexStatus(result.indexStatus);
      setUpdatedAt(result.updatedAt);
      setSuccessMessage("知识内容已更新。");
      onSaved();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新知识失败，请稍后重试。"));
    } finally {
      setSaving(false);
    }
  }

  async function handleRebuild() {
    setRebuilding(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await rebuildKnowledgeIndex({
        appId,
        entryIds: [entryId],
      });
      setIndexStatus(1);
      setSuccessMessage("当前知识已提交重建索引。");
      onSaved();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "重建知识索引失败，请稍后重试。"));
    } finally {
      setRebuilding(false);
    }
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-[20px] font-semibold tracking-[-0.02em] text-fg-default">查看详情</h2>
          <p className="mt-2 text-[13px] text-fg-muted">查看知识详情，支持编辑内容和重建索引。</p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button onClick={handleRebuild} disabled={rebuilding || loading} variant="secondary">
            {rebuilding ? "提交中..." : "重建当前知识索引"}
          </Button>
          <Button onClick={onBack} variant="ghost">
            返回列表
          </Button>
        </div>
      </div>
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
      <Card className="p-5">
        {loading ? (
          <SkeletonDetail />
        ) : (
          <form className="space-y-5" onSubmit={handleSave}>
            <div className="grid gap-4 md:grid-cols-4">
              <div>
                <div className="text-[12px] font-semibold text-fg-muted">分类编码</div>
                <div className="mt-2 text-[14px]">{categoryCode}</div>
              </div>
              <div>
                <div className="text-[12px] font-semibold text-fg-muted">索引状态</div>
                <div className="mt-2">
                  <StatusBadge tone={knowledgeIndexStatusTone(indexStatus)}>
                    {formatKnowledgeIndexStatus(indexStatus)}
                  </StatusBadge>
                </div>
              </div>
              <div>
                <div className="text-[12px] font-semibold text-fg-muted">分块方案</div>
                <div className="mt-2 text-[14px]">{segmentBuilders.find((b) => b.type === segmentBuilderType)?.name || "默认（文本拆分）"}</div>
              </div>
              <div>
                <div className="text-[12px] font-semibold text-fg-muted">更新时间</div>
                <div className="mt-2 text-[14px]">{updatedAt ? formatDate(updatedAt) : "-"}</div>
              </div>
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-detail-title">
                标题
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="knowledge-detail-title"
                onChange={(event) => setTitle(event.target.value)}
                required
                value={title}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-detail-tags">
                标签
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="knowledge-detail-tags"
                onChange={(event) => setTags(event.target.value)}
                placeholder="多个标签用逗号分隔"
                value={tags}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-detail-segment-builder">
                分块方案
              </label>
              <select
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="knowledge-detail-segment-builder"
                onChange={(event) => setSegmentBuilderType(event.target.value)}
                value={segmentBuilderType}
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
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-detail-remark">
                备注
              </label>
              <textarea
                className="min-h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="knowledge-detail-remark"
                onChange={(event) => setRemark(event.target.value)}
                value={remark}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-detail-content">
                知识内容
              </label>
              <textarea
                className="min-h-[360px] w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="knowledge-detail-content"
                onChange={(event) => setContent(event.target.value)}
                required
                value={content}
              />
            </div>
            <div className="flex justify-end gap-2">
              <Button disabled={saving} type="submit" variant="primary">
                {saving ? "保存中..." : "保存知识内容"}
              </Button>
            </div>
          </form>
        )}
      </Card>
    </div>
  );
}