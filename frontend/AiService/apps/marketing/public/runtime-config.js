window.__RUNTIME_CONFIG__ = {
  getStartedUrl: "/docs/user-guide/admin/overview",
  chatAppId: "app_a1042c6d0deb476abe891a914d1f38e2",
};

// aiservice-chat.js 配置
window.AIServiceChat = {
  appId: window.__RUNTIME_CONFIG__.chatAppId,
  // 开发环境走 Vite proxy，生产环境由反向代理处理 /portal-api/*
  apiBaseUrl: window.location.origin + '/portal-api',
  title: '在线咨询',
  position: 'right',
};
