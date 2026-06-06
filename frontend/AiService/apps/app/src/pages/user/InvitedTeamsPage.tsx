import { useEffect, useState } from "react";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import { resolveErrorMessage } from "../../lib/error-message";
import {
  formatJoinStatus,
  formatMemberStatus,
  getInvitingMembers,
  getMyApplications,
  joinStatusTone,
  removeInvitation,
  type TeamMemberDto,
} from "../../features/teams/api";
import { ListRow, SectionCard } from "../shared/PageBlocks";

function teamLabel(teamId: string) {
  return `团队 ${teamId.slice(0, 8)}`;
}

export function InvitedTeamsPage() {
  const [invitingMembers, setInvitingMembers] = useState<TeamMemberDto[]>([]);
  const [myApplications, setMyApplications] = useState<TeamMemberDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  async function loadData() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const [inviting, applications] = await Promise.all([
        getInvitingMembers(),
        getMyApplications(),
      ]);
      setInvitingMembers(inviting);
      setMyApplications(applications);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "邀请数据加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadData();
  }, []);

  async function handleCancelInvitation(memberId: string) {
    setErrorMessage(null);
    try {
      await removeInvitation(memberId);
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "撤销邀请失败，请稍后重试。"));
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title="邀请中的团队"
        description="查看当前账号发起的团队邀请，以及我主动申请过的团队。"
        actions={<Button onClick={() => void loadData()} variant="secondary">刷新列表</Button>}
      />

      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}

      <SectionCard description="owner 侧邀请中的成员来自 /teams-service/api/teams/inviting。" title="我发出的团队邀请">
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : invitingMembers.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有待接受的团队邀请。</div>
        ) : (
          invitingMembers.map((invite) => (
            <ListRow
              action={<Button onClick={() => void handleCancelInvitation(invite.id)} variant="ghost">撤销邀请</Button>}
              detail={formatJoinStatus(invite.joinStatus)}
              key={invite.id}
              meta={`${invite.memberEmail} · ${formatMemberStatus(invite.status)}`}
              title={teamLabel(invite.teamId)}
              tone={joinStatusTone(invite.joinStatus)}
            />
          ))
        )}
      </SectionCard>

      <SectionCard description="成员侧主动申请加入其它团队的记录来自 /teams-service/api/teams/my-applications。" title="我申请过的团队">
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : myApplications.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有主动申请过的团队。</div>
        ) : (
          myApplications.map((invite) => (
            <ListRow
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
