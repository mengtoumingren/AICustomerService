import { type FormEvent, useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import {
  createAgentToolVariable,
  deleteAgentToolVariable,
  getAgentToolVariables,
  updateAgentToolVariable,
  type AgentToolVariableDto,
} from "../../features/agents/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard } from "../shared/PageBlocks";

const CONFIDENTIAL_MASK = "••••••••";

type VariableModalState = {
  open: boolean;
  mode: "create" | "edit";
  variableId: string | null;
  name: string;
  value: string;
  description: string;
  isConfidential: boolean;
};

const defaultModalState: VariableModalState = {
  open: false,
  mode: "create",
  variableId: null,
  name: "",
  value: "",
  description: "",
  isConfidential: false,
};

function formatDate(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function ApplicationAgentToolVariablesPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [variables, setVariables] = useState<AgentToolVariableDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [processingVariableId, setProcessingVariableId] = useState<string | null>(null);
  const [modalState, setModalState] = useState<VariableModalState>(defaultModalState);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  async function loadVariables() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getAgentToolVariables(application.appId);
      setVariables(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "智能体工具变量加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadVariables();
  }, [application.appId]);

  function closeModal() {
    setModalState(defaultModalState);
  }

  function openCreateModal() {
    setModalState({
      ...defaultModalState,
      open: true,
    });
    setErrorMessage(null);
  }

  function openEditModal(variable: AgentToolVariableDto) {
    setModalState({
      open: true,
      mode: "edit",
      variableId: variable.id,
      name: variable.name,
      value: "",
      description: variable.description ?? "",
      isConfidential: variable.isConfidential,
    });
    setErrorMessage(null);
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    setSubmitting(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const payload = {
        name: modalState.name.trim(),
        value: modalState.isConfidential && modalState.value === "" ? "" : modalState.value,
        description: modalState.description.trim() || undefined,
        isConfidential: modalState.isConfidential,
      };

      if (modalState.mode === "create") {
        await createAgentToolVariable(application.appId, payload);
        setSuccessMessage("智能体工具变量已创建。");
      } else if (modalState.variableId) {
        await updateAgentToolVariable(modalState.variableId, payload);
        setSuccessMessage("智能体工具变量已更新。");
      }

      closeModal();
      await loadVariables();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "智能体工具变量保存失败，请稍后重试。"));
    } finally {
      setSubmitting(false);
    }
  }

  async function handleDelete(variable: AgentToolVariableDto) {
    const confirmed = window.confirm(`确认删除变量“${variable.name}”吗？此操作不可恢复。`);
    if (!confirmed) {
      return;
    }

    setProcessingVariableId(variable.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await deleteAgentToolVariable(variable.id);
      setSuccessMessage("智能体工具变量已删除。");
      await loadVariables();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "删除 智能体工具变量失败，请稍后重试。"));
    } finally {
      setProcessingVariableId(null);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 智能体工具变量`}
        description="维护系统工具可引用的变量，支持在字符串参数中通过 $(varname) 方式取值。"
        actions={
          <>
            <Button onClick={() => void loadVariables()} variant="secondary">
              刷新列表
            </Button>
            <Button onClick={openCreateModal} variant="primary">
              新增变量
            </Button>
          </>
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
      <div className="rounded-sm border border-[rgba(9,105,218,0.24)] bg-[rgba(9,105,218,0.08)] px-3 py-2 text-[12px] leading-5 text-accent">
        此处定义的变量对所有系统工具全局可见，所有工具均可通过 $(varname) 引用。变量值仅在工具执行时才会替换到对应参数中，不会随对话上下文发送给大模型，确保敏感信息不会泄露。
      </div>
      <SectionCard
        description={`当前共 ${variables.length} 个 智能体工具变量，变量名在同一应用下唯一。`}
        title="变量列表"
      >
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : variables.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前还没有 智能体工具变量，请先新增。</div>
        ) : (
          <div className="divide-y divide-border-muted">
            {variables.map((variable) => (
              <div className="grid gap-4 px-4 py-4 lg:grid-cols-[minmax(0,1fr)_auto]" key={variable.id}>
                <div className="min-w-0 space-y-2">
                  <div className="flex flex-wrap items-center gap-2">
                    <h3 className="text-[14px] font-semibold text-fg-default">{variable.name}</h3>
                    <span className="rounded-sm bg-canvas-subtle px-2 py-1 text-[11px] font-semibold text-fg-muted">
                      $({variable.name})
                    </span>
                    {variable.isConfidential ? (
                      <span className="rounded-sm border border-[rgba(154,103,0,0.3)] bg-[rgba(154,103,0,0.08)] px-2 py-1 text-[11px] font-semibold text-[rgba(154,103,0,1)]">
                        保密
                      </span>
                    ) : null}
                  </div>
                  <div className="rounded-sm border border-border-muted bg-canvas-subtle px-3 py-2 text-[12px] leading-6 text-fg-default">
                    {variable.isConfidential ? CONFIDENTIAL_MASK : variable.value || "<empty>"}
                  </div>
                  <p className="text-[13px] leading-6 text-fg-muted">{variable.description || "暂无变量说明"}</p>
                  <div className="text-[12px] text-fg-muted">最后更新时间 {formatDate(variable.updatedAtUtc)}</div>
                </div>
                <div className="flex flex-wrap items-start justify-end gap-2">
                  <Button onClick={() => openEditModal(variable)} variant="secondary">
                    编辑
                  </Button>
                  <Button
                    disabled={processingVariableId === variable.id}
                    onClick={() => void handleDelete(variable)}
                    variant="ghost"
                  >
                    {processingVariableId === variable.id ? "提交中..." : "删除"}
                  </Button>
                </div>
              </div>
            ))}
          </div>
        )}
      </SectionCard>
      {modalState.open ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[90vh] w-full max-w-3xl overflow-auto rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <div>
                <h2 className="text-[16px] font-semibold text-fg-default">
                  {modalState.mode === "create" ? "新增 智能体工具变量" : "编辑 智能体工具变量"}
                </h2>
                <p className="mt-1 text-[12px] text-fg-muted">系统工具可在字符串参数中通过 $(varname) 引用这里配置的值。</p>
              </div>
              <Button onClick={closeModal} variant="ghost">
                关闭
              </Button>
            </div>
            <form className="space-y-4 px-4 py-4" onSubmit={handleSubmit}>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-tool-variable-name">
                  变量名
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="agent-tool-variable-name"
                  onChange={(event) => setModalState((current) => ({ ...current, name: event.target.value }))}
                  placeholder="例如 api_token"
                  required
                  value={modalState.name}
                />
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-tool-variable-value">
                  变量值
                </label>
                <textarea
                  className="min-h-28 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] leading-6 outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="agent-tool-variable-value"
                  onChange={(event) => setModalState((current) => ({ ...current, value: event.target.value }))}
                  placeholder={modalState.isConfidential ? "不修改则留空，填入新值将覆盖原有值" : "输入变量实际值"}
                  value={modalState.value}
                />
                {modalState.mode === "edit" && modalState.isConfidential ? (
                  <p className="mt-1 text-[12px] leading-5 text-fg-muted">留空则不更新变量值，保留原值不变</p>
                ) : null}
              </div>
              <div className="flex items-center gap-2">
                <input
                  checked={modalState.isConfidential}
                  className="h-4 w-4 rounded-sm border-border-default accent-accent"
                  id="agent-tool-variable-is-confidential"
                  onChange={(event) =>
                    setModalState((current) => ({ ...current, isConfidential: event.target.checked }))
                  }
                  type="checkbox"
                />
                <label className="text-[12px] font-semibold text-fg-default" htmlFor="agent-tool-variable-is-confidential">
                  是否保密
                </label>
                <span className="text-[12px] text-fg-muted">勾选后，变量值在列表中隐藏，仅以加密形式展示</span>
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-tool-variable-description">
                  变量说明
                </label>
                <textarea
                  className="min-h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] leading-6 outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="agent-tool-variable-description"
                  onChange={(event) => setModalState((current) => ({ ...current, description: event.target.value }))}
                  placeholder="描述这个变量的用途和使用场景"
                  value={modalState.description}
                />
              </div>
              <div className="flex justify-end gap-2 border-t border-border-default pt-4">
                <Button onClick={closeModal} type="button" variant="ghost">
                  取消
                </Button>
                <Button disabled={submitting} type="submit" variant="primary">
                  {submitting ? "保存中..." : modalState.mode === "create" ? "创建变量" : "保存修改"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      ) : null}
    </div>
  );
}