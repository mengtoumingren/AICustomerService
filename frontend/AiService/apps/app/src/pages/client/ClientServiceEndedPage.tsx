import { useMemo } from "react";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";

import { Button } from "@aiservice/ui";

import { getServiceEndCallback } from "../../features/customer-auth/service-end-callback";

function getReasonCopy(reason: string | null) {
  if (reason === "customer") {
    return "你已主动结束本次在线服务。";
  }

  if (reason === "agent") {
    return "客服已结束本次在线服务。";
  }

  return "本次在线服务已结束。";
}

export function ClientServiceEndedPage() {
  const navigate = useNavigate();
  const params = useParams();
  const [searchParams] = useSearchParams();
  const appId = params.appId ?? "";
  const reason = searchParams.get("reason");
  const callbackUrl = useMemo(() => getServiceEndCallback(appId), [appId]);

  return (
    <div className="flex min-h-[520px] w-full min-w-0 flex-1 items-center justify-center px-6 py-12">
      <div className="w-full max-w-2xl space-y-5 text-center">
        <div className="space-y-3">
          <h1 className="text-[24px] font-semibold tracking-[-0.02em] text-fg-default">在线服务已结束</h1>
          <p className="text-[14px] leading-6 text-fg-muted">{getReasonCopy(reason)}</p>
          <p className="text-[14px] leading-6 text-fg-muted">
            你可以重新发起新的服务会话，也可以返回接入当前页面的业务系统。
          </p>
        </div>

        <div className="rounded-sm border border-border-default bg-canvas-subtle px-4 py-4 text-left text-[13px] leading-6 text-fg-muted">
          <div>当前应用编码：{appId || "未识别"}</div>
          <div>结束页路径：/client/{appId || ":appId"}/service-ended</div>
          <div>可选回调地址：{callbackUrl ?? "未配置 endCallbackUrl，将停留在当前页面。"}</div>
        </div>

        <div className="flex flex-wrap items-center justify-center gap-3">
          <Button onClick={() => navigate(`/client/${appId}/login`, { replace: true })} variant="primary">
            重新发起服务
          </Button>
          {callbackUrl ? (
            <Button onClick={() => window.location.assign(callbackUrl)} variant="secondary">
              返回接入系统
            </Button>
          ) : null}
        </div>
      </div>
    </div>
  );
}