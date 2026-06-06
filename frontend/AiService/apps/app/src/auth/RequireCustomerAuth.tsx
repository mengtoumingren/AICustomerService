import type { PropsWithChildren } from "react";
import { Navigate, useLocation, useParams } from "react-router-dom";

import { Skeleton } from "@aiservice/ui";
import { useCustomerAuth } from "./CustomerAuthProvider";

export function RequireCustomerAuth({ children }: PropsWithChildren) {
  const location = useLocation();
  const params = useParams();
  const auth = useCustomerAuth();
  const appId = params.appId ?? "";

  if (auth.status === "loading") {
    return (
      <div className="flex min-h-screen items-center justify-center bg-canvas-subtle px-4">
        <div className="w-80 space-y-4">
          <Skeleton className="mx-auto h-10 w-10 rounded-sm" />
          <Skeleton className="mx-auto h-4 w-40" />
          <Skeleton className="mx-auto h-4 w-28" />
        </div>
      </div>
    );
  }

  if (auth.status !== "authenticated") {
    return <Navigate replace state={{ from: location }} to={`/client/${appId}/login`} />;
  }

  return children;
}