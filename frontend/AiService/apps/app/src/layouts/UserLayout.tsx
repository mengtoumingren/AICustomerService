import { useEffect, useState } from "react";
import { Outlet, useLocation, useNavigate } from "react-router-dom";

import { AppShell, type NavigationGroup } from "@aiservice/ui";

import { useAuth } from "../auth/AuthProvider";
import { getJoinedApplications, type ApplicationSummaryDto } from "../features/applications/api";
import { getCurrentTeam } from "../features/teams/api";
import { clearTeamProfile, loadSavedTeamProfile, saveTeamProfile, teamProfileChangedEvent, toSavedTeamProfileFromContext, type SavedTeamProfile } from "../features/teams/setup";

export function UserLayout() {
  const location = useLocation();
  const navigate = useNavigate();
  const auth = useAuth();

  useEffect(() => {
    window.scrollTo(0, 0);
  }, [location.pathname]);

  const [teamProfile, setTeamProfile] = useState<SavedTeamProfile | null>(() => loadSavedTeamProfile());
  const [joinedApps, setJoinedApps] = useState<ApplicationSummaryDto[]>([]);
  const isRouteActive = (path: string) =>
    location.pathname === path || location.pathname.startsWith(`${path}/`);
  const teamConfigured = Boolean(teamProfile?.name.trim() && teamProfile?.code.trim());
  const teamIsOwner = teamProfile?.isOwner ?? false;

  useEffect(() => {
    const syncTeamConfigured = () => {
      setTeamProfile(loadSavedTeamProfile());
    };

    window.addEventListener("storage", syncTeamConfigured);
    window.addEventListener(teamProfileChangedEvent, syncTeamConfigured);

    return () => {
      window.removeEventListener("storage", syncTeamConfigured);
      window.removeEventListener(teamProfileChangedEvent, syncTeamConfigured);
    };
  }, []);

  useEffect(() => {
    let cancelled = false;

    async function syncTeamFromApi() {
      try {
        const currentTeam = await getCurrentTeam();
        if (cancelled) {
          return;
        }

        if (!currentTeam) {
          clearTeamProfile();
          setTeamProfile(null);
          return;
        }

        const nextProfile = toSavedTeamProfileFromContext(currentTeam);
        if (!nextProfile) {
          clearTeamProfile();
          setTeamProfile(null);
          return;
        }

        saveTeamProfile(nextProfile);
        setTeamProfile(nextProfile);
      } catch {
        if (!cancelled) {
          setTeamProfile(loadSavedTeamProfile());
        }
      }
    }

    void syncTeamFromApi();

    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    let cancelled = false;

    async function loadJoinedApps() {
      try {
        const apps = await getJoinedApplications();
        if (!cancelled) {
          setJoinedApps(apps);
        }
      } catch {
        if (!cancelled) {
          setJoinedApps([]);
        }
      }
    }

    void loadJoinedApps();

    return () => {
      cancelled = true;
    };
  }, []);

  const teamChildren: NavigationGroup["items"][number]["children"] = teamConfigured
    ? [
        {
          id: "user-team-info",
          label: "团队信息",
          active: isRouteActive("/user/team/info"),
          onSelect: () => navigate("/user/team/info"),
        },
        ...(teamIsOwner
          ? [
              {
                id: "user-team-my",
                label: "我的团队",
                active: isRouteActive("/user/team/my"),
                onSelect: () => navigate("/user/team/my"),
              },
              {
                id: "user-team-requests",
                label: "申请与邀请",
                active: isRouteActive("/user/team/requests"),
                onSelect: () => navigate("/user/team/requests"),
              },
            ]
          : []),
      ]
    : [
        {
          id: "user-team-info",
          label: "团队信息",
          active: isRouteActive("/user/team/info"),
          onSelect: () => navigate("/user/team/info"),
        },
        {
          id: "user-team-requests",
          label: "申请与邀请",
          active: isRouteActive("/user/team/requests"),
          onSelect: () => navigate("/user/team/requests"),
        },
      ];

  const joinedAppChildren: NavigationGroup["items"][number]["children"] = joinedApps.map((app) => ({
    id: `user-app-${app.id}`,
    label: app.name,
    prefix: "▸",
    active: location.pathname.startsWith(`/app/${app.id}`),
    onSelect: () => navigate(`/app/${app.id}/overview`),
  }));

  const navigationGroups: NavigationGroup[] = [
    {
      title: "用户主页",
      items: [
        {
          id: "user-overview",
          label: "概况",
          description: "查看团队、应用和服务的总体状态",
          active: isRouteActive("/user/overview"),
          onSelect: () => navigate("/user/overview"),
        },
      ],
    },
    {
      title: "用户管理",
      items: [
        {
          id: "user-team",
          label: "团队管理",
          description: "邀请成员、审批申请、维护成员状态",
          active: isRouteActive("/user/team"),
          onSelect: () => navigate(teamConfigured && teamIsOwner ? "/user/team/my" : "/user/team/info"),
          children: teamChildren,
        },
        {
          id: "user-applications",
          label: "应用管理",
          description: "查看我的应用并进入具体应用页",
          active: isRouteActive("/user/applications"),
          onSelect: () => navigate("/user/applications/my"),
          children: [
            {
              id: "user-applications-my",
              label: "我的应用",
              active: isRouteActive("/user/applications/my"),
              onSelect: () => navigate("/user/applications/my"),
            },
            {
              id: "user-applications-joined",
              label: "我加入的应用",
              active: isRouteActive("/user/applications/joined"),
              onSelect: () => navigate("/user/applications/joined"),
            },
            ...joinedAppChildren,
          ],
        },
        {
          id: "user-audit-logs",
          label: "审计日志",
          description: "查看平台所有服务的操作日志",
          active: isRouteActive("/user/audit-logs"),
          onSelect: () => navigate("/user/audit-logs"),
        },
        {
          id: "user-profile",
          label: "用户信息",
          description: "组织信息、等级配额和密码管理",
          active: isRouteActive("/user/profile"),
          onSelect: () => navigate("/user/profile/organization"),
          children: [
            {
              id: "user-profile-organization",
              label: "组织信息",
              active: isRouteActive("/user/profile/organization"),
              onSelect: () => navigate("/user/profile/organization"),
            },
            {
              id: "user-profile-security",
              label: "登录与安全",
              active: isRouteActive("/user/profile/security"),
              onSelect: () => navigate("/user/profile/security"),
            },
          ],
        },
      ],
    },
  ];

  return (
    <AppShell
      appName="AiService Console"
      currentUserLabel={auth.user?.email ?? auth.user?.account ?? "未登录"}
      navigationGroups={navigationGroups}
      onLogout={() => {
        auth.logout();
        navigate("/auth/login", { replace: true });
      }}
      pageLabel="用户页面"
      pageDescription="管理团队、应用和个人信息。"
      selectedApplication="未进入应用"
    >
      <Outlet />
    </AppShell>
  );
}