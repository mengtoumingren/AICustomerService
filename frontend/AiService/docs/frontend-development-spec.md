# 前端开发规范文档

## 1. 技术栈

- Monorepo: pnpm workspace
- App: React 19 + Vite
- 样式: Tailwind CSS + CSS Variables
- 组件基础: 自建共享组件层，后续可接入 shadcn/ui 或 Radix primitives
- 数据层: 首期按 REST 网关 client 组织

## 2. 设计令牌

所有颜色、间距、字号、圆角和阴影必须来自 packages/tokens。

### 色彩

- accent: #0969da
- accent-hover: #0550ae
- accent-muted: #ddf4ff
- success: #1a7f37
- danger: #cf222e
- warning: #9a6700
- neutral: #57606a
- canvas-default: #ffffff
- canvas-subtle: #f6f8fa
- border-default: #d0d7de
- border-muted: #eaeef2
- fg-default: #1f2328
- fg-muted: #656d76
- fg-subtle: #8c959f

### 间距

仅允许使用 4, 8, 16, 24, 32 五档。新增尺寸必须先更新 tokens。

### 字号

仅允许使用 11, 12, 14, 16, 24 五档。

## 3. 样式约束

- 禁止在组件中直接写十六进制颜色值。
- 禁止出现非 8px 体系的布局间距，4px 仅限极小间距。
- 表格与列表默认使用 GitHub 风格的分隔列表，而不是厚重网格表格。
- 悬浮阴影仅用于浮层，不用于普通卡片。
- Primary、Secondary、Danger、Ghost 四类按钮必须复用共享 Button 组件。

## 4. 组件分层

- 页面层: 只负责页面组合与领域状态，不直接定义设计规则。
- 共享组件层: 承载 Button、Card、PageHeader、StatusBadge、AppShell 等基础组件。
- 业务组件层: 后续按 TeamTable、ApplicationSwitcher、KnowledgeTree、ConversationPane 等领域组件扩展。
- 令牌层: 提供唯一的视觉来源。

## 5. 接口分层

所有请求统一走网关域名，并按领域拆分 client：

- identity
- teams
- applications
- agents
- knowledgebase
- conversation

页面不得直接拼接接口路径字符串。统一在 client 层封装。

## 6. 状态管理

- 服务端状态优先放在查询缓存层。
- 页面瞬时 UI 状态可保留在组件内部。
- 跨页面但非服务端状态，后续优先使用轻量状态库，不引入重量级全局方案。

## 7. 命名规范

- React 组件使用 PascalCase。
- hooks 使用 use 前缀。
- 样式类优先通过 Tailwind utilities 组合，不新增无意义的全局 class。
- 组件 props 命名要表达语义，例如 tone、variant、selectedApplication。

## 8. 交互基线

- 列表行高优先 40px 左右的紧凑点击区域。
- 输入框和按钮默认高度 32px。
- 焦点态统一使用 accent 边框与 3px 外环。
- 空状态、错误状态、加载状态必须在页面层显式设计。

## 9. 质量门槛

提交前至少执行：

```bash
pnpm lint
pnpm typecheck
pnpm build
```

## 10. 首期范围约束

本阶段不包含：

- 营销页
- 支付计费
- 完整人工客服闭环
- 精细 RBAC
- 品牌定制化客户端

## 11. 消息插件开发

### 11.1 概述

消息插件系统用于扩展聊天消息的展示形态。每种消息类型（如外部链接、订单卡片、图表）由独立插件管理。

插件是独立的 JS 文件（IIFE 格式），通过 `window.__registerPlugin()` 自注册。插件源码存储在后台 Conversation.Host 的数据库中，前端在聊天页面初始化时通过 API 获取源码，通过 Blob URL 动态加载执行。

### 11.2 核心接口

**前端 PluginManager（React 侧）：**

```typescript
// src/plugins/plugin-interface.ts

export interface IMessagePlugin {
  readonly id: string;               // 唯一标识，如 "plugin.external-link"
  readonly name: string;             // 中文名称
  readonly messageTypes: string[];   // 处理的消息类型列表
  render(message: RenderableMessage, context: RenderContext): ReactNode | string;
  handleAction?(action: string, data: unknown): void;
}
```

**外部 JS 插件注册数据结构：**

```typescript
// 通过 window.__registerPlugin() 传入的原始格式
export type ScriptPluginData = {
  id: string;
  name: string;
  messageTypes: string[];
  render: (message: RenderableMessage) => string;  // 必须返回 HTML 字符串
};
```

### 11.3 消息解析流程

后端 LLM 回复统一存储为 `{"messageType":"text","content":"..."}`，插件的结构化 JSON 被序列化后嵌在 content 中：

```
后端存储:   {"messageType":"text","content":"{\"type\":\"external-link\",\"content\":{...}}"}
                    ↓
parseConversationMessageContent() 一次解析 → { messageType:"text", content: "..." }
                    ↓
检测到 content 为嵌套 JSON 且有 type/messageType 字段 → 二次解析
                    ↓
         { messageType:"external-link", content: { title, url, ... } }
                    ↓
         PluginManager 根据 messageType 找到对应插件 → 调用 render()
```

### 11.4 创建新插件

插件是独立于前端项目的 JS 文件，不依赖 React / Tailwind。

**步骤 1：编写插件 JS 文件**

```js
// external-link-plugin.js — IIFE 格式
(function () {
  window.__registerPlugin({
    id: "plugin.external-link",
    name: "外部链接插件",
    messageTypes: ["external-link"],

    render: function (message) {
      var data = message.content;

      // URL 安全校验
      var url = safeUrl(data.url);
      if (!url) {
        return (
          '<div style="border:1px solid #d0d7de;border-radius:6px;padding:12px;color:#999">' +
            "链接不可用" +
          "</div>"
        );
      }

      return (
        '<div style="isolation:isolate">' +
          '<div style="border:1px solid #d0d7de;border-radius:6px;padding:12px">' +
            '<h3 style="margin:0 0 4px;font-size:14px;font-weight:600">' +
              escapeHtml(data.title) +
            "</h3>" +
            (data.description
              ? '<p style="margin:0 0 8px;font-size:12px;color:#656d76">' +
                escapeHtml(data.description) +
                "</p>"
              : "") +
            '<a href="' + escapeAttr(url) + '" target="_blank" rel="noopener noreferrer" ' +
              'style="display:inline-block;padding:4px 12px;font-size:12px;color:#fff;background:#0969da;border-radius:6px;text-decoration:none">' +
              "打开链接" +
            "</a>" +
          "</div>" +
        "</div>"
      );
    },

    function escapeHtml(str) { /* ... */ },
    function escapeAttr(str) { /* ... */ },
    function safeUrl(url) { /* 只允许 https:/http: */ },
  });
})();
```

**步骤 2：通过后端 API 创建插件记录**

```bash
POST /api/ConversationPlugins
Content-Type: application/json

{
  "appId": "your-app-id",
  "name": "外部链接插件",
  "description": "渲染外部链接卡片",
  "prompt": "当返回外部链接时使用 external-link 类型，格式：{\"type\":\"external-link\",\"content\":{\"title\":\"...\",\"url\":\"...\"}}",
  "sourceCode": "(function() { window.__registerPlugin({...}) })();",
  "messageTypes": ["external-link"]
}
```

插件 API：

| 方法 | 路径 | 说明 | 认证 |
|------|------|------|------|
| GET | `/api/ConversationPlugins?appId=` | 获取启用插件列表 | AllowAnonymous |
| POST | `/api/ConversationPlugins` | 创建插件 | PlatformOnly |
| PUT | `/api/ConversationPlugins/{id}` | 更新插件 | PlatformOnly |
| DELETE | `/api/ConversationPlugins/{id}` | 删除插件 | PlatformOnly |

**步骤 3：前端自动加载**

前端无需手动注册。聊天页面初始化时，`usePluginManager(appId)` 自动调用 API 获取插件源码，通过 Blob URL 创建 `<script>` 标签加载执行，插件 IIFE 调用 `window.__registerPlugin()` 完成注册。

### 11.5 样式约定

- 插件使用内联样式（不依赖 Tailwind 或任何前端框架），文件内自包含
- 外层容器建议加 `style={{ isolation: "isolate" }}` 防止样式污染
- 如需使用主题色，通过 CSS 变量继承（`var(--color-accent)`）
- 可内嵌 `<style>` 标签定义样式，注意使用唯一的选择器前缀避免冲突
- 类名使用 BEM 命名：`plugin-{name}__element`

### 11.6 安全约束

- 动态加载的插件通过 `dangerouslySetInnerHTML` 渲染（代码由平台管理员在后台维护，不来自用户输入）
- 插件代码中所有用户/数据源传入的文本必须经过 `escapeHtml()` 转义
- HTML 属性值必须经过 `escapeAttr()` 转义
- 外部链接限定 `https:` / `http:` 协议，使用 `target="_blank" rel="noopener noreferrer"`
- URL 必须通过白名单协议校验，禁止 `javascript:`、`data:` 等协议
- 插件代码由平台管理员维护，不需要运行时沙箱，但代码审查时需要关注 XSS 风险
