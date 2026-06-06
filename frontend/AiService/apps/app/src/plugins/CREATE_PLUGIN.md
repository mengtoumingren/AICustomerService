# 如何创建一个消息插件

## 架构说明

插件是独立的 JS 文件（IIFE 格式），通过 `window.__registerPlugin()` 自注册。插件源码存储在后台数据库，前端在聊天页面初始化时从 API 获取源码，通过 Blob URL 动态加载执行。

插件不依赖 React、Tailwind 等前端框架 — 渲染函数返回 HTML 字符串，直接通过 `dangerouslySetInnerHTML` 插入 DOM。

## 1. 创建插件 JS 文件

在任意独立项目中创建插件 JS 文件，格式如下：

```js
// your-plugin.js
(function () {
  window.__registerPlugin({
    id: "plugin.your-card",
    name: "你的卡片插件",
    messageTypes: ["your-card"],

    render: function (message) {
      var data = message.content;

      if (!data.title) {
        return '<div style="color:#999;padding:8px">数据无效</div>';
      }

      return (
        '<div style="isolation:isolate">' +
          '<div style="border:1px solid #d0d7de;border-radius:6px;padding:12px">' +
            '<h3 style="margin:0 0 4px;font-size:14px;font-weight:600">' +
              escapeHtml(data.title) +
            "</h3>" +
            (data.description
              ? '<p style="margin:0;font-size:12px;color:#656d76">' +
                escapeHtml(data.description) +
                "</p>"
              : "") +
          "</div>" +
        "</div>"
      );
    },
  });

  /**
   * 简单的 HTML 转义，防止 XSS
   */
  function escapeHtml(str) {
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }
})();
```

### 关键约束

| 要求 | 说明 |
|------|------|
| 格式 | 必须是 IIFE（自执行函数），不能是 ES module |
| 注册 | 内部必须调用 `window.__registerPlugin()` |
| render 返回值 | **必须是 HTML 字符串**，不能是 JSX |
| messageTypes | 与 LLM 提示词约定的 type 值一致 |
| 安全性 | 所有动态文本必须经过 `escapeHtml()` 转义 |
| 交互方式 | 使用 data-attribute + 事件委托，**不要使用 `insertFn.toString()` 嵌入 onclick** |

## 2. 在本地测试插件

在浏览器控制台直接模拟注册进行测试：

```js
window.__registerPlugin({
  id: "plugin.test",
  name: "测试插件",
  messageTypes: ["test-card"],
  render: function (msg) {
    return "<div>Hello, " + JSON.stringify(msg.content) + "</div>";
  },
});
```

## 3. 通过后台 API 创建插件

调用后端 API 创建插件记录：

```bash
POST /api/ConversationPlugins
Content-Type: application/json

{
  "appId": "your-app-id",
  "name": "卡片插件",
  "description": "展示自定义卡片消息",
  "prompt": "当需要展示卡片信息时，返回 {"type":"your-card","content":{"title":"...","description":"..."}}。直接输出纯 JSON，不要 markdown 代码块。",
  "sourceCode": "(function() { window.__registerPlugin({...}) })();",
  "messageTypes": ["your-card"]
}
```

参数说明：

| 字段 | 说明 |
|------|------|
| `appId` | 所属应用 ID |
| `name` | 插件名称 |
| `description` | 插件描述（可选） |
| `prompt` | LLM 提示词，告诉 LLM 何时返回该类型及格式 |
| `sourceCode` | 插件 JS 源码（IIFE 格式） |
| `messageTypes` | 该插件处理的消息类型列表 |

## 4. 编写 LLM 提示词

插件的 `prompt` 会在每次对话时自动作为 system 消息注入 Agent 的 History。需要让 LLM 按约定返回 JSON：

```
当满足 XXX 条件时，返回以下 JSON 格式（直接输出纯 JSON，不要 markdown 代码块）：
{"type":"your-card","content":{"title":"...","description":"..."}}
```

## 5. 验证

- 启动 dev server，在聊天中触发对应场景
- 控制台可查看插件加载日志
- 后端 LLM 返回 `{"type":"your-card","content":{...}}` 被包裹为 `{messageType:"text", content:"..."}`
- 前端解析器自动识别 `your-card` 类型并调用插件渲染

## 参考

- `src/plugins/message-renderer.tsx` — 渲染入口，处理插件返回值
- `src/plugins/usePluginManager.ts` — 插件加载逻辑
- 样式不限定框架，使用内联样式 + `isolation: isolate`
- 交互操作（打开链接等）使用 `<a target="_blank">`
- 所有动态文本必须 `escapeHtml()` 转义

## 6. 事件总线：交互模式

插件可以通过事件总线与页面交互。当前支持的 action：
- `"insert-content"`：将内容注入到消息输入框
  - **客户聊天页面**：自动作为消息发送
  - **客服工作台**：注入到回复输入框，不自动发送

### 简单交互：按钮 → 注入内容

对于简单的按钮点击交互，使用 data-attribute 传递数据，`onclick` 直接调用 `window.__pluginEventBus.emit()`：

```js
(function () {
  window.__registerPlugin({
    id: "plugin.confirm-order",
    name: "订单确认",
    messageTypes: ["confirm-order"],
    render: function (message) {
      var data = message.content;
      var payload = JSON.stringify({ type: "order", content: data });
      var encodedPayload = escapeAttr(payload);

      return (
        '<div style="isolation:isolate">' +
          '<div style="border:1px solid #d0d7de;border-radius:6px;padding:12px">' +
            '<h3 style="margin:0 0 4px;font-size:14px;font-weight:600">' +
              '确认订单 #' + escapeHtml(data.orderId) +
            "</h3>" +
            '<button onclick="window.__pluginEventBus.emit(\'insert-content\', this.getAttribute(\'data-payload\'))" ' +
              'data-payload="' + encodedPayload + '" ' +
              'style="padding:6px 12px;background:#0969da;color:#fff;border:none;border-radius:4px;cursor:pointer"' +
            ">" +
              "发送订单信息" +
            "</button>" +
          "</div>" +
        "</div>"
      );
    },
  });

  function escapeHtml(str) {
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function escapeAttr(str) {
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;");
  }
})();
```

### 复杂交互：表单（含状态保持）

当插件包含表单输入（input/textarea/select）时，需要注意：

1. React 的 `dangerouslySetInnerHTML` 在重新渲染时会重建 DOM，导致用户已输入的表单内容丢失
2. 使用 `window.__formState` 在每次 input 变化时保存表单状态
3. `render()` 中从 `window.__formState` 恢复之前保存的值

完整示例（工单表单）：

```js
(function () {
  function escapeHtml(str) {
    return String(str).replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;").replace(/'/g, "&#39;");
  }
  function escapeAttr(str) {
    return String(str).replace(/&/g, "&amp;").replace(/"/g, "&quot;").replace(/'/g, "&#39;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
  }

  // 全局表单状态管理（key = 表单ID，value = { fieldName: value }）
  window.__formState = window.__formState || {};

  // 事件委托：监听所有 input 变化，实时保存到 __formState
  document.body.addEventListener("input", function (e) {
    var form = e.target.closest("[data-ticket-form]");
    if (!form) return;
    var formId = form.id;
    window.__formState[formId] = window.__formState[formId] || {};
    window.__formState[formId][e.target.name] = e.target.value;
  });

  // 事件委托：监听提交按钮
  document.body.addEventListener("click", function (e) {
    var btn = e.target.closest("[data-submit-form]");
    if (!btn) return;
    var formId = btn.getAttribute("data-submit-form");
    var form = document.getElementById(formId);
    if (!form) return;
    var els = form.querySelectorAll("input, textarea, select");
    var data = {};
    var valid = true;
    var firstInvalid = null;

    for (var i = 0; i < els.length; i++) {
      var el = els[i];
      data[el.name] = el.value;
      if (el.hasAttribute("required") && !el.value.trim()) {
        valid = false;
        if (!firstInvalid) firstInvalid = el;
        el.style.borderColor = "#cf222e";
      } else {
        el.style.borderColor = "#d0d7de";
      }
    }

    if (!valid) {
      if (firstInvalid) firstInvalid.focus();
      return;
    }

    // 组装文本输出
    var output = "📋 " + (data._title || "") + "\n";
    for (var k in data) {
      if (data.hasOwnProperty(k) && k !== "_title") {
        output += "\n**" + k + "**：" + data[k];
      }
    }

    if (typeof window.__pluginEventBus !== "undefined") {
      window.__pluginEventBus.emit("insert-content", output);
    }

    // 提交后清除保存的状态，下次 render 会得到空白表单
    delete window.__formState[formId];
  });

  window.__registerPlugin({
    id: "plugin.ticket-form",
    name: "工单表单插件",
    messageTypes: ["ticket-form"],
    render: function (message, context) {
      var data = message.content;
      var title = data.title || "提交工单";
      var fields = data.fields || [];
      var submitLabel = data.submitLabel || "提交";
      var formId = "ticket-form-" + message.id;

      // 获取之前保存的表单状态
      var savedState = window.__formState[formId] || {};

      var fieldsHtml = "";
      for (var i = 0; i < fields.length; i++) {
        var field = fields[i];
        var label = field.label || "";
        var name = field.name || "field_" + i;
        var type = field.type || "text";
        var required = field.required ? "required" : "";
        var requiredMark = field.required ? '<span style="color:#cf222e;margin-left:2px">*</span>' : "";
        var fieldId = formId + "-" + name;
        var savedValue = savedState[name] || "";

        fieldsHtml += '<div style="margin-bottom:10px">' +
          '<label for="' + escapeAttr(fieldId) + '" style="display:block;font-size:13px;font-weight:600;margin-bottom:4px;color:#24292f">' +
          escapeHtml(label) + requiredMark + '</label>';

        if (type === "textarea") {
          fieldsHtml += '<textarea id="' + escapeAttr(fieldId) + '" name="' + escapeAttr(name) + '" ' + required + ' ' +
            'style="width:100%;box-sizing:border-box;padding:6px 8px;font-size:13px;border:1px solid #d0d7de;border-radius:4px;min-height:72px;resize:vertical;font-family:inherit" ' +
            'placeholder="请输入' + escapeHtml(label) + '">' + escapeHtml(savedValue) + '</textarea>';
        } else if (type === "select" && field.options) {
          fieldsHtml += '<select id="' + escapeAttr(fieldId) + '" name="' + escapeAttr(name) + '" ' + required + ' ' +
            'style="width:100%;box-sizing:border-box;padding:6px 8px;font-size:13px;border:1px solid #d0d7de;border-radius:4px;background:#fff">' +
            '<option value="">请选择</option>';
          for (var j = 0; j < field.options.length; j++) {
            var selected = field.options[j] === savedValue ? ' selected' : '';
            fieldsHtml += '<option value="' + escapeAttr(field.options[j]) + '"' + selected + '>' + escapeHtml(field.options[j]) + '</option>';
          }
          fieldsHtml += '</select>';
        } else {
          fieldsHtml += '<input type="' + escapeAttr(type) + '" id="' + escapeAttr(fieldId) + '" name="' + escapeAttr(name) + '" ' + required + ' ' +
            'style="width:100%;box-sizing:border-box;padding:6px 8px;font-size:13px;border:1px solid #d0d7de;border-radius:4px" ' +
            'placeholder="请输入' + escapeHtml(label) + '" value="' + escapeAttr(savedValue) + '" />';
        }

        fieldsHtml += '</div>';
      }

      return '<div style="isolation:isolate;border:1px solid #d0d7de;border-radius:8px;padding:16px;background:#fff;max-width:400px" id="' + escapeAttr(formId) + '" data-ticket-form>' +
        '<div style="font-size:15px;font-weight:600;color:#1f2328;margin-bottom:12px;padding-bottom:8px;border-bottom:1px solid #d8dee4">' +
        escapeHtml(title) + '</div>' +
        '<form id="__form_' + escapeAttr(formId) + '" onsubmit="return false">' +
        '<input type="hidden" name="_title" value="' + escapeAttr(title) + '" />' +
        fieldsHtml +
        '<button type="button" data-submit-form="__form_' + escapeAttr(formId) + '" ' +
          'style="width:100%;padding:8px 16px;font-size:14px;font-weight:600;background:#0969da;color:#fff;border:none;border-radius:6px;cursor:pointer;margin-top:4px"' +
          'onmouseover="this.style.background=\'#0550ae\'" onmouseout="this.style.background=\'#0969da\'">' +
        escapeHtml(submitLabel) + '</button>' +
        '</form>' +
        '</div>';
    }
  });
})();
```

#### 表单插件的关键约定

| 属性 | 用途 |
|------|------|
| `data-ticket-form` | 标记外层的表单容器，用于 input 事件委托 |
| `data-submit-form` | 标记提交按钮，值为对应的 `<form id>` |
| `window.__formState` | 全局表单状态存储，key = 容器 ID |
| `form id="__form_{containerId}"` | 表单元素的 ID，与 `data-submit-form` 对应 |
| `message.id` | 每个消息的唯一 ID，用于构造表单唯一标识 |

### 在 React 插件中使用

通过 `context.eventBus.emit("insert-content", rawJsonString)` 发布事件：

```tsx
render(message, context) {
  return (
    <button onClick={() => context.eventBus?.emit("insert-content", message.rawContent ?? "")}>
      插入内容
    </button>
  );
}
```

### 注意事项

- **必须检查可用性**：在 React 插件中使用 `context.eventBus?.emit()`（可选链），在脚本插件中检查 `typeof window.__pluginEventBus !== "undefined"`
- **不要使用 `fn.toString()` 嵌入 onclick**：闭包中的变量在序列化后会丢失作用域，且函数体过长时会被浏览器截断导致点击无响应。改为 data-attribute 传递数据，onclick 中通过 `this.getAttribute()` 读取，或使用事件委托模式
- **事件委托**：对于复杂表单，优先使用 `document.body.addEventListener` 事件委托，避免 inline onclick 的局限性
- **表单状态保持**：React 重建 DOM 会导致 input 值丢失，必须使用 `window.__formState` 保存用户输入
- 客服工作台收到 `"insert-content"` 事件后，内容注入到回复输入框（不自动发送）
- 客户聊天页面收到 `"insert-content"` 事件后，自动作为消息发送
- `setContent` 会替换输入框的全部内容（不是追加）
