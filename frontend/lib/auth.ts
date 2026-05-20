'use client';

const TOKEN_KEY = 'devops_token';
const USER_KEY = 'devops_user';

export function getToken(): string | null {
  if (typeof window === 'undefined') return null;
  return localStorage.getItem(TOKEN_KEY);
}

export function setToken(token: string) {
  if (typeof window === 'undefined') return;
  localStorage.setItem(TOKEN_KEY, token);
}

export function clearAuth() {
  if (typeof window === 'undefined') return;
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
}

export function getStoredUser(): any | null {
  if (typeof window === 'undefined') return null;
  const v = localStorage.getItem(USER_KEY);
  return v ? JSON.parse(v) : null;
}

export function setStoredUser(u: any) {
  if (typeof window === 'undefined') return;
  localStorage.setItem(USER_KEY, JSON.stringify(u));
}

export function isAdmin(): boolean {
  const u = getStoredUser();
  return u?.role === 'admin';
}
