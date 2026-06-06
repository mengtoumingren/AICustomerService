import { type FormEvent, useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, StatusBadge, SkeletonListRows } from "@aiservice/ui";

import {
  agentSkillScopeOptions,
  agentSkillStatusTone,
  changeAgentSkillStatus,
  createAgentSkill,
  deleteAgentSkill,
  formatAgentSkillScope,
  formatAgentSkillStatus,
  generateSkill,
  getAgentSkill,
  getAgentSkills,
  getSystemSkills,
  updateAgentSkill,
  type AgentSkillDto,
  type AgentSkillScope,
  type AgentSkillSummaryDto,
} from "../../features/agents/api";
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

type SkillModalState = {
  open: boolean;
  mode: "create" | "edit";
  skillId: string | null;
  name: string;
  description: string;
  content: string;
  availableScopes: AgentSkillScope;
};

const defaultModalState: SkillModalState = {
  open: false,
  mode: "create",
  skillId: null,
  name: "",
  description: "",
  content: "",
  availableScopes: 2,
};

type TabType = "user" | "system";

export function ApplicationAgentSkillsPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [tab, setTab] = useState<TabType>("user");
  const [skills, setSkills] = useState<AgentSkillSummaryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [filterScope, setFilterScope] = useState<AgentSkillScope>(0);
  const [modalState, setModalState] = useState<SkillModalState>(defaultModalState);
  const [detailLoading, setDetailLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [processingSkillId, setProcessingSkillId] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [systemSkills, setSystemSkills] = useState<AgentSkillDto[]>([]);
  const [systemLoading, setSystemLoading] = useState(false);
  const [viewingSkill, setViewingSkill] = useState<AgentSkillDto | null>(null);
  const [showSkillGenerator, setShowSkillGenerator] = useState(false);
  const [skillGenerating, setSkillGenerating] = useState(false);
  const [skillGenDescription, setSkillGenDescription] = useState("");
  const [skillGenError, setSkillGenError] = useState<string | null>(null);

  async function loadSkills() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getAgentSkills(
        application.appId,
        filterScope === 0 ? undefined : (filterScope as Exclude<AgentSkillScope, 0>),
      );
      setSkills(result.items);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "技能列表加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  async function loadSystemSkills() {
    setSystemLoading(true);
    setErrorMessage(null);

    try {
      const result = await getSystemSkills();
      setSystemSkills(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "系统技能加载失败，请稍后重试。"));
    } finally {
      setSystemLoading(false);
    }
  }

  useEffect(() => {
    if (tab === "user") {
      void loadSkills();
    } else {
      void loadSystemSkills();
    }
  }, [tab, application.appId, filterScope]);

  function closeModal() {
    setModalState(defaultModalState);
    setShowSkillGenerator(false);
    setSkillGenError(null);
  }

  function openCreateModal() {
    setModalState({
      ...defaultModalState,
      open: true,
    });
    setErrorMessage(null);
  }

  async function openEditModal(skillId: string) {
    setDetailLoading(true);
    setErrorMessage(null);

    try {
      const detail = await getAgentSkill(skillId);
      setModalState({
        open: true,
        mode: "edit",
        skillId: detail.id,
        name: detail.name,
        description: detail.description ?? "",
        content: detail.content,
        availableScopes: detail.availableScopes,
      });
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "技能详情加载失败，请稍后重试。"));
    } finally {
      setDetailLoading(false);
    }
  }

  function toggleScope(scope: 1 | 2) {
    setModalState((current) => {
      const hasScope = (current.availableScopes & scope) === scope;
      const nextScope = hasScope
        ? ((current.availableScopes & ~scope) as AgentSkillScope)
        : ((current.availableScopes | scope) as AgentSkillScope);

      return {
        ...current,
        availableScopes: nextScope,
      };
    });
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (modalState.availableScopes === 0) {
      setErrorMessage("请至少选择一个技能作用域。")
      return;
    }

    setSubmitting(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const payload = {
        name: modalState.name.trim(),
        description: modalState.description.trim() || undefined,
        content: modalState.content.trim(),
        availableScopes: modalState.availableScopes,
      };

      if (modalState.mode === "create") {
        await createAgentSkill(application.appId, payload);
        setSuccessMessage("技能已创建。")
      } else if (modalState.skillId) {
        await updateAgentSkill(modalState.skillId, payload);
        setSuccessMessage("技能已更新。")
      }

      closeModal();
      await loadSkills();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "技能保存失败，请稍后重试。"));
    } finally {
      setSubmitting(false);
    }
  }

  async function handleSkillGenerate() {
    if (!skillGenDescription.trim()) return;
    setSkillGenerating(true);
    setSkillGenError(null);

    try {
      const result = await generateSkill(application.appId, skillGenDescription.trim());
      // Auto-fill form fields from generated result
      setModalState((current) => ({
        ...current,
        name: result.name,
        description: result.description,
        content: result.content,
        availableScopes: result.availableScopes as AgentSkillScope,
      }));
      setShowSkillGenerator(false);
      setSkillGenDescription("");
    } catch (error) {
      setSkillGenError(resolveErrorMessage(error, "生成失败，请稍后重试。"));
    } finally {
      setSkillGenerating(false);
    }
  }

  async function handleDelete(skill: AgentSkillSummaryDto) {
    const confirmed = window.confirm(`确认删除技能“${skill.name}”吗？此操作不可恢复。`);
    if (!confirmed) {
      return;
    }

    setProcessingSkillId(skill.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await deleteAgentSkill(skill.id);
      setSuccessMessage("技能已删除。")
      await loadSkills();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "删除技能失败，请稍后重试。"));
    } finally {
      setProcessingSkillId(null);
    }
  }

  async function handleToggleStatus(skill: AgentSkillSummaryDto) {
    setProcessingSkillId(skill.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await changeAgentSkillStatus(skill.id, skill.status !== 1);
      setSuccessMessage(skill.status === 1 ? "技能已停用。" : "技能已启用。");
      await loadSkills();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新技能状态失败，请稍后重试。"));
    } finally {
      setProcessingSkillId(null);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 技能管理`}
        description="维护应用私有技能，支持新增、编辑、删除以及启停控制。"
        actions={
          <>
            <Button onClick={() => void (tab === "user" ? loadSkills() : loadSystemSkills())} variant="secondary">
              刷新列表
            </Button>
            {tab === "user" ? (
              <Button disabled={detailLoading} onClick={openCreateModal} variant="primary">
                新增技能
              </Button>
            ) : null}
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

      {/* Tab Switcher */}
      <div className="flex gap-1 rounded-sm bg-canvas-subtle p-1">
        <button
          className={`flex-1 rounded-sm px-4 py-2 text-[13px] font-semibold transition ${
            tab === "user"
              ? "bg-canvas-default text-fg-default shadow-sm"
              : "text-fg-muted hover:text-fg-default"
          }`}
          onClick={() => setTab("user")}
        >
          用户技能
        </button>
        <button
          className={`flex-1 rounded-sm px-4 py-2 text-[13px] font-semibold transition ${
            tab === "system"
              ? "bg-canvas-default text-fg-default shadow-sm"
              : "text-fg-muted hover:text-fg-default"
          }`}
          onClick={() => setTab("system")}
        >
          系统技能
        </button>
      </div>

      {tab === "user" ? (
        <SectionCard
          actions={
            <div className="flex items-center gap-2">
              <label className="text-[12px] font-semibold text-fg-muted" htmlFor="agent-skill-scope-filter">
                作用域筛选
              </label>
              <select
                className="h-9 rounded-sm border border-border-default bg-canvas-default px-3 text-[13px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="agent-skill-scope-filter"
                onChange={(event) => setFilterScope(Number(event.target.value) as AgentSkillScope)}
                value={filterScope}
              >
                <option value="0">全部</option>
                {agentSkillScopeOptions().map((option) => (
                  <option key={option.value} value={option.value}>
                    {option.label}
                  </option>
                ))}
              </select>
            </div>
          }
          description={`当前共 ${skills.length} 条技能记录。`}
          title="技能列表"
        >
          {loading ? (
            <SkeletonListRows rows={5} />
          ) : skills.length === 0 ? (
            <div className="px-4 py-6 text-[13px] text-fg-muted">当前还没有技能，请先新增。</div>
          ) : (
            <div className="divide-y divide-border-muted">
              {skills.map((skill) => (
                <div className="grid gap-4 px-4 py-4 lg:grid-cols-[minmax(0,1fr)_auto]" key={skill.id}>
                  <div className="min-w-0 space-y-2">
                    <div className="flex flex-wrap items-center gap-2">
                      <h3 className="text-[14px] font-semibold text-fg-default">{skill.name}</h3>
                      <StatusBadge tone={agentSkillStatusTone(skill.status)}>
                        {formatAgentSkillStatus(skill.status)}
                      </StatusBadge>
                      <span className="rounded-sm bg-canvas-subtle px-2 py-1 text-[11px] font-semibold text-fg-muted">
                        {formatAgentSkillScope(skill.availableScopes)}
                      </span>
                    </div>
                    <p className="text-[13px] leading-6 text-fg-muted">{skill.description || "暂无技能说明"}</p>
                    <div className="text-[12px] text-fg-muted">最后更新时间 {formatDate(skill.updatedAtUtc)}</div>
                  </div>
                  <div className="flex flex-wrap items-start justify-end gap-2">
                    <Button disabled={detailLoading} onClick={() => void openEditModal(skill.id)} variant="secondary">
                      {detailLoading && modalState.skillId === skill.id ? "加载中..." : "编辑"}
                    </Button>
                    <Button
                      disabled={processingSkillId === skill.id}
                      onClick={() => void handleToggleStatus(skill)}
                      variant={skill.status === 1 ? "secondary" : "primary"}
                    >
                      {processingSkillId === skill.id ? "提交中..." : skill.status === 1 ? "停用" : "启用"}
                    </Button>
                    <Button disabled={processingSkillId === skill.id} onClick={() => void handleDelete(skill)} variant="ghost">
                      删除
                    </Button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </SectionCard>
      ) : (
        <SectionCard
          description={`当前共 ${systemSkills.length} 条系统内置技能。`}
          title="系统技能"
        >
          {systemLoading ? (
            <SkeletonListRows rows={5} />
          ) : systemSkills.length === 0 ? (
            <div className="px-4 py-6 text-[13px] text-fg-muted">暂无系统技能。</div>
          ) : (
            <div className="divide-y divide-border-muted">
              {systemSkills.map((skill) => (
                <div className="grid gap-4 px-4 py-4 lg:grid-cols-[minmax(0,1fr)_auto]" key={skill.id}>
                  <div className="min-w-0 space-y-2">
                    <div className="flex flex-wrap items-center gap-2">
                      <h3 className="text-[14px] font-semibold text-fg-default">{skill.name}</h3>
                      <StatusBadge tone="success">已启用</StatusBadge>
                      <span className="rounded-sm bg-canvas-subtle px-2 py-1 text-[11px] font-semibold text-fg-muted">
                        {formatAgentSkillScope(skill.availableScopes)}
                      </span>
                    </div>
                    <p className="text-[13px] leading-6 text-fg-muted">{skill.description || "暂无技能说明"}</p>
                  </div>
                  <div className="flex flex-wrap items-start justify-end gap-2">
                    <Button onClick={() => setViewingSkill(skill)} variant="secondary">
                      查看
                    </Button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </SectionCard>
      )}

      {/* User Skill Create/Edit Modal */}
      {modalState.open ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[90vh] w-full max-w-3xl overflow-auto rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <div>
                <h2 className="text-[16px] font-semibold text-fg-default">
                  {modalState.mode === "create" ? "新增技能" : "编辑技能"}
                </h2>
                <p className="mt-1 text-[12px] text-fg-muted">技能内容将作为系统提示的一部分提供给智能体。</p>
              </div>
              <div className="flex items-center gap-2">
                {modalState.mode === "create" ? (
                  <Button onClick={() => { setSkillGenDescription(""); setSkillGenError(null); setShowSkillGenerator(true); }} variant="secondary">
                    一键生成技能
                  </Button>
                ) : null}
                <Button onClick={closeModal} variant="ghost">
                  关闭
                </Button>
              </div>
            </div>
            <div className="p-4">
                <form className="space-y-4" onSubmit={handleSubmit}>
                  <div>
                    <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-skill-name">
                      技能名称
                    </label>
                    <input
                      className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                      id="agent-skill-name"
                      onChange={(event) => setModalState((current) => ({ ...current, name: event.target.value }))}
                      required
                      value={modalState.name}
                    />
                  </div>
                  <div>
                    <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-skill-description">
                      技能说明
                    </label>
                    <textarea
                      className="min-h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                      id="agent-skill-description"
                      onChange={(event) => setModalState((current) => ({ ...current, description: event.target.value }))}
                      value={modalState.description}
                    />
                  </div>
                  <div>
                    <span className="mb-2 inline-block text-[12px] font-semibold text-fg-default">作用域</span>
                    <div className="flex flex-wrap gap-3 rounded-sm border border-border-default px-3 py-3">
                      {agentSkillScopeOptions().map((option) => {
                        const checked = (modalState.availableScopes & option.value) === option.value;

                        return (
                          <label className="flex items-center gap-2 text-[13px] text-fg-default" key={option.value}>
                            <input checked={checked} onChange={() => toggleScope(option.value)} type="checkbox" />
                            <span>{option.label}</span>
                          </label>
                        );
                      })}
                    </div>
                  </div>
                  <div>
                    <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-skill-content">
                      技能内容
                    </label>
                    <textarea
                      className="min-h-[320px] w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 font-mono text-[13px] leading-6 outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                      id="agent-skill-content"
                      onChange={(event) => setModalState((current) => ({ ...current, content: event.target.value }))}
                      required
                      value={modalState.content}
                    />
                  </div>
                  <div className="flex justify-end gap-2">
                    <Button onClick={closeModal} variant="ghost">
                      取消
                    </Button>
                    <Button disabled={submitting} type="submit" variant="primary">
                      {submitting ? "提交中..." : modalState.mode === "create" ? "创建技能" : "保存技能"}
                    </Button>
                  </div>
                </form>
              </div>
          </div>
        </div>
      ) : null}

      {/* Skill Generator Dialog */}
      {showSkillGenerator ? (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-[rgba(15,23,42,0.3)] p-4">
          <div className="w-[500px] rounded-sm border border-border-default bg-canvas-default p-6 shadow-xl">
            <h3 className="text-[16px] font-semibold text-fg-default">一键生成技能</h3>
            <p className="mt-1 text-[12px] text-fg-muted">描述你想要的技能功能，AI 将自动生成 SKILL.md 格式的内容并填充到表单。</p>

            {skillGenError ? (
              <div className="mt-3 rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
                {skillGenError}
              </div>
            ) : null}

            <textarea
              className="mt-3 h-[140px] w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)] resize-none"
              onChange={(e) => setSkillGenDescription(e.target.value)}
              placeholder="例如：创建一个处理订单查询的技能，包括订单状态查询、物流追踪等功能"
              value={skillGenDescription}
            />

            <div className="mt-4 flex justify-end gap-2">
              <Button onClick={() => { setShowSkillGenerator(false); setSkillGenError(null); setSkillGenDescription(""); }} variant="ghost">
                取消
              </Button>
              <Button disabled={skillGenerating || !skillGenDescription.trim()} onClick={() => void handleSkillGenerate()} variant="primary">
                {skillGenerating ? "生成中..." : "生成"}
              </Button>
            </div>
          </div>
        </div>
      ) : null}

      {/* System Skill Read-only Detail Modal */}
      {viewingSkill ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[90vh] w-full max-w-3xl overflow-auto rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <div>
                <h2 className="text-[16px] font-semibold text-fg-default">{viewingSkill.name}</h2>
                <p className="mt-1 text-[12px] text-fg-muted">
                  {formatAgentSkillScope(viewingSkill.availableScopes)} · 系统内置技能
                </p>
              </div>
              <Button onClick={() => setViewingSkill(null)} variant="ghost">
                关闭
              </Button>
            </div>
            <div className="space-y-4 px-4 py-4">
              {viewingSkill.description ? (
                <div>
                  <span className="mb-2 inline-block text-[12px] font-semibold text-fg-default">技能说明</span>
                  <p className="text-[13px] leading-6 text-fg-muted">{viewingSkill.description}</p>
                </div>
              ) : null}
              <div>
                <span className="mb-2 inline-block text-[12px] font-semibold text-fg-default">技能内容</span>
                <pre className="min-h-[320px] w-full whitespace-pre-wrap rounded-sm border border-border-default bg-canvas-default px-3 py-2 font-mono text-[13px] leading-6 text-fg-default">
                  {viewingSkill.content}
                </pre>
              </div>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}