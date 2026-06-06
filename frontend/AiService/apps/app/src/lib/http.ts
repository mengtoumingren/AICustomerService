import {
  clearSessionTokens,
  ensureSessionTokens,
  refreshSessionTokens,
} from "../auth/session";
import {
  isApiEnvelope,
  parseResponsePayload,
  resolveApiError,
  unwrapResponseData,
} from "./api-response";

export class ApiError extends Error {
  status: number;
  data: unknown;

  constructor(message: string, status: number, data: unknown) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.data = data;
  }
}

const gatewayBaseUrl =
  (import.meta.env.VITE_GATEWAY_BASE_URL as string | undefined)?.replace(/\/$/, "") ??
  "";

export function buildUrl(path: string) {
  if (/^https?:\/\//i.test(path)) {
    return path;
  }

  const normalizedPath = path.startsWith("/") ? path : `/${path}`;

  return gatewayBaseUrl ? `${gatewayBaseUrl}${normalizedPath}` : normalizedPath;
}

export async function requestJson<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const response = await fetch(buildUrl(path), {
    ...init,
    headers: {
      Accept: "application/json",
      ...(init.body ? { "Content-Type": "application/json" } : {}),
      ...init.headers,
    },
  });

  const data = await parseResponsePayload(response);

  if (!response.ok || (isApiEnvelope(data) && !data.success)) {
    const error = resolveApiError(data, response.status);

    throw new ApiError(error.message, error.status, error.data);
  }

  return unwrapResponseData<T>(data);
}

export async function authenticatedRequestJson<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const tokens = await ensureSessionTokens();

  if (!tokens?.accessToken) {
    throw new ApiError("需要身份验证", 401, null);
  }

  try {
    return await requestJson<T>(path, {
      ...init,
      headers: {
        ...init.headers,
        Authorization: `Bearer ${tokens.accessToken}`,
      },
    });
  } catch (error) {
    if (!(error instanceof ApiError) || error.status !== 401) {
      throw error;
    }

    const refreshedTokens = await refreshSessionTokens();

    if (!refreshedTokens?.accessToken) {
      clearSessionTokens();
      throw error;
    }

    return requestJson<T>(path, {
      ...init,
      headers: {
        ...init.headers,
        Authorization: `Bearer ${refreshedTokens.accessToken}`,
      },
    });
  }
}
