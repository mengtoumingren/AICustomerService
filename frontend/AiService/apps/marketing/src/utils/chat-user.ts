export interface ChatUser {
  account: string;
  name: string;
}

const STORAGE_KEY = "aiservice.chat.user";

export function getOrCreateChatUser(): ChatUser {
  try {
    const stored = localStorage.getItem(STORAGE_KEY);
    if (stored) {
      const parsed = JSON.parse(stored) as ChatUser;
      if (parsed.account && parsed.name) {
        return parsed;
      }
    }
  } catch {
    // ignore and create new
  }

  const suffix = Math.random().toString(36).slice(2, 8);
  const user: ChatUser = {
    account: `demo-user-${suffix}`,
    name: `访客${suffix}`,
  };

  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(user));
  } catch {
    // localStorage may be unavailable
  }

  return user;
}
