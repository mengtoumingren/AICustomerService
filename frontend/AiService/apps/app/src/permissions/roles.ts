import { P } from "./permissions";
import type { Permission, RoleName } from "./types";

export const RolePresets: Record<RoleName, Permission[]> = {
  owner: ["*"],

  admin: [
    P.tickets,
    P.ticketsList,
    P.ticketsMy,
    P.ticketsSearch,
    P.conversations,
    P.conversationsSessions,
    P.conversationsQueue,
    P.conversationsPendingDispatch,
    P.conversationsActive,
    P.conversationsRecords,
  ],

  agent: [
    P.serviceSettings,
    P.tickets,
    P.ticketsMy,
    P.ticketsSearch,
    P.conversations,
    P.conversationsQueue,
    P.conversationsActive,
    P.conversationsRecords,
  ],
};

export function resolveRole(
  isApplicationOwner: boolean,
  isAdmin: boolean,
): RoleName {
  if (isApplicationOwner) return "owner";
  if (isAdmin) return "admin";
  return "agent";
}
