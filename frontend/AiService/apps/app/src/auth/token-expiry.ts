const DEFAULT_REFRESH_BUFFER_MS = 30_000;

function decodeBase64Url(value: string) {
  const normalized = value.replace(/-/g, "+").replace(/_/g, "/");
  const padded = normalized.padEnd(Math.ceil(normalized.length / 4) * 4, "=");

  return atob(padded);
}

export function getJwtExpiryTime(token: string) {
  try {
    const [, payload] = token.split(".");

    if (!payload) {
      return null;
    }

    const parsed = JSON.parse(decodeBase64Url(payload)) as { exp?: unknown };

    return typeof parsed.exp === "number" ? parsed.exp * 1000 : null;
  } catch {
    return null;
  }
}

export function shouldRefreshAccessToken(
  token: string,
  refreshBufferMs = DEFAULT_REFRESH_BUFFER_MS,
) {
  const expiryTime = getJwtExpiryTime(token);

  if (expiryTime == null) {
    return false;
  }

  return expiryTime <= Date.now() + refreshBufferMs;
}