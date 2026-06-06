import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import {
  addApplicationMembers,
  addOrUpdateMemberTag,
  applicationMemberStatusTone,
  changeApplicationMemberStatus,
  changeMemberAdminStatus,
  customerServiceStatusTone,
  formatApplicationMemberStatus,
  formatCustomerServiceStatus,
  formatTicketServiceStatus,
  getApplicationMembers,
  getMemberTags,
  removeApplicationMembers,
  removeMemberTag,
  ticketServiceStatusTone,
  updateCustomerServiceStatus,
  updateTicketServiceStatus,
  type ApplicationMemberDto,
  type MemberTagDto,
} from "../../features/applications/api";
import { lookupAllJoinedTeamMembers, type TeamMemberDto } from "../../features/teams/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow, SectionCard } from "../shared/PageBlocks";

function formatDate(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function ApplicationMembersPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [members, setMembers] = useState<ApplicationMemberDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const pageSize = 20;
  const [processingMemberId, setProcessingMemberId] = useState<string | null>(null);
  const [lookupOpen, setLookupOpen] = useState(false);
  const [lookupLoading, setLookupLoading] = useState(false);
  const [lookupSubmitting, setLookupSubmitting] = useState(false);
  const [lookupMembers, setLookupMembers] = useState<TeamMemberDto[]>([]);
  const [lookupKeyword, setLookupKeyword] = useState("");
  const [selectedMemberEmails, setSelectedMemberEmails] = useState<string[]>([]);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const existingMemberAccountIds = new Set(members.map((member) => member.memberAccountId));
  const normalizedLookupKeyword = lookupKeyword.trim().toLowerCase();
  const visibleLookupMembers = normalizedLookupKeyword
    ? lookupMembers.filter((member) => member.memberEmail.toLowerCase().includes(normalizedLookupKeyword))
    : lookupMembers;

  async function loadMembers(targetPage = page) {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getApplicationMembers(application.id, targetPage, pageSize);
      setMembers(result.items);
      setTotalCount(result.totalCount);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "应用成员加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  function goToPage(newPage: number) {
    setPage(newPage);
    void loadMembers(newPage);
  }

  useEffect(() => {
    setPage(1);
    void loadMembers(1);
  }, [application.id]);

  async function loadLookupMembers() {
    setLookupLoading(true);

    try {
      const result = await lookupAllJoinedTeamMembers();
      setLookupMembers(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "团队成员查询失败，请稍后重试。"));
    } finally {
      setLookupLoading(false);
    }
  }

  useEffect(() => {
    if (!lookupOpen) {
      return;
    }

    void loadLookupMembers();
  }, [lookupOpen]);

  function openLookupModal() {
    setLookupOpen(true);
    setLookupKeyword("");
    setSelectedMemberEmails([]);
    setErrorMessage(null);
  }

  function closeLookupModal() {
    setLookupOpen(false);
    setSelectedMemberEmails([]);
  }

  function toggleSelectedMember(email: string) {
    setSelectedMemberEmails((current) =>
      current.includes(email)
        ? current.filter((item) => item !== email)
        : [...current, email],
    );
  }

  async function handleAddSelectedMembers() {
    if (selectedMemberEmails.length === 0) {
      return;
    }

    setLookupSubmitting(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const result = await addApplicationMembers(application.id, {
        memberEmails: selectedMemberEmails,
      });

      if (result.failedKeys.length > 0) {
        setErrorMessage(`以下成员添加失败：${result.failedKeys.join("、")}`);
      } else {
        setSuccessMessage(`已添加 ${result.successItems.length} 个应用成员。`);
        closeLookupModal();
      }

      setPage(1);
      await loadMembers(1);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "添加应用成员失败，请稍后重试。"));
    } finally {
      setLookupSubmitting(false);
    }
  }

  async function handleRemoveMember(member: ApplicationMemberDto) {
    setProcessingMemberId(member.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const result = await removeApplicationMembers(application.id, {
        memberIds: [member.id],
      });

      if (result.failedKeys.length > 0) {
        setErrorMessage("移除成员失败，请确认该成员不是应用 owner。\n");
      } else {
        setSuccessMessage("应用成员已移除。");
      }

      await loadMembers();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "移除应用成员失败，请稍后重试。"));
    } finally {
      setProcessingMemberId(null);
    }
  }

  async function handleToggleTicketService(member: ApplicationMemberDto) {
    setProcessingMemberId(member.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await updateTicketServiceStatus(application.id, member.id, member.ticketServiceStatus !== 1);
      setSuccessMessage(member.ticketServiceStatus === 1 ? "已关闭工单服务。" : "已开启工单服务。");
      await loadMembers();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新工单服务状态失败，请稍后重试。"));
    } finally {
      setProcessingMemberId(null);
    }
  }

  async function handleToggleCustomerService(member: ApplicationMemberDto) {
    setProcessingMemberId(member.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await updateCustomerServiceStatus(application.id, member.id, member.customerServiceStatus !== 1);
      setSuccessMessage(member.customerServiceStatus === 1 ? "已关闭客服服务。" : "已开启客服服务。");
      await loadMembers();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新客服服务状态失败，请稍后重试。"));
    } finally {
      setProcessingMemberId(null);
    }
  }

  const [tagMemberId, setTagMemberId] = useState<string | null>(null);
  const [tagTags, setTagTags] = useState<MemberTagDto[]>([]);
  const [tagTotalCount, setTagTotalCount] = useState(0);
  const [tagPage, setTagPage] = useState(1);
  const tagPageSize = 20;
  const [tagDimension, setTagDimension] = useState("");
  const [tagValue, setTagValue] = useState("");

  async function loadMemberTags(memberId: string, targetPage = 1) {
    try {
      const result = await getMemberTags(application.id, memberId, targetPage, tagPageSize);
      setTagTags(result.items);
      setTagTotalCount(result.totalCount);
      setTagPage(targetPage);
    } catch {
      // error handled by modal context
    }
  }

  function openTagModal(memberId: string) {
    setTagMemberId(memberId);
    setTagDimension("");
    setTagValue("");
    setTagPage(1);
    setErrorMessage(null);
    setSuccessMessage(null);
    void loadMemberTags(memberId, 1);
  }

  function closeTagModal() {
    setTagMemberId(null);
    setTagTags([]);
    setTagTotalCount(0);
    setTagPage(1);
    setTagDimension("");
    setTagValue("");
  }

  async function handleAddTag() {
    if (!tagMemberId || !tagDimension.trim() || !tagValue.trim()) return;

    setProcessingMemberId(tagMemberId);
    setErrorMessage(null);

    try {
      await addOrUpdateMemberTag(application.id, tagMemberId, {
        dimension: tagDimension.trim(),
        tagValue: tagValue.trim(),
      });
      setSuccessMessage("标签已添加。");
      setTagDimension("");
      setTagValue("");
      await loadMemberTags(tagMemberId, 1);
      await loadMembers();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "添加标签失败，请稍后重试。"));
    } finally {
      setProcessingMemberId(null);
    }
  }

  async function handleRemoveTag(memberId: string, tagId: string) {
    setProcessingMemberId(memberId);
    setErrorMessage(null);

    try {
      await removeMemberTag(application.id, memberId, tagId);
      setSuccessMessage("标签已移除。");
      const newPage = tagTags.length <= 1 && tagPage > 1 ? tagPage - 1 : tagPage;
      await loadMemberTags(memberId, newPage);
      await loadMembers();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "移除标签失败，请稍后重试。"));
    } finally {
      setProcessingMemberId(null);
    }
  }

  async function handleToggleMemberStatus(member: ApplicationMemberDto) {
    setProcessingMemberId(member.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await changeApplicationMemberStatus(application.id, member.id, member.status !== 1);
      setSuccessMessage(member.status === 1 ? "成员已停用。" : "成员已启用。");
      await loadMembers();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新成员状态失败，请稍后重试。"));
    } finally {
      setProcessingMemberId(null);
    }
  }

  async function handleToggleAdminStatus(member: ApplicationMemberDto) {
    setProcessingMemberId(member.id);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await changeMemberAdminStatus(application.id, member.id, !member.isAdmin);
      setSuccessMessage(member.isAdmin ? "已撤销管理员权限。" : "已设为管理员。");
      await loadMembers();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "更新管理员状态失败，请稍后重试。"));
    } finally {
      setProcessingMemberId(null);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 应用成员`}
        description="从团队成员中分配到当前应用，控制谁可以服务该应用客户。"
        actions={
          <>
            <Button onClick={() => { setPage(1); void loadMembers(1); }} variant="secondary">
              刷新成员
            </Button>
            <Button onClick={openLookupModal} variant="primary">
              添加应用成员
            </Button>
          </>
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
      <SectionCard description={`当前共 ${totalCount} 个成员，owner 成员不可移除。可为成员设置服务标签（如语言、技能），用于工单自动分派匹配。`} title="应用成员列表">
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : members.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">当前还没有应用成员。</div>
        ) : (
          <>
            {members.map((member) => (
              <ListRow
                action={
                  <div className="flex flex-wrap gap-2">
                    {!member.isOwner ? (
                      <Button
                        disabled={processingMemberId === member.id}
                        onClick={() => void handleToggleMemberStatus(member)}
                        variant={member.status === 1 ? "secondary" : "primary"}
                      >
                        {processingMemberId === member.id
                          ? "提交中..."
                          : member.status === 1
                            ? "停用"
                            : "启用"}
                      </Button>
                    ) : null}
                    <Button
                      disabled={processingMemberId === member.id}
                      onClick={() => openTagModal(member.id)}
                      variant="secondary"
                    >
                      标签
                    </Button>
                    {!member.isOwner ? (
                      <Button
                        disabled={processingMemberId === member.id}
                        onClick={() => void handleToggleAdminStatus(member)}
                        variant={member.isAdmin ? "secondary" : "primary"}
                      >
                        {processingMemberId === member.id
                          ? "提交中..."
                          : member.isAdmin
                            ? "撤销管理员"
                            : "设为管理员"}
                      </Button>
                    ) : null}
                    <Button
                      disabled={processingMemberId === member.id}
                      onClick={() => void handleToggleTicketService(member)}
                      variant={member.ticketServiceStatus === 1 ? "secondary" : "primary"}
                    >
                      {processingMemberId === member.id
                        ? "提交中..."
                        : member.ticketServiceStatus === 1
                          ? "关闭工单服务"
                          : "开启工单服务"}
                    </Button>
                    <Button
                      disabled={processingMemberId === member.id}
                      onClick={() => void handleToggleCustomerService(member)}
                      variant={member.customerServiceStatus === 1 ? "secondary" : "primary"}
                    >
                      {processingMemberId === member.id
                        ? "提交中..."
                        : member.customerServiceStatus === 1
                          ? "关闭客服服务"
                          : "开启客服服务"}
                    </Button>
                    {!member.isOwner ? (
                      <Button
                        disabled={processingMemberId === member.id}
                        onClick={() => void handleRemoveMember(member)}
                        variant="ghost"
                      >
                        移除
                      </Button>
                    ) : null}
                  </div>
                }
                detail={
                  <div className="flex flex-wrap items-center gap-2">
                    {member.isAdmin ? (
                      <span className="inline-flex items-center rounded-sm border border-accent bg-accent/10 px-1.5 py-0.5 text-[11px] leading-4 text-accent">
                        管理员
                      </span>
                    ) : null}
                    <span className={ticketServiceStatusTone(member.ticketServiceStatus) === "success" ? "text-success" : "text-warning"}>
                      {formatTicketServiceStatus(member.ticketServiceStatus)}
                    </span>
                    <span className={customerServiceStatusTone(member.customerServiceStatus) === "success" ? "text-success" : "text-warning"}>
                      {formatCustomerServiceStatus(member.customerServiceStatus)}
                    </span>
                    <span className={applicationMemberStatusTone(member.status)}>
                      {formatApplicationMemberStatus(member.status)}
                    </span>
                  </div>
                }
                extra={
                  member.tags.length > 0 ? (
                    <div className="mt-1 flex flex-wrap gap-1">
                      {member.tags.map(t => (
                        <span key={t.id} className="inline-flex items-center rounded-sm border border-border-default bg-canvas-subtle px-1.5 py-0.5 text-[11px] leading-4 text-fg-muted">
                          {t.tagValue}
                        </span>
                      ))}
                    </div>
                  ) : undefined
                }
                key={member.id}
                meta={`${member.memberEmail} · ${member.memberAccount || "未绑定账号"} · ${member.isOwner ? "应用 Owner" : member.isAdmin ? "管理员" : `更新时间 ${formatDate(member.updatedAt)}`}`}
                title={member.memberEmail}
                tone={applicationMemberStatusTone(member.status)}
              />
            ))}
            {totalCount > pageSize ? (
              <div className="flex items-center justify-between border-t border-border-default px-4 py-3">
                <span className="text-[12px] text-fg-muted">
                  第 {page} / {Math.ceil(totalCount / pageSize)} 页，共 {totalCount} 条
                </span>
                <div className="flex gap-2">
                  <Button
                    disabled={page <= 1}
                    onClick={() => goToPage(page - 1)}
                    variant="secondary"
                  >
                    上一页
                  </Button>
                  <Button
                    disabled={page >= Math.ceil(totalCount / pageSize)}
                    onClick={() => goToPage(page + 1)}
                    variant="secondary"
                  >
                    下一页
                  </Button>
                </div>
              </div>
            ) : null}
          </>
        )}
      </SectionCard>
      {tagMemberId ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[85vh] w-full max-w-md overflow-hidden rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <div>
                <h2 className="text-[16px] font-semibold text-fg-default">管理标签</h2>
                <p className="mt-1 text-[12px] text-fg-muted">添加或移除服务标签，影响工单分派匹配。</p>
              </div>
              <Button onClick={closeTagModal} variant="ghost">关闭</Button>
            </div>
            <div className="space-y-4 px-4 py-4">
              <div className="flex items-end gap-2">
                <div className="min-w-0 flex-1">
                  <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default">维度</label>
                  <input
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    onChange={(e) => setTagDimension(e.target.value)}
                    placeholder="如 语言、技能、区域"
                    value={tagDimension}
                  />
                </div>
                <div className="min-w-0 flex-1">
                  <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default">值</label>
                  <input
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    onChange={(e) => setTagValue(e.target.value)}
                    placeholder="如 英语、售后、华东"
                    value={tagValue}
                  />
                </div>
                <Button
                  disabled={!tagDimension.trim() || !tagValue.trim()}
                  onClick={() => void handleAddTag()}
                  variant="primary"
                >
                  添加
                </Button>
              </div>
              <div className="max-h-[240px] overflow-auto rounded-sm border border-border-default">
                {tagTags.length === 0 ? (
                  <div className="px-4 py-6 text-[13px] text-fg-muted">暂无标签。</div>
                ) : (
                  tagTags.map((tag) => (
                    <div className="flex items-center justify-between border-b border-border-muted px-4 py-2 last:border-b-0" key={tag.id}>
                      <span className="text-[13px] text-fg-default">
                        <span className="font-semibold">{tag.dimension}</span>: {tag.tagValue}
                      </span>
                      <Button
                        onClick={() => void handleRemoveTag(tagMemberId, tag.id)}
                        variant="ghost"
                      >
                        删除
                      </Button>
                    </div>
                  ))
                )}
              </div>
              {tagTotalCount > tagPageSize ? (
                <div className="flex items-center justify-between border-t border-border-default pt-3">
                  <span className="text-[12px] text-fg-muted">
                    第 {tagPage} / {Math.ceil(tagTotalCount / tagPageSize)} 页，共 {tagTotalCount} 条
                  </span>
                  <div className="flex gap-2">
                    <Button
                      disabled={tagPage <= 1}
                      onClick={() => tagMemberId && void loadMemberTags(tagMemberId, tagPage - 1)}
                      variant="secondary"
                    >
                      上一页
                    </Button>
                    <Button
                      disabled={tagPage >= Math.ceil(tagTotalCount / tagPageSize)}
                      onClick={() => tagMemberId && void loadMemberTags(tagMemberId, tagPage + 1)}
                      variant="secondary"
                    >
                      下一页
                    </Button>
                  </div>
                </div>
              ) : null}
            </div>
          </div>
        </div>
      ) : null}
      {lookupOpen ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[85vh] w-full max-w-3xl overflow-hidden rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <div>
                <h2 className="text-[16px] font-semibold text-fg-default">选择团队成员</h2>
                <p className="mt-1 text-[12px] text-fg-muted">从已加入团队的成员中多选后添加到当前应用。</p>
              </div>
              <Button onClick={closeLookupModal} variant="ghost">
                关闭
              </Button>
            </div>
            <div className="space-y-4 px-4 py-4">
              <div className="flex flex-col gap-3 md:flex-row md:items-end">
                <div className="min-w-0 flex-1">
                  <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="team-member-lookup-keyword">
                    搜索成员
                  </label>
                  <input
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    id="team-member-lookup-keyword"
                    onChange={(event) => setLookupKeyword(event.target.value)}
                    placeholder="按邮箱搜索"
                    value={lookupKeyword}
                  />
                </div>
                <div className="flex gap-2">
                  <Button
                    onClick={() => {
                      setLookupKeyword("");
                    }}
                    variant="ghost"
                  >
                    重置
                  </Button>
                </div>
              </div>
              <div className="max-h-[380px] overflow-auto rounded-sm border border-border-default">
                {lookupLoading ? (
                  <div className="px-4 py-6 text-[13px] text-fg-muted">正在加载团队成员...</div>
                ) : visibleLookupMembers.length === 0 ? (
                  <div className="px-4 py-6 text-[13px] text-fg-muted">当前没有可选择的团队成员。</div>
                ) : (
                  visibleLookupMembers.map((member) => {
                    const disabled = existingMemberAccountIds.has(member.memberAccountId);
                    const checked = selectedMemberEmails.includes(member.memberEmail);

                    return (
                      <label
                        className="flex cursor-pointer items-start gap-3 border-b border-border-muted px-4 py-3 last:border-b-0 hover:bg-canvas-subtle"
                        key={member.id}
                      >
                        <input
                          checked={checked}
                          className="mt-1"
                          disabled={disabled}
                          onChange={() => toggleSelectedMember(member.memberEmail)}
                          type="checkbox"
                        />
                        <div className="min-w-0 flex-1">
                          <div className="flex flex-wrap items-center gap-2">
                            <span className="text-[13px] font-semibold text-fg-default">{member.memberEmail}</span>
                            {disabled ? (
                              <span className="text-[11px] font-semibold text-fg-muted">已在应用中</span>
                            ) : null}
                          </div>
                          <p className="mt-1 text-[12px] text-fg-muted">
                            {member.joinTime ? `加入时间 ${formatDate(member.joinTime)}` : "尚无加入时间"}
                          </p>
                        </div>
                      </label>
                    );
                  })
                )}
              </div>
              <div className="flex flex-col gap-3 border-t border-border-default pt-4 md:flex-row md:items-center md:justify-between">
                <div className="text-[12px] text-fg-muted">
                  共加载 {lookupMembers.length} 名团队成员，当前筛选结果 {visibleLookupMembers.length} 人，已选 {selectedMemberEmails.length} 人。
                </div>
                <div className="flex flex-wrap gap-2">
                  <Button onClick={closeLookupModal} variant="ghost">
                    取消
                  </Button>
                  <Button
                    disabled={lookupSubmitting || selectedMemberEmails.length === 0}
                    onClick={() => void handleAddSelectedMembers()}
                    variant="primary"
                  >
                    {lookupSubmitting ? "添加中..." : "添加成员"}
                  </Button>
                </div>
              </div>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}
