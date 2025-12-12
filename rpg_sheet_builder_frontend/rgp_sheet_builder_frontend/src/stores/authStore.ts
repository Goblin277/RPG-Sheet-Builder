import { defineStore } from 'pinia';

type StoredUser = { email: string; username: string } | null;

const STORAGE_KEY = 'rpg_sheet_builder_auth';

const loadInitialState = (): { token: string; user: StoredUser; userId: number | null } => {
  if (typeof window === 'undefined') {
    return { token: '', user: null, userId: null };
  }

  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return { token: '', user: null, userId: null };
    }

    const parsed = JSON.parse(raw) as { token?: string; user?: StoredUser; userId?: unknown };
    const userId = typeof parsed.userId === 'number' ? parsed.userId : null;

    return {
      token: parsed.token ?? '',
      user: parsed.user ?? null,
      userId
    };
  } catch (error) {
    console.warn('Failed to load auth state from storage', error);
    return { token: '', user: null, userId: null };
  }
};

const persistState = (token: string, user: StoredUser, userId: number | null) => {
  if (typeof window === 'undefined') {
    return;
  }

  const payload = JSON.stringify({ token, user, userId });
  window.localStorage.setItem(STORAGE_KEY, payload);
};

const clearPersistedState = () => {
  if (typeof window === 'undefined') {
    return;
  }
  window.localStorage.removeItem(STORAGE_KEY);
};

export const useAuthStore = defineStore('auth', {
  state: () => loadInitialState(),
  actions: {
    setToken(token: string) {
      this.token = token;
      persistState(this.token, this.user, this.userId);
    },
    setUser(email: string, username: string, userId?: number | null) {
      this.user = { email, username };
      this.userId = userId ?? this.userId;
      persistState(this.token, this.user, this.userId);
    },
    setUserId(userId: number | null) {
      this.userId = userId;
      persistState(this.token, this.user, this.userId);
    },
    logout() {
      this.token = '';
      this.user = null;
      this.userId = null;
      clearPersistedState();
    }
  }
});
