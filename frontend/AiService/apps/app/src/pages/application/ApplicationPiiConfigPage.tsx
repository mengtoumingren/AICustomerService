import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, StatusBadge } from "@aiservice/ui";

import {
  type CreatePiiDetectionRulePayload,
  type PiiDetectionMethod,
  type PiiDetectionRuleDto,
  type PiiProcessingMethod,
  type UpdatePiiDetectionRulePayload,
  PII_DETECTION_METHOD_LABELS,
  PII_PROCESSING_METHOD_LABELS,
  PII_SENSITIVE_TYPE_PRESETS,
  changePiiRuleStatus,
  createPiiDetectionRule,
  deletePiiDetectionRule,
  getPiiDetectionRules,
  updatePiiDetectionRule,
} from "../../features/applications/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { SurfaceCard } from "../shared/PageBlocks";

const EMPTY_FORM: CreatePiiDetectionRulePayload = {
  name: "",
  sensitiveType: "",
  detectionMethod: 0,
  detectionContent: "",
  processingMethod: 0,
  replacementText: null,
};

type RuleFormData = CreatePiiDetectionRulePayload & { id?: string };

export function ApplicationPiiConfigPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [rules, setRules] = useState<PiiDetectionRuleDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [showForm, setShowForm] = useState(false);
  const [formData, setFormData] = useState<RuleFormData>({ ...EMPTY_FORM });
  const [editingRuleId, setEditingRuleId] = useState<string | null>(null);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const pageSize = 20;

  async function loadRules() {
    setLoading(true);
    setErrorMessage(null);
    try {
      const data = await getPiiDetectionRules(application.id, page, pageSize);
      setRules(data.items);
      setTotalCount(data.totalCount);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "加载 PII 检测规则失败。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadRules();
  }, [application.id, page]);

  function resetForm() {
    setFormData({ ...EMPTY_FORM });
    setEditingRuleId(null);
    setShowForm(false);
  }

  function handleEdit(rule: PiiDetectionRuleDto) {
    setFormData({
      id: rule.id,
      name: rule.name,
      sensitiveType: rule.sensitiveType,
      detectionMethod: rule.detectionMethod,
      detectionContent: rule.detectionContent,
      processingMethod: rule.processingMethod,
      replacementText: rule.replacementText,
    });
    setEditingRuleId(rule.id);
    setShowForm(true);
  }

  async function handleSave() {
    setSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      if (editingRuleId) {
        const payload: UpdatePiiDetectionRulePayload = {
          name: formData.name,
          sensitiveType: formData.sensitiveType,
          detectionMethod: formData.detectionMethod,
          detectionContent: formData.detectionContent,
          processingMethod: formData.processingMethod,
          replacementText: formData.replacementText,
        };
        await updatePiiDetectionRule(application.id, editingRuleId, payload);
        setSuccessMessage("规则已更新。");
      } else {
        const payload: CreatePiiDetectionRulePayload = {
          name: formData.name,
          sensitiveType: formData.sensitiveType,
          detectionMethod: formData.detectionMethod,
          detectionContent: formData.detectionContent,
          processingMethod: formData.processingMethod,
          replacementText: formData.replacementText,
        };
        await createPiiDetectionRule(application.id, payload);
        setSuccessMessage("规则已创建。");
      }

      resetForm();
      setPage(1);
      await loadRules();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "保存规则失败。"));
    } finally {
      setSaving(false);
    }
  }

  async function handleDelete(ruleId: string) {
    if (!window.confirm("确定要删除该规则吗？")) return;

    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await deletePiiDetectionRule(application.id, ruleId);
      setSuccessMessage("规则已删除。");
      await loadRules();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "删除规则失败。"));
    }
  }

  async function handleToggleStatus(ruleId: string, current: boolean) {
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await changePiiRuleStatus(application.id, ruleId, !current);
      setSuccessMessage(current ? "规则已停用。" : "规则已启用。");
      setRules(rules.map((r) => (r.id === ruleId ? { ...r, isEnabled: !current } : r)));
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新规则状态失败。"));
    }
  }

  const detectionMethodLabel = (method: PiiDetectionMethod) =>
    PII_DETECTION_METHOD_LABELS[method] ?? "未知";

  const processingMethodLabel = (method: PiiProcessingMethod) =>
    PII_PROCESSING_METHOD_LABELS[method] ?? "未知";

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · PII 检测配置`}
        description="配置敏感信息检测规则，保护客户隐私和数据安全。"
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

      <SurfaceCard
        description="管理敏感信息检测规则，支持正则表达式、关键词和 LLM 检测。"
        title="检测规则列表"
      >
        {loading ? (
          <div className="py-4 text-center text-[13px] text-fg-muted">加载中...</div>
        ) : rules.length === 0 ? (
          <div className="py-4 text-center text-[13px] text-fg-muted">暂无检测规则，点击下方按钮添加。</div>
        ) : (
          <div className="mt-4 overflow-x-auto">
            <table className="w-full text-left text-[13px]">
              <thead>
                <tr className="border-b border-border-default text-fg-muted">
                  <th className="pb-2 pr-4 font-semibold">规则名称</th>
                  <th className="pb-2 pr-4 font-semibold">敏感类型</th>
                  <th className="pb-2 pr-4 font-semibold">检测方式</th>
                  <th className="pb-2 pr-4 font-semibold">处理方式</th>
                  <th className="pb-2 pr-4 font-semibold">状态</th>
                  <th className="pb-2 font-semibold">操作</th>
                </tr>
              </thead>
              <tbody>
                {rules.map((rule) => (
                  <tr key={rule.id} className="border-b border-border-default">
                    <td className="py-3 pr-4">{rule.name}</td>
                    <td className="py-3 pr-4">{rule.sensitiveType}</td>
                    <td className="py-3 pr-4">{detectionMethodLabel(rule.detectionMethod)}</td>
                    <td className="py-3 pr-4">{processingMethodLabel(rule.processingMethod)}</td>
                    <td className="py-3 pr-4">
                      <StatusBadge tone={rule.isEnabled ? "success" : "danger"}>
                        {rule.isEnabled ? "已启用" : "已停用"}
                      </StatusBadge>
                    </td>
                    <td className="py-3">
                      <div className="flex gap-2">
                        <Button
                          onClick={() => handleEdit(rule)}
                          type="button"
                          variant="secondary"
                        >
                          编辑
                        </Button>
                        <Button
                          onClick={() => void handleToggleStatus(rule.id, rule.isEnabled)}
                          type="button"
                          variant="secondary"
                        >
                          {rule.isEnabled ? "停用" : "启用"}
                        </Button>
                        <Button
                          onClick={() => void handleDelete(rule.id)}
                          type="button"
                          variant="danger"
                        >
                          删除
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {totalCount > pageSize ? (
              <div className="mt-3 flex items-center justify-between text-[13px] text-fg-muted">
                <span>共 {totalCount} 条规则</span>
                <div className="flex items-center gap-2">
                  <Button
                    disabled={page <= 1}
                    onClick={() => setPage(page - 1)}
                    type="button"
                    variant="secondary"
                  >
                    上一页
                  </Button>
                  <span>第 {page} / {Math.ceil(totalCount / pageSize)} 页</span>
                  <Button
                    disabled={page >= Math.ceil(totalCount / pageSize)}
                    onClick={() => setPage(page + 1)}
                    type="button"
                    variant="secondary"
                  >
                    下一页
                  </Button>
                </div>
              </div>
            ) : null}
          </div>
        )}

        {!showForm ? (
          <div className="mt-4">
            <Button
              onClick={() => {
                resetForm();
                setShowForm(true);
              }}
              type="button"
              variant="primary"
            >
              添加规则
            </Button>
          </div>
        ) : null}
      </SurfaceCard>

      {showForm ? (
        <SurfaceCard
          description={editingRuleId ? "编辑检测规则" : "添加新的检测规则"}
          title={editingRuleId ? "编辑规则" : "添加规则"}
        >
          <form
            className="mt-4 space-y-4"
            onSubmit={(e) => {
              e.preventDefault();
              void handleSave();
            }}
          >
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="pii-rule-name">
                规则名称
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="pii-rule-name"
                onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                required
                value={formData.name}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="pii-rule-sensitive-type">
                敏感信息类型
              </label>
              <div className="flex gap-2">
                <input
                  className="h-9 flex-1 rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="pii-rule-sensitive-type"
                  list="sensitive-type-presets"
                  onChange={(e) => setFormData({ ...formData, sensitiveType: e.target.value })}
                  placeholder="自定义或选择预设类型"
                  required
                  value={formData.sensitiveType}
                />
                <datalist id="sensitive-type-presets">
                  {PII_SENSITIVE_TYPE_PRESETS.map((p) => (
                    <option key={p.value} value={p.value} label={p.label} />
                  ))}
                </datalist>
              </div>
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="pii-rule-detection-method">
                检测方式
              </label>
              <select
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="pii-rule-detection-method"
                onChange={(e) => setFormData({ ...formData, detectionMethod: Number(e.target.value) as PiiDetectionMethod })}
                value={formData.detectionMethod}
              >
                <option value={0}>正则表达式</option>
                <option value={1}>关键词</option>
                <option value={2}>LLM 检测</option>
              </select>
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="pii-rule-detection-content">
                {formData.detectionMethod === 0
                  ? "正则表达式"
                  : formData.detectionMethod === 1
                    ? "关键词列表（用逗号分隔）"
                    : "风险内容描述"}
              </label>
              <textarea
                className="min-h-20 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="pii-rule-detection-content"
                onChange={(e) => setFormData({ ...formData, detectionContent: e.target.value })}
                placeholder={
                  formData.detectionMethod === 0
                    ? "例如：1[3-9]\\d{9}"
                    : formData.detectionMethod === 1
                      ? "例如：密码,验证码,身份证"
                      : "描述需要检测的敏感内容类型"
                }
                required
                value={formData.detectionContent}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="pii-rule-processing-method">
                处理方式
              </label>
              <select
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="pii-rule-processing-method"
                onChange={(e) => setFormData({ ...formData, processingMethod: Number(e.target.value) as PiiProcessingMethod })}
                value={formData.processingMethod}
              >
                <option value={0}>检测拦截（检测到敏感信息时拒绝发送）</option>
                <option value={1}>脱敏处理（替换敏感信息后继续发送）</option>
              </select>
            </div>
            {formData.processingMethod === 1 ? (
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="pii-rule-replacement">
                  脱敏替换文本
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="pii-rule-replacement"
                  onChange={(e) => setFormData({ ...formData, replacementText: e.target.value || null })}
                  placeholder="留空则使用 ***"
                  value={formData.replacementText ?? ""}
                />
              </div>
            ) : null}
            <div className="flex justify-end gap-2">
              <Button
                disabled={saving}
                onClick={resetForm}
                type="button"
                variant="secondary"
              >
                取消
              </Button>
              <Button disabled={saving} type="submit" variant="primary">
                {saving ? "保存中..." : "保存规则"}
              </Button>
            </div>
          </form>
        </SurfaceCard>
      ) : null}
    </div>
  );
}
