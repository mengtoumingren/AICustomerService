import { clearTokens, loadTokens, saveTokens } from "./storage";
import type { TokenPair } from "./types";
import { shouldRefreshAccessToken } from "./token-expiry";
import {
  isApiEnvelope,
  parseResponsePayload,
  resolveApiError,
  unwrapResponseData,
} from "../lib/api-response";

type SessionListener = (tokens: TokenPair | null) => void;

const gatewayBaseUrl =
  (import.meta.env.VITE_GATEWAY_BASE_URL as string | undefined)?.replace(/\/$/, "") ??
  "http://localhost:5233";

let currentTokens: TokenPair | null = null;
let refreshPromise: Promise<TokenPair | null> | null = null;
const listeners = new Set<SessionListener>();

function buildUrl(path: string) {
  if (/^https?:\/\//i.test(path)) {
    return path;
  }

  return `${gatewayBaseUrl}${path.startsWith("/") ? path : `/${path}`}`;
}

function notify() {
  listeners.forEach((listener) => listener(currentTokens));
}

export function getSessionTokens() {
  if (!currentTokens) {
    currentTokens = loadTokens();
  }

  return currentTokens;
}

export function setSessionTokens(tokens: TokenPair) {
  currentTokens = tokens;
  saveTokens(tokens);
  notify();
}

export function clearSessionTokens() {
  currentTokens = null;
  clearTokens();
  notify();
}

export function subscribeSession(listener: SessionListener) {
  listeners.add(listener);

  return () => {
    listeners.delete(listener);
  };
}

export async function refreshSessionTokens(): Promise<TokenPair | null> {
  const tokens = getSessionTokens();
  if (!tokens?.refreshToken) {
    clearSessionTokens();
    return null;
  }

  if (!refreshPromise) {
    refreshPromise = fetch(buildUrl("/identity-service/api/auth/refresh"), {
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

        const nextTokens = unwrapResponseData<TokenPair>(payload);

        setSessionTokens(nextTokens);
        return nextTokens;
      })
      .catch(() => {
        clearSessionTokens();
        return null;
      })
      .finally(() => {
        refreshPromise = null;
      });
  }

  return refreshPromise;
}

export async function ensureSessionTokens(): Promise<TokenPair | null> {
  const tokens = getSessionTokens();

  if (!tokens?.accessToken) {
    clearSessionTokens();
    return null;
  }

  if (!shouldRefreshAccessToken(tokens.accessToken)) {
    return tokens;
  }

  return refreshSessionTokens();
}
