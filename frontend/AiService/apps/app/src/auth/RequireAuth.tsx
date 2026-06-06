import type { PropsWithChildren } from "react";
import { Navigate, useLocation } from "react-router-dom";

import { Skeleton } from "@aiservice/ui";
import { useAuth } from "./AuthProvider";

export function RequireAuth({ children }: PropsWithChildren) {
  const location = useLocation();
  const auth = useAuth();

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
    return <Navigate replace state={{ from: location }} to="/auth/login" />;
  }

  return children;
}
