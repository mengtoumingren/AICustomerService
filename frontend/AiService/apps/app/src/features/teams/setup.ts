import type { TeamContextDto, TeamDto } from "./api";

export type SavedTeamProfile = {
  code: string;
  description: string;
  isOwner: boolean;
  name: string;
};

const storageKey = "aiservice.team.profile";
export const teamProfileChangedEvent = "aiservice:team-profile-changed";

export function loadSavedTeamProfile(): SavedTeamProfile | null {
  if (typeof window === "undefined") {
    return null;
  }

  const rawValue = window.localStorage.getItem(storageKey);
  if (!rawValue) {
    return null;
  }

  try {
    const parsed = JSON.parse(rawValue) as Partial<SavedTeamProfile>;
    if (
      typeof parsed.name !== "string"
      || typeof parsed.code !== "string"
      || typeof parsed.description !== "string"
      || typeof parsed.isOwner !== "boolean"
    ) {
      window.localStorage.removeItem(storageKey);
      return null;
    }

    return {
      code: parsed.code,
      description: parsed.description,
      isOwner: parsed.isOwner,
      name: parsed.name,
    };
  } catch {
    window.localStorage.removeItem(storageKey);
    return null;
  }
}

export function hasSavedTeamProfile() {
  const profile = loadSavedTeamProfile();
  return Boolean(profile?.name.trim() && profile?.code.trim());
}

export function saveTeamProfile(profile: SavedTeamProfile) {
  if (typeof window === "undefined") {
    return;
  }

  window.localStorage.setItem(storageKey, JSON.stringify(profile));
  window.dispatchEvent(new Event(teamProfileChangedEvent));
}

export function toSavedTeamProfile(team: TeamDto | null): SavedTeamProfile | null {
  if (!team) {
    return null;
  }

  return {
    code: team.code,
    description: team.description,
    isOwner: team.isOwner,
    name: team.name,
  };
}

export function toSavedTeamProfileFromContext(teamContext: TeamContextDto | null) {
  return toSavedTeamProfile(teamContext?.ownedTeam ?? teamContext?.joinedTeam ?? null);
}

export function clearTeamProfile() {
  if (typeof window === "undefined") {
    return;
  }

  window.localStorage.removeItem(storageKey);
  window.dispatchEvent(new Event(teamProfileChangedEvent));
}
