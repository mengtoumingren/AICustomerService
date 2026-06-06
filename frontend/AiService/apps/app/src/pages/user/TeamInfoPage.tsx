import { type FormEvent, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";

import { Button, PageHeader, SkeletonForm } from "@aiservice/ui";

import { applyToJoinTeam, createOrUpdateTeam, getCurrentTeam, leaveTeam, type TeamContextDto } from "../../features/teams/api";
import { clearTeamProfile, loadSavedTeamProfile, saveTeamProfile, toSavedTeamProfileFromContext } from "../../features/teams/setup";
import { resolveErrorMessage } from "../../lib/error-message";
import { SurfaceCard } from "../shared/PageBlocks";

export function TeamInfoPage() {
  const navigate = useNavigate();
  const initialTeamProfile = loadSavedTeamProfile();
  const [teamForm, setTeamForm] = useState(
    () => initialTeamProfile ?? { code: "", description: "", name: "" },
  );
  const [loadingTeam, setLoadingTeam] = useState(true);
  const [savingTeam, setSavingTeam] = useState(false);
  const [applying, setApplying] = useState(false);
  const [applyTeamCode, setApplyTeamCode] = useState("");
  const [leaving, setLeaving] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [teamContext, setTeamContext] = useState<TeamContextDto | null>(null);

  const ownedTeam = teamContext?.ownedTeam ?? null;
  const joinedTeam = teamContext?.joinedTeam ?? null;

  useEffect(() => {
    let cancelled = false;

    async function loadTeam() {
      setLoadingTeam(true);

      try {
        const currentTeam = await getCurrentTeam();
        if (cancelled) {
          return;
        }

        if (!currentTeam) {
          clearTeamProfile();
          setTeamContext(null);
          setTeamForm({ code: "", description: "", name: "" });
          return;
        }

        const nextProfile = toSavedTeamProfileFromContext(currentTeam);
        if (nextProfile) {
          saveTeamProfile(nextProfile);
        }
        setTeamContext(currentTeam);
        setTeamForm(
          currentTeam.ownedTeam
            ? {
                code: currentTeam.ownedTeam.code,
                description: currentTeam.ownedTeam.description,
                name: currentTeam.ownedTeam.name,
              }
            : { code: "", description: "", name: "" },
        );
      } catch (error) {
        if (cancelled) {
          return;
        }

        setErrorMessage(resolveErrorMessage(error, "获取团队信息失败，请稍后重试。"));
      } finally {
        if (!cancelled) {
          setLoadingTeam(false);
        }
      }
    }

    void loadTeam();

    return () => {
      cancelled = true;
    };
  }, []);

  async function handleSaveTeam(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSavingTeam(true);
    setErrorMessage(null);

    try {
      const result = await createOrUpdateTeam(teamForm);
      const nextProfile = toSavedTeamProfileFromContext(result);
      if (nextProfile) {
        saveTeamProfile(nextProfile);
      }
      setTeamContext(result);
      setTeamForm(
        result.ownedTeam
          ? {
              code: result.ownedTeam.code,
              description: result.ownedTeam.description,
              name: result.ownedTeam.name,
            }
          : teamForm,
      );
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "保存团队失败，请稍后重试。"));
    } finally {
      setSavingTeam(false);
    }
  }

  async function handleLeaveTeam() {
    setLeaving(true);
    setErrorMessage(null);

    try {
      await leaveTeam();
      const nextContext = await getCurrentTeam();
      const nextProfile = toSavedTeamProfileFromContext(nextContext);

      if (nextProfile) {
        saveTeamProfile(nextProfile);
      } else {
        clearTeamProfile();
      }

      setTeamContext(nextContext);
      setTeamForm(
        nextContext?.ownedTeam
          ? {
              code: nextContext.ownedTeam.code,
              description: nextContext.ownedTeam.description,
              name: nextContext.ownedTeam.name,
            }
          : { code: "", description: "", name: "" },
      );
      navigate("/user/team/info", { replace: true });
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "退出团队失败，请稍后重试。"));
    } finally {
      setLeaving(false);
    }
  }

  async function handleApplyToJoin(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setApplying(true);
    setErrorMessage(null);

    try {
      await applyToJoinTeam(applyTeamCode.trim());
      setApplyTeamCode("");
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "申请加入团队失败，请稍后重试。"));
    } finally {
      setApplying(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title="团队信息"
        description="查看当前团队信息。只有团队所有者可以更新团队名称、编号和说明。"
      />

      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}

      <div className="space-y-6">
        <SurfaceCard description={ownedTeam ? "查看和维护自己拥有的团队信息。" : "创建当前账号所属团队，提交后即可使用。"} title={ownedTeam ? "我的团队信息" : "创建团队"}>
          {loadingTeam ? <SkeletonForm fields={3} /> : null}
          <form className="mt-4 space-y-4" onSubmit={handleSaveTeam}>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="team-name">
                团队名称
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                disabled={loadingTeam}
                id="team-name"
                onChange={(event) => setTeamForm((current) => ({ ...current, name: event.target.value }))}
                placeholder="例如：Acme 服务团队"
                required
                value={teamForm.name}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="team-code">
                团队编号
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                disabled={loadingTeam}
                id="team-code"
                onChange={(event) => setTeamForm((current) => ({ ...current, code: event.target.value }))}
                placeholder="例如：ACME-TEAM"
                required
                value={teamForm.code}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="team-description">
                团队描述
              </label>
              <textarea
                className="min-h-28 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                disabled={loadingTeam}
                id="team-description"
                onChange={(event) => setTeamForm((current) => ({ ...current, description: event.target.value }))}
                placeholder="描述团队职责和服务范围"
                value={teamForm.description}
              />
            </div>
            <Button disabled={loadingTeam || savingTeam} type="submit" variant="primary">
              {savingTeam ? "保存中..." : ownedTeam ? "更新团队信息" : "创建团队"}
            </Button>
          </form>

          {ownedTeam ? (
            <div className="mt-4 rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-default">
              <div><span className="font-semibold">当前团队:</span> {ownedTeam.name}</div>
              <div><span className="font-semibold">团队编号:</span> {ownedTeam.code}</div>
              <div><span className="font-semibold">我的角色:</span> 团队所有者</div>
              <div><span className="font-semibold">说明:</span> {ownedTeam.description || "未填写"}</div>
            </div>
          ) : null}
        </SurfaceCard>

        {joinedTeam ? (
          <>
            <SurfaceCard description="当前账号加入的是其它人拥有的团队，因此这里只展示概要信息。" title="加入的团队信息">
              <div className="mt-4 rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-default">
                <div><span className="font-semibold">当前团队:</span> {joinedTeam.name}</div>
                <div><span className="font-semibold">团队编号:</span> {joinedTeam.code}</div>
                <div><span className="font-semibold">我的角色:</span> 团队成员</div>
                <div><span className="font-semibold">说明:</span> {joinedTeam.description || "未填写"}</div>
              </div>
            </SurfaceCard>

            <SurfaceCard description="退出后将失去该团队的成员身份。" title="退出团队">
              <div className="mt-4">
                <Button disabled={leaving} onClick={() => void handleLeaveTeam()} variant="ghost">
                  {leaving ? "退出中..." : "退出团队"}
                </Button>
              </div>
            </SurfaceCard>
          </>
        ) : (
          <SurfaceCard description="如果已有团队可通过团队编号申请加入，提交后会进入待审批状态。" title="申请加入团队">
            <form className="mt-4 space-y-4" onSubmit={handleApplyToJoin}>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="apply-team-code">
                  团队编号
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  disabled={loadingTeam || applying}
                  id="apply-team-code"
                  onChange={(event) => setApplyTeamCode(event.target.value)}
                  placeholder="输入要申请加入的团队编号"
                  required
                  value={applyTeamCode}
                />
              </div>
              <Button disabled={loadingTeam || applying || !applyTeamCode.trim()} type="submit" variant="secondary">
                {applying ? "提交申请中..." : "申请加入团队"}
              </Button>
            </form>
          </SurfaceCard>
        )}
      </div>
    </div>
  );
}