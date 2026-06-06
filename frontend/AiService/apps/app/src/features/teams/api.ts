import { ApiError, authenticatedRequestJson } from "../../lib/http";

type GetCurrentTeamOptions = {
  forceRefresh?: boolean;
};

let currentTeamPromise: Promise<TeamContextDto | null> | null = null;
let currentTeamCache: TeamContextDto | null = null;
let hasCurrentTeamCache = false;
let currentTeamRequestVersion = 0;

export type TeamDto = {
  id: string;
  name: string;
  description: string;
  code: string;
  ownerAccountId: string;
  isOwner: boolean;
};

export type TeamContextDto = {
  ownedTeam: TeamDto | null;
  joinedTeam: TeamDto | null;
};

export type TeamMemberDto = {
  id: string;
  teamId: string;
  memberAccountId: string;
  memberEmail: string;
  status: number;
  joinStatus: number;
  joinTime?: string | null;
};

export type PagedResultDto<T> = {
  totalCount: number;
  items: T[];
};

export type CreateOrUpdateTeamPayload = {
  name: string;
  description: string;
  code: string;
};

export type InviteMemberPayload = {
  memberEmail: string;
};

function setCurrentTeamCache<T extends TeamContextDto | null>(
  value: T,
  requestVersion = currentTeamRequestVersion,
) {
  if (requestVersion !== currentTeamRequestVersion) {
    return value;
  }

  currentTeamCache = value;
  hasCurrentTeamCache = true;
  return value;
}

export function invalidateCurrentTeamCache() {
  currentTeamRequestVersion += 1;
  currentTeamPromise = null;
  currentTeamCache = null;
  hasCurrentTeamCache = false;
}

export async function createOrUpdateTeam(payload: CreateOrUpdateTeamPayload) {
  const result = await authenticatedRequestJson<TeamContextDto>("/teams-service/api/teams", {
    method: "POST",
    body: JSON.stringify(payload),
  });

  return setCurrentTeamCache(result);
}

export async function getCurrentTeam(options: GetCurrentTeamOptions = {}) {
  if (options.forceRefresh) {
    invalidateCurrentTeamCache();
  }

  if (hasCurrentTeamCache) {
    return currentTeamCache;
  }

  if (currentTeamPromise) {
    return currentTeamPromise;
  }

  const requestVersion = currentTeamRequestVersion + 1;
  currentTeamRequestVersion = requestVersion;

  currentTeamPromise = authenticatedRequestJson<TeamContextDto>("/teams-service/api/teams/current")
    .then((result) => setCurrentTeamCache(result, requestVersion))
    .catch((error) => {
      if (error instanceof ApiError && error.status === 404) {
        return setCurrentTeamCache(null, requestVersion);
      }

      if (requestVersion === currentTeamRequestVersion) {
        hasCurrentTeamCache = false;
      }

      throw error;
    })
    .finally(() => {
      if (requestVersion === currentTeamRequestVersion) {
        currentTeamPromise = null;
      }
    });

  return currentTeamPromise;
}

export function resolvePrimaryTeam(teamContext: TeamContextDto | null) {
  return teamContext?.ownedTeam ?? teamContext?.joinedTeam ?? null;
}

export async function inviteTeamMember(payload: InviteMemberPayload) {
  return authenticatedRequestJson<void>("/teams-service/api/teams/invite", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function applyToJoinTeam(teamCode: string) {
  return authenticatedRequestJson<void>(`/teams-service/api/teams/apply/${encodeURIComponent(teamCode)}`, {
    method: "POST",
  });
}

export async function getJoinedMembers(page = 1, pageSize = 20) {
  return authenticatedRequestJson<TeamMemberDto[]>(
    `/teams-service/api/teams/members?page=${page}&pageSize=${pageSize}`,
  );
}

export async function lookupJoinedTeamMembers(page = 1, pageSize = 10, keyword = "") {
  const params = new URLSearchParams({
    page: String(page),
    pageSize: String(pageSize),
  });

  if (keyword.trim()) {
    params.set("keyword", keyword.trim());
  }

  return authenticatedRequestJson<PagedResultDto<TeamMemberDto>>(
    `/teams-service/api/teams/members/lookup?${params.toString()}`,
  );
}

export async function lookupAllJoinedTeamMembers(keyword = "") {
  const pageSize = 100;
  let page = 1;
  let totalCount = 0;
  const items: TeamMemberDto[] = [];

  do {
    const result = await lookupJoinedTeamMembers(page, pageSize, keyword);
    totalCount = result.totalCount;
    items.push(...result.items);
    page += 1;
  } while (items.length < totalCount);

  return items;
}

export async function getInvitingMembers(page = 1, pageSize = 20) {
  return authenticatedRequestJson<TeamMemberDto[]>(
    `/teams-service/api/teams/inviting?page=${page}&pageSize=${pageSize}`,
  );
}

export async function getApplyingMembers(page = 1, pageSize = 20) {
  return authenticatedRequestJson<TeamMemberDto[]>(
    `/teams-service/api/teams/applying?page=${page}&pageSize=${pageSize}`,
  );
}

export async function getMyInvitations() {
  return authenticatedRequestJson<TeamMemberDto[]>("/teams-service/api/teams/my-invitations");
}

export async function getMyApplications() {
  return authenticatedRequestJson<TeamMemberDto[]>("/teams-service/api/teams/my-applications");
}

export async function approveApplication(memberId: string) {
  return authenticatedRequestJson<void>(`/teams-service/api/teams/approve/${memberId}`, {
    method: "POST",
  });
}

export async function acceptInvitation(teamId: string) {
  const result = await authenticatedRequestJson<void>(`/teams-service/api/teams/accept/${teamId}`, {
    method: "POST",
  });

  invalidateCurrentTeamCache();
  return result;
}

export async function removeMember(memberId: string) {
  return authenticatedRequestJson<void>(`/teams-service/api/teams/members/${memberId}`, {
    method: "DELETE",
  });
}

export async function removeInvitation(memberId: string) {
  return authenticatedRequestJson<void>(`/teams-service/api/teams/invitations/${memberId}`, {
    method: "DELETE",
  });
}

export async function leaveTeam() {
  const result = await authenticatedRequestJson<void>("/teams-service/api/teams/leave", {
    method: "POST",
  });

  invalidateCurrentTeamCache();
  return result;
}

export function formatMemberStatus(status: number) {
  return status === 1 ? "已启用" : "停用中";
}

export function formatJoinStatus(joinStatus: number) {
  if (joinStatus === 1) {
    return "邀请中";
  }

  if (joinStatus === 2) {
    return "申请中";
  }

  if (joinStatus === 3) {
    return "已加入";
  }

  return "未知";
}

export function joinStatusTone(joinStatus: number): "warning" | "success" | "info" {
  if (joinStatus === 3) {
    return "success";
  }

  if (joinStatus === 2) {
    return "info";
  }

  return "warning";
}
