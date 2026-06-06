import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, SkeletonListRows } from "@aiservice/ui";

import {
  buildConversationWorkspacePath,
  conversationSessionStatusTone,
  formatConversationSessionStatus,
  getActiveAgentSessions,
  type ConversationSessionDto,
} from "../../features/conversation/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow } from "../shared/PageBlocks";

function formatDateTime(value?: string | null) {
  if (!value) {
    return "暂无";
  }

  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function ConversationActiveSessionsPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [sessions, setSessions] = useState<ConversationSessionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  async function loadSessions() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getActiveAgentSessions(application.appId);
      setSessions(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "接待中客户列表加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadSessions();
  }, [application.appId]);

  function openWorkspace(session: ConversationSessionDto) {
    const workspacePath = buildConversationWorkspacePath(application.id, session.id, session.customerId, application.appId);
    window.open(workspacePath, "客服工作台", "width=1200,height=800,location=no,noopener,noreferrer");
  }

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between gap-3 px-4 pt-4">
        <div className="text-[12px] leading-5 text-fg-muted">
          当前仅展示属于你的接待中会话，打开后进入独立客服工作台继续处理。
        </div>
        <Button onClick={() => void loadSessions()} variant="secondary">
          刷新列表
        </Button>
      </div>
      {errorMessage ? (
        <div className="mx-4 rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      {loading ? (
        <SkeletonListRows rows={5} />
      ) : sessions.length === 0 ? (
        <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有接待中的客户会话。</div>
      ) : (
        sessions.map((session) => (
          <ListRow
            action={
              <Button onClick={() => openWorkspace(session)} variant="primary">
                打开工作台
              </Button>
            }
            detail={formatConversationSessionStatus(session.status)}
            key={session.id}
            meta={`${session.agentUserId ? `客服 ${session.agentUserId} · ` : ""}最近会话 ${formatDateTime(session.lastConversationAtUtc)} · 最近服务 ${formatDateTime(session.lastServedAtUtc)}`}
            title={`客户 ${session.customerId}`}
            tone={conversationSessionStatusTone(session.status)}
          />
        ))
      )}
    </div>
  );
}