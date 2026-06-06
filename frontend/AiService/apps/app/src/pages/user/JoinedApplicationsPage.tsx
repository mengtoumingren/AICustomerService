import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows, StatusBadge } from "@aiservice/ui";

import {
  applicationStatusTone,
  formatApplicationStatus,
  getJoinedApplications,
  type ApplicationSummaryDto,
} from "../../features/applications/api";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard } from "../shared/PageBlocks";

export function JoinedApplicationsPage() {
  const navigate = useNavigate();
  const [applications, setApplications] = useState<ApplicationSummaryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  async function loadApplications() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getJoinedApplications();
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

  return (
    <div className="space-y-6">
      <PageHeader
        title="我加入的应用"
        description="查看你参与协作的应用列表，并进入应用配置页继续处理成员、知识库或会话工作。"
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
      <SectionCard
        description={`当前共加入 ${applications.length} 个应用。`}
        title="协作应用列表"
      >
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : applications.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前还没有加入任何应用。</div>
        ) : (
          applications.map((application) => (
          <div
            className="grid grid-cols-[minmax(0,1fr)_auto] gap-4 border-b border-border-muted px-4 py-4 last:border-b-0 hover:bg-canvas-subtle"
            key={application.id}
          >
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-semibold text-fg-default">{application.name}</span>
                <StatusBadge tone={applicationStatusTone(application.status)}>
                  {formatApplicationStatus(application.status)}
                </StatusBadge>
              </div>
              <p className="mt-1 text-[12px] text-fg-muted">{application.description || "未填写应用说明"}</p>
              <p className="mt-2 text-[12px] text-fg-subtle">应用编码：{application.appId}</p>
            </div>
            <Button onClick={() => navigate(`/app/${application.id}/overview`)} variant="primary">
              进入应用
            </Button>
          </div>
          ))
        )}
      </SectionCard>
    </div>
  );
}