// Shared state of the title details: one popup for the whole app, opened by whichever
// poster the mouse rests on, or as a bottom sheet by a tap on a touch screen. Details come from Jellyfin's own item
// endpoint with the user's token, so library access rules still apply.

import { jellyfin, jellypoll, posterUrl } from './api';
import type { ItemInfo } from './types';

const OPEN_DELAY_MS = 250;

export const itemInfoPopup = $state({
  info: null as ItemInfo | null,
  poster: null as string | null, // larger poster next to the text
  anchor: null as DOMRect | null,
  sheet: false,
  failed: false
});

const cache = new Map<string, Promise<ItemInfo>>();
let activeId = 0;
let openTimer: ReturnType<typeof setTimeout> | undefined;

async function loadInfo(itemId: string): Promise<ItemInfo> {
  const info = await jellyfin.itemInfo(itemId);
  if (info.ProviderIds?.Imdb) {
    try {
      info.ImdbRating = (await jellypoll.imdbRating(itemId)).ImdbRating;
    } catch {
      /* the score is optional — show the rest */
    }
  }
  return info;
}

function fetchInfo(itemId: string): Promise<ItemInfo> {
  let entry = cache.get(itemId);
  if (!entry) {
    entry = loadInfo(itemId);
    cache.set(itemId, entry);
    // Failures aren't cached, so the next hover tries again.
    entry.catch(() => cache.delete(itemId));
  }
  return entry;
}

/** Opens the popup next to the poster after a short delay. Returns a token for hideItemInfo. */
export function showItemInfo(itemId: string, poster: HTMLElement): number {
  hideItemInfo();
  const id = ++activeId;
  openTimer = setTimeout(async () => {
    try {
      const [info, url] = await Promise.all([fetchInfo(itemId), posterUrl(itemId)]);
      // The mouse may have moved on, or the row may be gone, while this was loading.
      if (id !== activeId || !poster.isConnected) return;
      itemInfoPopup.anchor = poster.getBoundingClientRect();
      itemInfoPopup.poster = url;
      itemInfoPopup.info = info;
    } catch {
      /* the popup is optional — show nothing */
    }
  }, OPEN_DELAY_MS);
  return id;
}

/** Opens the details as a bottom sheet right away; they fill in once loaded. */
export async function openItemSheet(itemId: string): Promise<void> {
  hideItemInfo();
  const id = ++activeId;
  itemInfoPopup.sheet = true;
  try {
    const [info, url] = await Promise.all([fetchInfo(itemId), posterUrl(itemId)]);
    if (id !== activeId) return;
    itemInfoPopup.poster = url;
    itemInfoPopup.info = info;
  } catch {
    if (id === activeId) itemInfoPopup.failed = true;
  }
}

/** Closes the popup. With a token, only if that poster's popup is still the current one. */
export function hideItemInfo(id?: number): void {
  if (id !== undefined && id !== activeId) return;
  activeId++;
  clearTimeout(openTimer);
  itemInfoPopup.info = null;
  itemInfoPopup.poster = null;
  itemInfoPopup.anchor = null;
  itemInfoPopup.sheet = false;
  itemInfoPopup.failed = false;
}
