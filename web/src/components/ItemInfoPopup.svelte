<script lang="ts">
  import { itemInfoPopup, hideItemInfo } from '../lib/itemInfo.svelte';
  import { t } from '../lib/i18n.svelte';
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
  onscrollcapture={() => hideItemInfo()}
  onhashchange={() => hideItemInfo()}
/>

{#if info && anchor}
  <div
    class="popup"
    role="tooltip"
    style="left: {left}px; top: {top}px"
    bind:offsetWidth={width}
    bind:offsetHeight={height}
  >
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
    <span class="overview" class:none={!overview}>{overview || t('info.noOverview')}</span>
  </div>
{/if}

<style>
  .popup {
    position: fixed; z-index: 50;
    width: 320px; max-width: calc(100vw - 16px);
    display: flex; flex-direction: column; gap: 0.35rem;
    background: var(--jp-surface-2); color: var(--jp-text);
    border: 1px solid var(--jp-border); border-radius: var(--jp-radius);
    box-shadow: var(--jp-shadow);
    padding: 0.7rem 0.8rem;
    pointer-events: none;
  }
  .title { font-size: 0.95rem; font-weight: 600; }
  .meta { font-size: 0.75rem; color: var(--jp-text-dim); }
  .ratings { display: flex; flex-wrap: wrap; gap: 0.2rem 0.9rem; font-size: 0.78rem; color: var(--jp-text-dim); }
  .rating { display: inline-flex; align-items: center; gap: 0.25rem; }
  .rating b { color: var(--jp-text); }
  .star { display: inline-flex; color: var(--jp-gold); }
  .overview {
    font-size: 0.8rem; line-height: 1.4;
    display: -webkit-box; -webkit-box-orient: vertical;
    -webkit-line-clamp: 7; line-clamp: 7; overflow: hidden;
  }
  .overview.none { color: var(--jp-text-dim); font-style: italic; }
</style>
