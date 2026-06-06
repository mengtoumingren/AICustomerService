import { P } from "../permissions/permissions";
import type { NavGroup } from "../permissions/types";

/**
 * Application-level navigation tree.
 *
 * Each item declares its `permission` (required to see it) and optionally
 * `parentMatch` (show parent when any child item is visible).
 *
 * Filtered at runtime via `filterNavTree()` — no role-based branching needed.
 */
export function buildApplicationNavTree(
  applicationBasePath: string,
  conversationsBasePath: string,
  isRouteActive: (path: string) => boolean,
  navigate: (path: string) => void,
): NavGroup[] {
  const nav = (path: string) => () => navigate(path);

  return [
    {
      title: "应用主页",
      items: [
        {
          id: "app-overview",
          label: "概况",
          description: "查看应用状态、关键指标与常用入口",
          path: `${applicationBasePath}/overview`,
          permission: P.overview,
          active: isRouteActive(`${applicationBasePath}/overview`),
          onSelect: nav(`${applicationBasePath}/overview`),
        },
        {
          id: "app-settings",
          label: "应用管理",
          description: "应用配置、成员管理、审计日志与客户登录设置",
          path: `${applicationBasePath}/config/basic`,
          permission: P.config,
          parentMatch: true,
          active: isRouteActive(`${applicationBasePath}/config`) || isRouteActive(`${applicationBasePath}/members`) || isRouteActive(`${applicationBasePath}/audit-logs`),
          onSelect: nav(`${applicationBasePath}/config/basic`),
          children: [
            {
              id: "app-config-basic",
              label: "应用配置",
              permission: P.configBasic,
              active: isRouteActive(`${applicationBasePath}/config/basic`),
              onSelect: nav(`${applicationBasePath}/config/basic`),
            },
            {
              id: "app-config-client-login",
              label: "客户登录配置",
              permission: P.configClientLogin,
              active: isRouteActive(`${applicationBasePath}/config/client-login`),
              onSelect: nav(`${applicationBasePath}/config/client-login`),
            },
            {
              id: "app-members",
              label: "应用成员",
              permission: P.members,
              active: isRouteActive(`${applicationBasePath}/members`),
              onSelect: nav(`${applicationBasePath}/members`),
            },
            {
              id: "app-audit-logs",
              label: "审计日志",
              permission: P.auditLogs,
              active: isRouteActive(`${applicationBasePath}/audit-logs`),
              onSelect: nav(`${applicationBasePath}/audit-logs`),
            },
          ],
        },
      ],
    },
    {
      title: "应用能力",
      items: [
        {
          id: "app-knowledge",
          label: "知识库",
          description: "分类、导入、索引和检索覆盖面",
          path: `${applicationBasePath}/knowledge/list`,
          permission: P.knowledge,
          parentMatch: true,
          active: isRouteActive(`${applicationBasePath}/knowledge`),
          onSelect: nav(`${applicationBasePath}/knowledge/list`),
          children: [
            {
              id: "app-knowledge-catalog",
              label: "目录管理",
              permission: P.knowledgeCatalog,
              active: isRouteActive(`${applicationBasePath}/knowledge/catalog`),
              onSelect: nav(`${applicationBasePath}/knowledge/catalog`),
            },
            {
              id: "app-knowledge-list",
              label: "知识列表",
              permission: P.knowledgeList,
              active: isRouteActive(`${applicationBasePath}/knowledge/list`),
              onSelect: nav(`${applicationBasePath}/knowledge/list`),
            },
            {
              id: "app-knowledge-search",
              label: "知识检索",
              permission: P.knowledgeSearch,
              active: isRouteActive(`${applicationBasePath}/knowledge/search`),
              onSelect: nav(`${applicationBasePath}/knowledge/search`),
            },
          ],
        },
        {
          id: "app-agent",
          label: "智能体配置",
          description: "系统工具、技能编排与应用内测试",
          path: `${applicationBasePath}/agent/tools`,
          permission: P.agent,
          parentMatch: true,
          active: isRouteActive(`${applicationBasePath}/agent`),
          onSelect: nav(`${applicationBasePath}/agent/tools`),
          children: [
            {
              id: "app-agent-tools",
              label: "工具管理",
              permission: P.agentTools,
              active: isRouteActive(`${applicationBasePath}/agent/tools`),
              onSelect: nav(`${applicationBasePath}/agent/tools`),
            },
            {
              id: "app-agent-tool-variables",
              label: "工具变量",
              permission: P.agentToolVars,
              active: isRouteActive(`${applicationBasePath}/agent/tool-variables`),
              onSelect: nav(`${applicationBasePath}/agent/tool-variables`),
            },
            {
              id: "app-agent-skills",
              label: "技能管理",
              permission: P.agentSkills,
              active: isRouteActive(`${applicationBasePath}/agent/skills`),
              onSelect: nav(`${applicationBasePath}/agent/skills`),
            },
            {
              id: "app-agent-test",
              label: "智能体测试",
              permission: P.agentTest,
              active: isRouteActive(`${applicationBasePath}/agent/test`),
              onSelect: nav(`${applicationBasePath}/agent/test`),
            },
            {
              id: "app-agent-model-providers",
              label: "模型提供商管理",
              permission: P.agentModelProviders,
              active: isRouteActive(`${applicationBasePath}/agent/model-providers`),
              onSelect: nav(`${applicationBasePath}/agent/model-providers`),
            },
          ],
        },
      ],
    },
    {
      title: "客户服务",
      items: [
        {
          id: "app-service-settings",
          label: "服务配置",
          description: "管理服务状态和标签",
          path: `${applicationBasePath}/service-settings`,
          permission: P.serviceSettings,
          active: isRouteActive(`${applicationBasePath}/service-settings`),
          onSelect: nav(`${applicationBasePath}/service-settings`),
        },
        {
          id: "app-tickets",
          label: "工单服务",
          description: "工单列表、处理和管理员",
          path: `${applicationBasePath}/tickets/list`,
          permission: P.tickets,
          parentMatch: true,
          active: isRouteActive(`${applicationBasePath}/tickets`),
          onSelect: nav(`${applicationBasePath}/tickets/list`),
          children: [
            {
              id: "app-tickets-list",
              label: "工单列表",
              permission: P.ticketsList,
              active: isRouteActive(`${applicationBasePath}/tickets/list`),
              onSelect: nav(`${applicationBasePath}/tickets/list`),
            },
            {
              id: "app-tickets-my",
              label: "我的工单",
              permission: P.ticketsMy,
              active: isRouteActive(`${applicationBasePath}/tickets/my`),
              onSelect: nav(`${applicationBasePath}/tickets/my`),
            },
            {
              id: "app-tickets-search",
              label: "工单查询",
              permission: P.ticketsSearch,
              active: isRouteActive(`${applicationBasePath}/tickets/search`),
              onSelect: nav(`${applicationBasePath}/tickets/search`),
            },
          ],
        },
        {
          id: "app-conversations",
          label: "在线服务",
          description: "会话流转、人工接入和 AI 副驾驶",
          path: `${conversationsBasePath}/queue`,
          permission: P.conversations,
          parentMatch: true,
          active: isRouteActive(conversationsBasePath),
          onSelect: nav(`${conversationsBasePath}/queue`),
          children: [

            {
              id: "app-conversations-message-plugins",
              label: "消息插件管理",
              permission: P.conversationsPlugins,
              active: isRouteActive(`${conversationsBasePath}/message-plugins`),
              onSelect: nav(`${conversationsBasePath}/message-plugins`),
            },
            {
              id: "app-conversations-pii",
              label: "PII 检测配置",
              permission: P.configPii,
              active: isRouteActive(`${conversationsBasePath}/pii`),
              onSelect: nav(`${conversationsBasePath}/pii`),
            },
            {
              id: "app-conversations-sessions",
              label: "会话列表",
              permission: P.conversationsSessions,
              active: isRouteActive(`${conversationsBasePath}/sessions`),
              onSelect: nav(`${conversationsBasePath}/sessions`),
            },
            {
              id: "app-conversations-pending-dispatch",
              label: "客户服务队列",
              permission: P.conversationsPendingDispatch,
              active: isRouteActive(`${conversationsBasePath}/pending-dispatch`),
              onSelect: nav(`${conversationsBasePath}/pending-dispatch`),
            },
            {
              id: "app-conversations-queue",
              label: "待接待客户",
              permission: P.conversationsQueue,
              active: isRouteActive(`${conversationsBasePath}/queue`),
              onSelect: nav(`${conversationsBasePath}/queue`),
            },
            {
              id: "app-conversations-active",
              label: "接待中客户",
              permission: P.conversationsActive,
              active: isRouteActive(`${conversationsBasePath}/active`),
              onSelect: nav(`${conversationsBasePath}/active`),
            },
            {
              id: "app-conversations-records",
              label: "服务记录",
              permission: P.conversationsRecords,
              active: isRouteActive(`${conversationsBasePath}/records`),
              onSelect: nav(`${conversationsBasePath}/records`),
            },
          ],
        },
      ],
    },
  ];
}
