import { createContext, type PropsWithChildren, useContext, useEffect, useMemo, useState } from "react";

import {
  clearCustomerSessionTokens,
  ensureCustomerSessionTokens,
  getCustomerSessionTokens,
  setCustomerSessionTokens,
  subscribeCustomerSession,
} from "./customer-session";
import type { CustomerSessionTokens } from "./customer-types";

type CustomerAuthStatus = "loading" | "authenticated" | "anonymous";

type CustomerAuthContextValue = {
  establishSession: (tokens: CustomerSessionTokens) => void;
  logout: () => void;
  status: CustomerAuthStatus;
  tokens: CustomerSessionTokens | null;
};

const CustomerAuthContext = createContext<CustomerAuthContextValue | null>(null);

export function CustomerAuthProvider({ children }: PropsWithChildren) {
  const [tokens, setTokens] = useState<CustomerSessionTokens | null>(null);
  const [status, setStatus] = useState<CustomerAuthStatus>("loading");

  useEffect(() => {
    let ignore = false;

    const unsubscribe = subscribeCustomerSession((nextTokens) => {
      setTokens(nextTokens);
      setStatus(nextTokens?.accessToken ? "authenticated" : "anonymous");
    });

    async function bootstrap() {
      const storedTokens = getCustomerSessionTokens();
      if (!storedTokens) {
        if (!ignore) {
          setTokens(null);
          setStatus("anonymous");
        }
        return;
      }

      const ensuredTokens = await ensureCustomerSessionTokens();
      if (ignore) {
        return;
      }

      setTokens(ensuredTokens);
      setStatus(ensuredTokens?.accessToken ? "authenticated" : "anonymous");
    }

    void bootstrap();

    return () => {
      ignore = true;
      unsubscribe();
    };
  }, []);

  const value = useMemo<CustomerAuthContextValue>(
    () => ({
      establishSession(nextTokens) {
        setCustomerSessionTokens(nextTokens);
      },
      logout() {
        clearCustomerSessionTokens();
      },
      status,
      tokens,
    }),
    [status, tokens],
  );

  return <CustomerAuthContext.Provider value={value}>{children}</CustomerAuthContext.Provider>;
}

export function useCustomerAuth() {
  const context = useContext(CustomerAuthContext);

  if (!context) {
    throw new Error("useCustomerAuth must be used within CustomerAuthProvider");
  }

  return context;
}