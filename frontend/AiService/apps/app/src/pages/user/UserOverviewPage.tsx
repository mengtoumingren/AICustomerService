import { useCallback, useEffect, useState } from "react";
import { Button, PageHeader, SkeletonMetricGrid, StatusBadge } from "@aiservice/ui";

import type { TeamMemberOverviewDto, TeamSummaryStatsDto, ApplicationSummaryStatsDto } from "../../features/statistics/api";
import { getTeamStatisticsSummary, getTeamMembersOverview, getApplicationStatisticsSummary, formatMemberJoinStatus, joinStatusTone, memberRoleLabel } from "../../features/statistics/api";
import { ListRow, MetricGrid, SectionCard } from "../shared/PageBlocks";

type OverviewData = {
  teamSummary: TeamSummaryStatsDto;
  teamMembers: TeamMemberOverviewDto[];
  applicationSummary: ApplicationSummaryStatsDto;
};

function AdminOverview({ data, teamMembers, totalApplications }: { data: OverviewData; teamMembers: TeamMemberOverviewDto[]; totalApplications: number }) {
  const { teamSummary, applicationSummary } = data;

  const metrics = [
    { label: "团队成员", value: String(teamSummary.totalMembers), hint: "当前团队规模" },
    { label: "待处理邀请", value: String(teamSummary.pendingInvitations), hint: "等待响应的邀请" },
    { label: "我的应用", value: String(totalApplications), hint: `已创建 ${applicationSummary.ownedCount} 个，参与 ${applicationSummary.joinedCount} 个` },
    { label: "待处理申请", value: String(teamSummary.pendingApplications), hint: "等待审核的入团申请" },
  ] as const;

  return (
    <>
      <div className="mb-2 flex items-center gap-2">
        <StatusBadge tone="info">管理员面板</StatusBadge>
        <span className="text-[12px] text-fg-muted">团队管理、成员审批与应用总览</span>
      </div>
      <MetricGrid items={metrics} />
      <section className="grid gap-6 xl:grid-cols-[minmax(0,1.3fr)_minmax(340px,0.9fr)]">
        <SectionCard description="团队成员状态概览。" title="团队成员">
          {teamMembers.length === 0 ? (
            <p className="px-4 py-6 text-center text-[12px] text-fg-muted">暂无团队成员</p>
          ) : (
            teamMembers.map((member) => (
              <ListRow
                detail={formatMemberJoinStatus(member.joinStatus)}
                key={member.id}
                meta={`${memberRoleLabel(member.isOwner)} · ${member.memberEmail}`}
                title={member.memberEmail.split("@")[0]}
                tone={joinStatusTone(member.joinStatus)}
              />
            ))
          )}
        </SectionCard>
        <SectionCard description="待处理事项概览。" title="待处理事项">
          {teamSummary.pendingInvitations === 0 && teamSummary.pendingApplications === 0 ? (
            <p className="px-4 py-6 text-center text-[12px] text-fg-muted">暂无待处理事项</p>
          ) : (
            <>
              {teamSummary.pendingInvitations > 0 ? (
                <ListRow
                  detail="待处理"
                  key="pending-invitations"
                  meta={`${teamSummary.pendingInvitations} 条待处理的成员邀请`}
                  title="邀请待响应"
                  tone="warning"
                />
              ) : null}
              {teamSummary.pendingApplications > 0 ? (
                <ListRow
                  detail="待审核"
                  key="pending-applications"
                  meta={`${teamSummary.pendingApplications} 条待审核的入团申请`}
                  title="申请待审核"
                  tone="info"
                />
              ) : null}
            </>
          )}
        </SectionCard>
      </section>
    </>
  );
}

function AgentOverview({ data, teamMembers, totalApplications }: { data: OverviewData; teamMembers: TeamMemberOverviewDto[]; totalApplications: number }) {
  const { teamSummary, applicationSummary } = data;

  const metrics = [
    { label: "团队成员", value: String(teamSummary.totalMembers), hint: "当前团队规模" },
    { label: "我的应用", value: String(totalApplications), hint: `已创建 ${applicationSummary.ownedCount} 个，参与 ${applicationSummary.joinedCount} 个` },
  ] as const;

  const joinedMembers = teamMembers.filter((m) => m.joinStatus === 3);

  return (
    <>
      <div className="mb-2 flex items-center gap-2">
        <StatusBadge tone="neutral">客服面板</StatusBadge>
        <span className="text-[12px] text-fg-muted">团队成员协作与个人工作台</span>
      </div>
      <MetricGrid items={metrics} />
      <section className="grid gap-6 xl:grid-cols-[minmax(0,1.3fr)_minmax(340px,0.9fr)]">
        <SectionCard description="已加入团队的同仁。" title="团队成员">
          {joinedMembers.length === 0 ? (
            <p className="px-4 py-6 text-center text-[12px] text-fg-muted">暂无团队成员</p>
          ) : (
            joinedMembers.map((member) => (
              <ListRow
                detail={formatMemberJoinStatus(member.joinStatus)}
                key={member.id}
                meta={`${memberRoleLabel(member.isOwner)} · ${member.memberEmail}`}
                title={member.memberEmail.split("@")[0]}
                tone="success"
              />
            ))
          )}
        </SectionCard>
        <SectionCard description="与你相关的待办事项。" title="待处理事项">
          {teamSummary.pendingInvitations === 0 && teamSummary.pendingApplications === 0 ? (
            <p className="px-4 py-6 text-center text-[12px] text-fg-muted">暂无待处理事项</p>
          ) : (
            <>
              {teamSummary.pendingInvitations > 0 ? (
                <ListRow
                  detail="待响应"
                  key="pending-invitations"
                  meta={`${teamSummary.pendingInvitations} 条待处理的团队邀请`}
                  title="邀请待响应"
                  tone="warning"
                />
              ) : null}
              {teamSummary.pendingApplications > 0 ? (
                <ListRow
                  detail="待审核"
                  key="pending-applications"
                  meta={`${teamSummary.pendingApplications} 条待审核的入团申请`}
                  title="申请待审核"
                  tone="info"
                />
              ) : null}
            </>
          )}
        </SectionCard>
      </section>
    </>
  );
}

export function UserOverviewPage() {
  const [data, setData] = useState<OverviewData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadOverview = useCallback(async () => {
    setLoading(true);
    setError(null);

    try {
      const [teamSummary, teamMembers, applicationSummary] = await Promise.all([
        getTeamStatisticsSummary(),
        getTeamMembersOverview(),
        getApplicationStatisticsSummary(),
      ]);

      setData({ teamSummary, teamMembers, applicationSummary });
    } catch (err) {
      console.error("Failed to load overview data:", err);
      setError("加载概况数据失败，请稍后重试。");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadOverview();
  }, [loadOverview]);

  const refreshActions = (
    <Button onClick={() => void loadOverview()} variant="secondary">
      刷新概况
    </Button>
  );

  if (loading) {
    return (
      <div className="space-y-6">
        <PageHeader
          actions={refreshActions}
          title="用户主页"
          description="聚合查看团队、应用与服务对话的运行状态。"
        />
        <SkeletonMetricGrid cards={4} />
      </div>
    );
  }

  if (error || !data) {
    return (
      <div className="space-y-6">
        <PageHeader
          actions={refreshActions}
          title="用户主页"
          description="聚合查看团队、应用与服务对话的运行状态。"
        />
        <div className="flex flex-col items-center gap-3 py-12">
          <p className="text-fg-muted">{error ?? "暂无数据"}</p>
          <button
            className="rounded-md bg-accent-default px-4 py-2 text-sm font-medium text-white hover:bg-accent-emphasis"
            onClick={loadOverview}
          >
            重新加载
          </button>
        </div>
      </div>
    );
  }

  const { teamSummary, teamMembers, applicationSummary } = data;
  const totalApplications = applicationSummary.ownedCount + applicationSummary.joinedCount;

  return (
    <div className="space-y-6">
      <PageHeader
        actions={refreshActions}
        title="用户主页"
        description="聚合查看团队、应用与服务对话的运行状态。"
      />
      {teamSummary.isTeamOwner ? (
        <AdminOverview data={data} teamMembers={teamMembers} totalApplications={totalApplications} />
      ) : (
        <AgentOverview data={data} teamMembers={teamMembers} totalApplications={totalApplications} />
      )}
    </div>
  );
}
