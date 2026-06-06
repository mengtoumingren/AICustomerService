import { useCallback, useEffect, useRef, useState } from "react";

import { Button } from "@aiservice/ui";

import type {
  ConversationPluginDto,
  CreateConversationPluginPayload,
  UpdateConversationPluginPayload,
} from "../../features/conversation/api";
import { resolveErrorMessage } from "../../lib/error-message";

type FormMode = "create" | "edit";

type FormData = {
  name: string;
  description: string;
  prompt: string;
  sourceCode: string;
  messageTypes: string;
  isEnabled: boolean;
};

const emptyForm: FormData = {
  name: "",
  description: "",
  prompt: "",
  sourceCode: "",
  messageTypes: "",
  isEnabled: true,
};

function formToCreatePayload(appId: string, form: FormData): CreateConversationPluginPayload {
  return {
    appId,
    name: form.name,
    description: form.description || undefined,
    prompt: form.prompt || undefined,
    sourceCode: form.sourceCode,
    messageTypes: form.messageTypes
      .split(",")
      .map((s) => s.trim())
      .filter(Boolean),
  };
}

function formToUpdatePayload(form: FormData): UpdateConversationPluginPayload {
  return {
    name: form.name,
    description: form.description || undefined,
    prompt: form.prompt || undefined,
    sourceCode: form.sourceCode,
    messageTypes: form.messageTypes
      .split(",")
      .map((s) => s.trim())
      .filter(Boolean),
    isEnabled: form.isEnabled,
  };
}

function pluginToForm(plugin: ConversationPluginDto): FormData {
  return {
    name: plugin.name,
    description: plugin.description ?? "",
    prompt: plugin.prompt ?? "",
    sourceCode: plugin.sourceCode,
    messageTypes: plugin.messageTypes.join(", "),
    isEnabled: plugin.isEnabled,
  };
}

interface MessagePluginEditorProps {
  appId: string;
  mode: FormMode;
  plugin: ConversationPluginDto | null;
  open: boolean;
  onClose: () => void;
  onSaved: () => void;
}

export function MessagePluginEditor({ appId, mode, plugin, open, onClose, onSaved }: MessagePluginEditorProps) {
  const [formData, setFormData] = useState<FormData>(emptyForm);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [sampleJson, setSampleJson] = useState('{\n  "title": "示例标题",\n  "description": "示例描述内容"\n}');
  const [previewHtml, setPreviewHtml] = useState<string | null>(null);
  const [previewError, setPreviewError] = useState<string | null>(null);
  const [showPreview, setShowPreview] = useState(false);
  const [previewLoading, setPreviewLoading] = useState(false);
  const [showGenerator, setShowGenerator] = useState(false);
  const [generating, setGenerating] = useState(false);
  const [genDescription, setGenDescription] = useState("");
  const [genError, setGenError] = useState<string | null>(null);
  useEffect(() => {
    if (open && mode === "edit" && plugin) {
      setFormData(pluginToForm(plugin));
    } else if (open && mode === "create") {
      setFormData(emptyForm);
    }
    setFormError(null);
    setPreviewHtml(null);
    setPreviewError(null);
    setShowPreview(false);
    setShowGenerator(false);
    setSampleJson('{\n  "title": "示例标题",\n  "description": "示例描述内容"\n}');
  }, [open, mode, plugin]);

  function handleChange(field: keyof FormData, value: string | boolean) {
    setFormData((prev) => ({ ...prev, [field]: value }));
  }

  async function handleGenerate() {
    if (!genDescription.trim()) return;
    setGenerating(true);
    setGenError(null);

    try {
      const { generatePlugin } = await import("../../features/agents/api");
      const result = await generatePlugin(appId, genDescription.trim());
      // Auto-fill form fields from generated result
      setFormData((prev) => ({
        ...prev,
        name: result.name,
        description: result.description,
        messageTypes: result.messageTypes.join(", "),
        sourceCode: result.sourceCode,
        prompt: result.prompt,
      }));
      setShowGenerator(false);
      setGenDescription("");
    } catch (error) {
      setGenError(resolveErrorMessage(error, "生成失败，请稍后重试。"));
    } finally {
      setGenerating(false);
    }
  }

  async function handleSave() {
    setFormError(null);

    if (!formData.name.trim()) {
      setFormError("插件名称不能为空。");
      return;
    }

    if (!formData.sourceCode.trim()) {
      setFormError("插件源码不能为空。");
      return;
    }

    setSaving(true);

    try {
      const { createConversationPlugin, updateConversationPlugin } = await import("../../features/conversation/api");

      if (mode === "create") {
        const payload = formToCreatePayload(appId, formData);
        await createConversationPlugin(payload);
      } else if (plugin) {
        const payload = formToUpdatePayload(formData);
        await updateConversationPlugin(plugin.id, payload);
      }

      onSaved();
      onClose();
    } catch (error) {
      setFormError(resolveErrorMessage(error, "保存失败，请稍后重试。"));
    } finally {
      setSaving(false);
    }
  }

  // Refs for auto-preview
  const autoPreviewTimerRef = useRef<number>(0);

  function handleSampleJsonChange(value: string) {
    setSampleJson(value);
    if (!showPreview) return;
    clearTimeout(autoPreviewTimerRef.current);
    autoPreviewTimerRef.current = setTimeout(() => {
      runPreview(formData.sourceCode, value);
    }, 500);
  }

  // Cleanup timer on unmount
  useEffect(() => {
    return () => clearTimeout(autoPreviewTimerRef.current);
  }, []);

  const runPreview = useCallback((src: string, sample: string) => {
    setPreviewHtml(null);
    setPreviewError(null);

    if (!src.trim()) {
      setPreviewError("请先编写插件源码。");
      return;
    }

    let parsedData: unknown;
    try {
      parsedData = JSON.parse(sample);
    } catch {
      setPreviewError("示例数据 JSON 格式不正确，请检查后重试。");
      return;
    }

    setPreviewLoading(true);
    setShowPreview(true);

    let captured: any = null;
    const originalRegister = (window as any).__registerPlugin;

    try {
      (window as any).__registerPlugin = (data: any) => {
        captured = data;
      };
      new Function(src)();

      if (!captured) {
        setPreviewError("插件未调用 window.__registerPlugin()，请检查源码。");
        setPreviewLoading(false);
        return;
      }

      const messageType = captured.messageTypes?.[0] || "preview";
      const html = String(captured.render({ id: 0, type: messageType, content: parsedData }));
      setPreviewHtml(html);
    } catch (e: any) {
      setPreviewError(`执行错误：${e.message}`);
    } finally {
      (window as any).__registerPlugin = originalRegister;
      setPreviewLoading(false);
    }
  }, []);

  const handlePreview = useCallback(() => {
    runPreview(formData.sourceCode, sampleJson);
  }, [formData.sourceCode, sampleJson, runPreview]);

  if (!open) {
    return null;
  }

  return (
    <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
      <div className="flex h-[80vh] w-full max-w-6xl flex-col rounded-sm border border-border-default bg-canvas-default shadow-xl">
        {/* Header */}
        <div className="flex items-center justify-between gap-3 border-b border-border-default px-4 py-3">
          <h3 className="text-[16px] font-semibold text-fg-default">
            {mode === "create" ? "新建插件" : "编辑插件"}
          </h3>
          <div className="flex items-center gap-2">
            {mode === "create" ? (
              <Button onClick={() => { setGenDescription(""); setGenError(null); setShowGenerator(true); }} variant="secondary">
                一键生成插件
              </Button>
            ) : null}
            <Button onClick={onClose} variant="ghost">
              取消
            </Button>
          </div>
        </div>

        {/* Body */}
        <div className="flex min-h-0 flex-1 gap-4 overflow-hidden p-4">
          {/* Left: form fields */}
          <div className="flex w-[380px] shrink-0 flex-col gap-4 overflow-hidden">
            {formError ? (
              <div className="shrink-0 rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
                {formError}
              </div>
            ) : null}

            <div className="shrink-0">
              <label className="block text-[13px] font-medium text-fg-default">
                插件名称 <span className="text-danger">*</span>
              </label>
              <input
                className="mt-1 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => handleChange("name", e.target.value)}
                placeholder="例如：外部链接插件"
                type="text"
                value={formData.name}
              />
            </div>

            <div className="shrink-0">
              <label className="block text-[13px] font-medium text-fg-default">描述</label>
              <input
                className="mt-1 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => handleChange("description", e.target.value)}
                placeholder="插件用途说明（可选）"
                type="text"
                value={formData.description}
              />
            </div>

            <div className="shrink-0">
              <label className="block text-[13px] font-medium text-fg-default">
                消息类型 <span className="text-danger">*</span>
              </label>
              <input
                className="mt-1 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => handleChange("messageTypes", e.target.value)}
                placeholder="多个类型用逗号分隔"
                type="text"
                value={formData.messageTypes}
              />
              <p className="mt-1 text-[11px] text-fg-subtle">与 LLM 提示词中约定的 type 值一致</p>
            </div>

            <div className="flex min-h-0 flex-1 flex-col">
              <label className="block text-[13px] font-medium text-fg-default">LLM 提示词</label>
              <textarea
                className="mt-1 min-h-0 flex-1 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)] resize-none"
                onChange={(e) => handleChange("prompt", e.target.value)}
                placeholder="告诉 LLM 何时返回该类型及 JSON 格式（可选）"
                value={formData.prompt}
              />
            </div>

            {mode === "edit" ? (
              <div className="shrink-0 flex items-center gap-3">
                <label className="text-[13px] font-medium text-fg-default">启用状态</label>
                <button
                  className={`relative inline-flex h-5 w-9 cursor-pointer items-center rounded-full transition-colors ${
                    formData.isEnabled ? "bg-accent" : "bg-border-default"
                  }`}
                  onClick={() => handleChange("isEnabled", !formData.isEnabled)}
                  type="button"
                >
                  <span
                    className={`inline-block h-3.5 w-3.5 transform rounded-full bg-white transition-transform ${
                      formData.isEnabled ? "translate-x-4.5" : "translate-x-1"
                    }`}
                  />
                </button>
                <span className="text-[12px] text-fg-muted">
                  {formData.isEnabled ? "已启用" : "已禁用"}
                </span>
              </div>
            ) : null}
          </div>

          {/* Right: code editor + preview */}
          <div className="flex min-w-0 flex-1 flex-col gap-3 overflow-hidden">
            <div className="flex items-center justify-between">
              <label className="text-[13px] font-medium text-fg-default">
                插件源码（JS） <span className="text-danger">*</span>
              </label>
              <Button onClick={() => {
                if (showPreview) {
                  setShowPreview(false);
                } else {
                  void handlePreview();
                }
              }} variant="primary">
                {previewLoading ? "预览中..." : showPreview ? "取消预览" : "预览"}
              </Button>
            </div>

            <div className="flex min-h-0 flex-1 gap-4 overflow-hidden">
              {!showPreview ? (
                <textarea
                  className="min-h-0 flex-1 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 font-mono text-[13px] leading-6 text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)] resize-none"
                  onChange={(e) => handleChange("sourceCode", e.target.value)}
                  placeholder="(function() { window.__registerPlugin({...}) })();"
                  spellCheck={false}
                  value={formData.sourceCode}
                />
              ) : null}

              {showPreview ? (
                <div className="flex min-h-0 flex-1 flex-col gap-3 overflow-hidden">
                  <div className="flex shrink-0 flex-col">
                    <label className="block text-[13px] font-medium text-fg-default">
                      示例数据（JSON）
                    </label>
                    <p className="mb-1 text-[11px] text-fg-subtle">插件接收的是消息中 content 字段内的 JSON 数据，此处只需填写 content 内的内容</p>
                    <textarea
                      className="h-[200px] w-full rounded-sm border border-border-default bg-canvas-subtle px-3 py-2 font-mono text-[12px] leading-5 text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)] resize-none"
                      onChange={(e) => handleSampleJsonChange(e.target.value)}
                      placeholder='{"key": "value"}'
                      spellCheck={false}
                      value={sampleJson}
                    />
                  </div>

                  <div className="flex min-h-0 flex-1 flex-col">
                    <label className="mb-1 block text-[13px] font-medium text-fg-default">预览结果</label>
                    <div className="min-h-0 flex-1 rounded-sm border border-border-default bg-canvas-default overflow-hidden">
                      {previewError ? (
                        <div className="p-3 text-[12px] leading-5 text-danger whitespace-pre-wrap">{previewError}</div>
                      ) : previewHtml ? (
                        <div
                          className="h-full w-full overflow-auto p-3 text-[13px] leading-6"
                          dangerouslySetInnerHTML={{ __html: previewHtml }}
                        />
                      ) : (
                        <div className="flex h-full items-center justify-center text-[12px] text-fg-muted">
                          {previewLoading ? "渲染中..." : "等待预览..."}
                        </div>
                      )}
                    </div>
                  </div>
                </div>
              ) : null}
            </div>

            <p className="shrink-0 text-[11px] text-fg-subtle">
              IIFE 格式，内部调用 window.__registerPlugin() 注册
            </p>
          </div>
        </div>

        {/* Footer */}
        <div className="flex justify-end gap-2 border-t border-border-default px-4 py-3">
          <Button onClick={onClose} variant="ghost">
            取消
          </Button>
          <Button disabled={saving} onClick={() => void handleSave()} variant="primary">
            {saving ? "保存中..." : "保存"}
          </Button>
        </div>
      </div>

      {/* Generator Dialog */}
      {showGenerator ? (
        <div className="absolute inset-0 z-50 flex items-center justify-center">
          <div className="w-[500px] rounded-sm border border-border-default bg-canvas-default p-6 shadow-xl">
            <h3 className="text-[16px] font-semibold text-fg-default">一键生成插件</h3>
            <p className="mt-1 text-[12px] text-fg-muted">描述你想要的插件功能，AI 将自动生成插件代码和提示词并填充到表单。</p>

            {genError ? (
              <div className="mt-3 rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
                {genError}
              </div>
            ) : null}

            <textarea
              className="mt-3 h-[140px] w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)] resize-none"
              onChange={(e) => setGenDescription(e.target.value)}
              placeholder="例如：创建一个展示订单信息的卡片插件，包含订单号、金额、状态"
              value={genDescription}
            />

            <div className="mt-4 flex justify-end gap-2">
              <Button onClick={() => { setShowGenerator(false); setGenError(null); setGenDescription(""); }} variant="ghost">
                取消
              </Button>
              <Button disabled={generating || !genDescription.trim()} onClick={() => void handleGenerate()} variant="primary">
                {generating ? "生成中..." : "生成"}
              </Button>
            </div>
          </div>
        </div>
      ) : null}

    </div>
  );
}
