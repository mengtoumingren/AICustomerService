import { useEffect, useState } from "react";
import { PageHeader } from "@aiservice/ui";
import { useAuth } from "../../auth/AuthProvider";
import { getUserConfiguration, type ConfigurationEntryDto } from "../../features/user-configuration/api";
import { SectionCard, SurfaceCard } from "../shared/PageBlocks";

export function OrganizationInfoPage() {
  const auth = useAuth();
  const user = auth.user;
  const [configs, setConfigs] = useState<ConfigurationEntryDto[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    getUserConfiguration()
      .then((res) => setConfigs(res.configurations))
      .catch(() => {})
      .finally(() => setLoading(false));
  }, []);

  const getValue = (key: string): string =>
    configs.find((c) => c.key === key)?.value ?? "-";

  const level = getValue("identity.level");
  const maxApps = getValue("applications.max-count");
  const maxAppMembers = getValue("applications.max-member-count");
  const maxTeamMembers = getValue("teams.max-member-count");
  const maxKb = getValue("knowledgebase.max-count");
  const maxTools = getValue("agents.max-custom-tools");
  const maxSkills = getValue("agents.max-skills");
  const maxPlugins = getValue("conversation.max-message-plugins");
  const callQuota = getValue("agents.default-monthly-call-quota");

  const accountFields = [
    { label: "账号", value: user?.account ?? "-" },
    { label: "用户名", value: user?.username ?? "-" },
    { label: "邮箱", value: user?.email ?? "-" },
    { label: "账号状态", value: user?.isActive ? "已启用" : "已停用" },
  ];

  const quotaItems = loading
    ? []
    : [
        { label: "用户等级", value: `Lv.${level}`, hint: "当前账号的服务等级，等级越高可用的功能与配额越多。" },
        { label: "应用配额", value: maxApps, hint: "当前账号最多可创建的应用数量。达到上限后需升级等级或联系管理员。" },
        { label: "应用成员配额", value: maxAppMembers, hint: "每个应用内最多可添加的成员数量，包括所有角色。" },
        { label: "团队配额", value: maxTeamMembers, hint: "每个团队内最多可容纳的成员数量。团队用于跨应用协作管理。" },
        { label: "知识库配额", value: maxKb, hint: "当前账号最多可创建的知识库数量。知识库用于集中管理问答素材。" },
        { label: "自定义工具", value: maxTools === "0" ? "未开放" : maxTools, hint: maxTools === "0" ? "当前等级未开放自定义工具上传功能。" : "可上传的自定义工具数量，用于扩展 AI 能力。" },
        { label: "技能配额", value: maxSkills, hint: "当前账号最多可创建的技能数量。技能定义了 AI 的行为与工具编排。" },
        { label: "消息插件", value: maxPlugins, hint: "当前账号最多可管理的消息插件数量。插件用于在会话中嵌入自定义功能。" },
        { label: "模型调用额度", value: callQuota, hint: "每月默认的 AI 模型调用次数上限。超出后需等待下月重置或申请扩容。" },
      ];

  return (
    <div className="space-y-6">
      <PageHeader
        title="账号信息"
        description="查看账号基础信息，包括账号、用户名和邮箱等资料。"
      />
      <SurfaceCard description="账号基础资料，不可编辑。" title="基础资料">
        <div className="mt-6 grid gap-4 md:grid-cols-2">
          {accountFields.map((field) => (
            <div className="rounded-sm border border-border-default bg-canvas-subtle p-3" key={field.label}>
              <p className="text-[12px] font-semibold text-fg-muted">{field.label}</p>
              <p className="mt-2 text-[14px] text-fg-default">{field.value}</p>
            </div>
          ))}
        </div>
      </SurfaceCard>

      {!loading && configs.length > 0 && (
        <SectionCard title="等级与配额" description="当前账号等级及各项资源使用额度。">
          <div className="divide-y divide-border-muted">
            {quotaItems.map((item) => (
              <div className="flex items-center justify-between gap-4 px-4 py-3" key={item.label}>
                <div className="min-w-0 flex-1">
                  <p className="text-[13px] font-semibold text-fg-default">{item.label}</p>
                  <p className="mt-0.5 text-[12px] text-fg-muted">{item.hint}</p>
                </div>
                <span className="shrink-0 text-[15px] font-semibold text-fg-default">{item.value}</span>
              </div>
            ))}
          </div>
        </SectionCard>
      )}
    </div>
  );
}
