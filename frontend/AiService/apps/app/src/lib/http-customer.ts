import {
  clearCustomerSessionTokens,
  ensureCustomerSessionTokens,
  refreshCustomerSessionTokens,
} from "../auth/customer-session";
import { isApiEnvelope, parseResponsePayload, resolveApiError, unwrapResponseData } from "./api-response";
import { ApiError } from "./http";

const gatewayBaseUrl =
  (import.meta.env.VITE_GATEWAY_BASE_URL as string | undefined)?.replace(/\/$/, "") ??
  "";

function buildUrl(path: string) {
  if (/^https?:\/\//i.test(path)) {
    return path;
  }

  const normalizedPath = path.startsWith("/") ? path : `/${path}`;

  return gatewayBaseUrl ? `${gatewayBaseUrl}${normalizedPath}` : normalizedPath;
}

export async function customerAuthenticatedRequestJson<T>(path: string, init: RequestInit = {}): Promise<T> {
  const tokens = await ensureCustomerSessionTokens();

  if (!tokens?.accessToken) {
    throw new ApiError("客户需要身份验证", 401, null);
  }

  async function executeRequest(accessToken: string) {
    const response = await fetch(buildUrl(path), {
      ...init,
      headers: {
        Accept: "application/json",
        ...(init.body ? { "Content-Type": "application/json" } : {}),
        ...init.headers,
        Authorization: `Bearer ${accessToken}`,
      },
    });

    const data = await parseResponsePayload(response);

    if (!response.ok || (isApiEnvelope(data) && !data.success)) {
      const error = resolveApiError(data, response.status);
      throw new ApiError(error.message, error.status, error.data);
    }

    return unwrapResponseData<T>(data);
  }

  try {
    return await executeRequest(tokens.accessToken);
  } catch (error) {
    if (!(error instanceof ApiError) || error.status !== 401) {
      throw error;
    }

    const refreshedTokens = await refreshCustomerSessionTokens();

    if (!refreshedTokens?.accessToken) {
      clearCustomerSessionTokens();
      throw error;
    }

    return executeRequest(refreshedTokens.accessToken);
  }
}