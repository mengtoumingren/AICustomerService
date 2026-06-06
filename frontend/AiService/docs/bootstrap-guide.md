# 基础框架搭建说明

## 当前范围

首期仅搭建登录后业务 App，不包含营销页。前端通过 pnpm workspace 组织，便于后续按需追加独立客户端或公开站点。

## 目录职责

- apps/app: 业务后台应用，负责路由、页面编排和领域接口接入。
- packages/tokens: 颜色、间距、字号、圆角、阴影等设计令牌来源。
- packages/ui: 共享基础组件，禁止直接硬编码色值与尺寸。
- packages/utils: 轻量工具函数。
- packages/config: 工程配置预设，统一 ESLint、Stylelint 和 Tailwind。

## 初始化顺序

1. 安装根依赖与应用依赖。
2. 先验证 tokens、ui、utils 可以被 app 正常引用。
3. 跑通 AppShell 和首页骨架。
4. 再按领域接入 identity、teams、applications、knowledgebase、conversation、agents 六类 client。

## 建议的后续接入顺序

1. 鉴权与会话管理。
2. 团队管理与应用切换。
3. 应用配置与知识库。
4. 服务管理与服务对话。
5. SignalR 和流式 AI 调用。
