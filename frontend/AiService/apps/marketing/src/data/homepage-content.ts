import type { DocContentBlock } from "./docs-types";

export interface FeatureItem {
  icon: string;
  title: string;
  description: string;
}

export interface ScenarioItem {
  icon: string;
  title: string;
  description: string;
}

export const features: FeatureItem[] = [
  {
    icon: "\u{1F916}",
    title: "智能问答",
    description:
      "基于大语言模型的智能问答系统，准确理解用户意图，结合知识库提供精准、自然的回复。",
  },
  {
    icon: "\u{1F4DA}",
    title: "知识库管理",
    description:
      "灵活的知识库管理系统，支持文档上传、自动分段、向量化存储和语义检索，持续积累业务知识。",
  },
  {
    icon: "\u{1F310}",
    title: "多渠道接入",
    description:
      "支持 Web 端、移动端等多种渠道接入，统一管理所有客户会话，实现全渠道服务协同。",
  },
  {
    icon: "\u{1F4CA}",
    title: "数据统计分析",
    description:
      "全面的数据统计和分析功能，实时掌握服务质量和运营状况，为决策提供数据支撑。",
  },
  {
    icon: "\u{1F9F0}",
    title: "可扩展架构",
    description:
      "支持自定义消息类型、技能和工具，插件化架构设计，灵活扩展平台能力，满足个性化需求。",
  },
  {
    icon: "\u{1F512}",
    title: "安全可靠",
    description:
      "企业级安全保障，数据加密传输和存储，完善的权限管理体系和审计日志，确保数据安全。",
  },
];

export interface CaseStudyScreenshot {
  url: string;
  description: string;
}

export interface CaseStudyItem {
  id: string;
  title: string;
  scene: string;
  goal: string;
  extensions: string[];
  highlights: string[];
  screenshots: CaseStudyScreenshot[];
  content: DocContentBlock[];
}

export const caseStudies: CaseStudyItem[] = [
  {
    id: "after-sales-ticket",
    title: "售后工单自动处理",
    scene: "客户在电商平台提交退换货申请，客服系统需要自动识别诉求、查询订单、生成售后工单并跟踪处理进度。",
    goal: "无需人工介入，自动完成售后工单全流程处理，5 分钟内响应客户。",
    extensions: ["知识库", "工具", "技能"],
    highlights: [
      "知识库检索退换货政策与流程",
      "工具调用订单查询、工单创建 API",
      "技能编排自动分类与升级策略",
    ],
    screenshots: [
      { url: "/images/cases/after-sales-ticket/shot-01.png", description: "识别用户可能需要创建售后工单的消息，自动回复引导" },
      { url: "/images/cases/after-sales-ticket/shot-02.png", description: "引导用户补全工单信息（如订单号、问题描述等）" },
      { url: "/images/cases/after-sales-ticket/shot-03.png", description: "自动创建售后工单并通知客户处理进度" },
      { url: "/images/cases/after-sales-ticket/shot-04.png", description: "客服在后台查看工单处理进度" },
    ],
    content: [
      { type: "paragraph", content: "售后工单处理是电商客服最核心的场景之一，客户从提交申请到问题解决，涉及退换货政策匹配、订单信息查询、工单创建与跟踪等多个环节。传统模式需要客服人员逐一操作多个后台系统，耗时且易出错。" },
      {
        type: "heading", content: "处理流程", level: 2,
      },
      { type: "paragraph", content: "通过知识库、工具和技能的组合编排，系统可在 5 分钟内自动完成全流程处理：" },
      {
        type: "list", items: [
          "客户发送售后请求，系统通过 **技能** 自动识别诉求类型（退货/换货/退款）",
          "**知识库** 匹配最新的退换货政策和流程说明",
          "**工具** 调用订单查询 API 获取订单状态和商品信息",
          "**工具** 创建售后工单并写入企业工单系统",
          "系统自动回复客户，告知工单编号和预计处理时间",
        ],
      },
      {
        type: "heading", content: "异常升级策略", level: 2,
      },
      { type: "paragraph", content: "对于无法自动处理的复杂场景（如超出保修期、金额超限等），技能编排支持自动升级至人工客服，并将完整上下文一并移交，确保无缝衔接。" },
      {
        type: "note", content: "升级时自动附带：客户会话记录、已执行的操作步骤、订单信息快照，人工客服无需重复询问。", variant: "tip",
      },
    ],
  },
  {
    id: "rich-card-render",
    title: "商品卡片与工单表单渲染",
    scene: "客户询问商品详情或提交售后申请，系统需要以富交互卡片形式展示商品信息，或嵌入可填写的工单表单。",
    goal: "通过前端消息渲染插件呈现丰富的交互式消息，提升客户自助服务体验。",
    extensions: ["消息插件", "工具"],
    highlights: [
      "消息插件将商品数据渲染为图文卡片，支持点击跳转",
      "工具查询订单状态后将结果以可视化时间线展示",
      "工单创建表单嵌入聊天消息，客户可直接填写提交",
    ],
    screenshots: [
      { url: "/images/cases/rich-card-render/shot-01.png", description: "商品信息图文卡片展示价格、规格与评价" },
      { url: "/images/cases/rich-card-render/shot-02.png", description: "订单进度时间线可视化展示物流状态" },
      { url: "/images/cases/rich-card-render/shot-03.png", description: "嵌入式工单表单，客户可直接在聊天中填写提交" },
    ],
    content: [
      { type: "paragraph", content: "传统的客服消息以纯文本为主，信息密度低、交互体验差。平台支持自定义消息渲染插件，可以将 LLM 返回的结构化数据渲染为丰富的交互式卡片，实现数据的个性化显示。" },
      { type: "paragraph", content: "开发者只需按照约定编写插件（IIFE 格式 JS 文件），注册到平台后，前端会自动匹配并渲染对应类型的消息。典型的应用包括图文商品卡片、订单进度时间线、嵌入式工单表单等。" },
    ],
  },
  {
    id: "agent-assistant",
    title: "客服工作台智能助手",
    scene: "客服在处理客户会话时，需要借助 AI 分析客户诉求、组织回复或提炼关键信息，传统模式下只能凭经验判断，缺乏智能辅助手段。",
    goal: "通过工作台右侧「智能助手」面板，客服可选择对话内容发送给 AI 分析，助手回复可一键发送给客户，提升服务效率。",
    extensions: ["消息插件"],
    highlights: [
      "选择会话中的消息，发送给助手进行上下文分析",
      "助手回复支持 Markdown 渲染，结果可一键「发送给客户」",
      "引用消息插件（QuoteMessagePlugin）保留原文上下文",
    ],
    screenshots: [
      { url: "/images/cases/agent-assistant/shot-01.png", description: "客服工作台双栏布局：左侧会话列表，右侧智能助手面板" },
    ],
    content: [
      { type: "paragraph", content: "客服工作台采用双栏布局：左侧为「客服工作台」展示与客户的实时会话，右侧为「智能助手」面板。客服无需切换系统，即可在工作台中调用 AI 能力分析对话上下文。" },
      {
        type: "heading", content: "交互流程", level: 2,
      },
      { type: "paragraph", content: "智能助手的完整使用流程如下：" },
      {
        type: "list", ordered: true, items: [
          "客服在左侧会话中勾选需要分析的消息（支持多选），或在输入框中输入分析指令",
          "点击「选择对话内容发送」进入消息选择模式，勾选完成后点击「发送给助手」提交",
          "系统调用 AI 分析接口，结合会话上下文生成分析结果",
          "助手以 Markdown 格式返回分析内容，并标注所使用的 AI 模型（如 DeepSeek / deepseek-chat）",
          "客服可点击回复中的「发送给客户」按钮，将结果一键插入到回复输入框，快速回复客户",
        ],
      },
      {
        type: "heading", content: "消息引用机制", level: 2,
      },
      { type: "paragraph", content: "当客服勾选对话消息发送给助手时，引用消息插件（QuoteMessagePlugin）将选中的消息原文渲染在助手对话框中，保留完整的上下文信息，确保 AI 分析有据可依。" },
      {
        type: "note", content: "助手面板同时支持实时状态展示：分析中、待分析、发送失败等状态均有明确标识，并显示 AI 服务提供商和模型信息。", variant: "info",
      },
      {
        type: "heading", content: "典型使用场景", level: 2,
      },
      { type: "paragraph", content: "智能助手在工作台中最常见的用途包括：" },
      {
        type: "list", items: [
          "**分析客户诉求**：将客户的投诉或咨询消息发送给助手，快速获取问题定性分析",
          "**组织回复**：向助手描述需要回复的内容要点，让 AI 生成完整的回复草稿",
          "**提炼关键信息**：对于较长的对话历史，让助手提炼关键结论和待办事项",
        ],
      },
    ],
  },
  {
    id: "portal-embed",
    title: "门户网站客服嵌入",
    scene: "企业官网需要快速接入在线智能客服，访客点击「在线联系」即可与 AI 客服对话，无需注册或安装任何软件。",
    goal: "一行 HTML 代码即可为任意网站嵌入智能客服悬浮框，访客零门槛发起对话，提升网站转化率和客户满意度。",
    extensions: ["门户嵌入"],
    highlights: [
      "独立 JS 脚本，无任何第三方依赖，仅 ~20KB",
      "支持 data 属性和全局对象两种配置方式，appId 可灵活切换",
      "自动生成匿名访客身份，存入 localStorage 保持会话连续",
      "响应式布局：移动端全屏、桌面端 680×600 悬浮窗",
      "完整的加载动画、错误重试、键盘快捷键（Esc 关闭）",
      "访客身份可自定义传入，对接企业已有用户系统",
    ],
    screenshots: [
      { url: "/images/cases/home-service/shot-01.png", description: "网页右下角悬浮「在线咨询」按钮" },
      { url: "/images/cases/home-service/shot-02.png", description: "点击后弹出 iframe 客服对话框，展示客户登录入口" },
    ],
    content: [
      { type: "paragraph", content: "仅需在网站首页引入一段 `<script>` 标签，即可拥有一个完整的智能客服悬浮框。脚本会自动在页面右下角生成「在线咨询」按钮，点击后弹出客服对话框，访客完成登录即可开始对话。" },
      {
        type: "heading", content: "方式一：data 属性配置（推荐）", level: 2,
      },
      { type: "paragraph", content: "在网站的 `<head>` 或 `</body>` 前加入以下代码，将 `data-app-id` 替换为你的应用编码：" },
      {
        type: "code", language: "html", content:
`<script
  src="https://your-domain.com/aiservice-chat.js"
  data-app-id="app_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
  data-api-base-url="https://aiservice.pandorabox.top/portal-api"
  data-title="在线咨询"
  data-position="right">
</script>`,
      },
      {
        type: "heading", content: "方式二：全局对象配置", level: 2,
      },
      { type: "paragraph", content: "在 script 标签之前设置 `window.AIServiceChat` 全局对象，适合需要动态传入参数的场景：" },
      {
        type: "code", language: "html", content:
`<script>
  window.AIServiceChat = {
    appId:      "app_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
    apiBaseUrl: "https://your-portal-api.com",
    title:      "在线咨询",
    position:   "right",
  };
</script>
<script src="https://your-domain.com/aiservice-chat.js"></script>`,
      },
      { type: "paragraph", content: "如果希望传入真实访客身份，可以在 `AIServiceChat` 中设置 `user` 字段：`user: { account: 'user-001', name: '张三' }`。不传则脚本自动生成匿名身份。" },
      {
        type: "heading", content: "参数说明", level: 2,
      },
      {
        type: "list", items: [
          "**appId**（必填）— 应用编码，格式如 `app_a1042c6d0deb476abe891a914d1f38e2`",
          "**apiBaseUrl**（必填）— Portal API 地址，`{apiBaseUrl}` 默认为 `https://aiservice.pandorabox.top/portal-api`，脚本会调用 `{apiBaseUrl}/api/launch` 获取客服入口",
          "**title**（可选，默认 `在线咨询`）— 悬浮按钮上显示的文字",
          "**position**（可选，默认 `right`）— 按钮在页面中的位置，可选 `left` 或 `right`",
          "**user**（可选）— 自定义访客身份 `{ account: string, name: string }`，不传则自动生成匿名访客",
        ],
      },
      {
        type: "heading", content: "访客身份说明", level: 2,
      },
      { type: "paragraph", content: "脚本会自动创建一个匿名访客身份并存储在浏览器的 localStorage 中，同一设备上始终保持该身份，避免重复创建。如果希望对接企业自己的用户系统，设置 `user` 字段即可覆盖自动生成的身份。脚本的访客身份管理优先使用外部传入的 user，其次读取 localStorage 中的持久化身份，最后兜底生成新身份。" },
      {
        type: "heading", content: "CORS 跨域说明", level: 2,
      },
      { type: "paragraph", content: "当门户 API 与嵌入网站不同源时，无需手动配置 CORS 策略。在应用管理的「客户登录配置」中，找到「嵌入白名单」设置项，将嵌入网站域名添加到白名单即可。脚本使用 `XMLHttpRequest` 发出 `POST /api/launch` 请求，服务端会自动校验请求源是否在白名单内，决定是否允许跨域访问。" },
      {
        type: "note", content: "对于需要为已登录用户提供服务的场景，推荐自行实现对接服务，将业务系统的用户认证与客服会话打通。具体可参考「对接说明」中的服务端集成示例。", variant: "tip",
      },
      {
        type: "heading", content: "工作原理", level: 2,
      },
      { type: "paragraph", content: "完整的工作流程如下：" },
      {
        type: "list", ordered: true, items: [
          "访客点击右下角「在线咨询」按钮，脚本打开对话框并显示「正在连接客服」加载动画",
          "脚本生成/获取访客身份，向 `{apiBaseUrl}/api/launch` 发送 POST 请求，携带 `appId`、访客 `account` 和 `userName`",
          "服务端（LaunchController）根据 appId 查找应用配置，生成临时认证票据存入缓存，构造签名并返回重定向 URL",
          "脚本将 iframe 的 src 设置为返回的 `redirectUrl`，iframe 加载客户端登录页面",
          "客户端登录页面自动完成认证，跳转到聊天页面，访客即可开始与客服对话",
        ],
      },
      { type: "paragraph", content: "整个过程只需一次 API 调用和一次页面重定向，访客无感知即可进入客服对话。" },
      {
        type: "heading", content: "应用配置", level: 2,
      },
      { type: "paragraph", content: "在应用管理的「客户登录配置」中，需要配置以下两个地址以确保认证流程正常运转：" },
      {
        type: "list", items: [
          "**认证地址** — `https://portal-aiservice.pandorabox.top/auth/mock`，用于服务端验证客户身份并换取 `customerId` 和 `customerName`",
          "**客户端登录地址** — `https://app-aiservice.pandorabox.top/client`，即前端应用部署地址 + `/client`，用于构建客户登录入口的重定向地址",
        ],
      },
      { type: "paragraph", content: "认证地址对应应用配置中的 authUrl 字段，客户端登录地址对应 clientPageBaseUrl 字段。保存配置后，嵌入脚本即可通过 Launch API 获取正确的重定向地址，引导访客完成登录后进入聊天页面。" },
      {
        type: "heading", content: "文件下载", level: 2,
      },
      {
        type: "download",
        url: "/aiservice-chat.js",
        label: "下载 aiservice-chat.js",
        description: "独立 JS 脚本，无外部依赖，下载后上传到你的服务器或 CDN，在网站首页引入即可使用。",
      },
    ],
  },
];

export const scenarios: ScenarioItem[] = [
  {
    icon: "\u{1F3E0}",
    title: "企业门户",
    description: "为企业官网嵌入智能在线客服，访客一键「联系我们」即可获得即时响应，不错过每一个潜在商机。",
  },
  {
    icon: "\u{1F393}",
    title: "教育门户",
    description: "为在线教育平台提供课程咨询、报名引导和助学支持，7x24 小时在线接待，提升学员转化率。",
  },
  {
    icon: "\u{1F3EC}",
    title: "商品门户",
    description: "为商品展示和电商网站嵌入智能导购与售后咨询，帮助客户快速了解产品、完成购买。",
  },
];
