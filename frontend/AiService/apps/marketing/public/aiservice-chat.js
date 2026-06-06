/**
 * AIService Chat — 智能客服悬浮框
 * ================================
 * 轻量级独立 JS 脚本，为任意网站添加智能客服悬浮按钮和聊天对话框。
 * 无外部依赖，下载后使用 <script> 标签引入即可。
 *
 * ── 用法 ──────────────────────────────────────
 *
 *   <!-- 方式 A：data 属性配置（推荐） -->
 *   <script
 *     src="https://your-domain.com/aiservice-chat.js"
 *     data-app-id="app_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
 *     data-api-base-url="https://your-portal-domain.com"
 *   ></script>
 *
 *   <!-- 方式 B：全局对象配置 -->
 *   <script>
 *     window.AIServiceChat = {
 *       appId:       'app_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx',
 *       apiBaseUrl:  'https://your-portal-domain.com',
 *       title:       '在线咨询',   // 按钮文字，默认 "在线咨询"
 *       position:    'right',     // 按钮位置 left|right，默认 right
 *       user:        { account: 'user-001', name: '张三' },
 *     };
 *   </script>
 *   <script src="https://your-domain.com/aiservice-chat.js"></script>
 *
 * ── 参数 ──────────────────────────────────────
 *
 *   appId       (必填) 应用编码，如 "app_a1042c6d0deb476abe891a914d1f38e2"
 *   apiBaseUrl  (必填) Portal API 地址，脚本会调用 {apiBaseUrl}/api/launch
 *   title       (可选) 悬浮按钮文字，默认 "在线咨询"
 *   position    (可选) 按钮位置 "left" | "right"，默认 "right"
 *
 * ── 访客身份 ──────────────────────────────────
 *
 *   默认自动生成匿名访客并保存在 localStorage，同设备保持同一身份。
 *   如需传入真实用户信息，设置 user 对象：
 *   { account: '用户 ID', name: '用户姓名' }
 */

(function (global) {
  'use strict';

  /* =================================================================
   * 0. 命名空间
   * ================================================================= */
  var NS = 'aiservice-chat';

  /* =================================================================
   * 1. 配置读取
   * ================================================================= */
  var config = {
    appId: '',
    apiBaseUrl: 'https://aiservice.pandorabox.top/portal-api',
    title: '在线咨询',
    position: 'right',
    user: null,
  };

  // 1a. 从 window.AIServiceChat 读取
  if (global.AIServiceChat && typeof global.AIServiceChat === 'object') {
    var cfg = global.AIServiceChat;
    if (cfg.appId)      config.appId      = cfg.appId;
    if (cfg.apiBaseUrl) config.apiBaseUrl = cfg.apiBaseUrl.replace(/\/+$/, '');
    if (cfg.title)      config.title      = cfg.title;
    if (cfg.position)   config.position   = cfg.position;
    if (cfg.user)       config.user       = cfg.user;
  }

  // 1b. 从 data-* 属性覆盖（优先级更高）
  var scriptTag = document.currentScript;
  if (!scriptTag) {
    var scripts = document.getElementsByTagName('script');
    for (var si = scripts.length - 1; si >= 0; si--) {
      if (scripts[si].getAttribute('data-app-id')) {
        scriptTag = scripts[si];
        break;
      }
    }
  }
  if (scriptTag) {
    if (scriptTag.getAttribute('data-app-id'))       config.appId      = scriptTag.getAttribute('data-app-id');
    if (scriptTag.getAttribute('data-api-base-url')) config.apiBaseUrl = scriptTag.getAttribute('data-api-base-url').replace(/\/+$/, '');
    if (scriptTag.getAttribute('data-title'))         config.title      = scriptTag.getAttribute('data-title');
    if (scriptTag.getAttribute('data-position'))      config.position   = scriptTag.getAttribute('data-position');
  }

  // 1c. 兼容营销站点原有 __RUNTIME_CONFIG__ 方式
  if (!config.appId && global.__RUNTIME_CONFIG__ && global.__RUNTIME_CONFIG__.chatAppId) {
    config.appId = global.__RUNTIME_CONFIG__.chatAppId;
  }

  if (!config.appId) {
    console.error('[AIServiceChat] 缺少必填参数 appId。请在 script 标签上设置 data-app-id 或在 window.AIServiceChat 中提供。');
    return;
  }

  /* =================================================================
   * 2. 访客身份管理
   * ================================================================= */
  var USER_KEY = 'aiservice.chat.user';

  function getOrCreateUser() {
    if (config.user && config.user.account && config.user.name) {
      return { account: config.user.account, name: config.user.name };
    }
    try {
      var stored = global.localStorage.getItem(USER_KEY);
      if (stored) {
        var parsed = JSON.parse(stored);
        if (parsed.account && parsed.name) return parsed;
      }
    } catch (_) { /* ignore */ }

    var suffix = Math.random().toString(36).slice(2, 8);
    var user = { account: 'guest-' + suffix, name: '访客' + suffix }; // "访客" + suffix
    try { global.localStorage.setItem(USER_KEY, JSON.stringify(user)); } catch (_) { /* ignore */ }
    return user;
  }

  /* =================================================================
   * 3. DOM 工具
   * ================================================================= */
  function createElement(tag, attrs, children) {
    var el = document.createElement(tag);
    if (attrs) {
      for (var k in attrs) {
        if (!attrs.hasOwnProperty(k)) continue;
        var v = attrs[k];
        if (k === 'className')       el.className  = v;
        else if (k === 'style')       el.style.cssText = v;
        else if (k === 'htmlContent') el.innerHTML = v;
        else if (k.slice(0, 2) === 'on')
          el.addEventListener(k.slice(2).toLowerCase(), v);
        else
          el.setAttribute(k, v);
      }
    }
    if (children) {
      var arr = Array.isArray(children) ? children : [children];
      for (var ci = 0; ci < arr.length; ci++) {
        var child = arr[ci];
        if (typeof child === 'string') el.appendChild(document.createTextNode(child));
        else if (child && child.nodeType) el.appendChild(child);
      }
    }
    return el;
  }

  /* =================================================================
   * 4. CSS 注入
   * ================================================================= */
  function injectStyles() {
    var sid = NS + '-styles';
    if (document.getElementById(sid)) return;

    var side = config.position === 'left' ? 'left' : 'right';
    // prettier-ignore
    var css = [
      '#' + NS + '-button {',
        'position:fixed; bottom:1.5rem; ' + side + ':1.5rem; z-index:2147483646;',
        'display:flex; align-items:center; gap:0.625rem;',
        'padding:0.75rem 1.25rem; border:none; border-radius:9999px;',
        'background:#0969da; color:#fff;',
        'font:600 14px/-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,Helvetica,Arial,sans-serif;',
        'cursor:pointer;',
        'box-shadow:0 4px 12px rgba(0,0,0,0.15);',
        'transition:background .2s,box-shadow .2s,transform .15s;',
        'user-select:none;-webkit-user-select:none;',
      '}',
      '#' + NS + '-button:hover { background:#0550ae; box-shadow:0 6px 20px rgba(0,0,0,0.2); }',
      '#' + NS + '-button:active { transform:scale(.95); }',
      '#' + NS + '-svg { font-size:1.25rem; line-height:1; flex-shrink:0; }',
      '#' + NS + '-label { white-space:nowrap; }',
      '@media(max-width:767px) {',
        '#' + NS + '-label { display:none; }',
        '#' + NS + '-button { padding:.875rem; }',
      '}',
      '#' + NS + '-dialog {',
        'position:fixed; inset:0; z-index:2147483647;',
        'display:none; flex-direction:column; background:#fff;',
        'font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,Helvetica,Arial,sans-serif;',
      '}',
      '#' + NS + '-dialog.is-open { display:flex; }',
      '#' + NS + '-dialog-inner { position:relative; flex:1; overflow:hidden; }',
      '#' + NS + '-iframe { display:block; width:100%; height:100%; border:none; opacity:0; transition:opacity .3s; }',
      '#' + NS + '-iframe.is-loaded { opacity:1; }',
      '#' + NS + '-loading {',
        'position:absolute; inset:0; z-index:1;',
        'display:flex; align-items:center; justify-content:center; background:#fff;',
      '}',
      '#' + NS + '-loading.is-hidden { display:none; }',
      '#' + NS + '-loading-inner { text-align:center; }',
      '#' + NS + '-loading-icon { position:relative; width:4rem; height:4rem; margin:0 auto; display:flex; align-items:center; justify-content:center; }',
      '@keyframes ' + NS + '-ping { 0%{transform:scale(1);opacity:.3} 50%{transform:scale(1.3);opacity:.1} 100%{transform:scale(1);opacity:.3} }',
      '@keyframes ' + NS + '-pulse { 0%{transform:scale(1);opacity:.4} 50%{transform:scale(1.1);opacity:.2} 100%{transform:scale(1);opacity:.4} }',
      '@keyframes ' + NS + '-bounce { 0%,60%,100%{transform:translateY(0)} 30%{transform:translateY(-6px)} }',
      '@keyframes ' + NS + '-fadeIn { from{opacity:0;transform:translateY(8px)} to{opacity:1;transform:translateY(0)} }',
      '.' + NS + '-ping-ring { position:absolute; inset:0; border-radius:1rem; background:rgba(59,130,246,.15); animation:' + NS + '-ping 2s ease-in-out infinite; }',
      '.' + NS + '-pulse-ring { position:absolute; inset:.5rem; border-radius:.75rem; background:rgba(59,130,246,.2); animation:' + NS + '-pulse 2s ease-in-out infinite; }',
      '.' + NS + '-chat-svg { font-size:2rem; line-height:1; }',
      '.' + NS + '-loading-text { margin-top:1.5rem; font-size:15px; font-weight:500; color:#1f2328; }',
      '.' + NS + '-loading-dots { display:flex; align-items:center; justify-content:center; gap:.25rem; margin-top:.5rem; }',
      '.' + NS + '-loading-dot { width:.375rem; height:.375rem; border-radius:50%; background:#3b82f6; animation:' + NS + '-bounce 1.2s ease-in-out infinite; }',
      '.' + NS + '-loading-dot:nth-child(2) { animation-delay:.15s; }',
      '.' + NS + '-loading-dot:nth-child(3) { animation-delay:.3s; }',
      '#' + NS + '-error { position:absolute; inset:0; z-index:2; display:none; align-items:center; justify-content:center; background:#fff; }',
      '#' + NS + '-error.is-show { display:flex; }',
      '.' + NS + '-error-inner { max-width:20rem; text-align:center; animation:' + NS + '-fadeIn .3s ease-out; }',
      '.' + NS + '-error-icon { width:3rem;height:3rem; margin:0 auto; display:flex; align-items:center; justify-content:center; border-radius:50%; background:#fef2f2; color:#dc2626; }',
      '.' + NS + '-error-icon svg { width:1.5rem;height:1.5rem; fill:none; stroke:currentColor; stroke-width:2; stroke-linecap:round;stroke-linejoin:round; }',
      '.' + NS + '-error-title { margin-top:1rem; font-size:15px; font-weight:500; color:#1f2328; }',
      '.' + NS + '-error-msg { margin-top:.5rem; font-size:13px; line-height:1.6; color:#656d76; }',
      '.' + NS + '-error-btn { display:inline-flex; align-items:center; height:2.25rem; margin-top:1rem; padding:0 1rem; border:none; border-radius:.5rem; background:#0969da; color:#fff; font-size:13px; font-weight:600; cursor:pointer; transition:background .2s; }',
      '.' + NS + '-error-btn:hover { background:#0550ae; }',
      '#' + NS + '-close { position:absolute; z-index:10; display:flex; align-items:center; justify-content:center; width:1.75rem; height:1.75rem; border:none; border-radius:50%; background:rgba(0,0,0,.35); color:rgba(255,255,255,.9); font-size:1.125rem; line-height:1; cursor:pointer; backdrop-filter:blur(4px);-webkit-backdrop-filter:blur(4px); transition:background .2s; }',
      '#' + NS + '-close:hover { background:rgba(0,0,0,.55); }',
      '@media(min-width:768px) {',
        '#' + NS + '-dialog { top:auto; ' + side + ':1.5rem; bottom:5.5rem; left:auto; width:680px; height:600px; border-radius:.75rem; box-shadow:0 8px 32px rgba(0,0,0,.18); }',
        '#' + NS + '-dialog-inner { border-radius:.75rem; }',
        '#' + NS + '-close { right:.25rem; top:.25rem; width:1.5rem; height:1.5rem; font-size:1rem; }',
      '}',
      '@media(max-width:767px) {',
        '#' + NS + '-close { top:.5rem; right:.5rem; }',
      '}',
    ].join('\n');

    var style = document.createElement('style');
    style.id = sid;
    style.textContent = css;
    document.head.appendChild(style);
  }

  /* =================================================================
   * 5. UI 构建
   * ================================================================= */
  function buildUI() {
    var button = createElement('button', {
      id: NS + '-button',
      type: 'button',
      'aria-label': config.title,
    }, [
      createElement('span', { id: NS + '-svg', 'aria-hidden': 'true' }, ['💬']),
      createElement('span', { id: NS + '-label' }, [config.title]),
    ]);

    var dialog = createElement('div', { id: NS + '-dialog' }, [
      createElement('button', { id: NS + '-close', type: 'button', 'aria-label': '关闭' }, [ // "关闭"
        createElement('span', { 'aria-hidden': 'true' }, ['✕']),
      ]),
      createElement('div', { id: NS + '-dialog-inner' }, [
        createElement('div', { id: NS + '-loading' }, [
          createElement('div', { className: NS + '-loading-ct' }, [
            createElement('div', { className: NS + '-loading-icon' }, [
              createElement('div', { className: NS + '-ping-ring' }),
              createElement('div', { className: NS + '-pulse-ring' }),
              createElement('span', { className: NS + '-chat-svg', 'aria-hidden': 'true' }, ['💬']),
            ]),
            createElement('p', { className: NS + '-loading-text' }, ['正在连接客服']), // "正在连接客服"
            createElement('div', { className: NS + '-loading-dots' }, [
              createElement('span', { className: NS + '-loading-dot' }),
              createElement('span', { className: NS + '-loading-dot' }),
              createElement('span', { className: NS + '-loading-dot' }),
            ]),
          ]),
        ]),
        createElement('div', { id: NS + '-error' }, [
          createElement('div', { className: NS + '-error-inner' }, [
            createElement('div', { className: NS + '-error-icon' }, [
              createElement('svg', {
                viewBox: '0 0 24 24',
                htmlContent: '<path d="M12 9v2m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z"/>',
              }),
            ]),
            createElement('p', { className: NS + '-error-title' }, ['连接失败']), // "连接失败"
            createElement('p', { className: NS + '-error-msg', id: NS + '-error-msg' }),
            createElement('button', { className: NS + '-error-btn', type: 'button', id: NS + '-retry-btn' }, ['重试']), // "重试"
          ]),
        ]),
        createElement('iframe', {
          id: NS + '-iframe',
          name: NS + '-frame',
          title: config.title,
          allow: 'microphone; camera',
        }),
      ]),
    ]);

    document.body.appendChild(button);
    document.body.appendChild(dialog);
  }

  /* =================================================================
   * 6. 核心交互
   * ================================================================= */
  function getEls() {
    return {
      btn:    document.getElementById(NS + '-button'),
      dialog: document.getElementById(NS + '-dialog'),
      load:   document.getElementById(NS + '-loading'),
      err:    document.getElementById(NS + '-error'),
      errMsg: document.getElementById(NS + '-error-msg'),
      retry:  document.getElementById(NS + '-retry-btn'),
      frame:  document.getElementById(NS + '-iframe'),
      close:  document.getElementById(NS + '-close'),
    };
  }

  function openChat() {
    var els = getEls();
    if (!els.dialog) return;

    // Lock background scroll (mobile)
    var sy = global.scrollY;
    document.body.style.position = 'fixed';
    document.body.style.top = '-' + sy + 'px';
    document.body.style.width = '100%';
    document.body.style.overflow = 'hidden';

    els.dialog.classList.add('is-open');
    els.load.classList.remove('is-hidden');
    els.err.classList.remove('is-show');
    els.frame.classList.remove('is-loaded');
    els.frame.src = 'about:blank';

    doLaunch();
  }

  function closeChat() {
    var els = getEls();
    if (!els.dialog) return;

    var sy = parseInt(document.body.style.top || '0', 10) * -1;
    document.body.style.position = '';
    document.body.style.top = '';
    document.body.style.width = '';
    document.body.style.overflow = '';
    global.scrollTo(0, sy);

    els.dialog.classList.remove('is-open');
    els.frame.src = 'about:blank';
    els.load.classList.remove('is-hidden');
    els.frame.classList.remove('is-loaded');
    els.err.classList.remove('is-show');
  }

  function doLaunch() {
    var els = getEls();
    var user = getOrCreateUser();
    var xhr = new XMLHttpRequest();
    xhr.open('POST', config.apiBaseUrl + '/api/launch', true);
    xhr.setRequestHeader('Content-Type', 'application/json');

    xhr.onreadystatechange = function () {
      if (xhr.readyState !== 4) return;
      if (xhr.status >= 200 && xhr.status < 300) {
        try {
          var data = JSON.parse(xhr.responseText);
          if (data.redirectUrl) {
            els.frame.src = data.redirectUrl;
          } else {
            showError('服务响应异常，请稍后重试。'); // "服务响应异常，请稍后重试。"
          }
        } catch (_) {
          showError('服务响应解析失败，请稍后重试。'); // "服务响应解析失败，请稍后重试。"
        }
      } else {
        try {
          var err = JSON.parse(xhr.responseText);
          showError(err.error || '认证请求失败 (' + xhr.status + ')');
        } catch (_) {
          showError('认证请求失败 (' + xhr.status + ')');
        }
      }
    };

    xhr.onerror = function () {
      showError('无法连接客服服务，请稍后重试。'); // "无法连接客服服务，请稍后重试。"
    };

    xhr.send(JSON.stringify({
      account:  user.account,
      userName: user.name,
      appId:    config.appId,
    }));
  }

  function showError(msg) {
    var els = getEls();
    els.load.classList.add('is-hidden');
    els.errMsg.textContent = msg || '无法连接客服服务，请稍后重试。';
    els.err.classList.add('is-show');
  }

  function bindEvents() {
    var els = getEls();
    if (!els.btn) return;

    els.btn.addEventListener('click', openChat);
    els.close.addEventListener('click', closeChat);

    els.frame.addEventListener('load', function () {
      if (els.frame.src === 'about:blank' || els.frame.src === '') return;
      els.load.classList.add('is-hidden');
      els.err.classList.remove('is-show');
      els.frame.classList.add('is-loaded');
    });

    els.retry.addEventListener('click', function () {
      els.load.classList.remove('is-hidden');
      els.err.classList.remove('is-show');
      doLaunch();
    });

    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape' && els.dialog.classList.contains('is-open')) {
        closeChat();
      }
    });
  }

  /* =================================================================
   * 7. 启动
   * ================================================================= */
  function init() {
    if (document.getElementById(NS + '-button')) return;
    function boot() { injectStyles(); buildUI(); bindEvents(); }
    if (document.readyState === 'loading') {
      document.addEventListener('DOMContentLoaded', boot);
    } else {
      boot();
    }
  }

  init();
})(typeof window !== 'undefined' ? window : this);
