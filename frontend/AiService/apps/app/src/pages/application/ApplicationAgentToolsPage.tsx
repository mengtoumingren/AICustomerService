import { useState } from "react";
import { useOutletContext } from "react-router-dom";

import { PageHeader } from "@aiservice/ui";

import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { ApplicationAgentSystemTools } from "./ApplicationAgentSystemTools";
import { ApplicationAgentCustomTools } from "./ApplicationAgentCustomTools";

export function ApplicationAgentToolsPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [tab, setTab] = useState<"system" | "custom">("system");

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 工具管理`}
        description="查看系统工具和管理自定义工具包。"
      />
      <div className="flex gap-1 rounded-sm bg-canvas-subtle p-1">
        <button
          className={`flex-1 rounded-sm px-4 py-2 text-[13px] font-semibold transition ${
            tab === "system"
              ? "bg-canvas-default text-fg-default shadow-sm"
              : "text-fg-muted hover:text-fg-default"
          }`}
          onClick={() => setTab("system")}
        >
          工具概览
        </button>
        <button
          className={`flex-1 rounded-sm px-4 py-2 text-[13px] font-semibold transition ${
            tab === "custom"
              ? "bg-canvas-default text-fg-default shadow-sm"
              : "text-fg-muted hover:text-fg-default"
          }`}
          onClick={() => setTab("custom")}
        >
          自定义工具
        </button>
      </div>
      {tab === "system" ? <ApplicationAgentSystemTools appId={application.appId} /> : <ApplicationAgentCustomTools />}
    </div>
  );
}
