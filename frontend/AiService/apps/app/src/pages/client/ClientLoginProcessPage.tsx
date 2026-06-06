import { useEffect, useState } from "react";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";

import { useCustomerAuth } from "../../auth/CustomerAuthProvider";
import { saveServiceEndCallback } from "../../features/customer-auth/service-end-callback";
import { authenticateClient } from "../../features/customer-auth/api";
import { resolveErrorMessage } from "../../lib/error-message";

export function ClientLoginProcessPage() {
  const auth = useCustomerAuth();
  const navigate = useNavigate();
  const params = useParams();
  const [searchParams] = useSearchParams();
  const appId = params.appId ?? "";
  const credentialCode = searchParams.get("credentialCode") ?? "";
  const signature = searchParams.get("signature") ?? "";
  const endCallbackUrl = searchParams.get("endCallbackUrl");
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    saveServiceEndCallback(appId, endCallbackUrl);

    // 当 URL 中带有 credentialCode 和 signature 时，始终重新认证，
    // 不要复用 localStorage 中缓存的旧 session（否则更改客户 ID 后登录会仍使用旧 ID）。
    const hasFreshCredentials = !!appId && !!credentialCode && !!signature;

    if (!hasFreshCredentials) {
      if (auth.status === "authenticated") {
        navigate(`/client/${appId}/chat`, { replace: true });
        return;
      }

      setErrorMessage("缺少 appId、credentialCode 或 signature，无法完成客户自动登录。");
      return;
    }

    let cancelled = false;

    async function login() {
      setErrorMessage(null);

      try {
        const result = await authenticateClient({
          appId,
          credentialCode,
          signature,
        });

        if (cancelled) {
          return;
        }

        auth.establishSession(result);
        navigate(`/client/${appId}/chat`, { replace: true });
      } catch (error) {
        if (!cancelled) {
          setErrorMessage(resolveErrorMessage(error, "客户自动登录失败，请检查凭证编号和签名是否正确。"));
        }
      }
    }

    void login();

    return () => {
      cancelled = true;
    };
  }, [appId, auth, credentialCode, endCallbackUrl, navigate, signature]);

  return (
    <div className="flex min-h-[520px] w-full min-w-0 flex-1 items-center justify-center px-6 py-12">
      <div className="w-full max-w-sm space-y-6 text-center">
        <div className="inline-flex h-10 w-10 items-center justify-center rounded-sm border border-border-default bg-canvas-default text-[14px] font-bold text-fg-default shadow-sm">
          AI
        </div>
        <div className="space-y-2">
          <h1 className="text-[20px] font-semibold tracking-[-0.02em] text-fg-default">正在登录客户服务</h1>
          <p className="text-[13px] leading-5 text-fg-muted">
            正在使用凭证编号和签名换取客户访问令牌，完成后将自动进入聊天页面。
          </p>
        </div>
        {errorMessage ? (
          <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-4 py-3 text-left text-[13px] leading-6 text-danger">
            {errorMessage}
          </div>
        ) : (
          <div className="flex items-center justify-center gap-2.5 rounded-sm border border-border-default bg-canvas-subtle px-4 py-3 text-[13px] leading-6 text-fg-muted">
            <svg className="h-4 w-4 shrink-0 text-fg-muted" viewBox="0 0 16 16" fill="none">
              <circle cx="8" cy="8" r="6" stroke="currentColor" strokeWidth="2" strokeDasharray="40 10" strokeLinecap="round">
                <animateTransform attributeName="transform" type="rotate" from="0 8 8" to="360 8 8" dur="0.6s" repeatCount="indefinite" />
              </circle>
            </svg>
            登录中，请稍候...
          </div>
        )}
      </div>
    </div>
  );
}