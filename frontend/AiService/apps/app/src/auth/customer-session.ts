import { clearCustomerTokens, loadCustomerTokens, saveCustomerTokens } from "./customer-storage";
import type { CustomerSessionTokens } from "./customer-types";
import { shouldRefreshAccessToken } from "./token-expiry";
import {
  isApiEnvelope,
  parseResponsePayload,
  resolveApiError,
  unwrapResponseData,
} from "../lib/api-response";

type CustomerSessionListener = (tokens: CustomerSessionTokens | null) => void;

const gatewayBaseUrl =
  (import.meta.env.VITE_GATEWAY_BASE_URL as string | undefined)?.replace(/\/$/, "") ??
  "";

let currentTokens: CustomerSessionTokens | null = null;
let refreshPromise: Promise<CustomerSessionTokens | null> | null = null;
const listeners = new Set<CustomerSessionListener>();

function buildUrl(path: string) {
  if (/^https?:\/\//i.test(path)) {
    return path;
  }

  const normalizedPath = path.startsWith("/") ? path : `/${path}`;

  return gatewayBaseUrl ? `${gatewayBaseUrl}${normalizedPath}` : normalizedPath;
}

function notify() {
  listeners.forEach((listener) => listener(currentTokens));
}

export function getCustomerSessionTokens() {
  if (!currentTokens) {
    currentTokens = loadCustomerTokens();
  }

  return currentTokens;
}

export function setCustomerSessionTokens(tokens: CustomerSessionTokens) {
  currentTokens = tokens;
  saveCustomerTokens(tokens);
  notify();
}

export function clearCustomerSessionTokens() {
  currentTokens = null;
  clearCustomerTokens();
  notify();
}

export function subscribeCustomerSession(listener: CustomerSessionListener) {
  listeners.add(listener);

  return () => {
    listeners.delete(listener);
  };
}

export async function refreshCustomerSessionTokens(): Promise<CustomerSessionTokens | null> {
  const tokens = getCustomerSessionTokens();

  if (!tokens?.refreshToken) {
    clearCustomerSessionTokens();
    return null;
  }

  if (!refreshPromise) {
    refreshPromise = fetch(buildUrl("/applications-service/api/client-auth/refresh"), {
      method: "POST",
      headers: {
        Accept: "application/json",
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ refreshToken: tokens.refreshToken }),
    })
      .then(async (response) => {
        const payload = await parseResponsePayload(response);

        if (!response.ok || (isApiEnvelope(payload) && !payload.success)) {
          const error = resolveApiError(payload, response.status);
          throw new Error(error.message);
        }

        const nextTokens = unwrapResponseData<CustomerSessionTokens>(payload);

        setCustomerSessionTokens(nextTokens);
        return nextTokens;
      })
      .catch(() => {
        clearCustomerSessionTokens();
        return null;
      })
      .finally(() => {
        refreshPromise = null;
      });
  }

  return refreshPromise;
}

export async function ensureCustomerSessionTokens(): Promise<CustomerSessionTokens | null> {
  const tokens = getCustomerSessionTokens();

  if (!tokens?.accessToken) {
    clearCustomerSessionTokens();
    return null;
  }

  if (!shouldRefreshAccessToken(tokens.accessToken)) {
    return tokens;
  }

  return refreshCustomerSessionTokens();
}