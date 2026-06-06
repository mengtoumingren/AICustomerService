import type { DocSection } from "./docs-types";

export const contactSections: DocSection[] = [
  {
    id: "contact",
    label: "联系我们",
    pages: [
      {
        id: "overview",
        label: "联系我们",
        content: {
          title: "联系我们",
          description: "兼职开发，支持定制，期待与您的合作",
          blocks: [
            {
              type: "paragraph",
              content: "AiService 是一个由个人开发者兼职维护的智能客服平台项目。虽然不是全职团队在运营，但我们始终保持对产品质量的坚持和热情。",
            },
            {
              type: "paragraph",
              content: "项目的核心架构设计充分考虑了可扩展性，如果您有特定的业务需求，我们支持**定制开发**服务，包括但不限于：",
            },
            {
              type: "list",
              items: [
                "定制消息插件（自定义卡片展示、表单、图表等）",
                "定制 AI 技能（特定业务流程引导、规则约束）",
                "定制后端工具（对接企业内部系统 API、CRM、ERP 等）",
                "私有化部署方案",
                "UI 界面定制",
              ],
              ordered: false,
            },
            {
              type: "paragraph",
              content: "无论是企业级部署、功能定制，还是技术咨询，都欢迎联系沟通。",
            },
            {
              type: "divider",
            },
            {
              type: "paragraph",
              content: "**联系方式**：",
            },
            {
              type: "list",
              items: [
                "邮箱：联系开发者获取技术支持或商务合作",
                "在线客服：网站右下角在线聊窗口直接留言",
              ],
              ordered: false,
            },
            {
              type: "divider",
            },
            {
              type: "paragraph",
              content: "我看到了千万种可能，但只能做其中 1-2，而你们，才是那千千万万。",
            },
          ],
        },
      },
    ],
  },
];
