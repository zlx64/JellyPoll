// Same-origin auth (doc 05 §5): reuse jellyfin-web's token from localStorage,
// validate it, fall back to a login form.

import { t } from './i18n.svelte';
import { serverUrl } from './paths';

interface JellyfinCredentials {
  Servers?: Array<{
    Id?: string;
    AccessToken?: string;
    UserId?: string;
  }>;
}

export const auth = $state({
  status: 'checking' as 'checking' | 'logged-in' | 'logged-out',
  token: null as string | null,
  userId: null as string | null,
  serverId: null as string | null,
  deviceId: getOrCreateDeviceId()
});

/** crypto.randomUUID is only available in secure contexts (HTTPS) — provide a fallback for plain-HTTP LAN access. */
function uuid(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  const b = crypto.getRandomValues(new Uint8Array(16));
  b[6] = (b[6] & 0x0f) | 0x40;
  b[8] = (b[8] & 0x3f) | 0x80;
  const h = Array.from(b, (x) => x.toString(16).padStart(2, '0')).join('');
  return `${h.slice(0, 8)}-${h.slice(8, 12)}-${h.slice(12, 16)}-${h.slice(16, 20)}-${h.slice(20)}`;
}

function getOrCreateDeviceId(): string {
  let id = localStorage.getItem('jellypoll-device-id');
  if (!id) {
    id = uuid();
    localStorage.setItem('jellypoll-device-id', id);
  }
  return id;
}

export function authHeader(token = auth.token): string {
  return (
    'MediaBrowser Client="JellyPoll Web", Device="Web", DeviceId="' +
    auth.deviceId + '", Version="1.0.0", Token="' + (token ?? '') + '"'
  );
}

/** Boots the auth flow: try stored jellyfin-web credentials, else show login. */
export async function initAuth(): Promise<void> {
  const stored = tryReadStoredCredentials();
  if (stored) {
    const ok = await validateToken(stored.accessToken);
    if (ok) {
      auth.token = stored.accessToken;
      auth.userId = stored.userId;
      auth.status = 'logged-in';
      return;
    }
  }
  // A session from this app's own login form survives reloads and is shared between tabs.
  const session = readSession();
  if (session) {
    const ok = await validateToken(session.token);
    if (ok) {
      auth.token = session.token;
      auth.userId = session.userId;
      auth.status = 'logged-in';
      return;
    }
    localStorage.removeItem('jellypoll-session');
  }
  auth.status = 'logged-out';
}

function readSession(): { token: string; userId: string | null } | null {
  try {
    const raw = localStorage.getItem('jellypoll-session');
    if (!raw) return null;
    const parsed = JSON.parse(raw) as { token?: string; userId?: string };
    if (!parsed?.token) return null;
    return { token: parsed.token, userId: parsed.userId ?? null };
  } catch {
    return null;
  }
}

function tryReadStoredCredentials(): { accessToken: string; userId: string | null } | null {
  try {
    const raw = localStorage.getItem('jellyfin_credentials');
    if (!raw) return null;
    const parsed = JSON.parse(raw) as JellyfinCredentials;
    const server = parsed?.Servers?.[0];
    if (!server?.AccessToken) return null;
    return { accessToken: server.AccessToken, userId: server.UserId ?? null };
  } catch {
    return null;
  }
}

async function validateToken(token: string): Promise<boolean> {
  try {
    const res = await fetch(serverUrl('/System/Info'), { headers: { Authorization: authHeader(token) } });
    return res.ok;
  } catch {
    return false;
  }
}

/** Login fallback (doc 05 §5 step 3). Kept in localStorage, like jellyfin-web, so new tabs stay signed in. */
export async function login(username: string, password: string): Promise<void> {
  const res = await fetch(serverUrl('/Users/AuthenticateByName'), {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      Authorization: authHeader(null)
    },
    body: JSON.stringify({ Username: username, Pw: password })
  });
  if (!res.ok) {
    throw new Error(t('login.failed', { status: res.status }));
  }
  const data = (await res.json()) as { AccessToken: string; User: { Id: string; SessionInfo?: { ServerId?: string } } };
  auth.token = data.AccessToken;
  auth.userId = data.User.Id;
  auth.serverId = data.User.SessionInfo?.ServerId ?? null;
  localStorage.setItem('jellypoll-session', JSON.stringify({ token: data.AccessToken, userId: data.User.Id }));
  auth.status = 'logged-in';
}

/** Restore a login-form session after page reload. */
export function restoreSession(): void {
  const session = readSession();
  if (session && !auth.token) {
    auth.token = session.token;
    auth.userId = session.userId;
  }
}

export function logout(): void {
  auth.token = null;
  auth.userId = null;
  localStorage.removeItem('jellypoll-session');
  auth.status = 'logged-out';
}
