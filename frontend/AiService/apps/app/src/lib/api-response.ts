export type ApiEnvelope<T = unknown> = {
  success: boolean;
  code: number;
  message: string;
  data: T;
  errors?: unknown;
  traceId?: string | null;
};

export async function parseResponsePayload(response: Response): Promise<unknown> {
  if (response.status === 204 || response.status === 205) {
    return null;
  }

  const contentType = response.headers.get("content-type") ?? "";
  if (contentType.includes("application/json")) {
    return (await response.json()) as unknown;
  }

  const text = await response.text();
  return text.length > 0 ? text : null;
}

export function isApiEnvelope(value: unknown): value is ApiEnvelope {
  if (typeof value !== "object" || value === null) {
    return false;
  }

  return "success" in value && "code" in value && "message" in value;
}

export function unwrapResponseData<T>(payload: unknown): T {
  if (isApiEnvelope(payload)) {
    return payload.data as T;
  }

  return payload as T;
}

export function resolveApiError(payload: unknown, fallbackStatus: number) {
  if (isApiEnvelope(payload)) {
    return {
      status: payload.code || fallbackStatus,
      message: payload.message || `请求失败，状态码 ${fallbackStatus}`,
      data: payload,
    };
  }

  if (typeof payload === "object" && payload !== null && "message" in payload) {
    return {
      status: fallbackStatus,
      message: String(payload.message),
      data: payload,
    };
  }

  return {
    status: fallbackStatus,
    message: `请求失败，状态码 ${fallbackStatus}`,
    data: payload,
  };
}