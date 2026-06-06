import { useEffect, useRef, useState } from "react";
import { Link, Navigate, useNavigate } from "react-router-dom";

import { Button, Card } from "@aiservice/ui";

import { useAuth } from "../../auth/AuthProvider";
import { requestJson } from "../../lib/http";
import { resolveErrorMessage } from "../../lib/error-message";

type RegisterResult = {
  userId: string;
  message: string;
};

export function RegisterPage() {
  const auth = useAuth();
  const navigate = useNavigate();
  const [account, setAccount] = useState("");
  const [username, setUsername] = useState("");
  const [email, setEmail] = useState("");
  const [verificationCode, setVerificationCode] = useState("");
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [sendingCode, setSendingCode] = useState(false);
  const [codeSent, setCodeSent] = useState(false);
  const [countdown, setCountdown] = useState(0);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const countdownRef = useRef<ReturnType<typeof setInterval>>(undefined);

  useEffect(() => {
    if (countdown > 0) {
      countdownRef.current = setInterval(() => {
        setCountdown((prev) => {
          if (prev <= 1) {
            clearInterval(countdownRef.current);
            return 0;
          }
          return prev - 1;
        });
      }, 1000);
    }

    return () => clearInterval(countdownRef.current);
  }, [countdown]);

  if (auth.status === "authenticated") {
    return <Navigate replace to="/user/overview" />;
  }

  async function handleSendCode() {
    if (!email) {
      setErrorMessage("请先输入邮箱地址");
      return;
    }

    setSendingCode(true);
    setErrorMessage(null);

    try {
      await requestJson("/identity-service/api/auth/send-verification-code", {
        method: "POST",
        body: JSON.stringify({ email }),
      });
      setCodeSent(true);
      setCountdown(60);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "验证码发送失败，请检查邮箱是否正确。"));
    } finally {
      setSendingCode(false);
    }
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setErrorMessage(null);

    if (password !== confirmPassword) {
      setErrorMessage("两次输入的密码不一致");
      return;
    }

    if (!verificationCode) {
      setErrorMessage("请先获取并输入验证码");
      return;
    }

    setSubmitting(true);

    try {
      await requestJson<RegisterResult>("/identity-service/api/auth/register", {
        method: "POST",
        body: JSON.stringify({ account, username, email, password, verificationCode }),
      });
      navigate("/auth/login", { state: { registered: true }, replace: true });
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "注册失败，请检查信息后重试。"));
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
                  创建账号
                </h1>
                <p className="max-w-2xl text-[14px] leading-7 text-fg-muted">
                  注册后即可使用客服助手、应用管理等服务。
                </p>
              </div>

              <form className="space-y-4" onSubmit={handleSubmit}>
                <div>
                  <label
                    className="mb-2 inline-block text-[12px] font-semibold text-fg-default"
                    htmlFor="account"
                  >
                    账号
                  </label>
                  <input
                    className="h-10 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    id="account"
                    onChange={(event) => setAccount(event.target.value)}
                    placeholder="请设置账号"
                    required
                    value={account}
                  />
                </div>

                <div>
                  <label
                    className="mb-2 inline-block text-[12px] font-semibold text-fg-default"
                    htmlFor="username"
                  >
                    用户名
                  </label>
                  <input
                    className="h-10 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    id="username"
                    onChange={(event) => setUsername(event.target.value)}
                    placeholder="请输入用户名"
                    required
                    value={username}
                  />
                </div>

                <div>
                  <label
                    className="mb-2 inline-block text-[12px] font-semibold text-fg-default"
                    htmlFor="email"
                  >
                    邮箱
                  </label>
                  <div className="flex gap-2">
                    <input
                      className="h-10 flex-1 rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                      id="email"
                      onChange={(event) => setEmail(event.target.value)}
                      placeholder="请输入邮箱"
                      required
                      type="email"
                      value={email}
                    />
                    <Button
                      className="shrink-0"
                      disabled={sendingCode || countdown > 0 || !email}
                      onClick={handleSendCode}
                      type="button"
                      variant="secondary"
                    >
                      {sendingCode ? "发送中..." : countdown > 0 ? `${countdown}秒后重试` : codeSent ? "重新发送" : "获取验证码"}
                    </Button>
                  </div>
                </div>

                {codeSent && (
                  <div>
                    <label
                      className="mb-2 inline-block text-[12px] font-semibold text-fg-default"
                      htmlFor="verificationCode"
                    >
                      验证码
                    </label>
                    <input
                      className="h-10 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                      id="verificationCode"
                      onChange={(event) => setVerificationCode(event.target.value)}
                      placeholder="请输入 6 位验证码"
                      required
                      value={verificationCode}
                    />
                  </div>
                )}

                <div>
                  <div className="mb-2 flex items-center justify-between gap-3">
                    <label
                      className="inline-block text-[12px] font-semibold text-fg-default"
                      htmlFor="password"
                    >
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
                    placeholder="请设置密码"
                    required
                    type={showPassword ? "text" : "password"}
                    value={password}
                  />
                </div>

                <div>
                  <label
                    className="mb-2 inline-block text-[12px] font-semibold text-fg-default"
                    htmlFor="confirmPassword"
                  >
                    确认密码
                  </label>
                  <input
                    className="h-10 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    id="confirmPassword"
                    onChange={(event) => setConfirmPassword(event.target.value)}
                    placeholder="请再次输入密码"
                    required
                    type={showPassword ? "text" : "password"}
                    value={confirmPassword}
                  />
                </div>

                {errorMessage && (
                  <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
                    {errorMessage}
                  </div>
                )}

                <Button
                  className="w-full"
                  disabled={submitting}
                  type="submit"
                  variant="primary"
                >
                  {submitting ? "注册中..." : "注册"}
                </Button>

                <p className="text-center text-[12px] text-fg-muted">
                  已有账号？
                  <Link
                    className="font-semibold text-accent hover:text-accent-hover"
                    to="/auth/login"
                  >
                    立即登录
                  </Link>
                </p>
              </form>
            </div>
          </Card>
        </div>
      </div>
    </div>
  );
}
