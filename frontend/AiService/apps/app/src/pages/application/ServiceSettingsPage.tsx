import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import {
  addOrUpdateMemberTag,
  formatTicketServiceStatus,
  formatCustomerServiceStatus,
  getApplicationMembers,
  removeMemberTag,
  ticketServiceStatusTone,
  customerServiceStatusTone,
  updateTicketServiceStatus,
  updateCustomerServiceStatus,
  type ApplicationMemberDto,
  type MemberTagDto,
} from "../../features/applications/api";
import { useAuth } from "../../auth/AuthProvider";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard } from "../shared/PageBlocks";

export function ServiceSettingsPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const auth = useAuth();
  const [member, setMember] = useState<ApplicationMemberDto | null>(null);
  const [tags, setTags] = useState<MemberTagDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  // Tag form
  const [tagDimension, setTagDimension] = useState("");
  const [tagValue, setTagValue] = useState("");

  async function loadData() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getApplicationMembers(application.id);
      const currentMember = result.items.find(m => m.memberAccountId === auth.user?.id);
      if (currentMember) {
        setMember(currentMember);
        setTags(currentMember.tags);
      } else {
        setErrorMessage("未在当前应用中找到您的成员信息。");
      }
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "加载数据失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadData();
  }, [application.id]);

  async function handleToggleTicketService() {
    if (!member) return;
    setSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await updateTicketServiceStatus(application.id, member.id, member.ticketServiceStatus !== 1);
      setSuccessMessage(member.ticketServiceStatus === 1 ? "已关闭工单服务，将不会再被派发工单。" : "已开启工单服务，可被派发工单。");
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新工单服务状态失败。"));
    } finally {
      setSaving(false);
    }
  }

  async function handleToggleCustomerService() {
    if (!member) return;
    setSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await updateCustomerServiceStatus(application.id, member.id, member.customerServiceStatus !== 1);
      setSuccessMessage(member.customerServiceStatus === 1 ? "已关闭客服服务。" : "已开启客服服务。");
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新客服服务状态失败。"));
    } finally {
      setSaving(false);
    }
  }

  async function handleAddTag() {
    if (!member || !tagDimension.trim() || !tagValue.trim()) return;
    setSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await addOrUpdateMemberTag(application.id, member.id, {
        dimension: tagDimension.trim(),
        tagValue: tagValue.trim(),
      });
      setSuccessMessage("标签已添加。");
      setTagDimension("");
      setTagValue("");
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "添加标签失败。"));
    } finally {
      setSaving(false);
    }
  }

  async function handleRemoveTag(tagId: string) {
    if (!member) return;
    setSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await removeMemberTag(application.id, member.id, tagId);
      setSuccessMessage("标签已移除。");
      await loadData();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "移除标签失败。"));
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 服务设置`}
        description="管理您的服务状态和服务标签，影响工单分派匹配。"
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
      {loading ? (
        <SkeletonListRows rows={3} />
      ) : member ? (
        <>
          <SectionCard description="开启工单服务后，您将可以被派发工单。关闭后将不会被自动分派。" title="工单服务">
            <div className="flex items-center justify-between px-4 py-4">
              <div>
                <span className={`text-[14px] font-semibold ${ticketServiceStatusTone(member.ticketServiceStatus) === "success" ? "text-success" : "text-warning"}`}>
                  {formatTicketServiceStatus(member.ticketServiceStatus)}
                </span>
              </div>
              <Button
                disabled={saving}
                onClick={() => void handleToggleTicketService()}
                variant={member.ticketServiceStatus === 1 ? "secondary" : "primary"}
              >
                {saving ? "提交中..." : member.ticketServiceStatus === 1 ? "关闭工单服务" : "开启工单服务"}
              </Button>
            </div>
          </SectionCard>
          <SectionCard description="开启客服服务后，您将可以被分配客户会话。关闭后将不会被接入客户。" title="客服服务">
            <div className="flex items-center justify-between px-4 py-4">
              <div>
                <span className={`text-[14px] font-semibold ${customerServiceStatusTone(member.customerServiceStatus) === "success" ? "text-success" : "text-warning"}`}>
                  {formatCustomerServiceStatus(member.customerServiceStatus)}
                </span>
              </div>
              <Button
                disabled={saving}
                onClick={() => void handleToggleCustomerService()}
                variant={member.customerServiceStatus === 1 ? "secondary" : "primary"}
              >
                {saving ? "提交中..." : member.customerServiceStatus === 1 ? "关闭客服服务" : "开启客服服务"}
              </Button>
            </div>
          </SectionCard>
          <SectionCard
            actions={
              <div className="flex items-end gap-2">
                <div>
                  <input
                    className="h-9 w-28 rounded-sm border border-border-default bg-canvas-default px-3 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    onChange={(e) => setTagDimension(e.target.value)}
                    placeholder="维度"
                    value={tagDimension}
                  />
                </div>
                <div>
                  <input
                    className="h-9 w-28 rounded-sm border border-border-default bg-canvas-default px-3 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    onChange={(e) => setTagValue(e.target.value)}
                    placeholder="值"
                    value={tagValue}
                  />
                </div>
                <Button
                  disabled={saving || !tagDimension.trim() || !tagValue.trim()}
                  onClick={() => void handleAddTag()}
                  variant="primary"
                >
                  添加
                </Button>
              </div>
            }
            description="设置服务标签，如语言、技能、区域等，影响工单分派匹配。"
            title="服务标签"
          >
            {tags.length === 0 ? (
              <div className="px-4 py-6 text-[13px] text-fg-muted">暂无标签。添加标签有助于工单更精准地分派到您。</div>
            ) : (
              <div>
                {tags.map((tag) => (
                  <div className="flex items-center justify-between border-b border-border-muted px-4 py-3 last:border-b-0" key={tag.id}>
                    <span className="text-[13px] text-fg-default">
                      <span className="font-semibold">{tag.dimension}</span>: {tag.tagValue}
                    </span>
                    <Button
                      disabled={saving}
                      onClick={() => void handleRemoveTag(tag.id)}
                      variant="ghost"
                    >
                      删除
                    </Button>
                  </div>
                ))}
              </div>
            )}
          </SectionCard>
        </>
      ) : null}
    </div>
  );
}
