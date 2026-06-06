import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, StatusBadge, SkeletonListRows } from "@aiservice/ui";

import {
  getCustomTools,
  createCustomTool,
  updateCustomToolInfo,
  updateCustomToolPackage,
  deleteCustomTool,
  changeCustomToolStatus,
  type CustomToolDto,
  type PagedCustomTools,
} from "../../features/agents/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard } from "../shared/PageBlocks";

const PAGE_SIZE = 20;

type ModalMode = "closed" | "create" | "edit-info" | "update-package";

export function ApplicationAgentCustomTools() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [data, setData] = useState<PagedCustomTools | null>(null);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  // Modal state
  const [modalMode, setModalMode] = useState<ModalMode>("closed");
  const [selectedTool, setSelectedTool] = useState<CustomToolDto | null>(null);
  const [formName, setFormName] = useState("");
  const [formDescription, setFormDescription] = useState("");
  const [formEntryDll, setFormEntryDll] = useState("");
  const [formVersion, setFormVersion] = useState("");
  const [formFile, setFormFile] = useState<File | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [processingId, setProcessingId] = useState<string | null>(null);

  async function loadData() {
    setLoading(true);
    setErrorMessage(null);
    try {
      const result = await getCustomTools(application.appId, page, PAGE_SIZE);
      setData(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "自定义工具列表加载失败。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadData();
  }, [page, application.appId]);

  function openCreateModal() {
    setSelectedTool(null);
    setFormName("");
    setFormDescription("");
    setFormEntryDll("");
    setFormVersion("");
    setFormFile(null);
    setModalMode("create");
  }

  function openEditInfoModal(tool: CustomToolDto) {
    setSelectedTool(tool);
    setFormName(tool.name);
    setFormDescription(tool.description);
    setModalMode("edit-info");
  }

  function openUpdatePackageModal(tool: CustomToolDto) {
    setSelectedTool(tool);
    setFormEntryDll(tool.entryDllName);
    setFormVersion("");
    setFormFile(null);
    setModalMode("update-package");
  }

  function closeModal() {
    setModalMode("closed");
    setSelectedTool(null);
    setFormName("");
    setFormDescription("");
    setFormEntryDll("");
    setFormVersion("");
    setFormFile(null);
  }

  async function handleCreate() {
    if (!formName.trim() || !formEntryDll.trim() || !formVersion.trim() || !formFile) return;
    setSubmitting(true);
    try {
      await createCustomTool(application.appId, formName.trim(), formDescription.trim(), formEntryDll.trim(), formVersion.trim(), formFile);
      setSuccessMessage("工具创建成功。");
      closeModal();
      void loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "创建失败。"));
    } finally {
      setSubmitting(false);
    }
  }

  async function handleUpdateInfo() {
    if (!selectedTool || !formName.trim()) return;
    setSubmitting(true);
    try {
      await updateCustomToolInfo(selectedTool.id, { name: formName.trim(), description: formDescription.trim() });
      setSuccessMessage("工具信息更新成功。");
      closeModal();
      void loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新失败。"));
    } finally {
      setSubmitting(false);
    }
  }

  async function handleUpdatePackage() {
    if (!selectedTool || !formEntryDll.trim() || !formVersion.trim() || !formFile) return;
    setSubmitting(true);
    try {
      await updateCustomToolPackage(selectedTool.id, formEntryDll.trim(), formVersion.trim(), formFile);
      setSuccessMessage("工具包更新成功。");
      closeModal();
      void loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新失败。"));
    } finally {
      setSubmitting(false);
    }
  }

  async function handleDelete(tool: CustomToolDto) {
    if (!window.confirm(`确定要删除工具 "${tool.name}" 吗？此操作不可恢复。`)) return;
    setProcessingId(tool.id);
    try {
      await deleteCustomTool(tool.id);
      setSuccessMessage("工具已删除。");
      void loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "删除失败。"));
    } finally {
      setProcessingId(null);
    }
  }

  async function handleToggleStatus(tool: CustomToolDto) {
    setProcessingId(tool.id);
    try {
      await changeCustomToolStatus(tool.id, !tool.isEnabled);
      setSuccessMessage(tool.isEnabled ? "工具已停用。" : "工具已启用。");
      void loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "状态变更失败。"));
    } finally {
      setProcessingId(null);
    }
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / PAGE_SIZE)) : 1;

  return (
    <div className="space-y-6">
      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      {successMessage ? (
        <div className="rounded-sm border border-[rgba(26,127,55,0.24)] bg-[rgba(26,127,55,0.08)] px-3 py-2 text-[12px] leading-5 text-success">
          {successMessage}
        </div>
      ) : null}

      <SectionCard
        description={`管理自定义工具包。当前共 ${data?.totalCount ?? 0} 个工具。`}
        title="自定义工具"
        actions={
          <div className="flex gap-2">
            <Button disabled={loading} onClick={() => { void loadData(); }}>
              刷新
            </Button>
            <Button onClick={openCreateModal} variant="primary">
              新增工具
            </Button>
          </div>
        }
      >
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : !data || data.items.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有自定义工具。</div>
        ) : (
          <div>
            <div className="overflow-x-auto">
              <table className="w-full text-[13px]">
                <thead>
                  <tr className="border-b border-border-default text-left text-xs font-semibold text-fg-muted">
                    <th className="px-4 py-3">名称</th>
                    <th className="px-4 py-3">版本</th>
                    <th className="px-4 py-3">入口 DLL</th>
                    <th className="px-4 py-3">状态</th>
                    <th className="px-4 py-3">更新时间</th>
                    <th className="px-4 py-3">操作</th>
                  </tr>
                </thead>
                <tbody>
                  {data.items.map((tool) => (
                    <tr key={tool.id} className="border-b border-border-default hover:bg-[rgba(0,0,0,0.02)]">
                      <td className="px-4 py-3 font-medium">{tool.name}</td>
                      <td className="px-4 py-3 text-fg-muted">{tool.version}</td>
                      <td className="px-4 py-3 text-fg-muted">{tool.entryDllName}</td>
                      <td className="px-4 py-3">
                        <StatusBadge tone={tool.isEnabled ? "success" : "warning"}>
                          {tool.isEnabled ? "已启用" : "已停用"}
                        </StatusBadge>
                      </td>
                      <td className="px-4 py-3 text-fg-muted">
                        {new Date(tool.updatedAtUtc).toLocaleString()}
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex gap-2">
                          <button
                            className="text-[13px] text-accent hover:underline disabled:opacity-40"
                            disabled={processingId === tool.id}
                            onClick={() => openEditInfoModal(tool)}
                          >
                            编辑
                          </button>
                          <button
                            className="text-[13px] text-accent hover:underline disabled:opacity-40"
                            disabled={processingId === tool.id}
                            onClick={() => openUpdatePackageModal(tool)}
                          >
                            更新包
                          </button>
                          <button
                            className="text-[13px] text-accent hover:underline disabled:opacity-40"
                            disabled={processingId === tool.id}
                            onClick={() => handleToggleStatus(tool)}
                          >
                            {tool.isEnabled ? "停用" : "启用"}
                          </button>
                          <button
                            className="text-[13px] text-danger hover:underline disabled:opacity-40"
                            disabled={processingId === tool.id}
                            onClick={() => handleDelete(tool)}
                          >
                            删除
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {totalPages > 1 && (
              <div className="flex items-center justify-between border-t border-border-default px-4 py-3">
                <span className="text-[12px] text-fg-muted">
                  共 {data.totalCount} 条，第 {page}/{totalPages} 页
                </span>
                <div className="flex gap-2">
                  <button
                    className="rounded-sm px-3 py-1 text-[13px] text-fg-muted hover:bg-canvas-subtle disabled:opacity-30"
                    disabled={page <= 1}
                    onClick={() => setPage(page - 1)}
                  >
                    上一页
                  </button>
                  <button
                    className="rounded-sm px-3 py-1 text-[13px] text-fg-muted hover:bg-canvas-subtle disabled:opacity-30"
                    disabled={page >= totalPages}
                    onClick={() => setPage(page + 1)}
                  >
                    下一页
                  </button>
                </div>
              </div>
            )}
          </div>
        )}
      </SectionCard>

      {/* Create Modal */}
      {modalMode === "create" && (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)]">
          <div className="max-h-[90vh] w-full max-w-3xl overflow-auto rounded-sm border bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-6 py-4">
              <div>
                <h2 className="text-[15px] font-semibold">新增自定义工具</h2>
                <p className="text-[13px] text-fg-muted">上传工具包并配置基本信息</p>
              </div>
              <button className="text-fg-muted hover:text-fg-default" onClick={closeModal}>
                ✕
              </button>
            </div>
            <form
              className="space-y-5 p-6"
              onSubmit={(e) => {
                e.preventDefault();
                void handleCreate();
              }}
            >
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">工具名称 *</label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  placeholder="例如：天气查询"
                  value={formName}
                  onChange={(e) => setFormName(e.target.value)}
                  required
                />
              </div>
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">工具描述</label>
                <textarea
                  className="min-h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  placeholder="描述工具的用途和参数用法..."
                  value={formDescription}
                  onChange={(e) => setFormDescription(e.target.value)}
                />
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-[13px] font-semibold">入口 DLL 名称 *</label>
                  <input
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    placeholder="例如：MyTool.dll"
                    value={formEntryDll}
                    onChange={(e) => setFormEntryDll(e.target.value)}
                    required
                  />
                </div>
                <div className="space-y-2">
                  <label className="text-[13px] font-semibold">版本号 *</label>
                  <input
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    placeholder="例如：1.0.0"
                    value={formVersion}
                    onChange={(e) => setFormVersion(e.target.value)}
                    required
                  />
                </div>
              </div>
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">工具包文件 (.rar) *</label>
                <input
                  type="file"
                  accept=".rar"
                  className="w-full text-[13px] file:mr-3 file:rounded-sm file:border-0 file:bg-accent file:px-3 file:py-1 file:text-[13px] file:text-white"
                  onChange={(e) => setFormFile(e.target.files?.[0] ?? null)}
                  required
                />
              </div>
              <div className="flex justify-end gap-3 border-t border-border-default pt-4">
                <Button onClick={closeModal} variant="ghost" type="button">
                  取消
                </Button>
                <Button disabled={submitting} type="submit" variant="primary">
                  {submitting ? "提交中..." : "创建"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Edit Info Modal */}
      {modalMode === "edit-info" && selectedTool && (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)]">
          <div className="max-h-[90vh] w-full max-w-3xl overflow-auto rounded-sm border bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-6 py-4">
              <div>
                <h2 className="text-[15px] font-semibold">编辑工具信息</h2>
                <p className="text-[13px] text-fg-muted">{selectedTool.name}</p>
              </div>
              <button className="text-fg-muted hover:text-fg-default" onClick={closeModal}>
                ✕
              </button>
            </div>
            <form
              className="space-y-5 p-6"
              onSubmit={(e) => {
                e.preventDefault();
                void handleUpdateInfo();
              }}
            >
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">工具名称 *</label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  value={formName}
                  onChange={(e) => setFormName(e.target.value)}
                  required
                />
              </div>
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">工具描述</label>
                <textarea
                  className="min-h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  value={formDescription}
                  onChange={(e) => setFormDescription(e.target.value)}
                />
              </div>
              <div className="flex justify-end gap-3 border-t border-border-default pt-4">
                <Button onClick={closeModal} variant="ghost" type="button">
                  取消
                </Button>
                <Button disabled={submitting} type="submit" variant="primary">
                  {submitting ? "提交中..." : "保存"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Update Package Modal */}
      {modalMode === "update-package" && selectedTool && (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)]">
          <div className="max-h-[90vh] w-full max-w-3xl overflow-auto rounded-sm border bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-6 py-4">
              <div>
                <h2 className="text-[15px] font-semibold">更新工具包</h2>
                <p className="text-[13px] text-fg-muted">
                  {selectedTool.name} (当前版本: {selectedTool.version})
                </p>
              </div>
              <button className="text-fg-muted hover:text-fg-default" onClick={closeModal}>
                ✕
              </button>
            </div>
            <form
              className="space-y-5 p-6"
              onSubmit={(e) => {
                e.preventDefault();
                void handleUpdatePackage();
              }}
            >
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">入口 DLL 名称</label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  value={formEntryDll}
                  onChange={(e) => setFormEntryDll(e.target.value)}
                  required
                />
              </div>
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">新版本号 * (必须更新)</label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  placeholder="例如：1.1.0"
                  value={formVersion}
                  onChange={(e) => setFormVersion(e.target.value)}
                  required
                />
              </div>
              <div className="space-y-2">
                <label className="text-[13px] font-semibold">新工具包文件 (.rar) *</label>
                <input
                  type="file"
                  accept=".rar"
                  className="w-full text-[13px] file:mr-3 file:rounded-sm file:border-0 file:bg-accent file:px-3 file:py-1 file:text-[13px] file:text-white"
                  onChange={(e) => setFormFile(e.target.files?.[0] ?? null)}
                  required
                />
              </div>
              <div className="flex justify-end gap-3 border-t border-border-default pt-4">
                <Button onClick={closeModal} variant="ghost" type="button">
                  取消
                </Button>
                <Button disabled={submitting} type="submit" variant="primary">
                  {submitting ? "提交中..." : "更新"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
