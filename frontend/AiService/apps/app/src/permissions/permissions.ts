export const P = {
  // 应用管理
  overview: "overview:view",
  config: "config:view",
  configBasic: "config:basic",
  configClientLogin: "config:client-login",

  configPii: "config:pii",
  members: "members:view",
  auditLogs: "audit-logs:view",
  serviceSettings: "service-settings:view",

  // 工单
  tickets: "tickets:view",
  ticketsList: "tickets:list",
  ticketsMy: "tickets:my",
  ticketsSearch: "tickets:search",

  // 知识库
  knowledge: "knowledge:view",
  knowledgeCatalog: "knowledge:catalog",
  knowledgeList: "knowledge:list",
  knowledgeSearch: "knowledge:search",

  // 智能体
  agent: "agent:view",
  agentTools: "agent:tools",
  agentToolVars: "agent:tool-variables",
  agentSkills: "agent:skills",
  agentTest: "agent:test",
  agentModelProviders: "agent:model-providers",

  // 客户服务
  conversations: "conversations:view",
  conversationsSessions: "conversations:sessions",
  conversationsQueue: "conversations:queue",
  conversationsPendingDispatch: "conversations:pending-dispatch",
  conversationsActive: "conversations:active",
  conversationsRecords: "conversations:records",
  conversationsPlugins: "conversations:message-plugins",
} as const;
