// Shared state of the poster hover popup: one popup for the whole app, opened by
// whichever poster the mouse rests on. Details come from Jellyfin's own item
// endpoint with the user's token, so library access rules still apply.

import { jellyfin, jellypoll } from './api';
import type { ItemInfo } from './types';

const OPEN_DELAY_MS = 250;

export const itemInfoPopup = $state({
  info: null as ItemInfo | null,
  anchor: null as DOMRect | null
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
      const info = await fetchInfo(itemId);
      // The mouse may have moved on, or the row may be gone, while this was loading.
      if (id !== activeId || !poster.isConnected) return;
      itemInfoPopup.anchor = poster.getBoundingClientRect();
      itemInfoPopup.info = info;
    } catch {
      /* the popup is optional — show nothing */
    }
  }, OPEN_DELAY_MS);
  return id;
}

/** Closes the popup. With a token, only if that poster's popup is still the current one. */
export function hideItemInfo(id?: number): void {
  if (id !== undefined && id !== activeId) return;
  activeId++;
  clearTimeout(openTimer);
  itemInfoPopup.info = null;
  itemInfoPopup.anchor = null;
}
