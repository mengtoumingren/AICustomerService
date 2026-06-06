import { useEffect, useState } from "react";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import {
  acceptInvitation,
  approveApplication,
  formatJoinStatus,
  formatMemberStatus,
  getApplyingMembers,
  getCurrentTeam,
  getInvitingMembers,
  getMyApplications,
  getMyInvitations,
  joinStatusTone,
  removeInvitation,
  type TeamMemberDto,
} from "../../features/teams/api";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow, SectionCard } from "../shared/PageBlocks";

function teamLabel(teamId: string) {
  return `团队 ${teamId.slice(0, 8)}`;
}

export function TeamRequestsPage() {
  const [isOwner, setIsOwner] = useState(false);
  const [applyingMembers, setApplyingMembers] = useState<TeamMemberDto[]>([]);
  const [invitingMembers, setInvitingMembers] = useState<TeamMemberDto[]>([]);
  const [myApplications, setMyApplications] = useState<TeamMemberDto[]>([]);
  const [invitations, setInvitations] = useState<TeamMemberDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  async function loadData(options?: { forceRefresh?: boolean }) {
    setLoading(true);
    setErrorMessage(null);

    try {
      const currentTeam = await getCurrentTeam({ forceRefresh: options?.forceRefresh });
      const owner = Boolean(currentTeam?.ownedTeam?.isOwner);
      setIsOwner(owner);

      const [incoming, applications, applying, inviting] = await Promise.all([
        getMyInvitations(),
        getMyApplications(),
        owner ? getApplyingMembers() : Promise.resolve([]),
        owner ? getInvitingMembers() : Promise.resolve([]),
      ]);

      setInvitations(incoming);
      setMyApplications(applications);
      setApplyingMembers(applying);
      setInvitingMembers(inviting);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "申请与邀请数据加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadData();
  }, []);

  async function handleApprove(memberId: string) {
    setErrorMessage(null);

    try {
      await approveApplication(memberId);
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "通过申请失败，请稍后重试。"));
    }
  }

  async function handleCancelInvitation(memberId: string) {
    setErrorMessage(null);

    try {
      await removeInvitation(memberId);
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "撤销邀请失败，请稍后重试。"));
    }
  }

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
        title="申请与邀请"
        description="把待审批申请、发出的邀请、收到的邀请和我的申请集中到同一个页面处理。"
        actions={<Button onClick={() => void loadData({ forceRefresh: true })} variant="secondary">刷新列表</Button>}
      />

      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}

      {isOwner ? (
        <SectionCard description="待审批的成员申请，可直接通过申请。" title="申请中的成员">
          {loading ? (
            <SkeletonListRows rows={5} />
          ) : applyingMembers.length === 0 ? (
            <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有待审批申请。</div>
          ) : (
            applyingMembers.map((member) => (
              <ListRow
                action={<Button onClick={() => void handleApprove(member.id)} variant="primary">通过申请</Button>}
                detail={formatJoinStatus(member.joinStatus)}
                key={member.id}
                meta={`${member.memberEmail} · ${formatMemberStatus(member.status)}`}
                title={member.memberEmail}
                tone={joinStatusTone(member.joinStatus)}
              />
            ))
          )}
        </SectionCard>
      ) : null}

      {isOwner ? (
        <SectionCard description="已发出的成员邀请列表。" title="邀请中的团队">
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
      ) : null}

      <SectionCard description="收到的团队邀请列表。" title="邀请我的团队">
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

      <SectionCard description="主动申请加入其它团队的记录。" title="我申请过的团队">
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