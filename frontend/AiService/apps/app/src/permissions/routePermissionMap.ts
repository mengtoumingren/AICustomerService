import { P } from "./permissions";

/** Maps relative path segments (under /app/:applicationId) to required permission. */
export const routePermissionMap: Record<string, string> = {
  "/overview": P.overview,
  "/config": P.config,
  "/config/basic": P.configBasic,
  "/config/client-login": P.configClientLogin,

  "/config/pii": P.configPii,
  "/members": P.members,
  "/service-settings": P.serviceSettings,
  "/audit-logs": P.auditLogs,
  "/tickets": P.tickets,
  "/tickets/list": P.ticketsList,
  "/tickets/my": P.ticketsMy,
  "/tickets/search": P.ticketsSearch,
  "/knowledge": P.knowledge,
  "/knowledge/catalog": P.knowledgeCatalog,
  "/knowledge/list": P.knowledgeList,
  "/knowledge/search": P.knowledgeSearch,
  "/agent": P.agent,
  "/agent/tools": P.agentTools,
  "/agent/tool-variables": P.agentToolVars,
  "/agent/skills": P.agentSkills,
  "/agent/test": P.agentTest,
  "/agent/model-providers": P.agentModelProviders,
  "/conversations": P.conversations,
  "/conversations/sessions": P.conversationsSessions,
  "/conversations/queue": P.conversationsQueue,
  "/conversations/pending-dispatch": P.conversationsPendingDispatch,
  "/conversations/active": P.conversationsActive,
  "/conversations/records": P.conversationsRecords,
  "/conversations/message-plugins": P.conversationsPlugins,
  "/conversations/pii": P.configPii,
};

/**
 * Extracts the path segment after the application base path and finds
 * the matching permission. Returns undefined if no match found (allow).
 */
export function matchRoutePermission(
  pathname: string,
  applicationBasePath: string,
): string | undefined {
  const relative = pathname.replace(applicationBasePath, "").replace(/\/$/, "") || "/";
  // Exact match first
  if (routePermissionMap[relative]) return routePermissionMap[relative];
  // Fallback: check parent path (e.g., /tickets/list -> /tickets)
  const parts = relative.split("/").filter(Boolean);
  for (let i = parts.length - 1; i >= 1; i--) {
    const parent = "/" + parts.slice(0, i).join("/");
    if (routePermissionMap[parent]) return routePermissionMap[parent];
  }
  return undefined;
}
