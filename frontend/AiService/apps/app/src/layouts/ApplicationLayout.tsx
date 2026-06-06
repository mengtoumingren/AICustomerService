import { useEffect, useState } from "react";
import { Outlet, useLocation, useNavigate, useParams } from "react-router-dom";

import { AppShell, Button, Skeleton, type NavigationGroup } from "@aiservice/ui";

import { useAuth } from "../auth/AuthProvider";
import { type ApplicationDto, getApplication } from "../features/applications/api";
import { resolveErrorMessage } from "../lib/error-message";
import { PermissionProvider, buildPermissionSet } from "../permissions/context";
import { RolePresets } from "../permissions/roles";
import { matchRoutePermission } from "../permissions/routePermissionMap";
import { filterNavTree, toNavigationGroups } from "../permissions/permissionUtils";
import { buildApplicationNavTree } from "./applicationNavigation";

export type ApplicationRouteContext = {
  application: ApplicationDto;
  isApplicationOwner: boolean;
  refreshApplication: () => Promise<void>;
};

export function ApplicationLayout() {
  const location = useLocation();
  const navigate = useNavigate();
  const params = useParams();
  const auth = useAuth();

  useEffect(() => {
    window.scrollTo(0, 0);
  }, [location.pathname]);

  const applicationId = params.applicationId ?? "";
  const [application, setApplication] = useState<ApplicationDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const isRouteActive = (path: string) =>
    location.pathname === path || location.pathname.startsWith(`${path}/`);

  async function loadApplication() {
    if (!applicationId) {
      setApplication(null);
      setErrorMessage("缺少应用标识，无法加载应用详情。");
      setLoading(false);
      return;
    }

    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getApplication(applicationId);
      setApplication(result);
    } catch (error) {
      setApplication(null);
      setErrorMessage(resolveErrorMessage(error, "应用数据加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadApplication();
  }, [applicationId]);

  const applicationBasePath = applicationId ? `/app/${applicationId}` : "/user/applications/my";
  const conversationsBasePath = `${applicationBasePath}/conversations`;
  const selectedApplicationLabel = application?.name ?? (loading ? "加载应用中" : "未找到应用");
  const isApplicationOwner = Boolean(
    application
      && ((auth.user?.id && application.ownerAccountId === auth.user.id)
        || (auth.user?.account && application.ownerAccount === auth.user.account)),
  );
  const isAdmin = Boolean(application?.isAdmin);

  // ── Permission-based route guard ──────────────────────────────
  useEffect(() => {
    if (loading || !application) return;

    const required = matchRoutePermission(
      location.pathname,
      applicationBasePath,
    );
    if (required) {
      // Compute the permission set inline (avoids creating a component just for this)
      const role = isApplicationOwner ? "owner" : isAdmin ? "admin" : "agent";
      const base = role === "owner" ? ["*"] : RolePresets[role];
      const permSet = buildPermissionSet(base);
      if (!permSet.has(required)) {
        navigate(`${conversationsBasePath}/queue`, { replace: true });
      }
    }
  }, [
    application,
    applicationBasePath,
    conversationsBasePath,
    isApplicationOwner,
    isAdmin,
    loading,
    location.pathname,
    navigate,
  ]);

  // ── Navigation tree (built from permissions) ──
  const role = isApplicationOwner ? "owner" : isAdmin ? "admin" : "agent";
  const permissionSet = buildPermissionSet(
    role === "owner" ? ["*"] : RolePresets[role],
  );

  const backToUserNavigationGroup: NavigationGroup = {
    title: "页面导航",
    items: [
      {
        id: "back-to-user-home",
        label: "返回用户页",
        description: "回到用户主页下的应用与团队操作入口",
        tone: "accent",
        onSelect: () => navigate("/user/applications/my"),
      },
    ],
  };

  const rawNavTree = buildApplicationNavTree(
    applicationBasePath,
    conversationsBasePath,
    isRouteActive,
    navigate,
  );

  const filteredNav = filterNavTree(rawNavTree, permissionSet);
  const navigationGroups: NavigationGroup[] = [
    backToUserNavigationGroup,
    ...toNavigationGroups(filteredNav),
  ];

  return (
    <PermissionProvider isAdmin={isAdmin} isApplicationOwner={isApplicationOwner}>
      <AppShell
        appName="AiService Console"
        currentUserLabel={auth.user?.email ?? auth.user?.account ?? "未登录"}
        navigationGroups={navigationGroups}
        onLogout={() => {
          auth.logout();
          navigate("/auth/login", { replace: true });
        }}
        pageDescription="在应用内使用配置、成员、知识库和智能体等管理功能。"
        pageLabel="应用页面"
        selectedApplication={selectedApplicationLabel}
      >
        {loading ? (
          <div className="space-y-6">
            <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
              {Array.from({ length: 4 }).map((_, i) => (
                <div key={i} className="rounded-sm border border-border-default p-4">
                  <Skeleton className="mb-3 h-3 w-1/2" />
                  <div className="flex items-end justify-between gap-3">
                    <Skeleton className="h-8 w-16" />
                    <Skeleton className="h-3 w-1/3" />
                  </div>
                </div>
              ))}
            </div>
            <div className="space-y-3 rounded-sm border border-border-default p-4">
              <Skeleton className="h-4 w-3/4" />
              <Skeleton className="h-4 w-full" />
              <Skeleton className="h-4 w-5/6" />
              <Skeleton className="h-4 w-full" />
              <Skeleton className="h-4 w-2/3" />
              <Skeleton className="h-4 w-1/2" />
            </div>
          </div>
        ) : null}
        {!loading && errorMessage ? (
          <div className="space-y-3">
            <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
              {errorMessage}
            </div>
            <Button onClick={() => void loadApplication()} variant="secondary">
              重试加载
            </Button>
          </div>
        ) : null}
        {!loading && application && !errorMessage && !isApplicationOwner ? (
          <div className="mb-4 rounded-sm border border-[rgba(9,105,218,0.24)] bg-[rgba(9,105,218,0.08)] px-3 py-2 text-[12px] leading-5 text-fg-default">
            {isAdmin ? "当前账号为应用管理员，仅可访问客服工作台与工单相关页面。" : "当前账号不是该应用所有者，仅可访问客服工作台相关页面。"}
          </div>
        ) : null}
        {!loading && application ? (
          <Outlet
            context={{
              application,
              isApplicationOwner,
              refreshApplication: loadApplication,
            } satisfies ApplicationRouteContext}
          />
        ) : null}
      </AppShell>
    </PermissionProvider>
  );
}