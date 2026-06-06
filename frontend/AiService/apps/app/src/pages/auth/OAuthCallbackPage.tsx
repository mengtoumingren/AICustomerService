import { useEffect, useRef } from "react";
import { Navigate, useNavigate, useSearchParams } from "react-router-dom";

import { useAuth } from "../../auth/AuthProvider";
import { setSessionTokens } from "../../auth/session";

export function OAuthCallbackPage() {
  const auth = useAuth();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const processed = useRef(false);

  useEffect(() => {
    if (processed.current) return;
    processed.current = true;

    const accessToken = searchParams.get("access_token");
    const refreshToken = searchParams.get("refresh_token");

    if (accessToken && refreshToken) {
      setSessionTokens({ accessToken, refreshToken });
      // AuthProvider's bootstrap will pick up the new tokens
      window.location.href = "/user/overview";
    } else {
      navigate("/auth/login", { replace: true });
    }
  }, [searchParams, navigate]);

  if (auth.status === "authenticated") {
    return <Navigate replace to="/user/overview" />;
  }

  return (
    <div className="min-h-screen overflow-hidden bg-canvas-subtle px-4 py-6 lg:px-6 lg:py-10">
      <div className="mx-auto flex min-h-[calc(100vh-3rem)] max-w-[1240px] items-center justify-center">
        <p className="text-[14px] text-fg-muted">正在登录...</p>
      </div>
    </div>
  );
}
