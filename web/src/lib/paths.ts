// Server URL helpers. Jellyfin can run under a BaseUrl (e.g. https://host/jellyfin),
// so every server URL is built from the prefix in front of /JellyPoll/Web in the
// page's own address instead of assuming the server root.

const SPA_SEGMENT = '/jellypoll/web';

/** BaseUrl prefix of the Jellyfin server ('' at the root, e.g. '/jellyfin' otherwise). */
export function computeBasePath(pathname: string): string {
  const idx = pathname.toLowerCase().indexOf(SPA_SEGMENT);
  if (idx <= 0) return '';
  return pathname.slice(0, idx).replace(/\/+$/, '');
}

export const basePath = computeBasePath(location.pathname);

/** Absolute-path URL for a server endpoint, e.g. serverUrl('/JellyPoll/Polls'). */
export function serverUrl(path: string): string {
  return basePath + (path.startsWith('/') ? path : '/' + path);
}

/** Full URL into the Jellyfin web client, e.g. webClientUrl('#!/home'). */
export function webClientUrl(hash: string): string {
  return `${location.origin}${basePath}/web/index.html${hash}`;
}
