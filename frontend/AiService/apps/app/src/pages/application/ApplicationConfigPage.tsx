import { type FormEvent, useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, StatusBadge, SkeletonForm } from "@aiservice/ui";

import {
  applicationStatusTone,
  changeApplicationStatus,
  formatApplicationStatus,
  getApplicationConfig,
  upsertApplicationConfig,
  updateApplication,
} from "../../features/applications/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { SurfaceCard } from "../shared/PageBlocks";

function formatDate(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function ApplicationConfigPage() {
  const { application, refreshApplication } = useOutletContext<ApplicationRouteContext>();
  const [name, setName] = useState(application.name);
  const [description, setDescription] = useState(application.description);
  const [sessionWindowHours, setSessionWindowHours] = useState("24");
  const [configLoading, setConfigLoading] = useState(true);
  const [configSaving, setConfigSaving] = useState(false);
  const [saving, setSaving] = useState(false);
  const [changingStatus, setChangingStatus] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  useEffect(() => {
    setName(application.name);
    setDescription(application.description);
  }, [application.description, application.name]);

  useEffect(() => {
    let cancelled = false;

    async function loadConfig() {
      setConfigLoading(true);

      try {
        const config = await getApplicationConfig(application.id);

        if (cancelled) {
          return;
        }

        setSessionWindowHours(String(config?.sessionWindowHours ?? 24));
      } catch (error) {
        if (!cancelled) {
          setErrorMessage(resolveErrorMessage(error, "应用配置加载失败，请稍后重试。"));
        }
      } finally {
        if (!cancelled) {
          setConfigLoading(false);
        }
      }
    }

    void loadConfig();

    return () => {
      cancelled = true;
    };
  }, [application.id]);

  async function handleSave(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await updateApplication(application.id, {
        name,
        description,
      });
      await refreshApplication();
      setSuccessMessage("应用基本信息已更新。");
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新应用信息失败，请稍后重试。"));
    } finally {
      setSaving(false);
    }
  }

  async function handleToggleStatus() {
    setChangingStatus(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await changeApplicationStatus(application.id, application.status !== 1);
      await refreshApplication();
      setSuccessMessage(application.status === 1 ? "应用已停用。" : "应用已启用。");
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新应用状态失败，请稍后重试。"));
    } finally {
      setChangingStatus(false);
    }
  }

  async function handleSaveConfig(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setConfigSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await upsertApplicationConfig(application.id, {
        sessionWindowHours: Number(sessionWindowHours),
      });
      setSuccessMessage("应用配置已保存。");
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "保存应用配置失败，请稍后重试。"));
    } finally {
      setConfigSaving(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 应用配置`}
        description="维护应用的基础信息与运行状态。"
        actions={
          <Button onClick={() => void refreshApplication()} variant="secondary">
            刷新数据
          </Button>
        }
      />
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
      <section className="space-y-6">
        <SurfaceCard description="这里维护应用基础信息与运行状态。" title="基础信息">
          <form className="mt-4 space-y-4" onSubmit={handleSave}>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="application-config-name">
                应用名称
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="application-config-name"
                onChange={(event) => setName(event.target.value)}
                required
                value={name}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="application-config-description">
                应用说明
              </label>
              <textarea
                className="min-h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="application-config-description"
                onChange={(event) => setDescription(event.target.value)}
                value={description}
              />
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-semibold">当前状态:</span>
              <StatusBadge tone={applicationStatusTone(application.status)}>
                {formatApplicationStatus(application.status)}
              </StatusBadge>
            </div>
            <div><span className="font-semibold">应用编码:</span> {application.appId}</div>
            <div><span className="font-semibold">创建时间:</span> {formatDate(application.createdAt)}</div>
            <div className="flex flex-wrap justify-end gap-2">
              <Button
                disabled={changingStatus}
                onClick={() => void handleToggleStatus()}
                type="button"
                variant={application.status === 1 ? "danger" : "secondary"}
              >
                {changingStatus ? "提交中..." : application.status === 1 ? "停用应用" : "启用应用"}
              </Button>
              <Button disabled={saving} type="submit" variant="primary">
                {saving ? "保存中..." : "保存应用信息"}
              </Button>
            </div>
          </form>
        </SurfaceCard>
        <SurfaceCard description="配置会话窗口期。" title="应用配置">
          {configLoading ? (
            <SkeletonForm fields={4} />
          ) : (
            <form className="mt-4 space-y-4" onSubmit={handleSaveConfig}>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="application-config-session-window-hours">
                  会话窗口期（小时）
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="application-config-session-window-hours"
                  min="1"
                  onChange={(event) => setSessionWindowHours(event.target.value)}
                  required
                  type="number"
                  value={sessionWindowHours}
                />
              </div>
              <div className="flex justify-end">
                <Button disabled={configSaving} type="submit" variant="primary">
                  {configSaving ? "保存中..." : "保存配置"}
                </Button>
              </div>
            </form>
          )}
        </SurfaceCard>
        <SurfaceCard description="使用说明" title="使用说明">
          <div className="mt-4 space-y-3 text-[13px] leading-6 text-fg-default">
            <p>在这里维护应用名称、说明和运行状态。</p>
            <p>会话窗口期在下方配置。</p>
            <p>客户登录相关的凭证编号、认证地址和密钥策略，请切换到"客户登录配置"子菜单。</p>
          </div>
        </SurfaceCard>
      </section>
    </div>
  );
}
