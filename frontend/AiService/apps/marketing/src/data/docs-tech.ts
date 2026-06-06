import type { DocSection } from "./docs-types";

export const techDocSections: DocSection[] = [
  {
    id: "custom-messages",
    label: "自定义会话消息",
    pages: [
      {
        id: "overview",
        label: "概述",
        content: {
          title: "自定义会话消息插件概述",
          description:
            "了解消息插件系统的架构设计、核心概念和工作原理。",
          blocks: [
            {
              type: "paragraph",
              content:
                "消息插件系统是 AiService 平台的前端扩展机制，允许开发者注册自定义的消息渲染器，以在聊天界面中展示富媒体内容。插件以独立 JS 文件（IIFE 格式）存在，源码存储在后台数据库，前端在聊天页面初始化时从 API 动态加载执行。通过消息插件，可以在标准文本消息之外展示商品卡片、订单状态卡片、图文混排等丰富内容。",
            },
            { type: "heading", content: "系统架构", level: 2 },
            {
              type: "paragraph",
              content:
                "消息插件采用「源码入库 → 动态加载 → 自注册 → 按类型匹配渲染」的架构。插件源码以 IIFE（立即执行函数）格式存储在「消息插件管理」后台数据库中。前端加载时通过 API 获取源码，创建 Blob URL 动态加载执行，插件通过 window.__registerPlugin() 自注册到插件管理器。渲染时系统根据消息类型自动匹配已注册的插件进行渲染。",
            },
            { type: "heading", content: "核心概念", level: 2 },
            {
              type: "list",
              items: [
                "IIFE 自执行函数：插件必须包装为 (function() { ... })() 格式，不能使用 ES Module",
                "window.__registerPlugin()：插件内部调用此函数完成自注册，传入包含 id、name、messageTypes 和 render 方法的对象",
                "消息类型标识（messageTypes）：每个插件声明一个或多个消息类型字符串（如 order-card、product-card），与 LLM 约定的 type 值一致",
                "render 函数：接收消息数据，返回 HTML 字符串（非 JSX），通过 dangerouslySetInnerHTML 渲染",
                "LLM 提示词（prompt）：插件的 prompt 字段会在每次对话时自动作为 system 消息注入 Agent，指导 LLM 何时返回该类型及 JSON 格式",
              ],
              ordered: false,
            },
            { type: "heading", content: "工作流程", level: 2 },
            {
              type: "paragraph",
              content:
                "LLM 根据插件 prompt 的指导，在需要时返回约定格式的纯 JSON（如 {\"type\":\"order-card\",\"content\":{...}}）。后端将该 JSON 包裹为 {messageType:\"text\", content:\"...\"} 存储。前端解析器识别到 content 中包含插件类型标记时，自动提取并匹配已注册的插件进行渲染。如果插件尚未加载完成，显示「卡片加载中...」占位。",
            },
            {
              type: "note",
              content:
                "插件渲染函数必须是纯函数，返回 HTML 字符串。不依赖 React、Vue 等框架，使用内联样式 + isolation: isolate 隔离样式作用域。所有动态文本必须经过 escapeHtml() 转义以防止 XSS 攻击。",
              variant: "info",
            },
          ],
        },
      },
      {
        id: "guide",
        label: "开发指南",
        content: {
          title: "消息插件开发指南",
          description:
            "学习如何开发一个完整的消息插件，从 JS 文件编写到后台注册和验证。",
          blocks: [
            {
              type: "paragraph",
              content:
                "本指南详细介绍消息插件的完整开发流程。插件是独立的 JS 文件（IIFE 格式），不依赖任何前端框架。",
            },
            { type: "heading", content: "创建插件 JS 文件", level: 2 },
            {
              type: "paragraph",
              content:
                "在任意独立项目中创建插件 JS 文件。插件必须是 IIFE 格式，内部调用 window.__registerPlugin() 完成注册：",
            },
            {
              type: "code",
              content:
                '(function () {\n  window.__registerPlugin({\n    id: "plugin.your-card",\n    name: "卡片插件",\n    messageTypes: ["your-card"],\n\n    render: function (message) {\n      var data = message.content;\n\n      if (!data.title) {\n        return \'<div style="color:#999;padding:8px">数据无效</div>\';\n      }\n\n      return (\n        \'<div style="isolation:isolate">\' +\n          \'<div style="border:1px solid #d0d7de;border-radius:6px;padding:12px">\' +\n            \'<h3 style="margin:0 0 4px;font-size:14px;font-weight:600">\' +\n              escapeHtml(data.title) +\n            "</h3>" +\n            (data.description\n              ? \'<p style="margin:0;font-size:12px;color:#656d76">\' +\n                escapeHtml(data.description) +\n                "</p>"\n              : "") +\n          "</div>" +\n        "</div>"\n      );\n    },\n  });\n\n  function escapeHtml(str) {\n    return String(str)\n      .replace(/&/g, "&amp;")\n      .replace(/</g, "&lt;")\n      .replace(/>/g, "&gt;")\n      .replace(/"/g, "&quot;")\n      .replace(/\'&#39;/g, "&#39;");\n  }\n})();',
              language: "javascript",
            },
            { type: "heading", content: "关键约束", level: 2 },
            {
              type: "paragraph",
              content: "开发消息插件时必须遵守以下约束：",
            },
            {
              type: "list",
              items: [
                "格式必须是 IIFE（自执行函数），不能是 ES Module",
                "内部必须调用 window.__registerPlugin() 完成自注册",
                "render 方法的返回值必须是 HTML 字符串，不能是 JSX",
                "messageTypes 数组中的值必须与 LLM 提示词中约定的 type 值一致",
                "所有动态文本必须经过 escapeHtml() 转义，防止 XSS 攻击",
                "样式使用内联样式，外层容器加 isolation: isolate 隔离样式作用域",
                "交互操作（如打开链接）使用 <a target=\"_blank\"> 实现",
              ],
              ordered: false,
            },
            { type: "heading", content: "编写 LLM 提示词", level: 2 },
            {
              type: "paragraph",
              content:
                "插件的 prompt 字段会在每次对话时自动作为 system 消息注入 Agent 的 History。它告诉 LLM 何时返回该类型消息以及 JSON 格式。例如：",
            },
            {
              type: "code",
              content:
                "当需要展示卡片信息时，返回以下 JSON 格式（直接输出纯 JSON，不要 markdown 代码块）：\n{\"type\":\"your-card\",\"content\":{\"title\":\"...\",\"description\":\"...\"}}",
              language: "text",
            },
            {
              type: "paragraph",
              content:
                "LLM 输出的纯 JSON 会被后端接收，包裹为 {messageType:\"text\", content:\"...\"} 存入数据库。前端解析器自动识别 your-card 类型并匹配对应插件渲染。",
            },
            { type: "heading", content: "通过后台 API 创建插件", level: 2 },
            {
              type: "paragraph",
              content:
                "在「客户服务管理 → 消息插件管理」页面点击「新建插件」，填写以下字段：",
            },
            {
              type: "list",
              items: [
                "插件名称：如「外部链接插件」、「商品卡片插件」",
                "描述（可选）：插件用途说明",
                "消息类型：多个类型用逗号分隔，如 external-link, order-card，必须与 LLM 约定的 type 值一致",
                "LLM 提示词（可选）：注入 Agent 的 system 消息，指导 LLM 何时返回该类型消息",
                "插件源码：IIFE 格式的 JS 源码，通过 window.__registerPlugin() 自注册",
                "启用状态：创建后可立即启用或稍后手动启用",
              ],
              ordered: false,
            },
            {
              type: "paragraph",
              content:
                "创建后，修改配置需要刷新页面才会生效。也可以在浏览器控制台直接调用 window.__registerPlugin() 进行快速测试。",
            },
            { type: "heading", content: "内置插件参考", level: 2 },
            {
              type: "paragraph",
              content:
                "平台提供了两个内置插件作为开发参考：",
            },
            {
              type: "list",
              items: [
                "引用消息插件（plugin.quote-message）：消息类型为 quote-message，展示输入文本和可展开的引用预览（截断 120 字）。内容结构：{ input?: string, quotes?: [{ role, content }] }",
                "外部链接插件（ExternalLinkPlugin）：已迁移为动态加载格式，通过 IIFE + window.__registerPlugin() 加载。内容结构：{ title, url, description?, thumbnail? }",
              ],
              ordered: false,
            },
            {
              type: "note",
              content:
                "开发阶段可以在浏览器控制台直接模拟注册进行测试：window.__registerPlugin({ id: \"plugin.test\", name: \"测试\", messageTypes: [\"test-card\"], render: function(msg) { return \"<div>Hello</div>\"; } })。验证通过后再通过后台 API 正式创建。",
              variant: "tip",
            },
          ],
        },
      },
      {
        id: "scenarios",
        label: "扩展场景",
        content: {
          title: "消息插件典型应用场景",
          description:
            "了解消息插件在不同业务场景中的实际应用案例。",
          blocks: [
            {
              type: "paragraph",
              content:
                "消息插件的灵活性使其能够满足各种业务场景的展示需求。以下是在实际业务中常见的几个应用场景。",
            },
            { type: "heading", content: "商品卡片展示", level: 2 },
            {
              type: "paragraph",
              content:
                "在电商客服场景中，当客户询问某件商品时，LLM 根据插件 prompt 返回商品卡片格式的 JSON。插件渲染为包含商品图片、名称、价格、库存状态和购买链接的卡片，信息层次分明，客户可以快速获取关键信息并点击链接跳转购买。",
            },
            { type: "heading", content: "订单状态跟踪", level: 2 },
            {
              type: "paragraph",
              content:
                "客户查询订单状态时，LLM 返回格式化的订单状态 JSON，插件渲染为订单状态卡片。卡片包含订单编号、当前状态（待付款/已付款/已发货/已完成/已取消）、物流单号和预计送达时间，每个状态节点有明确的时间戳。",
            },
            { type: "heading", content: "引用消息", level: 2 },
            {
              type: "paragraph",
              content:
                "平台内置的引用消息插件（quote-message）允许客服在回复时引用客户的历史消息。引用的内容以可折叠的预览块展示（截断 120 字），点击展开查看完整原文。这在处理复杂问题时特别有用，帮助客户理解回复针对的是哪条消息。",
            },
            { type: "heading", content: "动态内容渲染", level: 2 },
            {
              type: "paragraph",
              content:
                "插件系统支持混合内容渲染（Mixed Content Renderer），文本中可以嵌入多个插件消息。例如在客服回复中，文字说明和商品卡片可以交错排列。解析器会自动扫描文本中的 JSON 片段，提取插件类型并渲染对应的卡片。这一机制使得一条消息中可以包含多种类型的富媒体内容。",
            },
          ],
        },
      },
    ],
  },
  {
    id: "skills",
    label: "技能",
    pages: [
      {
        id: "overview",
        label: "概述",
        content: {
          title: "技能系统概述",
          description:
            "深入了解技能系统的架构设计、分类体系和配置管理方式。",
          blocks: [
            {
              type: "paragraph",
              content:
                "技能（Skills）是 AI 智能体的能力单元。每个技能定义了 AI 在特定场景下的行为指令和能力边界。通过技能的组合和配置，可以精确控制 AI 的行为模式，使其适应各种复杂的业务需求。技能系统分为用户技能和系统技能两大类。",
            },
            { type: "heading", content: "技能分类", level: 2 },
            {
              type: "paragraph",
              content:
                "在「技能管理」页面，技能以两个标签页组织：",
            },
            {
              type: "list",
              items: [
                "用户技能：由管理员根据业务需求自定义创建的技能。可以完全控制技能的名称、提示词（Prompt）、作用域（Scope）和启用状态。用户技能是定制 AI 行为的核心手段",
                "系统技能：平台内置的预置技能，覆盖通用的客服场景能力。系统技能默认启用，提供基础的客服对话能力，不可删除或修改",
              ],
              ordered: false,
            },
            { type: "heading", content: "作用域（Scope）", level: 2 },
            {
              type: "paragraph",
              content:
                "每个技能都有一个作用域属性，控制技能的生效范围：",
            },
            {
              type: "list",
              items: [
                "客户侧（Customer）：技能在客户与 AI 客服对话时生效。例如，客户咨询商品信息时触发的商品推荐技能",
                "客服侧（Agent）：技能在客服人员与 AI 辅助系统交互时生效。例如，辅助客服快速查询订单信息的技能",
                "双方（Both）：在客户侧和客服侧同时生效。例如，通用的知识检索技能",
              ],
              ordered: false,
            },
            { type: "heading", content: "技能与提示词（Prompt）", level: 2 },
            {
              type: "paragraph",
              content:
                "用户技能的核心是提示词（Prompt），即一段自然语言指令，告诉 AI 在该技能范围内应该如何行为。精心设计的提示词可以显著提升 AI 在特定场景下的表现。提示词通常包含：角色定义、行为规范、输出格式要求和边界条件。",
            },
            { type: "heading", content: "技能生命周期", level: 2 },
            {
              type: "paragraph",
              content:
                "用户技能经历以下阶段：创建（填写名称、提示词、作用域）→ 启用（技能生效）→ 优化（根据效果调整提示词）→ 停用（临时关闭技能）。系统技能自始至终由平台维护。",
            },
          ],
        },
      },
      {
        id: "guide",
        label: "配置指南",
        content: {
          title: "技能配置与管理指南",
          description:
            "学习如何创建、配置和优化用户技能，掌握提示词的编写技巧。",
          blocks: [
            {
              type: "paragraph",
              content:
                "本指南详细介绍用户技能的完整配置流程，从创建到优化，帮助您充分发挥技能系统的能力。",
            },
            { type: "heading", content: "创建用户技能", level: 2 },
            {
              type: "paragraph",
              content:
                "在「技能管理」页面的用户技能标签页，点击「创建技能」按钮，填写以下配置项：",
            },
            {
              type: "list",
              items: [
                "技能名称：简洁明了地概括技能的用途，如「订单查询」、「退货处理」、「商品推荐」",
                "提示词（Prompt）：详细描述 AI 在该技能下应如何行为。这是技能配置的核心，直接决定技能效果",
                "作用域（Scope）：选择客户侧、客服侧或双方生效",
                "启用状态：创建后默认启用，也可以先创建再在合适时机启用",
              ],
              ordered: false,
            },
            { type: "heading", content: "提示词编写指南", level: 2 },
            {
              type: "paragraph",
              content:
                "好的提示词是技能有效性的关键。以下是一些编写建议：",
            },
            {
              type: "list",
              items: [
                "明确角色定位：告诉 AI 它应该扮演什么角色，如「你是一名专业的售后客服人员」",
                "定义行为边界：明确 AI 能做什么、不能做什么，避免越权操作",
                "指定输出格式：如果需要结构化输出，明确要求的格式",
                "提供示例：给出输入输出的示例，帮助 AI 理解预期行为",
                "设置约束条件：如语气风格、回复长度、是否需要引用知识库等",
              ],
              ordered: false,
            },
            { type: "heading", content: "技能配置示例一：基础技能", level: 2 },
            {
              type: "paragraph",
              content:
                "以下是一个「礼貌用语技能」的完整配置示例，展示了技能的最基本用法：",
            },
            {
              type: "paragraph",
              content: "配置参数：",
            },
            {
              type: "list",
              items: [
                "技能名称：礼貌用语",
                "作用域：客户 + 客服",
                "启用状态：已启用",
              ],
              ordered: false,
            },
            {
              type: "paragraph",
              content: "提示词（Prompt）：",
            },
            {
              type: "code",
              content:
                "你是一名礼貌友好的客服人员。\n\n## 行为要求\n1. 始终使用礼貌用语开头和结尾，如「您好」、「请问」、「感谢您的咨询」、「祝您生活愉快」。\n2. 根据客户的语气和情绪调整回应风格：如果客户着急，保持冷静专业；如果客户友好，可以适当亲切。\n3. 每次回答必须包含称呼，如「先生/女士」或引用客户的名字（如果已知）。\n4. 当无法立即解决问题时，必须道歉并说明原因，然后提供后续步骤。\n5. 拒绝客户的不合理要求时，先表示理解再说明原因。\n\n## 示例对话\n客户：我要投诉！\n客服：您好，非常抱歉给您带来了不好的体验。请您详细描述一下遇到的问题，我会尽全力为您解决。\n\n客户：你们产品太贵了\n客服：感谢您的反馈。我们非常重视您的意见，目前产品提供了多种套餐方案，我可以为您介绍一下不同方案的价格和权益，看看是否有更适合您的选择。",
              language: "text",
            },
            {
              type: "paragraph",
              content:
                "在「智能体测试」页面选择作用域为「客户」，输入「你好」，预期 AI 会以礼貌的语气回应。可以调整温度系数（建议 0.2~0.5）控制回应的多样性。",
            },
            { type: "heading", content: "技能配置示例二：技能 + HTTP 工具查询天气", level: 2 },
            {
              type: "paragraph",
              content:
                "以下示例展示技能与内置 HTTP 请求工具（HttpRequestTool）配合使用。技能指导 AI 在客户询问天气时，调用 HTTP 工具请求外部天气 API 获取实时数据。",
            },
            {
              type: "paragraph",
              content: "前提条件：在「工具变量」中配置天气 API 的访问密钥：",
            },
            {
              type: "code",
              content:
                "变量名：weather_api_key\n变量值：your-actual-api-key-here\n变量说明：天气 API 的认证密钥",
              language: "text",
            },
            {
              type: "paragraph",
              content: "技能配置参数：",
            },
            {
              type: "list",
              items: [
                "技能名称：天气查询",
                "作用域：客户",
                "启用状态：已启用",
              ],
              ordered: false,
            },
            {
              type: "paragraph",
              content: "提示词（Prompt）：",
            },
            {
              type: "code",
              content:
                "你是一名天气查询客服助手。当客户询问天气信息时，按照以下步骤操作：\n\n## 步骤\n1. 确认客户要查询的城市和日期（今天 / 明天 / 本周）。\n2. 如果客户没有指定城市，询问客户所在城市。\n3. 调用 HTTP 请求工具查询天气数据：\n   - 使用 GET 方法\n   - URL：https://api.openweathermap.org/data/2.5/weather?q={city}&appid=$(weather_api_key)&units=metric&lang=zh_cn\n   - 将 {city} 替换为实际城市名（英文或拼音）\n4. 从返回结果中提取以下信息呈现给客户：\n   - 城市名称\n   - 当前温度（temp）\n   - 天气状况（weather[0].description）\n   - 湿度（humidity）\n   - 风速（wind.speed）\n5. 根据天气状况给出温馨提醒（如雨天提醒带伞，高温提醒防暑）。\n\n## 约束\n- 如果城市名无法识别，礼貌告知客户并提供常见城市列表引导\n- 如果 HTTP 请求失败，提示客户稍后重试\n- 不要编造天气数据，必须通过 HTTP 工具获取实时信息\n\n## 示例\n客户：北京今天天气怎么样？\n客服：正在为您查询北京的天气信息，请稍等...\n（调用 HTTP 工具：GET https://api.openweathermap.org/data/2.5/weather?q=beijing&appid=$(weather_api_key)&units=metric&lang=zh_cn）\n客服：北京今天天气情况如下：\n- 当前温度：22°C\n- 天气状况：晴\n- 湿度：45%\n- 风速：3.5 m/s\n\n天气晴好，适合户外活动，祝您有愉快的一天！",
              language: "text",
            },
            {
              type: "paragraph",
              content:
                "配置完成后，在「智能体测试」页面选择作用域为「客户」，输入「北京今天天气怎么样」，AI 会自动调用 HTTP 请求工具获取实时天气数据并生成回答。测试结果中会显示使用的工具列表和返回数据。",
            },
            {
              type: "note",
              content:
                "天气 API 需要使用工具变量 $(weather_api_key) 引用 API Key，而不是直接写在提示词中。这样既能保护敏感信息，又能方便地在不同环境间切换配置。效果测试请使用「智能体测试」页面的实际调用功能。",
              variant: "tip",
            },
            { type: "heading", content: "编辑与管理", level: 2 },
            {
              type: "paragraph",
              content:
                "创建技能后，您可以随时编辑技能的提示词和配置。编辑后变更立即生效（对新会话生效，进行中的会话不受影响）。在技能列表中，可以通过开关快速启用或停用技能，方便在测试和正式环境间切换。",
            },
            { type: "heading", content: "删除技能", level: 2 },
            {
              type: "paragraph",
              content:
                "当某个技能不再需要时，可以在技能列表中进行删除操作。删除后该技能将从系统中移除，正在使用该技能的会话不会受到影响，但新会话将不再应用该技能。系统技能不可删除。",
            },
            {
              type: "note",
              content:
                "建议在修改已启用的技能前，先在测试环境中验证效果。可以使用「智能体测试」功能模拟对话，检查技能提示词的修改是否达到预期效果。",
              variant: "tip",
            },
          ],
        },
      },
      {
        id: "scenarios",
        label: "扩展场景",
        content: {
          title: "技能应用与扩展场景",
          description:
            "了解技能在实际业务中的典型应用场景和组合使用方式。",
          blocks: [
            {
              type: "paragraph",
              content:
                "技能系统的灵活设计使其能够适应各种业务场景。以下是几个经过实践验证的典型应用场景。",
            },
            { type: "heading", content: "商品推荐技能", level: 2 },
            {
              type: "paragraph",
              content:
                "面向电商场景。当客户询问「有什么推荐的手机」时，该技能会引导 AI 先了解客户需求（预算、用途、品牌偏好），再结合知识库中的产品信息进行精准推荐。技能提示词中可以约束 AI 不得虚构不存在的产品信息。",
            },
            { type: "heading", content: "售后处理技能", level: 2 },
            {
              type: "paragraph",
              content:
                "专门处理退换货、退款等售后问题。该技能会引导 AI 按照标准的售后处理流程与客户沟通：先确认问题 → 核实订单信息 → 说明售后政策 → 引导客户完成申请。技能提示词中包含完整的售后政策要点和处理流程。",
            },
            { type: "heading", content: "多技能协同工作", level: 2 },
            {
                type: "paragraph",
                content:
                  "在实际对话中，多个技能可以协同工作。例如客户咨询「我想退货，但不知道运费怎么算」，系统可能会同时激活售后处理技能（处理退货流程）和知识检索技能（查询运费政策），两个技能共同作用生成完整的回答。系统会自动管理和协调多个技能的执行顺序和结果整合。",
            },
            {
              type: "note",
              content:
                "技能的执行是并行的还是串行的取决于具体配置。在设计多个技能时，需要注意技能之间不要有冲突的指令。建议先从一个核心技能开始，在测试中验证效果后再逐步添加更多技能。",
              variant: "warning",
            },
          ],
        },
      },
    ],
  },
  {
    id: "tools",
    label: "工具",
    pages: [
      {
        id: "overview",
        label: "概述",
        content: {
          title: "工具系统概述",
          description:
            "了解工具系统的整体架构、分类和核心概念。",
          blocks: [
            {
              type: "paragraph",
              content:
                "工具（Tools）是智能体与外部世界交互的标准化接口。通过工具，AI 可以获取实时数据、调用外部服务、执行业务操作，突破大语言模型自身的知识限制（如无法获取实时数据、无法执行操作等）。工具系统由系统工具、自定义工具和工具变量三部分组成，系统集成了 Semantic Kernel 来自动发现和调用工具函数。",
            },
            { type: "heading", content: "工具的分类", level: 2 },
            {
              type: "paragraph",
              content:
                "在「工具管理」页面，工具分为两大类：",
            },
            {
              type: "list",
              items: [
                "系统工具：平台内置的预置工具，注册为 Scoped IAgentTool 服务。包括知识库检索（KnowledgeBaseSearchTool）、HTTP 请求（HttpRequestTool）、会话消息搜索（ConversationMessageSearchTool）等。每个系统工具展示详细的参数表，包含参数名称、数据类型（string/int/bool/string[] 等）、是否必填和说明描述。系统工具开箱即用，无需额外开发",
                "自定义工具：根据业务需求使用 .NET 8.0 开发的专属工具，通过上传 .rar 工具包部署。运行时加载到独立的 AssemblyLoadContext 中，支持多版本管理和热插拔",
              ],
              ordered: false,
            },
            { type: "heading", content: "技术架构", level: 2 },
            {
              type: "paragraph",
              content:
                "工具系统基于 .NET 8.0 + Semantic Kernel 构建。工具通过 IAgentTool 接口统一注册，AgentToolRegistry 负责收集所有工具（包括内置和动态加载的），通过反射发现 [KernelFunction] 标记的方法，将其注册为 Semantic Kernel 的 Plugin Function。LLM 通过 FunctionChoiceBehavior 自动选择合适的工具进行调用，autoInvoke 模式让工具在推理过程中自动执行。",
            },
            { type: "heading", content: "工具变量", level: 2 },
            {
              type: "paragraph",
              content:
                "工具变量是管理敏感凭证的核心机制。在「智能体配置 → 工具变量」页面集中管理 API Key、连接字符串、认证令牌等敏感信息，每个变量包含变量名、变量值和说明。工具在运行时通过 $(varname) 语法引用变量，AgentToolVariableResolver 会递归遍历 JSON 参数树自动完成替换。",
            },
            {
              type: "paragraph",
              content:
                "这一设计带来三个关键优势：变量值仅在执行时替换到对应参数，不会随对话上下文发送给大模型，杜绝敏感信息泄露；配置与代码完全分离，同一工具包在不同环境（开发/测试/生产）可通过不同变量配置无缝切换；所有系统工具和自定义工具统一通过 $(varname) 语法引用，使用方式完全一致。",
            },
          ],
        },
      },
      {
        id: "guide",
        label: "开发指南",
        content: {
          title: "自定义工具开发与部署指南",
          description:
            "学习如何使用 Frameworks.AgentToolAbstractions 开发自定义工具包，并部署到平台中。",
          blocks: [
            {
              type: "paragraph",
              content:
                "本指南详细介绍自定义工具的完整开发流程。自定义工具使用 .NET 8.0 和 C# 开发，通过实现 IAgentTool 接口与平台集成。开发完成后编译为 DLL，打包为 .rar 文件上传部署。",
            },
            { type: "heading", content: "SDK 下载", level: 2 },
            {
              type: "paragraph",
              content:
                "下载 Frameworks.AgentToolAbstractions SDK 包，包含 IAgentTool 接口、AgentToolContext、AgentToolExecutionResult、AgentToolValueReader、AgentToolVariableResolver 等核心类型。解压后直接引用 DLL 即可开发自定义工具：",
            },
            {
              type: "download",
              url: "/AgentToolSDK.rar",
              label: "下载 AgentToolSDK.rar",
              description: "包含 IAgentTool 接口、AgentToolContext、AgentToolExecutionResult 等核心类型，解压后引用 DLL 即可开发自定义工具。",
            },
            {
              type: "paragraph",
              content:
                "将下载的 .rar 解压到项目中，添加 DLL 引用后即可实现 IAgentTool 接口开始开发。项目打包时同样打包为 .rar 上传部署。",
            },
            { type: "heading", content: "项目创建", level: 2 },
            {
              type: "paragraph",
              content:
                "创建一个 .NET 8.0 类库项目，添加对 Frameworks.AgentToolAbstractions 的引用（NuGet 包或项目引用）：",
            },
            {
              type: "code",
              content:
                '<Project Sdk="Microsoft.NET.Sdk">\n  <PropertyGroup>\n    <TargetFramework>net8.0</TargetFramework>\n    <ImplicitUsings>enable</ImplicitUsings>\n    <Nullable>enable</Nullable>\n  </PropertyGroup>\n\n  <ItemGroup>\n    <PackageReference Include="Frameworks.AgentToolAbstractions" Version="1.0.0" />\n  </ItemGroup>\n</Project>',
              language: "xml",
            },
            { type: "heading", content: "核心接口 IAgentTool", level: 2 },
            {
              type: "paragraph",
              content:
                "所有自定义工具必须实现 IAgentTool 接口，该接口定义在 Frameworks.AgentToolAbstractions 中：",
            },
            {
              type: "code",
              content:
                "public interface IAgentTool\n{\n    string Name { get; }\n    string Description { get; }\n    string InputDescription { get; }\n    Task<AgentToolExecutionResult> ExecuteAsync(\n        AgentToolContext context,\n        IReadOnlyDictionary<string, JsonElement> parameters,\n        CancellationToken cancellationToken);\n}",
              language: "csharp",
            },
            { type: "heading", content: "方式一：基础实现（单入口）", level: 2 },
            {
              type: "paragraph",
              content:
                "直接在 ExecuteAsync 中处理所有逻辑。使用 AgentToolValueReader 提供的静态方法从参数字典中安全提取强类型值：",
            },
            {
              type: "code",
              content:
                'using Frameworks.AgentToolAbstractions;\nusing System.Text.Json;\n\npublic class EchoTool : IAgentTool\n{\n    public string Name => "echo";\n    public string Description => "回声测试工具，返回传入的消息内容。";\n    public string InputDescription => "message: 需要回声的消息内容";\n\n    public Task<AgentToolExecutionResult> ExecuteAsync(\n        AgentToolContext context,\n        IReadOnlyDictionary<string, JsonElement> parameters,\n        CancellationToken cancellationToken)\n    {\n        var message = AgentToolValueReader.GetRequiredString(parameters, "message");\n        return Task.FromResult(\n            AgentToolExecutionResult.Ok($"你输入的是：{message}"));\n    }\n}',
              language: "csharp",
            },
            { type: "heading", content: "方式二：多函数模式（推荐）", level: 2 },
            {
              type: "paragraph",
              content:
                "使用 [KernelFunction] 和 [Description] 属性标记子方法，AgentToolRegistry 会自动发现每个方法并注册为独立的可调用函数。参数通过 [Description] 记录说明，系统自动将 JSON 参数解析为方法签名中的 C# 类型：",
            },
            {
              type: "code",
              content:
                'using Frameworks.AgentToolAbstractions;\nusing System.ComponentModel;\nusing System.Text.Json;\nusing Microsoft.SemanticKernel;\n\npublic class OrderTool : IAgentTool\n{\n    public string Name => "order";\n    public string Description => "订单查询工具。";\n    public string InputDescription => "提供查询订单详情和物流明细功能。";\n\n    // 分发入口：按 operation 参数路由到不同方法\n    public Task<AgentToolExecutionResult> ExecuteAsync(\n        AgentToolContext context,\n        IReadOnlyDictionary<string, JsonElement> parameters,\n        CancellationToken cancellationToken)\n    {\n        var operation = AgentToolValueReader.GetRequiredString(parameters, "operation");\n        return operation.ToLowerInvariant() switch\n        {\n            "detail" => GetOrderDetail(\n                AgentToolValueReader.GetRequiredString(parameters, "orderId"),\n                cancellationToken),\n            "logistics" => GetLogisticsDetail(\n                AgentToolValueReader.GetRequiredString(parameters, "orderId"),\n                cancellationToken),\n            _ => Task.FromResult(\n                AgentToolExecutionResult.Fail($"未知操作: \'{operation}\'."))\n        };\n    }\n\n    [KernelFunction]\n    [Description("根据订单号查询订单详情")]\n    public Task<AgentToolExecutionResult> GetOrderDetail(\n        [Description("订单号，例如：ORD202605180001")] string orderId,\n        CancellationToken cancellationToken)\n    {\n        // 调用订单系统 API 查询\n        return Task.FromResult(\n            AgentToolExecutionResult.Ok($"订单 {orderId} 详情：...", new { status = "已发货" }));\n    }\n\n    [KernelFunction]\n    [Description("根据订单号查询物流明细")]\n    public Task<AgentToolExecutionResult> GetLogisticsDetail(\n        [Description("订单号，例如：ORD202605180001")] string orderId,\n        CancellationToken cancellationToken)\n    {\n        // 调用物流 API 查询\n        return Task.FromResult(\n            AgentToolExecutionResult.Ok($"订单 {orderId} 物流信息：..."));\n    }\n}',
              language: "csharp",
            },
            { type: "heading", content: "AgentToolValueReader API", level: 2 },
            {
              type: "paragraph",
              content:
                "AgentToolValueReader 提供以下参数提取方法：",
            },
            {
              type: "list",
              items: [
                "GetRequiredString(dict, key) — 提取必需的字符串参数，缺失时抛出异常",
                "GetOptionalString(dict, key) — 提取可选的字符串参数，缺失返回 null",
                "GetOptionalInt(dict, key) — 提取可选整数参数",
                "GetStringDictionary(dict, key) — 提取嵌套的 JSON 对象为 Dictionary<string, string>",
                "GetStringList(dict, key) — 提取 JSON 数组为 List<string>",
                "GetOptionalContent(dict, key) — 提取用于创建 HttpContent 的内容",
              ],
              ordered: false,
            },
            { type: "heading", content: "AgentToolContext", level: 2 },
            {
              type: "paragraph",
              content:
                "工具的 ExecuteAsync 会收到一个 AgentToolContext 参数，包含当前会话的上下文信息：",
            },
            {
              type: "list",
              items: [
                "AppId：当前应用 ID",
                "Account：发起请求的账号",
                "ExternalPlatform / ExternalUserId：外部平台和用户标识",
                "AgentToolVariables：工具变量字典，已解析的 $(varname) 映射",
                "ExtensionData：扩展数据字典（如当前会话 ID）",
              ],
              ordered: false,
            },
            { type: "heading", content: "执行结果", level: 2 },
            {
              type: "paragraph",
              content:
                "ExecuteAsync 返回 AgentToolExecutionResult，提供了工厂方法快速创建结果：",
            },
            {
              type: "list",
              items: [
                "AgentToolExecutionResult.Ok(content, data?) — 执行成功，content 为呈现给 LLM 的文本，data 为可选的原始数据对象",
                "AgentToolExecutionResult.Fail(errorMessage) — 执行失败，返回错误信息让 LLM 决定如何处理",
              ],
              ordered: false,
            },
            { type: "heading", content: "打包与部署", level: 2 },
            {
              type: "paragraph",
              content:
                "编译项目生成 DLL 文件后，将所有依赖的程序集打包为 .rar 格式的压缩包。在「工具管理 → 自定义工具」页面创建工具并上传：",
            },
            {
              type: "list",
              items: [
                "工具名称：描述工具的用途，如「订单查询工具」",
                "工具描述：详细说明工具的功能和适用场景",
                "入口 DLL 名称（EntryDllName）：包含 IAgentTool 实现的主程序集文件名，如 OrderTool.dll",
                "版本号：语义版本号，如 1.0.0",
                "工具包文件（.rar）：包含所有依赖 DLL 的压缩包",
              ],
              ordered: false,
            },
            { type: "heading", content: "运行时加载机制", level: 2 },
            {
              type: "paragraph",
              content:
                "系统通过 ToolHostService 管理自定义工具的运行时生命周期：",
            },
            {
              type: "list",
              items: [
                "启动时从数据库查询所有已启用的自定义工具，依次调用 LoadToolAsync 加载",
                "每个工具加载到独立的可回收 AssemblyLoadContext(isCollectible: true) 中，支持不重启进程卸载",
                "通过反射扫描程序集中的 IAgentTool 实现，注册到 AgentToolRegistry",
                "当工具的启用/停用/新增/删除事件触发时，自动调用 LoadToolAsync 或 UnloadToolAsync 热插拔",
              ],
              ordered: false,
            },
            {
              type: "note",
              content:
                "工具包必须包含所有非框架依赖的程序集。Frameworks.AgentToolAbstractions 由宿主提供，不需要打包进去。生产环境中 .rar 文件通过远程服务存储，节点启动时自动下载到本地 ToolPackageLocal 目录后再加载。",
              variant: "warning",
            },
            { type: "heading", content: "工具变量说明", level: 2 },
            {
              type: "paragraph",
              content:
                "工具变量是平台提供的外部凭证和参数管理机制，用于将敏感配置信息（API Key、连接字符串、认证令牌等）与工具代码分离。变量在「智能体配置 → 工具变量」页面集中管理，对所有工具全局可见。工具在运行时通过 $(varname) 语法引用变量值，实现配置与代码的解耦。",
            },
            { type: "heading", content: "配置方式", level: 3 },
            {
              type: "paragraph",
              content:
                "在「工具变量」管理页面，您可以新增、编辑和删除变量。每个变量包含以下字段：",
            },
            {
              type: "list",
              items: [
                "变量名（name）：唯一标识符，如 api_token、db_connection_string、weather_api_key。命名建议使用小写字母和下划线",
                "变量值（value）：实际的凭证或参数值。保存后不可通过管理界面查看明文值（输入时可见），确保敏感信息安全",
                "变量说明（description）：描述变量的用途和使用场景，方便团队协作理解",
              ],
              ordered: false,
            },
            {
              type: "paragraph",
              content:
                "配置完成后，变量的引用形式为 $(变量名)，例如 $(weather_api_key)、$(db_connection_string)。所有系统工具和自定义工具均可通过此语法引用变量。",
            },
            { type: "heading", content: "解析机制 — AgentToolVariableResolver", level: 3 },
            {
              type: "paragraph",
              content:
                "工具执行时，AgentToolVariableResolver 负责解析所有 $(varname) 引用。它从 AgentToolContext.AgentToolVariables 字典中查找变量名并替换为实际值。解析过程具有以下特性：",
            },
            {
              type: "list",
              items: [
                "递归遍历：递归扫描整个 JSON 参数树，包括嵌套对象和数组中的字符串值，确保所有引用都被替换",
                "仅替换字符串：只对 JSON 字符串类型的值进行变量替换，不影响数字、布尔等类型",
                "未找到变量：如果 $(varname) 引用的变量在字典中不存在，保留原始 $(varname) 文本不变，不抛出异常",
                "执行时替换：变量替换发生在工具执行时，而不是对话上下文中。AgentToolVariables 字典仅注入到 AgentToolContext，不会随对话历史发送给大模型",
              ],
              ordered: false,
            },
            { type: "heading", content: "在自定义工具中访问工具变量", level: 3 },
            {
              type: "paragraph",
              content:
                "自定义工具通过 AgentToolContext 的 AgentToolVariables 属性获取已解析的变量值。在手写代码模式和 [KernelFunction] 模式下均可访问：",
            },
            {
              type: "code",
              content: [
                "// 方式一：ExecuteAsync 中通过 context 访问",
                'public Task<AgentToolExecutionResult> ExecuteAsync(',
                "    AgentToolContext context,",
                "    IReadOnlyDictionary<string, JsonElement> parameters,",
                "    CancellationToken cancellationToken)",
                "{",
                '    // 直接从 context 获取已解析的变量字典',
                '    var apiKey = context.AgentToolVariables["weather_api_key"];',
                '    var apiUrl = context.AgentToolVariables.GetValueOrDefault(',
                '        "weather_api_url", "https://api.openweathermap.org/data/2.5/weather");',
                "",
                "    // 构造请求",
                '    var city = AgentToolValueReader.GetRequiredString(parameters, "city");',
                '    var requestUrl = $"{apiUrl}?q={city}&appid={apiKey}&units=metric";',
                "",
                "    // 发送 HTTP 请求...",
                "    return Task.FromResult(",
                '        AgentToolExecutionResult.Ok("查询结果: ..."));',
                "}",
                "",
                "// 方式二：结合 $(varname) 自动解析",
                "// 如果参数值中包含 $(varname)，AgentToolVariableResolver",
                "// 会在 ExecuteAsync 被调用前自动完成替换。",
                "// 例如 parameters 字典中某个值为：",
                '//   "apiUrl": "$(weather_api_url)"',
                "// 在 ExecuteAsync 中读取时已被替换为实际值：",
                '//   "apiUrl": "https://api.openweathermap.org/data/2.5/weather"',
                "",
                "// 注意: 在方式二中，自定义工具代码中无需手动读取工具变量字典。",
                "// 变量解析器会在调用 ExecuteAsync 之前自动完成所有 $(varname) 替换。",
                "// 因此 parameters 中收到的值已经是替换后的真实值。",
                "",
                '// 调试时可以通过以下方式查看当前上下文的所有工具变量:',
                "// foreach (var kv in context.AgentToolVariables)",
                '//     Console.WriteLine($"{kv.Key} = {kv.Value}");',
              ].join("\n"),
            },
            {
              type: "note",
              content:
                "开发自定义工具需要 .NET 8.0 和 C# 编程基础。对于没有后端开发能力的团队，建议优先使用平台内置的系统工具满足需求。知识库检索工具和 HTTP 请求工具已经覆盖了大多数常见场景。",
              variant: "tip",
            },
          ],
        },
      },
      {
        id: "scenarios",
        label: "扩展场景",
        content: {
          title: "工具应用与扩展场景",
          description:
            "了解工具在不同业务场景中的实际应用案例和集成方式。",
          blocks: [
            {
              type: "paragraph",
              content:
                "工具的标准化 IAgentTool 接口设计使其可以对接几乎任何外部系统。以下是在实际业务中的几个典型应用场景。",
            },
            { type: "heading", content: "订单查询工具", level: 2 },
            {
              type: "paragraph",
              content:
                "如上面 OrderTool 示例所示，对接后端订单系统。支持查询订单详情和物流明细两个操作，LLM 根据客户问题自动选择调用 detail 或 logistics 分支。工具变量中配置订单系统的 API 地址和认证密钥。",
            },
            { type: "heading", content: "库存查询工具", level: 2 },
            {
              type: "paragraph",
              content:
                "对接企业 ERP 或 WMS 系统。实现 IAgentTool，在 ExecuteAsync 中调用库存 API 查询各仓库库存数据。使用 [KernelFunction] 方法如 CheckStock(productId, warehouseCode?) 提供灵活的查询维度。工具变量中配置 ERP 系统的连接凭证。",
            },
            { type: "heading", content: "工单系统对接", level: 2 },
            {
              type: "paragraph",
              content:
                "对接企业内部工单系统，开发工单创建和查询工具。提供 CreateTicket 和 GetTicketStatus 两个 [KernelFunction] 方法。当客户的问题需要人工跟进时，AI 可以自动创建工单并分配给合适的处理人员。",
            },
            { type: "heading", content: "内置工具的使用", level: 2 },
            {
              type: "paragraph",
              content:
                "平台提供了三个内置系统工具，开箱即用：",
            },
            {
              type: "list",
              items: [
                "知识库检索工具（KnowledgeBaseSearchTool）：从知识库中检索与客户问题相关的知识片段，为 LLM 提供业务知识支撑",
                "HTTP 请求工具（HttpRequestTool）：允许 LLM 发送 HTTP 请求到外部 API，通过工具变量配置认证凭证",
                "会话消息搜索工具（ConversationMessageSearchTool）：在历史会话中搜索相关消息，用于跟踪客户的历史咨询记录",
              ],
              ordered: false,
            },
            { type: "heading", content: "多工具协同", level: 2 },
            {
              type: "paragraph",
              content:
                "在实际业务场景中，LLM 通过 Semantic Kernel 的 FunctionChoiceBehavior 自动选择并调用多个工具来完成任务。例如客户申请退货时：首先调用订单查询工具确认订单状态和是否在退货期内，然后调用知识库检索工具查询退货政策，最后调用工单系统工具创建退货处理单。LLM 会自主判断需要调用哪些工具以及调用的顺序，autoInvoke 模式让整个流程自动完成。",
            },
          ],
        },
      },
    ],
  },
  {
    id: "integration",
    label: "融合示例",
    pages: [
      {
        id: "weather-demo",
        label: "天气查询：从工具到技能到消息插件",
        content: {
          title: "融合示例：天气查询功能",
          description:
            "通过一个完整的天气查询功能，展示 HTTP 工具、技能和自定义消息插件如何协同工作。",
          blocks: [
            {
              type: "paragraph",
              content:
                "本示例将演示：先配置工具变量存储天气 API 密钥 → 创建天气查询技能指导 LLM 调用 HttpRequestTool 获取天气 → 注册消息插件将返回结果渲染为富媒体天气卡片。",
            },
            { type: "heading", content: "前置准备：配置工具变量", level: 2 },
            {
              type: "paragraph",
              content:
                "在「智能体配置 → 工具变量」页面新增变量，用于存储天气 API 的访问密钥：",
            },
            {
              type: "code",
              content: "变量名：weather_api_key\n变量值：your-actual-api-key\n变量说明：天气 API 认证密钥",
              language: "text",
            },
            {
              type: "paragraph",
              content:
                "HttpRequestTool 是平台内置的系统工具，无需额外开发。它在 URL 中通过 $(weather_api_key) 引用此变量，执行时自动替换为实际值。",
            },
            { type: "heading", content: "第一步：创建天气查询技能", level: 2 },
            {
              type: "paragraph",
              content:
                "在「智能体配置 → 技能管理」页面创建用户技能，Prompt 中告诉 LLM 何时调用 HttpRequestTool、如何构造请求和解析响应：",
            },
            {
              type: "paragraph",
              content: "配置参数：",
            },
            {
              type: "list",
              items: [
                "技能名称：天气查询",
                "作用域：客户",
                "启用状态：已启用",
              ],
              ordered: false,
            },
            {
              type: "paragraph",
              content: "提示词（Prompt）：",
            },
            {
              type: "code",
              content: "你是一名天气查询助手。当客户询问天气时按以下步骤执行：\n\n## 步骤\n1. 确认城市，如客户未指定则主动询问\n2. 调用 HttpRequestTool，填入以下参数：\n   - method: GET\n   - url: https://api.openweathermap.org/data/2.5/weather?q={city}&appid=$(weather_api_key)&units=metric&lang=zh_cn\n   - headers: {}\n3. 从返回的 JSON 中提取:\n   - name: 城市名\n   - weather[0].description: 天气状况\n   - main.temp: 当前温度\n   - main.humidity: 湿度\n   - wind.speed: 风速\n4. 按以下格式组织回答（LLM 输出的纯文本中嵌入 JSON 标记）：\n\n天气信息如下：\n\n{\"type\":\"weather-card\",\"content\":{\"city\":\"北京\",\"temperature\":22,\"description\":\"晴\",\"humidity\":45,\"windSpeed\":3.5,\"icon\":\"01d\"}}\n\n同时用文字补充说明温馨提醒。\n\n## 约束\n- 不要编造数据，必须通过 HTTP 工具获取\n- 如果请求失败，告知客户稍后重试\n- 城市名使用拼音或英文传入 URL",
              language: "text",
            },
            {
              type: "paragraph",
              content:
                "Prompt 的第 4 步是关键：LLM 在文字回答中嵌入 {\"type\":\"weather-card\",\"content\":{...}} JSON，客户端会自动识别此标记并交给对应的插件渲染为卡片。",
            },
            { type: "heading", content: "第二步：创建天气卡片消息插件", level: 2 },
            {
              type: "paragraph",
              content:
                "开发一个 IIFE 格式的 JS 插件，注册消息类型 weather-card，将 LLM 返回的天气数据渲染为富媒体卡片：",
            },
            {
              type: "code",
              content: '(function () {\n  window.__registerPlugin({\n    id: "plugin.weather-card",\n    name: "天气卡片",\n    messageTypes: ["weather-card"],\n\n    render: function (message) {\n      var data = message.content;\n\n      if (!data.city) {\n        return "<div style=\'color:#999;padding:12px;text-align:center\'>天气数据加载中...</div>";\n      }\n\n      var iconUrl = "https://openweathermap.org/img/wn/" +\n        escapeHtml(data.icon || "01d") + "@2x.png";\n\n      return (\n        \'<div style="isolation:isolate;font-family:-apple-system,BlinkMacSystemFont,sans-serif">\' +\n          \'<div style="border:1px solid #e5e7eb;border-radius:12px;padding:16px;background:linear-gradient(135deg,#667eea 0%,#764ba2 100%);color:#fff;max-width:320px">\' +\n            \'<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">\' +\n              \'<span style="font-size:20px;font-weight:700">\' + escapeHtml(data.city) + "</span>" +\n              \'<span style="font-size:14px;opacity:0.9">\' + escapeHtml(data.description) + "</span>" +\n            "</div>" +\n            \'<div style="display:flex;justify-content:space-between;align-items:center">\' +\n              \'<span style="font-size:40px;font-weight:300">\' + data.temperature + "°C</span>" +\n              \'<img src="\' + iconUrl + \'" alt="\' + escapeHtml(data.description) + \'" style="width:64px;height:64px">\' +\n            "</div>" +\n            \'<div style="display:flex;gap:16px;margin-top:12px;padding-top:12px;border-top:1px solid rgba(255,255,255,0.3);font-size:13px;opacity:0.9">\' +\n              \'<span>\' + (data.humidity || "--") + "% 湿度</span>" +\n              \'<span>\' + (data.windSpeed || "--") + " m/s 风速</span>" +\n            "</div>" +\n          "</div>" +\n        "</div>"\n      );\n    },\n  });\n\n  function escapeHtml(str) {\n    return String(str)\n      .replace(/&/g, "&amp;")\n      .replace(/</g, "&lt;")\n      .replace(/>/g, "&gt;")\n      .replace(/"/g, "&quot;")\n      .replace(/\'&#39;/g, "&#39;");\n  }\n})();',
              language: "javascript",
            },
            { type: "heading", content: "第三步：注册插件", level: 2 },
            {
              type: "paragraph",
              content:
                "在「客户服务管理 → 消息插件管理」页面点击「新建插件」，填写以下信息：",
            },
            {
              type: "list",
              items: [
                "插件名称：天气卡片",
                "描述：将天气数据渲染为渐变背景的富媒体卡片",
                "消息类型：weather-card",
                "LLM 提示词：当需要展示天气信息时，返回 {\"type\":\"weather-card\",\"content\":{\"city\":\"...\",\"temperature\":0,\"description\":\"...\",\"humidity\":0,\"windSpeed\":0,\"icon\":\"...\"}}。直接输出纯 JSON，不要 markdown 代码块",
                "插件源码：上面编写的 IIFE JS 代码",
              ],
              ordered: false,
            },
            {
              type: "paragraph",
              content:
                "创建并启用后，刷新页面使插件生效。客服端和客户端的消息插件相互独立，需要在两端分别注册。",
            },
            { type: "heading", content: "验证与测试", level: 2 },
            {
              type: "paragraph",
              content:
                "配置完成后，在「智能体测试」页面选择作用域为「客户」，输入「北京今天天气怎么样」。确认调用结果中 AppliedSkillNames 包含天气查询技能，且最终回答中嵌入了 weather-card JSON。然后在客户端聊天页面发送同样消息，确认天气卡片正确渲染。",
            },
            {
              type: "note",
              content:
                "这个示例展示了工具、技能和消息插件三者的协同。工具变量配置 API Key，HttpRequestTool 获取天气数据，技能 Prompt 指导 LLM 调用工具并组织带 weather-card 标记的回答，消息插件将标记渲染为富媒体卡片。三个组件独立开发部署，通过标准接口集成。",
              variant: "tip",
            },
          ],
        },
      },
    ],
  },
  {
    id: "pii",
    label: "PII 检测",
    pages: [
      {
        id: "overview",
        label: "概述",
        content: {
          title: "PII 检测系统概述",
          description:
            "了解 PII 检测的架构设计、检测规则和脱敏机制。",
          blocks: [
            {
              type: "paragraph",
              content:
                "PII（Personally Identifiable Information）检测系统是 AiService 平台的数据安全组件，在 AI 客服对话中实时识别和防护个人敏感信息。系统采用**规则引擎 + 正则匹配**的检测策略，在消息流转的关键节点进行拦截处理。",
            },
            { type: "heading", content: "系统架构", level: 2 },
            {
              type: "paragraph",
              content:
                "PII 检测系统部署在后端服务的消息处理管线中，在消息写入数据库和推送给 AI 模型之前进行检测。检测流程为：消息接收 → PII 规则匹配 → 命中处理后（告警/脱敏/拦截）→ 继续后续流程。检测规则独立配置，与应用级别的配置绑定，不同应用可配置不同的检测策略。",
            },
            { type: "heading", content: "检测能力", level: 2 },
            {
              type: "paragraph",
              content:
                "系统基于正则表达式引擎实现敏感信息检测，当前支持以下 PII 类型：",
            },
            {
              type: "list",
              items: [
                "**姓名**：基于中文姓名模式匹配",
                "**手机号码**：中国大陆手机号（1xx-xxxx-xxxx 格式）",
                "**身份证号**：18 位公民身份证号码（含校验位验证）",
                "**邮箱地址**：标准 email 格式匹配",
                "**银行卡号**：Luhn 算法校验的银行卡/信用卡号",
                "**住址**：含省市街道等关键词的地址信息",
              ],
              ordered: false,
            },
            { type: "heading", content: "处理策略", level: 2 },
            {
              type: "paragraph",
              content:
                "检测命中后，系统支持以下三种处理策略（在管理后台配置）：",
            },
            {
              type: "list",
              items: [
                "**记录告警**（LogWarning）：在审计日志中记录告警信息，消息正常流转不做修改。适用于初期评估阶段，了解对话中出现的敏感信息类型和频率",
                "**自动脱敏**（Masking）：对敏感内容进行脱敏替换，如手机号 13812345678 → 138****5678。脱敏后的消息继续流转，AI 模型和客服看到的都是脱敏后的内容",
                "**拦截告警**（Block）：阻止包含敏感信息的消息继续流转，同时记录拦截事件到审计日志。适用于需要严格限制敏感信息传输的场景",
              ],
              ordered: false,
            },
            {
              type: "note",
              content:
                "脱敏策略采用**保留前后缀**的方式（如姓名 → 张*、手机号 → 138****5678），在保护隐私的同时保留必要的识别信息。检测规则配置后实时生效，仅影响配置后的新消息。",
              variant: "info",
            },
          ],
        },
      },
    ],
  },
  {
    id: "audit-log",
    label: "审计日志",
    pages: [
      {
        id: "overview",
        label: "概述",
        content: {
          title: "审计日志系统概述",
          description:
            "了解审计日志的架构设计、事件类型和查询机制。",
          blocks: [
            {
              type: "paragraph",
              content:
                "审计日志系统是 AiService 平台的合规审计组件，记录应用内所有配置变更和关键操作的全量历史。系统采用**事件驱动 + 异步写入**的架构，确保操作记录不遗漏且不影响主业务流程的性能。",
            },
            { type: "heading", content: "系统架构", level: 2 },
            {
              type: "paragraph",
              content:
                "审计日志系统基于 CAP 事件总线实现异步日志记录。关键操作通过发布集成事件（IntegrationEvent）触发日志写入，日志数据独立存储于专用数据库，与应用业务数据分离。这一架构设计确保日志记录不影响主业务流程的操作性能，同时支持跨服务的操作追踪（一个业务操作可能涉及多个后端服务，审计日志会聚合展示完整的操作链路）。",
            },
            { type: "heading", content: "记录的事件类型", level: 2 },
            {
              type: "paragraph",
              content:
                "系统自动记录以下类型的操作事件：",
            },
            {
              type: "list",
              items: [
                "**应用配置变更**：修改应用名称、描述、启用/停用状态、会话窗口期等",
                "**成员管理操作**：添加/移除应用成员、启用/禁用成员权限等",
                "**知识库操作**：创建/编辑/删除知识条目、重建索引等",
                "**智能体配置变更**：添加/修改/删除模型提供商、工具、技能等",
                "**PII 检测事件**：检测到敏感信息时的告警和拦截记录",
                "**服务配置变更**：修改服务状态、标签等配置",
              ],
              ordered: false,
            },
            { type: "heading", content: "审计日志数据结构", level: 2 },
            {
              type: "paragraph",
              content:
                "每条审计日志记录包含以下核心字段：",
            },
            {
              type: "list",
              items: [
                "**时间戳（Timestamp）**：操作发生的精确时间（UTC）",
                "**操作人（Operator）**：执行操作的账号标识",
                "**操作类型（ActionType）**：操作名称和所属分类",
                "**资源类型（ResourceType）**：被操作的对象类型（应用/成员/知识库/智能体等）",
                "**资源 ID（ResourceId）**：被操作的资源唯一标识",
                "**变更详情（Changes）**：操作前后的具体变更内容（JSON 格式），用于追踪修改细节",
                "**操作结果（Result）**：成功/失败，失败时包含错误信息",
                "**来源 IP（SourceIp）**：操作发起方的 IP 地址",
              ],
              ordered: false,
            },
            { type: "heading", content: "查询与筛选", level: 2 },
            {
              type: "paragraph",
              content:
                "管理员可以在**应用管理 → 审计日志**页面查看和查询操作记录。系统支持以下筛选维度：",
            },
            {
              type: "list",
              items: [
                "**按操作类型筛选**：选择特定的操作类别缩小范围",
                "**按操作人筛选**：查看指定账号的操作记录",
                "**按时间范围筛选**：指定开始和结束时间，查看特定时间段的操作",
                "**关键字搜索**：按操作详情中的关键字模糊匹配",
              ],
              ordered: false,
            },
            {
              type: "note",
              content:
                "审计日志数据长期保存，建议管理员定期审查日志，及时发现异常操作。对于安全敏感操作（如成员权限变更、应用配置修改等），建议设置定期审查机制。",
              variant: "warning",
            },
          ],
        },
      },
    ],
  },
];
