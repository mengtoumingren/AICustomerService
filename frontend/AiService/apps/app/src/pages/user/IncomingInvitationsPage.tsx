import { useEffect, useState } from "react";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import { resolveErrorMessage } from "../../lib/error-message";
import {
  acceptInvitation,
  formatJoinStatus,
  formatMemberStatus,
  getMyInvitations,
  joinStatusTone,
  type TeamMemberDto,
} from "../../features/teams/api";
import { ListRow, SectionCard } from "../shared/PageBlocks";

function teamLabel(teamId: string) {
  return `团队 ${teamId.slice(0, 8)}`;
}

export function IncomingInvitationsPage() {
  const [invitations, setInvitations] = useState<TeamMemberDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  async function loadData() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getMyInvitations();
      setInvitations(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "邀请数据加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadData();
  }, []);

  async function handleAccept(teamId: string) {
    setErrorMessage(null);
    try {
      await acceptInvitation(teamId);
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "接受邀请失败，请稍后重试。"));
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title="邀请我的团队"
        description="集中处理别人邀请我加入的团队，支持查看状态与后续接受。"
        actions={<Button onClick={() => void loadData()} variant="secondary">刷新邀请</Button>}
      />

      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}

      <SectionCard description="成员侧收到的邀请来自 /teams-service/api/teams/my-invitations。当前接口未返回团队名，先按 teamId 展示。" title="收到的团队邀请">
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : invitations.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有收到团队邀请。</div>
        ) : (
          invitations.map((invite) => (
            <ListRow
              action={<Button onClick={() => void handleAccept(invite.teamId)} variant="primary">接受邀请</Button>}
              detail={formatJoinStatus(invite.joinStatus)}
              key={invite.id}
              meta={`成员邮箱 ${invite.memberEmail} · ${formatMemberStatus(invite.status)}`}
              title={teamLabel(invite.teamId)}
              tone={joinStatusTone(invite.joinStatus)}
            />
          ))
        )}
      </SectionCard>
    </div>
  );
}
