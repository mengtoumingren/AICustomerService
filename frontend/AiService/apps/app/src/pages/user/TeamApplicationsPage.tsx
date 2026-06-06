import { useEffect, useState } from "react";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import {
  approveApplication,
  formatJoinStatus,
  formatMemberStatus,
  getApplyingMembers,
  joinStatusTone,
  type TeamMemberDto,
} from "../../features/teams/api";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow, SectionCard } from "../shared/PageBlocks";

export function TeamApplicationsPage() {
  const [applyingMembers, setApplyingMembers] = useState<TeamMemberDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  async function loadData() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const applying = await getApplyingMembers();
      setApplyingMembers(applying);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "申请数据加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadData();
  }, []);

  async function handleApprove(memberId: string) {
    setErrorMessage(null);
    try {
      await approveApplication(memberId);
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "通过申请失败，请稍后重试。"));
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title="申请中的成员"
        description="集中审批申请加入当前团队的成员。"
        actions={<Button onClick={() => void loadData()} variant="secondary">刷新列表</Button>}
      />

      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}

      <SectionCard description="待审批申请列表来自 /teams-service/api/teams/applying，可直接通过申请。" title="待审批申请">
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : applyingMembers.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有待审批申请。</div>
        ) : (
          applyingMembers.map((member) => (
            <ListRow
              action={<Button onClick={() => void handleApprove(member.id)} variant="primary">通过申请</Button>}
              detail={formatJoinStatus(member.joinStatus)}
              key={member.id}
              meta={`${member.memberEmail} · ${formatMemberStatus(member.status)}`}
              title={member.memberEmail}
              tone={joinStatusTone(member.joinStatus)}
            />
          ))
        )}
      </SectionCard>
    </div>
  );
}