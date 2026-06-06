import type { TokenPair } from "./types";

const storageKey = "aiservice.auth.tokens";

export function loadTokens(): TokenPair | null {
  const rawValue = window.localStorage.getItem(storageKey);
  if (!rawValue) {
    return null;
  }

  try {
    return JSON.parse(rawValue) as TokenPair;
  } catch {
    window.localStorage.removeItem(storageKey);
    return null;
  }
}

export function saveTokens(tokens: TokenPair) {
  window.localStorage.setItem(storageKey, JSON.stringify(tokens));
}

export function clearTokens() {
  window.localStorage.removeItem(storageKey);
}
