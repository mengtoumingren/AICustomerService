import { useOutletContext } from "react-router-dom";

import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { AuditLogPage } from "../admin/AuditLogPage";

export function AppAuditLogPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  return <AuditLogPage defaultAppId={application.appId} />;
}
