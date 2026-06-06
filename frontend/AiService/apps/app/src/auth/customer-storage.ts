import type { CustomerSessionTokens } from "./customer-types";

const storageKey = "aiservice.customer.tokens";

export function loadCustomerTokens(): CustomerSessionTokens | null {
  const rawValue = window.localStorage.getItem(storageKey);
  if (!rawValue) {
    return null;
  }

  try {
    return JSON.parse(rawValue) as CustomerSessionTokens;
  } catch {
    window.localStorage.removeItem(storageKey);
    return null;
  }
}

export function saveCustomerTokens(tokens: CustomerSessionTokens) {
  window.localStorage.setItem(storageKey, JSON.stringify(tokens));
}

export function clearCustomerTokens() {
  window.localStorage.removeItem(storageKey);
}