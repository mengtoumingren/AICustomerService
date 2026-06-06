import {
  createContext,
  type PropsWithChildren,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";

import { authenticatedRequestJson, requestJson } from "../lib/http";
import {
  clearSessionTokens,
  ensureSessionTokens,
  getSessionTokens,
  setSessionTokens,
  subscribeSession,
} from "./session";
import type { AuthUser, LoginPayload, TokenPair } from "./types";

type AuthStatus = "loading" | "authenticated" | "anonymous";

type GetCurrentUserOptions = {
  forceRefresh?: boolean;
};

type AuthContextValue = {
  login: (payload: LoginPayload) => Promise<void>;
  logout: () => void;
  refreshProfile: () => Promise<void>;
  status: AuthStatus;
  user: AuthUser | null;
};

const AuthContext = createContext<AuthContextValue | null>(null);

let currentUserPromise: Promise<AuthUser> | null = null;
let currentUserCache: AuthUser | null = null;
let hasCurrentUserCache = false;

async function loginRequest(payload: LoginPayload) {
  return requestJson<TokenPair>("/identity-service/api/auth/login", {
    method: "POST",
    body: JSON.stringify({
      account: payload.account,
      password: payload.password,
    }),
  });
}

function setCurrentUserCache(user: AuthUser) {
  currentUserCache = user;
  hasCurrentUserCache = true;
  return user;
}

function invalidateCurrentUserCache() {
  currentUserPromise = null;
  currentUserCache = null;
  hasCurrentUserCache = false;
}

async function getCurrentUser(options: GetCurrentUserOptions = {}) {
  if (options.forceRefresh) {
    invalidateCurrentUserCache();
  }

  if (hasCurrentUserCache && currentUserCache) {
    return currentUserCache;
  }

  if (currentUserPromise) {
    return currentUserPromise;
  }

  currentUserPromise = authenticatedRequestJson<AuthUser>("/identity-service/api/user/me")
    .then((user) => setCurrentUserCache(user))
    .catch((error) => {
      invalidateCurrentUserCache();
      throw error;
    })
    .finally(() => {
      currentUserPromise = null;
    });

  return currentUserPromise;
}

export function AuthProvider({ children }: PropsWithChildren) {
  const [status, setStatus] = useState<AuthStatus>("loading");
  const [user, setUser] = useState<AuthUser | null>(null);

  useEffect(() => {
    return subscribeSession((tokens) => {
      if (!tokens) {
        invalidateCurrentUserCache();
        setUser(null);
        setStatus("anonymous");
      }
    });
  }, []);

  useEffect(() => {
    let ignore = false;

    async function bootstrap() {
      const ensuredTokens = await ensureSessionTokens();
      if (!ensuredTokens) {
        if (!ignore) {
          setStatus("anonymous");
        }
        return;
      }

      try {
        const currentUser = await getCurrentUser();
        if (ignore) {
          return;
        }
        setUser(currentUser);
        setStatus("authenticated");
      } catch {
        if (ignore) {
          return;
        }

        clearSessionTokens();
        setUser(null);
        setStatus("anonymous");
      }
    }

    void bootstrap();

    return () => {
      ignore = true;
    };
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      async login(payload) {
        const nextTokens = await loginRequest(payload);
        setSessionTokens(nextTokens);
        invalidateCurrentUserCache();
        const currentUser = await getCurrentUser();
        setUser(currentUser);
        setStatus("authenticated");
      },
      logout() {
        clearSessionTokens();
        invalidateCurrentUserCache();
        setUser(null);
        setStatus("anonymous");
      },
      async refreshProfile() {
        if (!getSessionTokens()) {
          return;
        }
        const currentUser = await getCurrentUser({ forceRefresh: true });
        setUser(currentUser);
      },
      status,
      user,
    }),
    [status, user],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error("useAuth must be used within AuthProvider");
  }

  return context;
}
