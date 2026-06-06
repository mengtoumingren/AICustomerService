import { type FormEvent, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, StatusBadge } from "@aiservice/ui";

import {
  formatAgentSkillScope,
  invokeAgent,
  type AgentInvocationResponseDto,
  type AgentSkillScope,
} from "../../features/agents/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard, SurfaceCard } from "../shared/PageBlocks";

function formatDate(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
  });
}

export function ApplicationAgentTestPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [scope, setScope] = useState<AgentSkillScope>(2);
  const [input, setInput] = useState("");
  const [account, setAccount] = useState("");
  const [externalPlatform, setExternalPlatform] = useState("");
  const [externalUserId, setExternalUserId] = useState("");
  const [maxIterations, setMaxIterations] = useState("8");
  const [temperature, setTemperature] = useState("0.2");
  const [submitting, setSubmitting] = useState(false);
  const [result, setResult] = useState<AgentInvocationResponseDto | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSubmitting(true);
    setErrorMessage(null);

    try {
      const response = await invokeAgent(application.appId, {
        scope,
        input: input.trim(),
        account: account.trim() || undefined,
        externalPlatform: externalPlatform.trim() || undefined,
        externalUserId: externalUserId.trim() || undefined,
        maxIterations: maxIterations.trim() ? Number(maxIterations) : undefined,
        temperature: temperature.trim() ? Number(temperature) : undefined,
        history: [],
      });
      setResult(response);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "智能体调用失败，请稍后重试。"));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 智能体测试`}
        description="在线测试当前应用的智能体响应，验证技能和工具配置效果。"
      />
      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      <div className="space-y-6">
        <SectionCard description="提交测试输入、作用域和可选上下文，发起智能体调用。" title="调用参数">
          <form className="space-y-4 px-4 py-4" onSubmit={handleSubmit}>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-test-scope">
                技能作用域
              </label>
              <select
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="agent-test-scope"
                onChange={(event) => setScope(Number(event.target.value) as AgentSkillScope)}
                value={scope}
              >
                <option value="1">客服</option>
                <option value="2">客户</option>
              </select>
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-test-input">
                用户输入
              </label>
              <textarea
                className="min-h-40 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] leading-6 outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="agent-test-input"
                onChange={(event) => setInput(event.target.value)}
                placeholder="输入一段希望交给智能体处理的测试内容"
                required
                value={input}
              />
            </div>
            <div className="grid gap-4 md:grid-cols-2">
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-test-account">
                  账号
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="agent-test-account"
                  onChange={(event) => setAccount(event.target.value)}
                  placeholder="可选，覆盖当前账号"
                  value={account}
                />
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-test-platform">
                  外部平台
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="agent-test-platform"
                  onChange={(event) => setExternalPlatform(event.target.value)}
                  placeholder="例如企业微信、钉钉"
                  value={externalPlatform}
                />
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-test-user-id">
                  外部用户标识
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="agent-test-user-id"
                  onChange={(event) => setExternalUserId(event.target.value)}
                  placeholder="外部平台用户标识"
                  value={externalUserId}
                />
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-test-max-iterations">
                  最大迭代次数
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="agent-test-max-iterations"
                  min="1"
                  onChange={(event) => setMaxIterations(event.target.value)}
                  type="number"
                  value={maxIterations}
                />
              </div>
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="agent-test-temperature">
                温度系数
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="agent-test-temperature"
                max="2"
                min="0"
                onChange={(event) => setTemperature(event.target.value)}
                step="0.1"
                type="number"
                value={temperature}
              />
            </div>
            <div className="flex justify-end gap-2">
              <Button
                onClick={() => {
                  setInput("");
                  setAccount("");
                  setExternalPlatform("");
                  setExternalUserId("");
                  setMaxIterations("8");
                  setTemperature("0.2");
                  setResult(null);
                  setErrorMessage(null);
                }}
                type="button"
                variant="ghost"
              >
                重置
              </Button>
              <Button disabled={submitting || input.trim().length === 0} type="submit" variant="primary">
                {submitting ? "调用中..." : "发起测试"}
              </Button>
            </div>
          </form>
        </SectionCard>
        <div className="space-y-6">
          <SurfaceCard description="展示最近一次智能体调用的返回结果。" title="调用结果">
            {result ? (
              <div className="mt-4 space-y-4 text-[13px] leading-6 text-fg-default">
                <div className="flex flex-wrap items-center gap-2">
                  <StatusBadge tone="info">{formatAgentSkillScope(result.scope)}</StatusBadge>
                  <StatusBadge tone="success">{result.provider}</StatusBadge>
                  <StatusBadge tone="neutral">{result.model}</StatusBadge>
                </div>
                <div>
                  <span className="font-semibold">应用技能:</span>{" "}
                  {result.appliedSkillNames.length > 0 ? result.appliedSkillNames.join("、") : "本次未命中已启用技能"}
                </div>
                <div>
                  <span className="font-semibold">最大迭代:</span> {result.maxIterations}
                </div>
                <div>
                  <span className="font-semibold">返回时间:</span> {formatDate(result.timestampUtc)}
                </div>
                <div className="rounded-sm border border-border-default bg-canvas-subtle px-3 py-3 whitespace-pre-wrap">
                  {result.content || "智能体调用成功，未返回内容。"}
                </div>
              </div>
            ) : (
              <div className="mt-4 text-[13px] text-fg-muted">提交上方表单后，这里会显示智能体返回结果。</div>
            )}
          </SurfaceCard>
          <SurfaceCard description="测试建议" title="使用建议">
            <div className="mt-4 space-y-3 text-[13px] leading-6 text-fg-default">
              <p>先在"工具信息"中确认可用的系统工具，再编写技能内容，最后回到本页验证效果。</p>
              <p>如果技能未生效，请检查技能是否已启用，以及作用域是否和本次测试一致。</p>
            </div>
          </SurfaceCard>
        </div>
      </div>
    </div>
  );
}