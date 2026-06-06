import { useCallback, useEffect, useState } from "react";
import { useNavigate, useOutletContext } from "react-router-dom";

import { Button, PageHeader, Skeleton, StatusBadge, SkeletonCard, SkeletonListRows, SkeletonMetricGrid } from "@aiservice/ui";

import { applicationStatusTone, formatApplicationStatus, getApplicationConfig, getApplicationMembers, type ApplicationConfigDto, type ApplicationMemberDto, type PagedResultDto } from "../../features/applications/api";
import { getAppConversationStats, getAppKnowledgeStats, getAppSkillStats, type AppConversationStatsDto, type AppKnowledgeStatsDto, type AppSkillStatsDto } from "../../features/statistics/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { MetricGrid, SectionCard, SurfaceCard } from "../shared/PageBlocks";

type AppOverviewData = {
  config: ApplicationConfigDto | null;
  memberResult: PagedResultDto<ApplicationMemberDto>;
  conversationStats: AppConversationStatsDto;
  knowledgeStats: AppKnowledgeStatsDto;
  skillStats: AppSkillStatsDto;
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

function formatMemberStatus(status: number): string {
  return status === 1 ? "已启用" : "已停用";
}

function memberStatusTone(status: number): "success" | "warning" {
  return status === 1 ? "success" : "warning";
}

export function ApplicationOverviewPage() {
  const navigate = useNavigate();
  const { application } = useOutletContext<ApplicationRouteContext>();
  const applicationBasePath = `/app/${application.id}`;

  const [data, setData] = useState<AppOverviewData | null>(null);
  const [loading, setLoading] = useState(true);

  const loadOverview = useCallback(async () => {
    setLoading(true);

    try {
      const [config, memberResult, conversationStats, knowledgeStats, skillStats] = await Promise.all([
        getApplicationConfig(application.id),
        getApplicationMembers(application.id, 1, 5),
        getAppConversationStats(application.appId),
        getAppKnowledgeStats(application.appId),
        getAppSkillStats(application.appId),
      ]);

      setData({ config, memberResult, conversationStats, knowledgeStats, skillStats });
    } catch (err) {
      console.error("Failed to load app overview data:", err);
    } finally {
      setLoading(false);
    }
  }, [application.id, application.appId]);

  useEffect(() => {
    void loadOverview();
  }, [loadOverview]);

  const overviewMetrics = data
    ? [
        { label: "会话窗口期", value: data.config ? `${data.config.sessionWindowHours}h` : "-", hint: "用于 AI 上下文裁剪" },
        { label: "应用成员", value: String(data.memberResult.totalCount), hint: `最近加入 ${data.memberResult.items[0]?.memberAccount ?? ""}` },
        { label: "知识分类", value: String(data.knowledgeStats.totalCategories), hint: `共 ${data.knowledgeStats.totalEntries} 条知识条目` },
        { label: "今日对话", value: String(data.conversationStats.todayConversationCount), hint: `${data.conversationStats.activeSessionCount} 个活跃会话，队列 ${data.conversationStats.queueLength}` },
      ]
    : [];

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 概况`}
        description="集中查看当前应用的运行状态、基础信息和常用管理入口。"
        actions={
          <>
            <Button onClick={() => void loadOverview()} variant="secondary">
              刷新概况
            </Button>
            <Button onClick={() => navigate(`${applicationBasePath}/config/basic`)} variant="secondary">
              进入应用配置
            </Button>
            <Button onClick={() => navigate(`${applicationBasePath}/conversations`)} variant="primary">
              查看服务对话
            </Button>
          </>
        }
      />
      {loading ? (
        <div className="space-y-6">
          <SkeletonMetricGrid cards={4} />
          <section className="grid gap-6 xl:grid-cols-[minmax(0,1.2fr)_minmax(0,0.8fr)]">
            <div className="rounded-sm border border-border-default p-4">
              <Skeleton className="h-5 w-1/4" />
              <Skeleton className="mt-1 h-3 w-2/3" />
              <div className="mt-4 space-y-3">
                <Skeleton className="h-4 w-1/3" />
                <Skeleton className="h-4 w-1/2" />
                <Skeleton className="h-4 w-2/3" />
                <Skeleton className="h-4 w-2/5" />
                <Skeleton className="h-4 w-1/3" />
              </div>
              <div className="mt-4 flex gap-2">
                <Skeleton className="h-9 w-28" />
                <Skeleton className="h-9 w-20" />
                <Skeleton className="h-9 w-16" />
              </div>
            </div>
            <div className="rounded-sm border border-border-default p-4">
              <Skeleton className="h-5 w-1/4" />
              <Skeleton className="mt-1 h-3 w-2/3" />
              <div className="mt-4 space-y-3">
                <Skeleton className="h-4 w-full" />
                <Skeleton className="h-4 w-full" />
                <Skeleton className="h-4 w-4/5" />
              </div>
            </div>
          </section>
          <section className="grid gap-6 xl:grid-cols-2">
            <SkeletonCard>
              <SkeletonListRows rows={3} />
            </SkeletonCard>
            <SkeletonCard>
              <div className="space-y-3">
                <div className="flex items-center justify-between border-b border-border-muted px-4 py-3">
                  <Skeleton className="h-4 w-1/3" />
                  <Skeleton className="h-6 w-16" />
                </div>
                <div className="flex items-center justify-between border-b border-border-muted px-4 py-3">
                  <Skeleton className="h-4 w-1/4" />
                  <Skeleton className="h-6 w-20" />
                </div>
              </div>
            </SkeletonCard>
          </section>
        </div>
      ) : (
        <>
          <MetricGrid items={overviewMetrics} />

          <section className="grid gap-6 xl:grid-cols-[minmax(0,1.2fr)_minmax(0,0.8fr)]">
            <SurfaceCard description="概览当前应用的基础属性与常用管理入口。" title="应用摘要">
              <div className="mt-4 space-y-3 text-[13px] text-fg-default">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="font-semibold">运行状态:</span>
                  <StatusBadge tone={applicationStatusTone(application.status)}>
                    {formatApplicationStatus(application.status)}
                  </StatusBadge>
                </div>
                <div><span className="font-semibold">应用编码:</span> {application.appId}</div>
                <div><span className="font-semibold">应用说明:</span> {application.description || "未填写"}</div>
                <div><span className="font-semibold">创建时间:</span> {formatDate(application.createdAt)}</div>
                <div>
                  <span className="font-semibold">技能状态:</span>{" "}
                  {data ? `${data.skillStats.enabledSkills}/${data.skillStats.totalSkills} 已启用` : "-"}
                </div>
              </div>
              <div className="mt-4 flex flex-wrap gap-2">
                <Button onClick={() => navigate(`${applicationBasePath}/config/client-login`)} variant="secondary">
                  客户登录配置
                </Button>
                <Button onClick={() => navigate(`${applicationBasePath}/members`)} variant="secondary">
                  应用成员
                </Button>
                <Button onClick={() => navigate(`${applicationBasePath}/knowledge`)} variant="secondary">
                  知识库
                </Button>
              </div>
            </SurfaceCard>
            <SurfaceCard description="当前应用的主要快捷操作入口。" title="常用入口">
              <div className="mt-4 space-y-3 text-[13px] leading-6 text-fg-default">
                <p>应用配置：维护应用名称、说明和启停状态。</p>
                <p>客户登录配置：维护凭证编号、认证地址与客户端密钥，并查看对接说明。</p>
                <p>服务对话管理：查看实时会话、人工服务接待和 AI 智能分析。</p>
              </div>
            </SurfaceCard>
          </section>

          <section className="grid gap-6 xl:grid-cols-2">
            <SectionCard description="当前应用的成员状态。" title="成员概览">
              {data && data.memberResult.items.length > 0 ? (
                data.memberResult.items.map((member) => (
                  <div className="flex items-center justify-between border-b border-border-muted px-4 py-3 last:border-b-0" key={member.id}>
                    <div>
                      <p className="text-[13px] font-semibold text-fg-default">{member.memberAccount || member.memberEmail.split("@")[0]}</p>
                      <p className="mt-1 text-[12px] text-fg-muted">{member.memberEmail}{member.isOwner ? " · 所有者" : ""}</p>
                    </div>
                    <StatusBadge tone={memberStatusTone(member.status)}>{formatMemberStatus(member.status)}</StatusBadge>
                  </div>
                ))
              ) : (
                <p className="px-4 py-6 text-center text-[12px] text-fg-muted">暂无成员数据</p>
              )}
              {data && data.memberResult.totalCount > data.memberResult.items.length ? (
                <div className="border-t border-border-muted px-4 py-2 text-center">
                  <Button onClick={() => navigate(`${applicationBasePath}/members`)} variant="ghost">
                    查看全部 {data.memberResult.totalCount} 位成员
                  </Button>
                </div>
              ) : null}
            </SectionCard>
            <SectionCard description="当前知识库的分类覆盖情况。" title="知识概览">
              {data ? (
                <>
                  <div className="grid grid-cols-2 gap-4 px-4 py-4">
                    <div className="rounded-sm border border-border-default p-3 text-center">
                      <p className="text-[24px] font-semibold text-fg-default">{data.knowledgeStats.totalCategories}</p>
                      <p className="mt-1 text-[12px] text-fg-muted">知识分类</p>
                    </div>
                    <div className="rounded-sm border border-border-default p-3 text-center">
                      <p className="text-[24px] font-semibold text-fg-default">{data.knowledgeStats.totalEntries}</p>
                      <p className="mt-1 text-[12px] text-fg-muted">知识条目</p>
                    </div>
                  </div>
                  <div className="flex justify-center border-t border-border-muted px-4 py-2">
                    <Button onClick={() => navigate(`${applicationBasePath}/knowledge/list`)} variant="ghost">
                      管理知识库
                    </Button>
                  </div>
                </>
              ) : (
                <p className="px-4 py-6 text-center text-[12px] text-fg-muted">暂无知识数据</p>
              )}
            </SectionCard>
          </section>
        </>
      )}
    </div>
  );
}
