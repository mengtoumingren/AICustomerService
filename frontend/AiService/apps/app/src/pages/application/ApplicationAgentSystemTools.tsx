import { useEffect, useState } from "react";

import { Button, SkeletonListRows } from "@aiservice/ui";

import { getAgentTools, formatAgentToolScope, type AgentToolDescriptorDto } from "../../features/agents/api";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard, SurfaceCard } from "../shared/PageBlocks";

export function ApplicationAgentSystemTools({ appId }: { appId: string }) {
  const [tools, setTools] = useState<AgentToolDescriptorDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  async function loadTools() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getAgentTools(appId);
      setTools(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "工具列表加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadTools();
  }, []);

  return (
    <div className="space-y-6">
      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      <SectionCard
        description={`当前共 ${tools.length} 个系统工具。`}
        title="工具列表"
        actions={
          <Button onClick={() => void loadTools()} variant="secondary">
            刷新工具
          </Button>
        }
      >
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : tools.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有已注册的系统工具。</div>
        ) : (
          <div className="space-y-4 px-4 py-4">
            {tools.map((tool) => (
              <SurfaceCard
                description={tool.description || "暂无工具说明"}
                key={`${tool.name}-${tool.inputDescription}`}
                title={tool.name}
              >
                <div className="mt-4 space-y-2 text-[13px] leading-6 text-fg-default">
                  <div className="mb-3 flex items-center gap-2 text-[12px] text-fg-muted">
                    <span>范围:</span>
                    <span
                      className={
                        "inline-flex items-center rounded-sm px-1.5 py-0.5 text-[11px] font-medium leading-4 " +
                        (tool.scope === "Agent"
                          ? "text-accent"
                          : tool.scope === "Customer"
                            ? "text-success"
                            : "text-fg-muted")
                      }
                    >
                      {formatAgentToolScope(tool.scope)}
                    </span>
                  </div>
                  <div>
                    <span className="font-semibold">输入参数:</span>
                    {tool.parameters && tool.parameters.length > 0 ? (
                      <div className="mt-2 rounded-sm overflow-hidden text-[13px]">
                        <div className="grid grid-cols-12 gap-2 bg-[rgba(0,0,0,0.04)] px-3 py-2 text-xs font-semibold text-fg-muted">
                          <div className="col-span-3">名称</div>
                          <div className="col-span-2">类型</div>
                          <div className="col-span-2">必填</div>
                          <div className="col-span-5">说明</div>
                        </div>
                        {tool.parameters.map((p) => (
                          <div
                            key={p.name}
                            className="grid grid-cols-12 gap-2 px-3 py-2 odd:bg-[rgba(0,0,0,0.02)]"
                          >
                            <div className="col-span-3 font-medium">{p.name}</div>
                            <div className="col-span-2 text-fg-muted">{p.typeName}</div>
                            <div className="col-span-2">
                              {p.isRequired ? (
                                <span className="text-danger">必填</span>
                              ) : (
                                <span className="text-success">可选</span>
                              )}
                            </div>
                            <div className="col-span-5 text-fg-default">{p.description || "-"}</div>
                          </div>
                        ))}
                      </div>
                    ) : (
                      <span>{tool.inputDescription || "无"}</span>
                    )}
                  </div>
                </div>
              </SurfaceCard>
            ))}
          </div>
        )}
      </SectionCard>
    </div>
  );
}
