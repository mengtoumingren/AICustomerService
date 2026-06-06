import { type ReactNode, useEffect, useState } from "react";
import { Navigate, Route, Routes } from "react-router-dom";

import { RequireAuth } from "./auth/RequireAuth";
import { CustomerAuthProvider } from "./auth/CustomerAuthProvider";
import { RequireCustomerAuth } from "./auth/RequireCustomerAuth";
import { getCurrentTeam } from "./features/teams/api";
import { hasSavedTeamProfile, loadSavedTeamProfile } from "./features/teams/setup";
import { ApplicationLayout } from "./layouts/ApplicationLayout";
import { ClientLayout } from "./layouts/ClientLayout";
import { ApplicationClientLoginPage } from "./pages/application/ApplicationClientLoginPage";
import { UserLayout } from "./layouts/UserLayout";
import { ApplicationConfigPage } from "./pages/application/ApplicationConfigPage";

import { ApplicationPiiConfigPage } from "./pages/application/ApplicationPiiConfigPage";
import { ApplicationConversationsPage } from "./pages/application/ApplicationConversationsPage";
import { ConversationAgentWorkspacePage } from "./pages/application/ConversationAgentWorkspacePage";
import { ConversationActiveSessionsPage } from "./pages/application/ConversationActiveSessionsPage";
import { ConversationServiceRecordsPage } from "./pages/application/ConversationServiceRecordsPage";
import { ConversationSessionListPage } from "./pages/application/ConversationSessionListPage";
import { ConversationPendingDispatchPage } from "./pages/application/ConversationPendingDispatchPage";
import { ConversationWaitingQueuePage } from "./pages/application/ConversationWaitingQueuePage";
import { ClientChatPage } from "./pages/client/ClientChatPage";
import { ClientLoginProcessPage } from "./pages/client/ClientLoginProcessPage";
import { ClientServiceEndedPage } from "./pages/client/ClientServiceEndedPage";
import { ApplicationAgentSkillsPage } from "./pages/application/ApplicationAgentSkillsPage";
import { ApplicationAgentTestPage } from "./pages/application/ApplicationAgentTestPage";
import { AppAuditLogPage } from "./pages/application/AppAuditLogPage";
import { ApplicationAgentToolVariablesPage } from "./pages/application/ApplicationAgentToolVariablesPage";
import { ApplicationAgentToolsPage } from "./pages/application/ApplicationAgentToolsPage";
import { ApplicationModelProvidersPage } from "./pages/application/ApplicationModelProvidersPage";
import { ApplicationKnowledgePage } from "./pages/application/ApplicationKnowledgePage";
import { ApplicationKnowledgeListPage } from "./pages/application/ApplicationKnowledgeListPage";
import { ApplicationKnowledgeSearchPage } from "./pages/application/ApplicationKnowledgeSearchPage";
import { ApplicationMembersPage } from "./pages/application/ApplicationMembersPage";
import { ApplicationOverviewPage } from "./pages/application/ApplicationOverviewPage";
import { ServiceSettingsPage } from "./pages/application/ServiceSettingsPage";
import { TicketListPage } from "./pages/application/TicketListPage";
import { TicketSearchPage } from "./pages/application/TicketSearchPage";
import { MyTicketsPage } from "./pages/application/MyTicketsPage";
import { MessagePluginsPage } from "./pages/application/MessagePluginsPage";
import { JoinedApplicationsPage } from "./pages/user/JoinedApplicationsPage";
import { AuditLogPage } from "./pages/admin/AuditLogPage";
import { LoginSecurityPage } from "./pages/user/LoginSecurityPage";
import { MyApplicationsPage } from "./pages/user/MyApplicationsPage";
import { MyTeamPage } from "./pages/user/MyTeamPage";
import { OrganizationInfoPage } from "./pages/user/OrganizationInfoPage";
import { TeamInfoPage } from "./pages/user/TeamInfoPage";
import { TeamRequestsPage } from "./pages/user/TeamRequestsPage";
import { UserOverviewPage } from "./pages/user/UserOverviewPage";
import { LoginPage } from "./pages/auth/LoginPage";
import { OAuthCallbackPage } from "./pages/auth/OAuthCallbackPage";
import { RegisterPage } from "./pages/auth/RegisterPage";

function TeamIndexRoute() {
  const savedTeamProfile = loadSavedTeamProfile();

  return <Navigate replace to={savedTeamProfile?.isOwner ? "my" : "info"} />;
}

function RequireTeamSetup({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<"checking" | "missing" | "ready">(
    hasSavedTeamProfile() ? "ready" : "checking",
  );

  useEffect(() => {
    if (status !== "checking") {
      return;
    }

    let cancelled = false;

    async function validateTeamSetup() {
      try {
        const currentTeam = await getCurrentTeam();
        if (cancelled) {
          return;
        }

        setStatus(currentTeam?.ownedTeam || currentTeam?.joinedTeam ? "ready" : "missing");
      } catch {
        if (!cancelled) {
          setStatus(hasSavedTeamProfile() ? "ready" : "missing");
        }
      }
    }

    void validateTeamSetup();

    return () => {
      cancelled = true;
    };
  }, [status]);

  if (status === "checking") {
    return (
      <div className="flex min-h-screen items-center justify-center bg-canvas-subtle px-4">
        <div className="w-80 space-y-4">
          <div className="mx-auto h-10 w-10 animate-pulse rounded-sm bg-canvas-subtle" />
          <div className="mx-auto h-4 w-40 animate-pulse rounded-sm bg-canvas-subtle" />
          <div className="mx-auto h-4 w-28 animate-pulse rounded-sm bg-canvas-subtle" />
        </div>
      </div>
    );
  }

  if (status === "missing") {
    return <Navigate replace to="/user/team/info" />;
  }

  return children;
}

export function App() {
  return (
    <Routes>
      <Route element={<Navigate replace to="/user/overview" />} path="/" />
      <Route element={<LoginPage />} path="/auth/login" />
      <Route element={<RegisterPage />} path="/auth/register" />
      <Route element={<OAuthCallbackPage />} path="/auth/oauth-callback" />
      <Route
        element={
          <CustomerAuthProvider>
            <ClientLayout />
          </CustomerAuthProvider>
        }
        path="/client/:appId"
      >
        <Route element={<Navigate replace to="login" />} index />
        <Route element={<ClientLoginProcessPage />} path="login" />
        <Route element={<ClientServiceEndedPage />} path="service-ended" />
        <Route
          element={
            <RequireCustomerAuth>
              <ClientChatPage />
            </RequireCustomerAuth>
          }
          path="chat"
        />
      </Route>
      <Route
        element={
          <RequireAuth>
            <UserLayout />
          </RequireAuth>
        }
        path="/user"
      >
        <Route element={<Navigate replace to="overview" />} index />
        <Route element={<UserOverviewPage />} path="overview" />
        <Route path="team">
          <Route element={<TeamIndexRoute />} index />
          <Route element={<TeamInfoPage />} path="info" />
          <Route
            element={
              <RequireTeamSetup>
                <MyTeamPage />
              </RequireTeamSetup>
            }
            path="my"
          />
          <Route
            element={<TeamRequestsPage />}
            path="requests"
          />
          <Route element={<Navigate replace to="/user/team/requests" />} path="applications" />
          <Route element={<Navigate replace to="/user/team/requests" />} path="invited" />
          <Route element={<Navigate replace to="/user/team/requests" />} path="incoming" />
        </Route>
        <Route path="applications">
          <Route element={<Navigate replace to="my" />} index />
          <Route element={<MyApplicationsPage />} path="my" />
          <Route element={<JoinedApplicationsPage />} path="joined" />
        </Route>
        <Route path="profile">
          <Route element={<Navigate replace to="organization" />} index />
          <Route element={<OrganizationInfoPage />} path="organization" />
          <Route element={<LoginSecurityPage />} path="security" />
        </Route>
        <Route element={<AuditLogPage />} path="audit-logs" />
      </Route>
      <Route
        element={
          <RequireAuth>
            <ApplicationLayout />
          </RequireAuth>
        }
        path="/app/:applicationId"
      >
        <Route element={<Navigate replace to="overview" />} index />
        <Route element={<ApplicationOverviewPage />} path="overview" />
        <Route path="config">
          <Route element={<Navigate replace to="basic" />} index />
          <Route element={<ApplicationConfigPage />} path="basic" />
          <Route element={<ApplicationClientLoginPage />} path="client-login" />

          <Route element={<ApplicationPiiConfigPage />} path="pii" />
        </Route>
        <Route element={<ApplicationMembersPage />} path="members" />
        <Route element={<ServiceSettingsPage />} path="service-settings" />
        <Route path="tickets">
          <Route element={<Navigate replace to="list" />} index />
          <Route element={<TicketListPage />} path="list" />
          <Route element={<MyTicketsPage />} path="my" />
          <Route element={<TicketSearchPage />} path="search" />
        </Route>
        <Route path="knowledge">
          <Route element={<Navigate replace to="list" />} index />
          <Route element={<ApplicationKnowledgePage />} path="catalog" />
          <Route element={<ApplicationKnowledgeListPage />} path="list" />
          <Route element={<ApplicationKnowledgeSearchPage />} path="search" />
        </Route>
        <Route path="agent">
          <Route element={<Navigate replace to="tools" />} index />
          <Route element={<ApplicationAgentToolsPage />} path="tools" />
          <Route element={<ApplicationAgentToolVariablesPage />} path="tool-variables" />
          <Route element={<ApplicationAgentSkillsPage />} path="skills" />
          <Route element={<ApplicationAgentTestPage />} path="test" />
          <Route element={<ApplicationModelProvidersPage />} path="model-providers" />
        </Route>
        <Route element={<ConversationSessionListPage />} path="conversations/sessions" />
        <Route element={<ApplicationPiiConfigPage />} path="conversations/pii" />
        <Route element={<ApplicationConversationsPage />} path="conversations">
          <Route element={<Navigate replace to="queue" />} index />
          <Route element={<ConversationWaitingQueuePage />} path="queue" />
          <Route element={<ConversationPendingDispatchPage />} path="pending-dispatch" />
          <Route element={<ConversationActiveSessionsPage />} path="active" />
          <Route element={<ConversationServiceRecordsPage />} path="records" />
          <Route element={<MessagePluginsPage />} path="message-plugins" />
        </Route>
        <Route element={<AppAuditLogPage />} path="audit-logs" />
      </Route>
      <Route
        element={
          <RequireAuth>
            <ConversationAgentWorkspacePage />
          </RequireAuth>
        }
        path="/app/:applicationId/conversations/workspace/:conversationSessionId"
      />
      <Route element={<Navigate replace to="/user/overview" />} path="*" />
    </Routes>
  );
}
