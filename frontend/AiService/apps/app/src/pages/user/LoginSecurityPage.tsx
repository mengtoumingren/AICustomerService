import { useState } from "react";

import { Button, PageHeader } from "@aiservice/ui";

import { useAuth } from "../../auth/AuthProvider";
import { authenticatedRequestJson } from "../../lib/http";
import { resolveErrorMessage } from "../../lib/error-message";
import { SurfaceCard } from "../shared/PageBlocks";

export function LoginSecurityPage() {
  const auth = useAuth();
  const [oldPassword, setOldPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [verificationCode, setVerificationCode] = useState("");
  const [showPasswords, setShowPasswords] = useState(false);
  const [sendingCode, setSendingCode] = useState(false);
  const [codeSent, setCodeSent] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  async function handleSendCode() {
    setSendingCode(true);
    setErrorMessage(null);

    try {
      await authenticatedRequestJson("/identity-service/api/user/send-password-change-code", {
        method: "POST",
      });
      setCodeSent(true);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "验证码发送失败，请稍后重试。"));
    } finally {
      setSendingCode(false);
    }
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setErrorMessage(null);
    setSuccessMessage(null);

    if (newPassword !== confirmPassword) {
      setErrorMessage("两次输入的新密码不一致");
      return;
    }

    if (!verificationCode) {
      setErrorMessage("请先获取并输入验证码");
      return;
    }

    setSubmitting(true);

    try {
      await authenticatedRequestJson("/identity-service/api/user/change-password", {
        method: "POST",
        body: JSON.stringify({ oldPassword, newPassword, verificationCode }),
      });
      setSuccessMessage("密码修改成功。");
      setOldPassword("");
      setNewPassword("");
      setConfirmPassword("");
      setVerificationCode("");
      setCodeSent(false);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "密码修改失败，请检查信息后重试。"));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title="登录与安全"
        description="管理当前账号的登录密码。修改密码需要先通过邮箱验证。"
      />

      {errorMessage && (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      )}

      {successMessage && (
        <div className="rounded-sm border border-[rgba(9,105,218,0.24)] bg-[rgba(9,105,218,0.08)] px-3 py-2 text-[12px] leading-5 text-accent-hover">
          {successMessage}
        </div>
      )}

      <SurfaceCard description="修改当前账号的登录密码。" title="修改密码">
        <form className="mt-6 space-y-6" onSubmit={handleSubmit}>
          <div>
            <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="oldPassword">
              当前密码
            </label>
            <input
              className="h-10 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
              id="oldPassword"
              onChange={(event) => setOldPassword(event.target.value)}
              placeholder="请输入当前密码"
              required
              type={showPasswords ? "text" : "password"}
              value={oldPassword}
            />
          </div>

          <div>
            <div className="mb-2 flex items-center justify-between gap-4">
              <label className="inline-block text-[12px] font-semibold text-fg-default" htmlFor="newPassword">
                新密码
              </label>
              <button
                className="text-[12px] font-semibold text-accent hover:text-accent-hover"
                onClick={() => setShowPasswords((value) => !value)}
                type="button"
              >
                {showPasswords ? "隐藏" : "显示"}
              </button>
            </div>
            <input
              className="h-10 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
              id="newPassword"
              onChange={(event) => setNewPassword(event.target.value)}
              placeholder="请设置新密码"
              required
              type={showPasswords ? "text" : "password"}
              value={newPassword}
            />
          </div>

          <div>
            <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="confirmPassword">
              确认新密码
            </label>
            <input
              className="h-10 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
              id="confirmPassword"
              onChange={(event) => setConfirmPassword(event.target.value)}
              placeholder="请再次输入新密码"
              required
              type={showPasswords ? "text" : "password"}
              value={confirmPassword}
            />
          </div>

          <div>
            <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="verificationCode">
              邮箱验证码
            </label>
            <div className="flex gap-4">
              <input
                className="h-10 flex-1 rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="verificationCode"
                onChange={(event) => setVerificationCode(event.target.value)}
                placeholder="请输入 6 位验证码"
                required
                value={verificationCode}
              />
              <Button
                className="shrink-0"
                disabled={sendingCode || codeSent}
                onClick={handleSendCode}
                type="button"
                variant="secondary"
              >
                {sendingCode ? "发送中..." : codeSent ? "已发送" : "获取验证码"}
              </Button>
            </div>
            {codeSent && (
              <p className="mt-2 text-[12px] text-fg-muted">
                验证码已发送至 {auth.user?.email}
              </p>
            )}
          </div>

          <Button disabled={submitting} type="submit" variant="primary">
            {submitting ? "修改中..." : "修改密码"}
          </Button>
        </form>
      </SurfaceCard>
    </div>
  );
}
