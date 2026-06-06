const serviceEndCallbackStorageKeyPrefix = "aiservice.customer.service-end-callback";

function getServiceEndCallbackStorageKey(appId: string) {
  return `${serviceEndCallbackStorageKeyPrefix}:${appId}`;
}

function normalizeServiceEndCallbackUrl(callbackUrl: string | null | undefined) {
  const trimmedValue = callbackUrl?.trim();
  if (!trimmedValue) {
    return null;
  }

  try {
    const normalizedUrl = new URL(trimmedValue, window.location.origin);
    if (normalizedUrl.protocol !== "http:" && normalizedUrl.protocol !== "https:") {
      return null;
    }

    return normalizedUrl.toString();
  } catch {
    return null;
  }
}

export function getServiceEndCallback(appId: string) {
  if (!appId) {
    return null;
  }

  return normalizeServiceEndCallbackUrl(window.sessionStorage.getItem(getServiceEndCallbackStorageKey(appId)));
}

export function saveServiceEndCallback(appId: string, callbackUrl: string | null | undefined) {
  if (!appId) {
    return;
  }

  const normalizedUrl = normalizeServiceEndCallbackUrl(callbackUrl);
  const storageKey = getServiceEndCallbackStorageKey(appId);

  if (!normalizedUrl) {
    window.sessionStorage.removeItem(storageKey);
    return;
  }

  window.sessionStorage.setItem(storageKey, normalizedUrl);
}
