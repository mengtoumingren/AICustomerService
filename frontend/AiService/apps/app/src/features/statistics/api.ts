import { authenticatedRequestJson } from "../../lib/http";

export type TeamSummaryStatsDto = {
  totalMembers: number;
  pendingInvitations: number;
  pendingApplications: number;
  isTeamOwner: boolean;
};

export type TeamMemberOverviewDto = {
  id: string;
  memberAccountId: string;
  memberEmail: string;
  status: number;
  joinStatus: number;
  isOwner: boolean;
};

export type ApplicationSummaryStatsDto = {
  ownedCount: number;
  joinedCount: number;
};

export type UserOverviewDto = {
  teamSummary: TeamSummaryStatsDto;
  teamMembers: TeamMemberOverviewDto[];
  applicationSummary: ApplicationSummaryStatsDto;
};

export async function getTeamStatisticsSummary() {
  return authenticatedRequestJson<TeamSummaryStatsDto>(
    "/teams-service/api/TeamsStatistics/summary",
  );
}

export async function getTeamMembersOverview() {
  return authenticatedRequestJson<TeamMemberOverviewDto[]>(
    "/teams-service/api/TeamsStatistics/members",
  );
}

export async function getApplicationStatisticsSummary() {
  return authenticatedRequestJson<ApplicationSummaryStatsDto>(
    "/applications-service/api/ApplicationsStatistics/summary",
  );
}

export async function getUserOverviewData() {
  const [teamSummary, teamMembers, applicationSummary] = await Promise.all([
    getTeamStatisticsSummary(),
    getTeamMembersOverview(),
    getApplicationStatisticsSummary(),
  ]);

  return { teamSummary, teamMembers, applicationSummary } satisfies UserOverviewDto;
}

export function formatMemberJoinStatus(joinStatus: number): string {
  if (joinStatus === 1) return "邀请中";
  if (joinStatus === 2) return "申请中";
  if (joinStatus === 3) return "已加入";
  return "未知";
}

export function joinStatusTone(joinStatus: number): "warning" | "success" | "info" {
  if (joinStatus === 3) return "success";
  if (joinStatus === 2) return "info";
  return "warning";
}

export function memberRoleLabel(isOwner: boolean): string {
  return isOwner ? "所有者" : "成员";
}

// ── Per-Application Statistics ─────────────────────────

export type AppConversationStatsDto = {
  activeSessionCount: number;
  todayConversationCount: number;
  queueLength: number;
};

export type AppKnowledgeStatsDto = {
  totalEntries: number;
  totalCategories: number;
};

export type AppSkillStatsDto = {
  totalSkills: number;
  enabledSkills: number;
};

export type AppOverviewDto = {
  conversationStats: AppConversationStatsDto;
  knowledgeStats: AppKnowledgeStatsDto;
  skillStats: AppSkillStatsDto;
  memberTotalCount: number;
};

export async function getAppConversationStats(appId: string) {
  return authenticatedRequestJson<AppConversationStatsDto>(
    `/conversation-service/api/ConversationsStatistics/app-summary/${encodeURIComponent(appId)}`,
  );
}

export async function getAppKnowledgeStats(appId: string) {
  return authenticatedRequestJson<AppKnowledgeStatsDto>(
    `/knowledgebase-service/api/KnowledgeBaseStatistics/app-summary/${encodeURIComponent(appId)}`,
  );
}

export async function getAppSkillStats(appId: string) {
  return authenticatedRequestJson<AppSkillStatsDto>(
    `/agents-service/api/AgentsStatistics/skill-summary/${encodeURIComponent(appId)}`,
  );
}
