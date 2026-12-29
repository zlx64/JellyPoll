<script lang="ts">
  import { onDestroy, onMount } from 'svelte';
  import { posterUrl } from '../lib/api';
  import { hideItemInfo, openItemSheet, showItemInfo } from '../lib/itemInfo.svelte';

  let { itemId, name, size = 120, missing = false }: { itemId: string; name: string; size?: number; missing?: boolean } = $props();

  let url = $state<string | null>(null);

  onMount(async () => {
    url = await posterUrl(itemId);
  });

  // The title's details: a hover popup for the mouse, a bottom sheet on tap. Titles removed from the library have nothing to show.
  let popupId: number | undefined;
  let touched = false; // click events don't report the pointer type in every browser

  function onEnter(event: PointerEvent) {
    if (missing || event.pointerType === 'touch' || event.buttons !== 0) return;
    popupId = showItemInfo(itemId, event.currentTarget as HTMLElement);
  }

  function closePopup() {
    if (popupId !== undefined) hideItemInfo(popupId);
    popupId = undefined;
  }

  function onDown(event: PointerEvent) {
    touched = event.pointerType === 'touch';
    closePopup();
  }

  function onClick(event: MouseEvent) {
    if (!touched || missing) return;
    touched = false;
    // The poster can sit inside a button (search results): show the details, don't press it.
    event.preventDefault();
    event.stopPropagation();
    void openItemSheet(itemId);
  }

  onDestroy(closePopup);
</script>

<!-- svelte-ignore a11y_no_static_element_interactions, a11y_click_events_have_key_events (decorative hover, the details page is linked by the title) -->
<div
  class="poster"
  class:missing
  style="width: {size}px"
  onpointerenter={onEnter}
  onpointerleave={closePopup}
  onpointerdown={onDown}
  onclick={onClick}
>
  {#if url}
    <img src={url} alt={name} loading="lazy" />
  {:else}
    <div class="fallback" style="height: {size * 1.5}px">
      <span>{name.slice(0, 1)}</span>
    </div>
  {/if}
</div>

<style>
  .poster img,
  .fallback {
    width: 100%;
    aspect-ratio: 2 / 3;
    object-fit: cover;
    border-radius: var(--jp-radius-sm);
    display: block;
  }
  .fallback {
    background: linear-gradient(135deg, var(--jp-surface-2), var(--jp-surface));
    display: grid;
    place-items: center;
    font-size: 2rem;
    color: var(--jp-text-dim);
  }
  .missing img,
  .missing .fallback {
    filter: grayscale(1);
    opacity: 0.5;
  }
</style>
