import { ApiError } from "./http";

export function resolveErrorMessage(
  error: unknown,
  fallback = "请求失败，请稍后重试。",
) {
  if (error instanceof ApiError) {
    return error.message.trim() || fallback;
  }

  if (error instanceof Error) {
    return error.message.trim() || fallback;
  }

  return fallback;
}