import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, StatusBadge, SkeletonListRows } from "@aiservice/ui";

import {
  getModelProviders,
  createModelProvider,
  updateModelProvider,
  deleteModelProvider,
  changeModelProviderStatus,
  getDefaultModelCallUsage,
  type ModelProviderDto,
  type PagedModelProviders,
  type AgentCallUsageDto,
} from "../../features/agents/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard } from "../shared/PageBlocks";

const PAGE_SIZE = 20;

const defaultConfigContent = JSON.stringify(
  {
    Provider: "OpenAICompatible",
    Model: "",
    BaseUrl: "",
    ApiKey: "",
    OrganizationId: "",
    ServiceId: "agent-chat",
    MaxIterations: 8,
    DisableThinkingMode: true,
    SystemPrompt:
      "你是 AI 客服系统的平台智能体。遵循启用的技能，仅在需要时使用工具，返回简洁、有依据的答案。",
  },
  null,
  2,
);

type ModalMode = "closed" | "create" | "edit";

export function ApplicationModelProvidersPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [data, setData] = useState<PagedModelProviders | null>(null);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  // Usage state
  const [callUsage, setCallUsage] = useState<AgentCallUsageDto | null>(null);
  const [usageLoading, setUsageLoading] = useState(true);

  // Modal state
  const [modalMode, setModalMode] = useState<ModalMode>("closed");
  const [selectedProvider, setSelectedProvider] = useState<ModelProviderDto | null>(null);
  const [formProviderName, setFormProviderName] = useState("");
  const [formProviderCode, setFormProviderCode] = useState("");
  const [formProviderType, setFormProviderType] = useState("OpenAICompatible");
  const [formConfigContent, setFormConfigContent] = useState(defaultConfigContent);
  const [submitting, setSubmitting] = useState(false);
  const [processingId, setProcessingId] = useState<string | null>(null);

  async function loadData() {
    setLoading(true);
    setErrorMessage(null);
    try {
      const result = await getModelProviders(application.appId, page, PAGE_SIZE);
      setData(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "模型提供商列表加载失败。"));
    } finally {
      setLoading(false);
    }
  }

  async function loadCallUsage() {
    setUsageLoading(true);
    try {
      const usageResult = await getDefaultModelCallUsage(application.appId);
      setCallUsage(usageResult);
    } catch {
      // Usage load failure is non-critical
      setCallUsage(null);
    } finally {
      setUsageLoading(false);
    }
  }

  useEffect(() => {
    void loadData();
    void loadCallUsage();
  }, [page, application.appId]);

  function openCreateModal() {
    setSelectedProvider(null);
    setFormProviderName("");
    setFormProviderCode("");
    setFormProviderType("OpenAICompatible");
    setFormConfigContent(defaultConfigContent);
    setModalMode("create");
  }

  function openEditModal(provider: ModelProviderDto) {
    setSelectedProvider(provider);
    setFormProviderName(provider.providerName);
    setFormProviderCode(provider.providerCode);
    setFormProviderType(provider.providerType);
    setFormConfigContent(provider.configContent);
    setModalMode("edit");
  }

  function closeModal() {
    setModalMode("closed");
    setSelectedProvider(null);
    setFormProviderName("");
    setFormProviderCode("");
    setFormProviderType("OpenAICompatible");
    setFormConfigContent(defaultConfigContent);
  }

  async function handleCreate() {
    if (!formProviderName.trim() || !formProviderCode.trim() || !formConfigContent.trim()) return;
    setSubmitting(true);
    try {
      await createModelProvider({
        appId: application.appId,
        providerName: formProviderName.trim(),
        providerCode: formProviderCode.trim(),
        providerType: formProviderType,
        configContent: formConfigContent.trim(),
      });
      setSuccessMessage("模型提供商创建成功。");
      closeModal();
      void loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "创建失败。"));
    } finally {
      setSubmitting(false);
    }
  }

  async function handleUpdate() {
    if (!selectedProvider || !formProviderName.trim() || !formProviderCode.trim() || !formConfigContent.trim()) return;
    setSubmitting(true);
    try {
      await updateModelProvider(selectedProvider.id, {
        providerName: formProviderName.trim(),
        providerCode: formProviderCode.trim(),
        providerType: formProviderType,
        configContent: formConfigContent.trim(),
      });
      setSuccessMessage("模型提供商更新成功。");
      closeModal();
      void loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新失败。"));
    } finally {
      setSubmitting(false);
    }
  }

  async function handleDelete(provider: ModelProviderDto) {
    if (!window.confirm(`确定要删除模型提供商 "${provider.providerName}" 吗？此操作不可恢复。`)) return;
    setProcessingId(provider.id);
    try {
      await deleteModelProvider(provider.id);
      setSuccessMessage("模型提供商已删除。");
      void loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "删除失败。"));
    } finally {
      setProcessingId(null);
    }
  }

  async function handleToggleStatus(provider: ModelProviderDto) {
    setProcessingId(provider.id);
    try {
      await changeModelProviderStatus(provider.id, !provider.isEnabled);
      setSuccessMessage(provider.isEnabled ? "模型提供商已停用。" : "模型提供商已启用。");
      void loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "状态变更失败。"));
    } finally {
      setProcessingId(null);
    }
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / PAGE_SIZE)) : 1;

  return (
    <div className="space-y-6">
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

      {/* Default model call usage card */}
      <div className="rounded-sm border border-border-default bg-canvas-default">
        <div className="flex items-center justify-between border-b border-border-default px-5 py-3">
          <div>
            <h3 className="text-[14px] font-semibold">默认模型调用额度</h3>
            <p className="text-[12px] text-fg-muted">
              未启用自定义模型提供商时，使用系统默认配置的调用额度（客户使用智能客服额度也会累计计算）
            </p>
          </div>
          <Button
            disabled={usageLoading}
            onClick={() => { void loadCallUsage(); }}
            variant="ghost"
          >
            刷新
          </Button>
        </div>
        {usageLoading ? (
          <SkeletonListRows rows={1} />
        ) : callUsage ? (
          <div className="grid grid-cols-4 gap-4 px-5 py-4">
            <div>
              <div className="text-[12px] text-fg-muted">当月已用 / 额度</div>
              <div className="mt-1 text-[20px] font-semibold">
                {callUsage.monthlyCallCount}
                <span className="text-[14px] text-fg-muted"> / {callUsage.limitCount}</span>
              </div>
            </div>
            <div>
              <div className="text-[12px] text-fg-muted">累计调用</div>
              <div className="mt-1 text-[20px] font-semibold">{callUsage.totalCallCount}</div>
            </div>
            <div>
              <div className="text-[12px] text-fg-muted">剩余额度</div>
              <div
                className={`mt-1 text-[20px] font-semibold ${callUsage.monthlyCallCount >= callUsage.limitCount ? "text-danger" : ""}`}
              >
                {Math.max(0, callUsage.limitCount - callUsage.monthlyCallCount)}
              </div>
            </div>
            <div>
              <div className="text-[12px] text-fg-muted">下次重置</div>
              <div className="mt-1 text-[20px] font-semibold">
                {callUsage.nextResetDate
                  ? new Date(callUsage.nextResetDate).toLocaleDateString()
                  : "-"}
              </div>
            </div>
          </div>
        ) : (
          <div className="px-5 py-4 text-[13px] text-fg-muted">暂无调用记录</div>
        )}
      </div>

      <SectionCard
        description={`管理模型提供商配置（最多只能启用一个提供商）。当前共 ${data?.totalCount ?? 0} 个配置。`}
        title="模型提供商管理"
        actions={
          <div className="flex gap-2">
            <Button disabled={loading} onClick={() => { void loadData(); }}>
              刷新
            </Button>
            <Button onClick={openCreateModal} variant="primary">
              新增提供商
            </Button>
          </div>
        }
      >
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : !data || data.items.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有模型提供商配置。</div>
        ) : (
          <div>
            <div className="overflow-x-auto">
              <table className="w-full text-[13px]">
                <thead>
                  <tr className="border-b border-border-default text-left text-xs font-semibold text-fg-muted">
                    <th className="px-4 py-3">提供商名称</th>
                    <th className="px-4 py-3">编号</th>
                    <th className="px-4 py-3">类型</th>
                    <th className="px-4 py-3">状态</th>
                    <th className="px-4 py-3">更新时间</th>
                    <th className="px-4 py-3">操作</th>
                  </tr>
                </thead>
                <tbody>
                  {data.items.map((provider) => (
                    <tr key={provider.id} className="border-b border-border-default hover:bg-[rgba(0,0,0,0.02)]">
                      <td className="px-4 py-3 font-medium">{provider.providerName}</td>
                      <td className="px-4 py-3 text-fg-muted">{provider.providerCode}</td>
                      <td className="px-4 py-3">
                        <span className="rounded-sm bg-canvas-subtle px-2 py-0.5 text-[12px]">
                          {provider.providerType === "OpenAICompatible" ? "OpenAI 兼容" : "Ollama"}
                        </span>
                      </td>
                      <td className="px-4 py-3">
                        <StatusBadge tone={provider.isEnabled ? "success" : "warning"}>
                          {provider.isEnabled ? "已启用" : "已停用"}
                        </StatusBadge>
                      </td>
                      <td className="px-4 py-3 text-fg-muted">
                        {new Date(provider.updatedAtUtc).toLocaleString()}
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex gap-2">
                          <Button
                            disabled={processingId === provider.id}
                            onClick={() => openEditModal(provider)}
                            variant="ghost"
                          >
                            编辑
                          </Button>
                          <Button
                            disabled={processingId === provider.id}
                            onClick={() => handleToggleStatus(provider)}
                            variant={provider.isEnabled ? "secondary" : "primary"}
                          >
                            {provider.isEnabled ? "停用" : "启用"}
                          </Button>
                          <Button
                            disabled={processingId === provider.id || provider.isEnabled}
                            onClick={() => handleDelete(provider)}
                            variant="ghost"
                          >
                            删除
                          </Button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {totalPages > 1 && (
              <div className="flex items-center justify-between border-t border-border-default px-4 py-3">
                <span className="text-[12px] text-fg-muted">
                  共 {data.totalCount} 条，第 {page}/{totalPages} 页
                </span>
                <div className="flex gap-2">
                  <button
                    className="rounded-sm px-3 py-1 text-[13px] text-fg-muted hover:bg-canvas-subtle disabled:opacity-30"
                    disabled={page <= 1}
                    onClick={() => setPage(page - 1)}
                  >
                    上一页
                  </button>
                  <button
                    className="rounded-sm px-3 py-1 text-[13px] text-fg-muted hover:bg-canvas-subtle disabled:opacity-30"
                    disabled={page >= totalPages}
                    onClick={() => setPage(page + 1)}
                  >
                    下一页
                  </button>
                </div>
              </div>
            )}
          </div>
        )}
      </SectionCard>

      {/* Create Modal */}
      {modalMode === "create" && (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)]">
          <div className="max-h-[90vh] w-full max-w-3xl overflow-auto rounded-sm border bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-6 py-4">
              <div>
                <h2 className="text-[15px] font-semibold">新增模型提供商</h2>
                <p className="text-[13px] text-fg-muted">配置 AI 模型提供商信息</p>
              </div>
              <button className="text-fg-muted hover:text-fg-default" onClick={closeModal}>
                ✕
              </button>
            </div>
            <form
              className="space-y-5 p-6"
              onSubmit={(e) => {
                e.preventDefault();
                void handleCreate();
              }}
            >
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-[13px] font-semibold">提供商名称 *</label>
                  <input
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    placeholder="例如：DeepSeek"
                    value={formProviderName}
                    onChange={(e) => setFormProviderName(e.target.value)}
                    required
                  />
                </div>
                <div className="space-y-2">
                  <label className="text-[13px] font-semibold">提供商编号 *</label>
                  <input
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    placeholder="例如：deepseek-main"
                    value={formProviderCode}
                    onChange={(e) => setFormProviderCode(e.target.value)}
                    required
                  />
                </div>
              </div>
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">提供商类型 *</label>
                <select
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  value={formProviderType}
                  onChange={(e) => setFormProviderType(e.target.value)}
                  required
                >
                  <option value="OpenAICompatible">OpenAI 兼容 (OpenAICompatible)</option>
                  <option value="Ollama">Ollama</option>
                </select>
              </div>
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">配置内容 (JSON) *</label>
                <textarea
                  className="min-h-48 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] font-mono outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  value={formConfigContent}
                  onChange={(e) => setFormConfigContent(e.target.value)}
                  required
                />
              </div>
              <div className="flex justify-end gap-3 border-t border-border-default pt-4">
                <Button onClick={closeModal} variant="ghost" type="button">
                  取消
                </Button>
                <Button disabled={submitting} type="submit" variant="primary">
                  {submitting ? "提交中..." : "创建"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Edit Modal */}
      {modalMode === "edit" && selectedProvider && (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)]">
          <div className="max-h-[90vh] w-full max-w-3xl overflow-auto rounded-sm border bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-6 py-4">
              <div>
                <h2 className="text-[15px] font-semibold">编辑模型提供商</h2>
                <p className="text-[13px] text-fg-muted">{selectedProvider.providerName}</p>
              </div>
              <button className="text-fg-muted hover:text-fg-default" onClick={closeModal}>
                ✕
              </button>
            </div>
            <form
              className="space-y-5 p-6"
              onSubmit={(e) => {
                e.preventDefault();
                void handleUpdate();
              }}
            >
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-[13px] font-semibold">提供商名称 *</label>
                  <input
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    value={formProviderName}
                    onChange={(e) => setFormProviderName(e.target.value)}
                    required
                  />
                </div>
                <div className="space-y-2">
                  <label className="text-[13px] font-semibold">提供商编号 *</label>
                  <input
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    value={formProviderCode}
                    onChange={(e) => setFormProviderCode(e.target.value)}
                    required
                  />
                </div>
              </div>
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">提供商类型 *</label>
                <select
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  value={formProviderType}
                  onChange={(e) => setFormProviderType(e.target.value)}
                  required
                >
                  <option value="OpenAICompatible">OpenAI 兼容 (OpenAICompatible)</option>
                  <option value="Ollama">Ollama</option>
                </select>
              </div>
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">配置内容 (JSON) *</label>
                <textarea
                  className="min-h-48 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] font-mono outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  value={formConfigContent}
                  onChange={(e) => setFormConfigContent(e.target.value)}
                  required
                />
              </div>
              <div className="flex justify-end gap-3 border-t border-border-default pt-4">
                <Button onClick={closeModal} variant="ghost" type="button">
                  取消
                </Button>
                <Button disabled={submitting} type="submit" variant="primary">
                  {submitting ? "提交中..." : "保存"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
