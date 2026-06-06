import type { DocSection } from "./docs-types";

export const newsSections: DocSection[] = [
  {
    id: "product",
    label: "产品动态",
    pages: [
      {
        id: "core-features",
        label: "产品核心能力介绍",
        content: {
          title: "产品核心能力介绍",
          description: "了解 AiService 智能客服平台的核心架构与可动态扩展能力",
          blocks: [
            {
              type: "paragraph",
              content: "AiService 是一个基于 AI 大语言模型的新一代智能客服平台，它不仅提供开箱即用的智能问答能力，更核心的价值在于其**可动态扩展的架构设计**——让开发者能够根据业务需求，灵活扩展 AI 助手的消息展示、行为逻辑和工具能力。",
            },
            {
              type: "heading",
              content: "一、架构概览",
              level: 2,
            },
            {
              type: "paragraph",
              content: "平台采用前后端分离架构，前端基于 React 19 + TypeScript 构建，后端基于 .NET 8 + Semantic Kernel 实现 AI 编排。核心设计理念是**一切皆可扩展**——从消息渲染到 AI 行为指令，再到后端工具调用，都提供了标准化的扩展机制。",
            },
            {
              type: "paragraph",
              content: "AI 会话引擎通过 Semantic Kernel 编排大语言模型调用，支持多种模型提供商（如 OpenAI 兼容接口、Ollama 等），可根据业务场景灵活切换。会话上下文管理、技能加载、工具注册都在统一的编排管线中完成。",
            },
            {
              type: "divider",
            },
            {
              type: "heading",
              content: "二、消息插件系统——扩展消息展示形式",
              level: 2,
            },
            {
              type: "paragraph",
              content: "传统的文本消息无法满足复杂业务场景的展示需求。AiService 提供了**消息插件系统**，允许开发者注册自定义的消息渲染器，将 AI 输出的结构化数据渲染为丰富的 HTML 卡片。",
            },
            {
              type: "heading",
              content: "核心机制",
              level: 3,
            },
            {
              type: "paragraph",
              content: "插件采用 IIFE（立即执行函数表达式）格式，通过 `window.__registerPlugin()` 注册到系统中。每个插件声明一个或多个 `messageTypes` 类型标识，当 AI 输出匹配类型的消息时，对应插件的 `render()` 函数被调用，返回 HTML 字符串展示在聊天界面中。",
            },
            {
              type: "code",
              content: `(function () {
  function escapeHtml(str) { /* XSS 转义 */ }
  function escapeAttr(str) { /* 属性转义 */ }
  window.__registerPlugin({
    id: "plugin.custom-card",
    name: "自定义卡片",
    messageTypes: ["custom-card"],
    render: function (message) {
      var data = message.content;
      return '<div>' + escapeHtml(data.title) + '</div>';
    }
  });
})();`,
              language: "javascript",
            },
            {
              type: "note",
              content: 'AI 的提示词中只需要约定好消息类型的 JSON 格式，AI 就能在对话中按需输出结构化数据，前端插件自动渲染。这种「约定式通信」模式让消息展示与 AI 逻辑解耦。',
              variant: "info",
            },
            {
              type: "heading",
              content: "应用场景",
              level: 3,
            },
            {
              type: "list",
              items: [
                "订单卡片：展示订单号、金额、状态、物流信息等结构化订单数据",
                "商品展示：展示商品图片、价格、库存、推荐理由等营销信息",
                "外部链接：以卡片形式展示链接标题、描述和跳转按钮",
                "表单收集：渲染动态表单收集用户信息，提交到指定接口",
                "数据图表：将 AI 分析结果渲染为可视化图表",
              ],
              ordered: false,
            },
            {
              type: "divider",
            },
            {
              type: "heading",
              content: "三、技能系统——扩展 AI 行为指令",
              level: 2,
            },
            {
              type: "paragraph",
              content: "技能（Skill）是提供给 AI 助手的系统提示指令，告诉 AI 如何执行特定任务或遵循特定规则。通过技能系统，你可以**精确控制 AI 的行为方式**，而不需要修改核心代码。",
            },
            {
              type: "heading",
              content: "核心机制",
              level: 3,
            },
            {
              type: "paragraph",
              content: "每个技能包含名称、描述、Markdown 格式的指令内容和作用域配置。技能按作用域分为客服端（Agent）和客户自助端（Customer）。当 AI 处理会话时，系统自动加载匹配当前作用域的所有已启用技能，将其注入到系统提示词中。",
            },
            {
              type: "paragraph",
              content: "技能内容使用标准的 Markdown 格式，包含编号的操作步骤、要点指南和工具引用。开发者可以编写清晰的指令来引导 AI 的行为，例如如何搜索知识库、如何处理退款请求、如何升级到人工服务等。",
            },
            {
              type: "heading",
              content: "应用场景",
              level: 3,
            },
            {
              type: "list",
              items: [
                "知识库搜索技能：指导 AI 何时搜索知识库、如何构建查询、如何处理搜索结果",
                "会话历史检索技能：指导 AI 如何回溯历史消息以提供上下文连贯的回答",
                "转人工服务技能：识别用户转人工意图，确认后调用转接工具",
                "业务规则技能：根据业务规则约束 AI 的回答范围和行为边界",
              ],
              ordered: false,
            },
            {
              type: "note",
              content: "技能系统支持动态启用/停用，你可以随时调整生效的技能组合，而无需重新部署服务。",
              variant: "tip",
            },
            {
              type: "divider",
            },
            {
              type: "heading",
              content: "四、工具系统——扩展后端能力",
              level: 2,
            },
            {
              type: "paragraph",
              content: '工具（Tool）是 AI 可以调用的后端功能单元，相当于 AI 助手的「手」——让它不仅能说，还能做。工具系统采用**标准化的插件注册机制**，让开发者可以轻松将任意后端能力暴露给 AI。',
            },
            {
              type: "heading",
              content: "核心机制",
              level: 3,
            },
            {
              type: "paragraph",
              content: "工具基于 Semantic Kernel 的 Plugin 机制实现，每个工具实现 `IAgentTool` 接口，包含工具名称、描述、输入参数定义和执行逻辑。工具注册到 `AgentToolRegistry` 后，AI 在对话中会自动识别何时调用哪个工具。",
            },
            {
              type: "paragraph",
              content: "工具可以通过**工具变量**获取运行时配置（如 API 密钥、默认参数等），工具变量支持保密字段，敏感信息不会返回到前端展示。",
            },
            {
              type: "heading",
              content: "应用场景",
              level: 3,
            },
            {
              type: "list",
              items: [
                "知识库搜索工具：调用向量数据库检索相关文档内容",
                "会话消息搜索工具：在当前会话中检索历史消息",
                "邮件发送工具：通过配置的 SMTP 服务发送邮件通知",
                "转人工服务工具：将会话转接给人工客服处理",
                "自定义工具：对接任意外部 API（CRM、ERP、工单系统等）",
              ],
              ordered: false,
            },
            {
              type: "divider",
            },
            {
              type: "heading",
              content: "五、模型提供商——灵活切换 AI 引擎",
              level: 2,
            },
            {
              type: "paragraph",
              content: "平台支持**多模型提供商**的动态配置，不需要修改代码即可切换 AI 引擎。无论是 OpenAI 兼容接口还是本地部署的 Ollama，都可以通过管理后台进行配置。每个应用可以独立配置其使用的模型提供商，实现精细化的资源管理。",
            },
            {
              type: "divider",
            },
            {
              type: "heading",
              content: "六、可扩展架构的核心理念",
              level: 2,
            },
            {
              type: "paragraph",
              content: "AiService 的可扩展架构遵循三个核心设计原则：",
            },
            {
              type: "list",
              items: [
                "**约定优于配置**：消息插件通过 type 标识与 AI 输出约定通信；技能通过作用域自动匹配；工具通过描述让 AI 自主决策调用时机",
                "**关注点分离**：消息展示（插件）、行为指令（技能）、后端能力（工具）三者独立开发、独立部署、独立管理",
                "**热插拔**：所有扩展点都支持运行时动态加载——插件注册即用、技能启用即生效、工具注册即可调用，无需重新编译或重启服务",
              ],
              ordered: true,
            },
            {
              type: "paragraph",
              content: "这套架构设计使得 AiService 能够适应从标准客服场景到高度定制化业务系统的各种需求。随着业务的发展，你可以不断添加新的插件、技能和工具来扩展平台能力，而平台的核心始终保持稳定。",
            },
          ],
        },
      },
      {
        id: "recent-updates",
        label: "2026-05-26 功能更新",
        content: {
          title: "2026-05-26 功能更新",
          description: "PII 检测、工单管理、审计日志等功能正式上线",
          blocks: [
            {
              type: "paragraph",
              content: "AiService 持续迭代，近期新增了多项重要功能。以下是对三个核心新增功能的详细介绍。",
            },
            {
              type: "divider",
            },
            {
              type: "heading",
              content: "一、PII 检测——守护客户隐私数据",
              level: 2,
            },
            {
              type: "paragraph",
              content: "AI 客服在对话过程中可能接触到客户的个人敏感信息。新增的 **PII（Personally Identifiable Information）检测**功能帮助企业自动识别和防护敏感数据，确保客户隐私安全。",
            },
            {
              type: "paragraph",
              content: "PII 检测支持自动识别姓名、手机号码、身份证号、邮箱地址、银行卡号和住址等多种敏感信息类型。管理员可以在**应用管理 → 在线服务 → PII 检测配置**页面灵活配置检测规则，并选择**记录告警**、**自动脱敏**或**拦截告警**三种处理方式。配置启用后，系统自动检测会话中的敏感信息，检测结果可在审计日志中查看。",
            },
            {
              type: "divider",
            },
            {
              type: "heading",
              content: "二、工单系统——结构化问题跟踪",
              level: 2,
            },
            {
              type: "paragraph",
              content: "针对需要跨部门协作、长时间跟进的复杂问题，新增的**工单系统**提供了结构化的问题跟踪和处理能力。工单管理模块包含**工单列表**（查看全量工单）、**我的工单**（聚焦个人待办）和**工单查询**（按条件搜索历史工单）三个功能入口。",
            },
            {
              type: "paragraph",
              content: "每条工单支持编号、标题、状态（待处理/处理中/已解决/已关闭）、优先级（紧急/高/中/低）、提交人、处理人和创建时间等字段。客服人员可以在工单详情中查看完整处理记录，并通过**添加回复**功能跟进进度。",
            },
            {
              type: "divider",
            },
            {
              type: "heading",
              content: "三、审计日志——全量操作可追溯",
              level: 2,
            },
            {
              type: "paragraph",
              content: "为了满足合规审计和安全管理需求，新增的**审计日志**功能记录了应用内所有的配置变更和关键操作。管理员可以在**应用管理 → 审计日志**页面查看完整的操作历史。",
            },
            {
              type: "paragraph",
              content: "审计日志包含以下核心信息：",
            },
            {
              type: "list",
              items: [
                "**操作时间**：操作发生的精确时间戳",
                "**操作人**：执行操作的账号信息",
                "**操作类型**：操作名称和分类（如配置修改、成员变更、权限调整等）",
                "**操作详情**：变更前后的具体内容，便于追踪和回滚",
                "**操作结果**：操作是否成功",
              ],
              ordered: false,
            },
            {
              type: "paragraph",
              content: "审计日志支持按操作类型、操作人和时间范围进行筛选查询，帮助管理员快速定位特定操作记录。所有日志数据长期保存，满足合规审计需求。",
            },
            {
              type: "note",
              content: "以上三个功能均为**企业级应用**的核心组件，覆盖了数据安全、流程管理和合规审计三大关键领域。建议所有应用管理员尽快熟悉并配置使用。",
              variant: "tip",
            },
          ],
        },
      },
    ],
  },
];
