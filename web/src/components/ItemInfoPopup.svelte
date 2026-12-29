<script lang="ts">
  import { itemInfoPopup, hideItemInfo } from '../lib/itemInfo.svelte';
  import { t } from '../lib/i18n.svelte';
  import type { ItemInfo } from '../lib/types';
  import Icon from './Icon.svelte';

  const GAP = 10;
  const MARGIN = 8;
  const TICKS_PER_MINUTE = 600_000_000;

  const info = $derived(itemInfoPopup.info);
  const anchor = $derived(itemInfoPopup.anchor);

  let width = $state(0);
  let height = $state(0);
  let viewportWidth = $state(0);
  let viewportHeight = $state(0);

  // Right of the poster, or left of it when there is no room; always inside the viewport.
  const left = $derived.by(() => {
    if (!anchor) return 0;
    const right = anchor.right + GAP;
    const x = right + width + MARGIN <= viewportWidth ? right : anchor.left - GAP - width;
    return Math.max(MARGIN, Math.min(x, viewportWidth - width - MARGIN));
  });
  const top = $derived(
    anchor ? Math.max(MARGIN, Math.min(anchor.top, viewportHeight - height - MARGIN)) : 0
  );

  const meta = $derived.by(() => {
    if (!info) return '';
    const minutes = Math.round((info.RunTimeTicks ?? 0) / TICKS_PER_MINUTE);
    return [
      info.SeriesName,
      info.ProductionYear,
      minutes > 0 ? t('info.runtime', { minutes }) : null,
      info.Genres?.slice(0, 3).join(', ')
    ]
      .filter(Boolean)
      .join(' · ');
  });

  // Some metadata providers put simple HTML (<br>, <i>) into the overview.
  const overview = $derived((info?.Overview ?? '').replace(/<\/?[a-z][^>]*>/gi, ' ').trim());
</script>

<svelte:window
  bind:innerWidth={viewportWidth}
  bind:innerHeight={viewportHeight}
  onscrollcapture={() => !itemInfoPopup.sheet && hideItemInfo()}
  onkeydown={(e) => e.key === 'Escape' && itemInfoPopup.sheet && hideItemInfo()}
  onhashchange={() => hideItemInfo()}
/>

{#snippet heading(info: ItemInfo)}
  <span class="title">{info.Name}</span>
  {#if meta}<span class="meta">{meta}</span>{/if}
  {#if info.ImdbRating || info.CriticRating != null}
    <span class="ratings">
      {#if info.ImdbRating}
        <span class="rating">
          <span class="star"><Icon name="star" size={15} /></span>
          <b>{info.ImdbRating.toFixed(1)}</b> IMDb
        </span>
      {/if}
      {#if info.CriticRating != null}
        <span class="rating">🍅 <b>{Math.round(info.CriticRating)}%</b> Rotten Tomatoes</span>
      {/if}
    </span>
  {/if}
{/snippet}

{#snippet description()}
  <span class="overview" class:none={!overview}>{overview || t('info.noOverview')}</span>
{/snippet}

{#if itemInfoPopup.sheet}
  <!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions (Escape and the close button do the same) -->
  <div class="backdrop" onclick={() => hideItemInfo()}></div>
  <div class="sheet" role="dialog" aria-modal="true" aria-label={info?.Name}>
    <button class="iconbtn close" title={t('common.close')} onclick={() => hideItemInfo()}><Icon name="close" size={20} /></button>
    {#if info}
      <div class="head">
        {#if itemInfoPopup.poster}<img class="bigposter" src={itemInfoPopup.poster} alt="" />{/if}
        <div class="text">{@render heading(info)}</div>
      </div>
      {@render description()}
    {:else}
      <span class="meta">{t(itemInfoPopup.failed ? 'info.loadFailed' : 'common.loading')}</span>
    {/if}
  </div>
{:else if info && anchor}
  <div
    class="popup"
    class:withposter={itemInfoPopup.poster !== null}
    role="tooltip"
    style="left: {left}px; top: {top}px"
    bind:offsetWidth={width}
    bind:offsetHeight={height}
  >
    {#if itemInfoPopup.poster}<img class="bigposter" src={itemInfoPopup.poster} alt="" />{/if}
    <div class="text">{@render heading(info)}{@render description()}</div>
  </div>
{/if}

<style>
  .popup {
    position: fixed; z-index: 50;
    width: 400px; max-width: calc(100vw - 16px);
    display: flex; align-items: flex-start; gap: 0.9rem;
    background: var(--jp-surface-2); color: var(--jp-text);
    border: 1px solid var(--jp-border); border-radius: var(--jp-radius);
    box-shadow: var(--jp-shadow);
    padding: 0.7rem 0.8rem;
    pointer-events: none;
  }
  .popup.withposter { width: 640px; }
  .bigposter {
    width: 200px; aspect-ratio: 2 / 3; object-fit: cover; flex-shrink: 0;
    border-radius: var(--jp-radius-sm); display: block;
  }
  .text { flex: 1; min-width: 0; display: flex; flex-direction: column; gap: 0.35rem; }
  /* A narrow window has no room for both. */
  @media (max-width: 700px) {
    .popup.withposter { width: 400px; }
    .popup .bigposter { display: none; }
  }
  .title { font-size: 0.95rem; font-weight: 600; }
  .meta { font-size: 0.75rem; color: var(--jp-text-dim); }
  .ratings { display: flex; flex-wrap: wrap; gap: 0.2rem 0.9rem; font-size: 0.78rem; color: var(--jp-text-dim); }
  .rating { display: inline-flex; align-items: center; gap: 0.25rem; }
  .rating b { color: var(--jp-text); }
  .star { display: inline-flex; color: var(--jp-gold); }
  .overview {
    font-size: 0.95rem; line-height: 1.45;
    display: -webkit-box; -webkit-box-orient: vertical;
    -webkit-line-clamp: 20; line-clamp: 20; overflow: hidden;
  }
  /* The hover popup can't be scrolled, so it has to fit into a low window. */
  @media (max-height: 640px) { .overview { -webkit-line-clamp: 11; line-clamp: 11; } }
  .overview.none { color: var(--jp-text-dim); font-style: italic; }
  .backdrop { position: fixed; inset: 0; z-index: 60; background: rgba(0, 0, 0, 0.6); touch-action: none; }
  .sheet {
    position: fixed; left: 0; right: 0; bottom: 0; z-index: 61;
    max-width: 640px; max-height: 85vh; margin: 0 auto;
    overflow-y: auto; overscroll-behavior: contain;
    display: flex; flex-direction: column; gap: 0.5rem;
    min-height: 7rem;
    padding: 1.1rem 1rem calc(1.2rem + env(safe-area-inset-bottom));
    background: var(--jp-surface-2); color: var(--jp-text);
    border: 1px solid var(--jp-border); border-bottom: none;
    border-radius: 16px 16px 0 0; box-shadow: var(--jp-shadow);
  }
  .sheet > * { flex-shrink: 0; }
  .sheet .close { position: absolute; top: 0.4rem; right: 0.4rem; }
  .head { display: flex; align-items: flex-start; gap: 0.9rem; }
  .sheet .bigposter { width: 120px; }
  .sheet .title { font-size: 1.1rem; padding-right: 2.5rem; }
  .sheet .meta, .sheet .ratings { font-size: 0.85rem; }
  .sheet .overview { font-size: 1.05rem; line-height: 1.5; display: block; overflow: visible; }
</style>
