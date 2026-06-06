import { type FormEvent, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import { useAuth } from "../../auth/AuthProvider";
import { resolveErrorMessage } from "../../lib/error-message";
import {
  formatJoinStatus,
  formatMemberStatus,
  getCurrentTeam,
  getJoinedMembers,
  inviteTeamMember,
  joinStatusTone,
  leaveTeam,
  removeMember,
  type TeamDto,
  type TeamMemberDto,
} from "../../features/teams/api";
import { clearTeamProfile } from "../../features/teams/setup";
import { ListRow, SectionCard, SurfaceCard } from "../shared/PageBlocks";

function formatDate(value?: string | null) {
  if (!value) {
    return "尚未加入";
  }

  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function MyTeamPage() {
  const auth = useAuth();
  const navigate = useNavigate();
  const [currentTeam, setCurrentTeam] = useState<TeamDto | null>(null);
  const [members, setMembers] = useState<TeamMemberDto[]>([]);
  const [inviteEmail, setInviteEmail] = useState("");
  const [inviting, setInviting] = useState(false);
  const [leaving, setLeaving] = useState(false);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  function isCurrentUser(member: TeamMemberDto) {
    if (!auth.user) {
      return false;
    }

    return member.memberAccountId === auth.user.id || member.memberEmail === auth.user.email;
  }

  async function loadData(options?: { forceRefresh?: boolean }) {
    setLoading(true);
    setErrorMessage(null);

    try {
      const teamContext = await getCurrentTeam({ forceRefresh: options?.forceRefresh });
      const team = teamContext?.ownedTeam ?? teamContext?.joinedTeam ?? null;
      setCurrentTeam(team);

      if (!team) {
        setMembers([]);
        return;
      }

      if (!team.isOwner) {
        setMembers([]);
        return;
      }

      const joined = await getJoinedMembers();
      setMembers(joined);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "团队数据加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadData();
  }, []);

  async function handleInvite(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setInviting(true);
    setErrorMessage(null);

    try {
      await inviteTeamMember({ memberEmail: inviteEmail });
      setInviteEmail("");
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "邀请成员失败，请稍后重试。"));
    } finally {
      setInviting(false);
    }
  }

  async function handleRemoveMember(memberId: string) {
    setErrorMessage(null);
    try {
      await removeMember(memberId);
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "移除成员失败，请稍后重试。"));
    }
  }

  async function handleLeaveTeam() {
    setLeaving(true);
    setErrorMessage(null);

    try {
      await leaveTeam();
      clearTeamProfile();
      navigate("/user/team/info", { replace: true });
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "退出团队失败，请稍后重试。"));
    } finally {
      setLeaving(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title="我的团队"
        description={currentTeam?.isOwner ? "主账号在用户页面处理团队层面的成员关系、启停状态和审批。" : "查看当前加入团队的概要信息，并在需要时退出团队。"}
        actions={
          currentTeam?.isOwner ? (
            <>
              <Button onClick={() => void loadData({ forceRefresh: true })} variant="secondary">刷新数据</Button>
              <Button form="invite-member-form" type="submit" variant="primary">邀请成员</Button>
            </>
          ) : (
            <Button onClick={() => void loadData({ forceRefresh: true })} variant="secondary">刷新数据</Button>
          )
        }
      />

      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}

      {currentTeam?.isOwner ? (
        <SectionCard description="输入成员邮箱发送邀请。" title="邀请成员">
          <form className="space-y-4 px-4 py-4" id="invite-member-form" onSubmit={handleInvite}>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="invite-email">
                成员邮箱
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="invite-email"
                onChange={(event) => setInviteEmail(event.target.value)}
                placeholder="请输入成员邮箱"
                required
                type="email"
                value={inviteEmail}
              />
            </div>
            <Button disabled={inviting} type="submit" variant="primary">
              {inviting ? "发送邀请中..." : "发送团队邀请"}
            </Button>
          </form>
        </SectionCard>
      ) : null}

      {!loading && currentTeam && !currentTeam.isOwner ? (
        <>
          <SurfaceCard description="当前账号加入的是其它人拥有的团队，因此这里只展示概要信息，不提供成员管理能力。" title="团队概要">
            <div className="mt-4 space-y-3 text-[13px] text-fg-default">
              <div><span className="font-semibold">团队名称:</span> {currentTeam.name}</div>
              <div><span className="font-semibold">团队编号:</span> {currentTeam.code}</div>
              <div><span className="font-semibold">我的角色:</span> 团队成员</div>
              <div><span className="font-semibold">团队说明:</span> {currentTeam.description || "未填写"}</div>
            </div>
          </SurfaceCard>

          <SectionCard description="退出后将失去该团队的成员身份。" title="退出团队">
            <div className="px-4 py-4">
              <Button disabled={leaving} onClick={() => void handleLeaveTeam()} variant="ghost">
                {leaving ? "退出中..." : "退出团队"}
              </Button>
            </div>
          </SectionCard>
        </>
      ) : null}

      {currentTeam?.isOwner ? (
        <SectionCard description="当前团队的成员列表。" title="团队成员">
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : members.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有已加入的团队成员。</div>
        ) : (
          members.map((member) => (
            <ListRow
              action={
                isCurrentUser(member) ? null : <Button onClick={() => void handleRemoveMember(member.id)} variant="ghost">移除</Button>
              }
              detail={formatJoinStatus(member.joinStatus)}
              key={member.id}
              meta={`${member.memberEmail} · ${formatMemberStatus(member.status)} · 加入时间 ${formatDate(member.joinTime)}`}
              title={member.memberEmail}
              tone={joinStatusTone(member.joinStatus)}
            />
          ))
        )}
        </SectionCard>
      ) : null}
    </div>
  );
}
