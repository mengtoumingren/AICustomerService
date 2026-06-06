import { useState } from "react";
import { Link, Navigate, useLocation, useNavigate } from "react-router-dom";

import { Button, Card } from "@aiservice/ui";

import { useAuth } from "../../auth/AuthProvider";
import { resolveErrorMessage } from "../../lib/error-message";

type LocationState = {
  from?: {
    pathname?: string;
    search?: string;
  };
  registered?: boolean;
};

export function LoginPage() {
  const auth = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [account, setAccount] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  if (auth.status === "authenticated") {
    return <Navigate replace to="/user/overview" />;
  }

  const locationState = location.state as LocationState | null;
  const targetPath = locationState?.from?.pathname
    ? `${locationState.from.pathname}${locationState.from.search ?? ""}`
    : "/user/overview";
  const justRegistered = locationState?.registered;

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSubmitting(true);
    setErrorMessage(null);

    try {
      await auth.login({ account, password });
      navigate(targetPath, { replace: true });
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "登录失败，请检查账号和密码。"));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="min-h-screen overflow-hidden bg-canvas-subtle px-4 py-6 lg:px-6 lg:py-10">
      <div className="mx-auto flex min-h-[calc(100vh-3rem)] max-w-[1240px] items-center justify-center">
        <div className="relative w-full max-w-[520px]">
          <div className="absolute inset-x-10 top-0 h-48 rounded-full bg-[radial-gradient(circle,rgba(9,105,218,0.16),transparent_70%)] blur-2xl" />
          <Card className="relative overflow-hidden border-border-default bg-canvas-default p-6 shadow-[0_24px_60px_rgba(31,35,40,0.08)] lg:p-8">
            <div className="absolute inset-x-0 top-0 h-32 bg-[linear-gradient(180deg,rgba(246,248,250,0.9)_0%,rgba(246,248,250,0)_100%)] dark:bg-[linear-gradient(180deg,rgba(22,27,34,0.72)_0%,rgba(22,27,34,0)_100%)]" />

            <div className="relative space-y-6">
              <div className="flex items-center gap-3">
                <div className="inline-flex h-10 w-10 items-center justify-center rounded-sm border border-border-default bg-canvas-default text-[14px] font-bold text-fg-default shadow-sm">
                  AI
                </div>
                <p className="text-[12px] font-semibold uppercase tracking-[0.08em] text-fg-muted">
                  AiService Console
                </p>
              </div>

              <div className="space-y-3 border-b border-border-default pb-6">
                <h1 className="text-[34px] font-semibold leading-[1.08] tracking-[-0.04em] text-fg-default lg:text-[40px]">
                  登录
                </h1>
                <p className="max-w-2xl text-[14px] leading-7 text-fg-muted">
                  登录后即可使用控制台各项功能。
                </p>
              </div>

              <form className="space-y-4" onSubmit={handleSubmit}>
                <div>
                  <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="account">
                    账号
                  </label>
                  <input
                    className="h-10 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    id="account"
                    onChange={(event) => setAccount(event.target.value)}
                    placeholder="请输入账号"
                    required
                    value={account}
                  />
                </div>
                <div>
                  <div className="mb-2 flex items-center justify-between gap-3">
                    <label className="inline-block text-[12px] font-semibold text-fg-default" htmlFor="password">
                      密码
                    </label>
                    <button
                      className="text-[12px] font-semibold text-accent hover:text-accent-hover"
                      onClick={() => setShowPassword((value) => !value)}
                      type="button"
                    >
                      {showPassword ? "隐藏" : "显示"}
                    </button>
                  </div>
                  <input
                    className="h-10 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    id="password"
                    onChange={(event) => setPassword(event.target.value)}
                    placeholder="请输入密码"
                    required
                    type={showPassword ? "text" : "password"}
                    value={password}
                  />
                </div>

                {justRegistered && (
                  <div className="rounded-sm border border-[rgba(9,105,218,0.24)] bg-[rgba(9,105,218,0.08)] px-3 py-2 text-[12px] leading-5 text-accent-hover">
                    注册成功，请使用您的账号和密码登录。
                  </div>
                )}

                {errorMessage ? (
                  <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
                    {errorMessage}
                  </div>
                ) : null}

                <Button className="w-full" disabled={submitting} type="submit" variant="primary">
                  {submitting ? "登录中..." : "登录"}
                </Button>

                <p className="text-center text-[12px] text-fg-muted">
                  还没有账号？
                  <Link className="font-semibold text-accent hover:text-accent-hover" to="/auth/register">
                    立即注册
                  </Link>
                </p>
              </form>

              <div className="relative">
                <div className="absolute inset-0 flex items-center">
                  <div className="w-full border-t border-border-default" />
                </div>
                <div className="relative flex justify-center text-[12px]">
                  <span className="bg-canvas-default px-2 text-fg-muted">或</span>
                </div>
              </div>

              <a
                className="flex h-10 w-full items-center justify-center gap-2 rounded-sm border border-border-default bg-canvas-default text-[14px] font-medium text-fg-default transition hover:bg-canvas-subtle"
                href={`${import.meta.env.VITE_GATEWAY_BASE_URL || "https://app-aiservice.pandorabox.top"}/identity-service/api/auth/signin-github`}
              >
                <svg className="h-5 w-5" viewBox="0 0 16 16" fill="currentColor">
                  <path d="M8 0C3.58 0 0 3.58 0 8c0 3.54 2.29 6.53 5.47 7.59.4.07.55-.17.55-.38 0-.19-.01-.82-.01-1.49-2.01.37-2.53-.49-2.69-.94-.09-.23-.48-.94-.82-1.13-.28-.15-.68-.52-.01-.53.63-.01 1.08.58 1.23.82.72 1.21 1.87.87 2.33.66.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82.64-.18 1.32-.27 2-.27.68 0 1.36.09 2 .27 1.53-1.04 2.2-.82 2.2-.82.44 1.1.16 1.92.08 2.12.51.56.82 1.27.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48 0 1.07-.01 1.93-.01 2.2 0 .21.15.46.55.38A8.013 8.013 0 0016 8c0-4.42-3.58-8-8-8z" />
                </svg>
                使用 GitHub 登录
              </a>
            </div>
          </Card>
        </div>
      </div>
    </div>
  );
}
