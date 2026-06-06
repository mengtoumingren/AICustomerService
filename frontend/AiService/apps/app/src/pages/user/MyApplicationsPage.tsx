import { type FormEvent, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows, StatusBadge } from "@aiservice/ui";

import {
  applicationStatusTone,
  createApplication,
  formatApplicationStatus,
  getCreatedApplications,
  type ApplicationSummaryDto,
} from "../../features/applications/api";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard } from "../shared/PageBlocks";

export function MyApplicationsPage() {
  const navigate = useNavigate();
  const [applications, setApplications] = useState<ApplicationSummaryDto[]>([]);
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [loading, setLoading] = useState(true);
  const [creating, setCreating] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const runningCount = applications.filter((application) => application.status === 1).length;

  async function loadApplications() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getCreatedApplications();
      setApplications(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "应用列表加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadApplications();
  }, []);

  async function handleCreateApplication(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setCreating(true);
    setErrorMessage(null);

    try {
      await createApplication({
        name,
        description,
      });
      setName("");
      setDescription("");
      await loadApplications();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "创建应用失败，请稍后重试。"));
    } finally {
      setCreating(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title="我的应用"
        description="管理你创建的应用，可直接创建新应用，并进入应用页完成配置、启停与客户登录接入。"
        actions={
          <Button onClick={() => void loadApplications()} variant="secondary">
            刷新列表
          </Button>
        }
      />
      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      <SectionCard description="新建应用后会自动成为应用 owner，并出现在下方列表中。" title="创建应用">
        <form className="space-y-4 px-4 py-4" id="create-application-form" onSubmit={handleCreateApplication}>
          <div>
            <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="application-name">
              应用名称
            </label>
            <input
              className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
              id="application-name"
              onChange={(event) => setName(event.target.value)}
              placeholder="例如：Acme Support Cloud"
              required
              value={name}
            />
          </div>
          <div>
            <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="application-description">
              应用说明
            </label>
            <textarea
              className="min-h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
              id="application-description"
              onChange={(event) => setDescription(event.target.value)}
              placeholder="描述该应用的业务场景、服务范围或配置目标。"
              value={description}
            />
          </div>
          <Button disabled={creating} type="submit" variant="primary">
            {creating ? "创建中..." : "提交创建"}
          </Button>
        </form>
      </SectionCard>
      <SectionCard
        description={`共 ${applications.length} 个应用，当前 ${runningCount} 个运行中。`}
        title="应用列表"
      >
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : applications.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前还没有你创建的应用。</div>
        ) : (
          applications.map((application) => (
            <div
              className="border-b border-border-muted px-4 py-4 last:border-b-0 hover:bg-canvas-subtle"
              key={application.id}
            >
              <div className="grid grid-cols-[minmax(0,1fr)_auto] gap-4">
                <div className="min-w-0">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="font-semibold text-fg-default">{application.name}</span>
                    <StatusBadge tone={applicationStatusTone(application.status)}>
                      {formatApplicationStatus(application.status)}
                    </StatusBadge>
                  </div>
                  <p className="mt-1 text-[12px] text-fg-muted">{application.description || "未填写应用说明"}</p>
                  <div className="mt-2 flex flex-wrap gap-3 text-[12px] text-fg-subtle">
                    <span>应用编码：{application.appId}</span>
                  </div>
                </div>
                <div className="flex flex-wrap items-center justify-end gap-2">
                  <Button onClick={() => navigate(`/app/${application.id}/overview`)} variant="primary">
                    进入应用
                  </Button>
                </div>
              </div>
            </div>
          ))
        )}
      </SectionCard>
    </div>
  );
}