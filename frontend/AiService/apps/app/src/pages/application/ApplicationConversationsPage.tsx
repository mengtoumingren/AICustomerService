import { useEffect, useState } from "react";
import { Outlet, useLocation, useNavigate, useOutletContext } from "react-router-dom";

import { Button, PageHeader, StatusBadge } from "@aiservice/ui";

import {
  getHumanServiceQueue,
  getActiveAgentSessions,
  getAppConversationServiceRecordsPaged,
} from "../../features/conversation/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { usePermissions, P } from "../../permissions/RequirePermission";
import { SectionCard, SurfaceCard } from "../shared/PageBlocks";

export function ApplicationConversationsPage() {
  const location = useLocation();
  const navigate = useNavigate();
  const routeContext = useOutletContext<ApplicationRouteContext>();
  const { application } = routeContext;
  const applicationBasePath = `/app/${application.id}/conversations`;
  const isPluginPage = location.pathname.endsWith("/message-plugins") || location.pathname.endsWith("/pending-dispatch");

  const { has } = usePermissions();

  const [queueCount, setQueueCount] = useState<number | null>(null);
  const [activeCount, setActiveCount] = useState<number | null>(null);
  const [recordCount, setRecordCount] = useState<number | null>(null);

  async function loadStats() {
    try {
      const [queueResult, sessions, recordsResult] = await Promise.all([
        getHumanServiceQueue(application.appId, undefined, 1, 1),
        getActiveAgentSessions(application.appId),
        getAppConversationServiceRecordsPaged(application.appId, 1, 1),
      ]);
      setQueueCount(queueResult.totalCount);
      setActiveCount(sessions.length);
      setRecordCount(recordsResult.totalCount);
    } catch {
      // 加载失败不影响页面使用
    }
  }

  useEffect(() => {
    void loadStats();
  }, [application.appId]);

  const sections = [
    {
      key: "queue",
      title: "待接待客户",
      description: "展示排队中的人工服务请求，支持认领后进入客服工作台。",
      path: `${applicationBasePath}/queue`,
      tone: "warning" as const,
      badge: "待接待",
      permission: P.conversationsQueue,
    },
    {
      key: "active",
      title: "接待中客户",
      description: "查看当前客服正在服务的会话，并从列表直接打开工作台。",
      path: `${applicationBasePath}/active`,
      tone: "info" as const,
      badge: "接待中",
      permission: P.conversationsActive,
    },
    {
      key: "records",
      title: "服务记录",
      description: "查看人工服务的历史记录。",
      path: `${applicationBasePath}/records`,
      tone: "success" as const,
      badge: "服务记录",
      permission: P.conversationsRecords,
    },
  ].filter((s) => has(s.permission));

  return (
    <div className="space-y-6">
      {isPluginPage ? (
        <Outlet context={routeContext} />
      ) : (
        <>
          <PageHeader
            title={`${application.name} · 服务对话管理`}
            description="管理待接待队列、接待中会话和客服服务记录，聊天在独立工作台进行。"
            actions={
              <>
                {has(P.conversationsRecords) ? (
                  <Button onClick={() => navigate(`${applicationBasePath}/records`)} variant="secondary">
                    查看服务记录
                  </Button>
                ) : null}
                {has(P.conversationsQueue) ? (
                  <Button onClick={() => navigate(`${applicationBasePath}/queue`)} variant="primary">
                    进入待接待列表
                  </Button>
                ) : null}
              </>
            }
          />
          <SurfaceCard description="在各列表页进行会话管理，具体处理在独立客服工作台完成。" title="服务管理入口">
            <div className="mt-4 flex justify-end">
              <Button onClick={() => void loadStats()} variant="secondary">刷新</Button>
            </div>
            <div className="mt-3 grid gap-3 lg:grid-cols-3">
              {sections.map((section) => {
                const active = location.pathname === section.path;

                return (
                  <button
                    className={`rounded-sm border p-4 text-left transition-colors ${
                      active
                        ? "border-border-default bg-canvas-subtle"
                        : "border-border-default hover:bg-canvas-subtle"
                    }`}
                    key={section.key}
                    onClick={() => navigate(section.path)}
                    type="button"
                  >
                    <div className="flex items-center justify-between gap-3">
                      <p className="text-[13px] font-semibold text-fg-default">{section.title}</p>
                      <StatusBadge tone={section.tone}>{section.badge}</StatusBadge>
                    </div>
                    <p className="mt-2 text-[12px] leading-5 text-fg-muted">{section.description}</p>
                    {section.key === "queue" && queueCount !== null ? (
                      <p className="mt-3 text-[28px] font-semibold leading-none text-fg-default">{queueCount}</p>
                    ) : section.key === "active" && activeCount !== null ? (
                      <p className="mt-3 text-[28px] font-semibold leading-none text-fg-default">{activeCount}</p>
                    ) : section.key === "records" && recordCount !== null ? (
                      <p className="mt-3 text-[28px] font-semibold leading-none text-fg-default">{recordCount}</p>
                    ) : null}
                  </button>
                );
              })}
            </div>
          </SurfaceCard>
          <SectionCard description="在独立工作台完成客服处理。" title="当前视图">
            <Outlet context={routeContext} />
          </SectionCard>
        </>
      )}
    </div>
  );
}
