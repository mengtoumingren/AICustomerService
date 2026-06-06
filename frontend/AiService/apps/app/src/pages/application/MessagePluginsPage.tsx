import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import {
  type ConversationPluginDto,
  type ConversationPluginSummaryDto,
  getAllConversationPlugins,
  getConversationPlugin,
  deleteConversationPlugin,
  updateConversationPluginStatus,
} from "../../features/conversation/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow } from "../shared/PageBlocks";
import { MessagePluginEditor } from "./MessagePluginEditor";

function formatDateTime(value?: string | null) {
  if (!value) {
    return "暂无";
  }

  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

type FormMode = "create" | "edit";

export function MessagePluginsPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [plugins, setPlugins] = useState<ConversationPluginSummaryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  // Modal state
  const [modalOpen, setModalOpen] = useState(false);
  const [formMode, setFormMode] = useState<FormMode>("create");
  const [editingPlugin, setEditingPlugin] = useState<ConversationPluginDto | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  // Delete confirm state
  const [deleting, setDeleting] = useState<string | null>(null);
  const [deletingLoading, setDeletingLoading] = useState(false);

  async function loadPlugins() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getAllConversationPlugins(application.appId);
      setPlugins(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "插件列表加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadPlugins();
  }, [application.appId]);

  function openCreateModal() {
    setFormMode("create");
    setEditingPlugin(null);
    setModalOpen(true);
  }

  async function openEditModal(plugin: ConversationPluginSummaryDto) {
    setDetailLoading(true);
    setFormMode("edit");
    setEditingPlugin(null);

    try {
      const detail = await getConversationPlugin(plugin.id);
      setEditingPlugin(detail);
      setModalOpen(true);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "加载插件详情失败，请稍后重试。"));
    } finally {
      setDetailLoading(false);
    }
  }

  function closeModal() {
    setModalOpen(false);
    setEditingPlugin(null);
  }

  async function handleDelete(pluginId: string) {
    setDeletingLoading(true);

    try {
      await deleteConversationPlugin(pluginId);
      setDeleting(null);
      await loadPlugins();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "删除失败，请稍后重试。"));
      setDeleting(null);
    } finally {
      setDeletingLoading(false);
    }
  }

  async function handleToggleEnabled(plugin: ConversationPluginSummaryDto) {
    try {
      await updateConversationPluginStatus(plugin.id, { isEnabled: !plugin.isEnabled });
      await loadPlugins();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "状态更新失败，请稍后重试。"));
    }
  }

  return (
    <div className="space-y-4">
      <PageHeader
        title={`${application.name} · 消息插件管理`}
        description="管理对话消息插件的注册、启停和配置。修改后需刷新页面才会生效。"
        actions={
          <div className="flex flex-wrap items-end gap-2">
            <Button onClick={() => void loadPlugins()} variant="secondary">
              刷新
            </Button>
            <Button onClick={openCreateModal} variant="primary">
              新建插件
            </Button>
          </div>
        }
      />

      {errorMessage ? (
        <div className="mx-4 rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}

      {loading ? (
        <SkeletonListRows rows={5} />
      ) : plugins.length === 0 ? (
        <div className="px-4 py-6 text-[13px] text-fg-muted">
          暂无插件，点击"新建插件"创建一个。
        </div>
      ) : (
        plugins.map((plugin) => (
          <ListRow
            action={
              <div className="flex items-center gap-2">
                <Button
                  onClick={() => void handleToggleEnabled(plugin)}
                  variant={plugin.isEnabled ? "secondary" : "primary"}
                >
                  {plugin.isEnabled ? "停用" : "启用"}
                </Button>
                <Button onClick={() => void openEditModal(plugin)} variant="ghost">
                  {detailLoading ? "加载中..." : "编辑"}
                </Button>
                <Button onClick={() => setDeleting(plugin.id)} variant="ghost">
                  删除
                </Button>
              </div>
            }
            detail={plugin.isEnabled ? "已启用" : "已禁用"}
            key={plugin.id}
            meta={`类型: ${plugin.messageTypes.join(", ") || "无"} · 创建于 ${formatDateTime(plugin.createdAtUtc)}`}
            title={plugin.name}
            tone={plugin.isEnabled ? "success" : "neutral"}
          />
        ))
      )}

      {/* Delete confirmation */}
      {deleting ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="w-full max-w-sm rounded-sm border border-border-default bg-canvas-default p-6 shadow-xl">
            <h3 className="text-[16px] font-semibold text-fg-default">确认删除</h3>
            <p className="mt-2 text-[13px] leading-6 text-fg-muted">
              删除后该插件将无法使用，确定要删除此插件吗？
            </p>
            {deletingLoading ? (
              <div className="mt-4 text-[13px] text-fg-muted">正在删除...</div>
            ) : (
              <div className="mt-4 flex justify-end gap-2">
                <Button onClick={() => setDeleting(null)} variant="ghost">
                  取消
                </Button>
                <Button onClick={() => void handleDelete(deleting)} variant="primary">
                  确认删除
                </Button>
              </div>
            )}
          </div>
        </div>
      ) : null}

      {/* Create / Edit modal */}
      <MessagePluginEditor
        appId={application.appId}
        mode={formMode}
        open={modalOpen}
        plugin={editingPlugin}
        onClose={closeModal}
        onSaved={() => void loadPlugins()}
      />
    </div>
  );
}
