/**
 * ExternalLink 插件 — 动态加载示例
 *
 * 格式: IIFE + window.__registerPlugin()
 * 用途: 渲染外部链接卡片（标题、描述、缩略图、打开按钮）
 *
 * 使用方式:
 *   通过后台 API POST /api/ConversationPlugins 创建，
 *   sourceCode 字段填入此文件内容（或构建后的压缩版本）。
 *
 * LLM 提示词:
 *   当返回外部链接时使用 external-link 类型，
 *   格式：{"type":"external-link","content":{"title":"...","url":"...","description":"...","thumbnail":"..."}}
 *   直接输出纯 JSON，不要 markdown 代码块。
 */
(function () {
  // ---- 安全工具函数 ----

  /** HTML 文本转义，防止 XSS */
  function escapeHtml(str) {
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  /** HTML 属性值转义 */
  function escapeAttr(str) {
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;");
  }

  /** URL 安全校验：只允许 https: / http: 协议 */
  function safeUrl(raw) {
    try {
      var url = new URL(raw);
      if (url.protocol === "https:" || url.protocol === "http:") {
        return raw;
      }
    } catch (e) {
      // URL 解析失败，视为不安全
    }
    return null;
  }

  // ---- 插件注册 ----

  window.__registerPlugin({
    id: "plugin.external-link",
    name: "外部链接插件",
    messageTypes: ["external-link"],

    render: function (message) {
      var data = message.content;
      var title = data.title || "";
      var url = data.url || "";
      var description = data.description;
      var thumbnail = data.thumbnail;
      var validatedUrl = safeUrl(url);

      // URL 无效时的 fallback 渲染
      if (!validatedUrl) {
        return (
          '<div class="plugin-external-link" style="isolation:isolate">' +
            '<div style="border:1px solid #d0d7de;border-radius:6px;padding:12px;display:flex;align-items:center;gap:8px">' +
              '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#cf222e" stroke-width="2">' +
                '<path d="M12 9v2m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" stroke-linecap="round" stroke-linejoin="round"/>' +
              "</svg>" +
              '<span style="font-size:13px;color:#656d76">链接不可用</span>' +
            "</div>" +
          "</div>"
        );
      }

      // 正常渲染
      return (
        '<div class="plugin-external-link" style="isolation:isolate">' +
          '<div style="border:1px solid #d0d7de;border-radius:6px;padding:12px">' +

            // 标题行
            '<div style="display:flex;align-items:center;gap:8px">' +
              '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#0969da" stroke-width="2">' +
                '<path d="M10 6H6a2 2 0 00-2 2v10a2 2 0 002 2h10a2 2 0 002-2v-4M14 4h6m0 0v6m0-6L10 14" stroke-linecap="round" stroke-linejoin="round"/>' +
              "</svg>" +
              '<h3 style="margin:0;font-size:14px;font-weight:600;color:#1f2328">' +
                escapeHtml(title) +
              "</h3>" +
            "</div>" +

            // 描述
            (description
              ? '<p style="margin:6px 0 0;font-size:12px;line-height:20px;color:#656d76">' +
                  escapeHtml(description) +
                "</p>"
              : "") +

            // 缩略图
            (thumbnail
              ? '<img src="' + escapeAttr(thumbnail) + '" alt="' + escapeAttr(title) + '" ' +
                  'style="margin-top:8px;max-height:120px;width:100%;object-fit:cover;border-radius:4px" />'
              : "") +

            // 打开链接按钮
            '<a href="' + escapeAttr(validatedUrl) + '" ' +
              'target="_blank" rel="noopener noreferrer" ' +
              'style="display:inline-flex;align-items:center;gap:4px;margin-top:8px;padding:4px 10px;font-size:12px;color:#1f2328;border:1px solid #d0d7de;border-radius:4px;text-decoration:none;transition:background-color 0.15s" ' +
              'onmouseover="this.style.backgroundColor=\'#f6f8fa\'" ' +
              'onmouseout="this.style.backgroundColor=\'transparent\'">' +
              "打开链接" +
            "</a>" +

          "</div>" +
        "</div>"
      );
    },
  });
})();
