<script lang="ts">
  import { onDestroy } from 'svelte';
  import Poster from './Poster.svelte';
  import { t } from '../lib/i18n.svelte';
  import { detailUrl } from '../lib/api';
  import type { PollDetail } from '../lib/types';
  import { swipeLeft } from '../lib/swipe';
  import Icon from './Icon.svelte';

  let {
    detail,
    myBallot,
    saved,
    onReorder,
    onRemove,
    onSwipeRemove,
    shareRanking = false,
    onToggleShare
  }: {
    detail: PollDetail;
    myBallot: string[];
    saved: boolean;
    onReorder: (newOrder: string[]) => void;
    onRemove: (suggestionId: string) => void;
    onSwipeRemove: (suggestionId: string) => void;
    shareRanking?: boolean;
    onToggleShare?: () => void;
  } = $props();

  let dragIndex = $state<number | null>(null);

  const byId = $derived(new Map(detail.Suggestions.map((s) => [s.Id, s])));

  function move(index: number, delta: number) {
    const target = index + delta;
    if (target < 0 || target >= myBallot.length) return;
    const copy = [...myBallot];
    [copy[index], copy[target]] = [copy[target], copy[index]];
    onReorder(copy);
  }

  // ---------- touch reordering ----------
  // Native drag and drop needs a mouse (or a long press, where supported), so on touch
  // screens the handle moves the row itself. The rows only shift visually while the
  // finger is down; the new order is applied on release.
  const EDGE_PX = 90;
  const SCROLL_STEP_PX = 8;

  let listEl = $state<HTMLElement | null>(null);
  let touchDrag = $state<{ sid: string; from: number; to: number; dy: number; step: number } | null>(null);
  let rows: { sid: string; center: number }[] = []; // page coordinates when the drag started
  let startPageY = 0;
  let fingerY = 0;
  let pointerId = -1;
  let scrollFrame = 0;

  function onHandleDown(event: PointerEvent, sid: string) {
    if (event.pointerType === 'mouse' || touchDrag || !listEl) return;
    event.stopPropagation(); // the handle reorders, it doesn't start a swipe
    byTouch = true;
    const els = [...listEl.querySelectorAll<HTMLElement>('.row')];
    const rects = els.map((el) => el.getBoundingClientRect());
    rows = els.map((el, i) => ({
      sid: el.dataset.sid ?? '',
      center: rects[i].top + rects[i].height / 2 + window.scrollY
    }));
    const from = rows.findIndex((r) => r.sid === sid);
    if (from < 0) return;
    const step = rows.length > 1 ? (rows[rows.length - 1].center - rows[0].center) / (rows.length - 1) : 0;
    pointerId = event.pointerId;
    fingerY = event.clientY;
    startPageY = event.clientY + window.scrollY;
    touchDrag = { sid, from, to: from, dy: 0, step };
    scrollFrame = requestAnimationFrame(autoScroll);
  }

  function updateTouchDrag() {
    if (!touchDrag) return;
    const min = rows[0].center - rows[touchDrag.from].center;
    const max = rows[rows.length - 1].center - rows[touchDrag.from].center;
    const dy = Math.max(min, Math.min(max, fingerY + window.scrollY - startPageY));
    const center = rows[touchDrag.from].center + dy;
    let to = 0;
    rows.forEach((r, i) => {
      if (Math.abs(r.center - center) < Math.abs(rows[to].center - center)) to = i;
    });
    touchDrag.dy = dy;
    touchDrag.to = to;
  }

  /** Scrolls the page while the finger is held near the top or bottom of the screen. */
  function autoScroll() {
    if (!touchDrag) return;
    const { from, dy } = touchDrag;
    const up = fingerY < EDGE_PX && rows[from].center + dy > rows[0].center;
    const down = fingerY > window.innerHeight - EDGE_PX && rows[from].center + dy < rows[rows.length - 1].center;
    if (up || down) {
      window.scrollBy(0, up ? -SCROLL_STEP_PX : SCROLL_STEP_PX);
      updateTouchDrag();
    }
    scrollFrame = requestAnimationFrame(autoScroll);
  }

  function onPointerMove(event: PointerEvent) {
    if (!touchDrag || event.pointerId !== pointerId) return;
    fingerY = event.clientY;
    updateTouchDrag();
  }

  function endTouchDrag(event: PointerEvent, commit: boolean) {
    if (!touchDrag || event.pointerId !== pointerId) return;
    cancelAnimationFrame(scrollFrame);
    const { sid, from, to } = touchDrag;
    touchDrag = null;
    // Look both rows up by id: the list may have changed on the server meanwhile.
    const target = myBallot.indexOf(rows[to].sid);
    if (!commit || from === to || target < 0 || !myBallot.includes(sid)) return;
    const copy = myBallot.filter((id) => id !== sid);
    copy.splice(target, 0, sid);
    onReorder(copy);
  }

  onDestroy(() => cancelAnimationFrame(scrollFrame));

  function rowOffset(sid: string): number {
    if (!touchDrag) return 0;
    if (sid === touchDrag.sid) return touchDrag.dy;
    const i = rows.findIndex((r) => r.sid === sid);
    const { from, to, step } = touchDrag;
    if (i > from && i <= to) return -step;
    if (i < from && i >= to) return step;
    return 0;
  }

  let byTouch = false; // whether the last press on a row came from a finger

  let showShareHint = $state(false);

  function onDragStart(event: DragEvent, index: number) {
    if (byTouch) {
      event.preventDefault(); // touch has its own gestures: the handle and the swipe
      return;
    }
    dragIndex = index;
  }

  function onDragOver(event: DragEvent, index: number) {
    event.preventDefault();
    if (dragIndex === null || dragIndex === index) return;
    const copy = [...myBallot];
    const [moved] = copy.splice(dragIndex, 1);
    copy.splice(index, 0, moved);
    dragIndex = index;
    onReorder(copy);
  }

  function onDragEnd() {
    dragIndex = null;
  }
</script>

<svelte:window
  onpointermove={onPointerMove}
  onpointerup={(e) => endTouchDrag(e, true)}
  onpointercancel={(e) => endTouchDrag(e, false)}
/>

<div class="card">
  <h3 class="sechead"><Icon name="star" size={18} /> {t('ranking.title')}</h3>
  <p class="savehint" class:done={saved}>
    {#if saved}<Icon name="check" size={14} />{/if}
    {saved ? t('ranking.saved') : t('ranking.autoSave')}
  </p>

  <label class="share">
    <input type="checkbox" checked={shareRanking} onchange={onToggleShare} />
    <span class="sharelabel">{t('ranking.shareTitle')}</span>
    <button
      type="button"
      class="shareinfo"
      title={t('ranking.shareHint')}
      aria-expanded={showShareHint}
      onclick={() => (showShareHint = !showShareHint)}
    ><Icon name="info" size={14} /></button>
  </label>
  {#if showShareHint}<p class="sharehint dim">{t('ranking.shareHint')}</p>{/if}

  {#if myBallot.length === 0}
    <p class="empty dim"><Icon name="format_list_numbered" size={16} /> <span class="mouse-only">{t('ranking.empty')}</span><span class="touch-only">{t('ranking.emptyTouch')}</span></p>
  {:else}
    <p class="touch-only touchhint dim">{t('ranking.touchHint')}</p>
    <div class="list swipelist" class:sorting={touchDrag !== null} role="list" bind:this={listEl}>
      {#each myBallot as sid, index (sid)}
        {@const s = byId.get(sid)}
        {#if s}
          <div
            class="row swiperow"
            role="listitem"
            data-swipe={t('ranking.swipeRemove')}
            use:swipeLeft={{ enabled: true, onSwipe: () => onSwipeRemove(sid) }}
            onpointerdown={(e) => (byTouch = e.pointerType !== 'mouse')}
            class:dragging={dragIndex === index}
            class:lifted={touchDrag?.sid === sid}
            data-sid={sid}
            style:transform={touchDrag ? `translateY(${rowOffset(sid)}px)` : null}
            draggable="true"
            ondragstart={(e) => onDragStart(e, index)}
            ondragover={(e) => onDragOver(e, index)}
            ondragend={onDragEnd}
          >
            <span class="rank" class:gold={index === 0} class:silver={index === 1} class:bronze={index === 2}>{index + 1}</span>
            <!-- svelte-ignore a11y_no_static_element_interactions (the arrow buttons do the same) -->
            <span class="handle" title={t('ranking.dragTitle')} onpointerdown={(e) => onHandleDown(e, sid)}><Icon name="drag_indicator" size={16} /></span>
            <Poster itemId={s.ItemId} name={s.Name} size={32} missing={s.ItemMissing} />
            <div class="info">
              {#if s.ItemMissing}
                <span class="name dim">{s.Name}</span>
                <Icon name="visibility_off" size={13} class="missingicon" />
              {:else}
                <a class="name titlelink" href={detailUrl(s.ItemId)} target="_blank" rel="noreferrer">{s.Name}</a>
              {/if}
            </div>
            <span class="controls">
              <button class="iconbtn" title={t('ranking.moveUp')} onclick={() => move(index, -1)} disabled={index === 0}><Icon name="arrow_upward" size={16} /></button>
              <button class="iconbtn" title={t('ranking.moveDown')} onclick={() => move(index, 1)} disabled={index === myBallot.length - 1}><Icon name="arrow_downward" size={16} /></button>
              <button class="iconbtn danger" title={t('ranking.removeTitle')} onclick={() => onRemove(sid)}><Icon name="close" size={16} /></button>
            </span>
          </div>
        {/if}
      {/each}
    </div>
  {/if}
</div>

<style>
  .savehint {
    display: flex; align-items: center; gap: 0.3rem;
    margin: 0.15rem 0 0.6rem; font-size: 0.78rem; color: var(--jp-text-dim);
  }
  .savehint.done { color: var(--jp-success); }
  .share {
    display: flex; align-items: center; gap: 0.45rem;
    margin: 0 0 0.7rem; padding: 0.45rem 0.55rem;
    font-size: 0.8rem; color: var(--jp-text-dim);
    background: var(--jp-surface-2); border: 1px solid var(--jp-border);
    border-radius: var(--jp-radius-sm); cursor: pointer;
    transition: border-color 0.12s ease, color 0.12s ease;
  }
  .share:hover { border-color: var(--jp-accent); color: var(--jp-text); }
  .share input[type='checkbox'] {
    width: 1rem; height: 1rem; margin: 0; flex-shrink: 0;
    accent-color: var(--jp-accent); cursor: pointer;
  }
  .sharelabel { flex: 1; min-width: 0; }
  .shareinfo {
    display: inline-flex; color: var(--jp-text-dim); cursor: help;
    padding: 0; border: none; background: none;
  }
  .sharehint { font-size: 0.8rem; line-height: 1.4; margin: -0.3rem 0 0.7rem; }
  .shareinfo:hover { color: var(--jp-accent); background: none; }
  .empty {
    display: flex; align-items: flex-start; gap: 0.4rem;
    font-size: 0.82rem; margin: 0.2rem 0 0; line-height: 1.35;
  }
  .list { display: flex; flex-direction: column; gap: 0.3rem; }
  .row {
    display: flex;
    align-items: center;
    gap: 0.4rem;
    padding: 0.25rem;
    cursor: grab;
    border-radius: var(--jp-radius-sm);
    background: var(--jp-surface-2);
    border: 1px solid transparent;
    transition: border-color 0.12s ease, opacity 0.12s ease;
  }
  .row:hover { border-color: var(--jp-border); }
  .row.dragging { opacity: 0.5; }
  .rank {
    width: 1.4rem;
    height: 1.4rem;
    border-radius: 50%;
    background: var(--jp-surface-3);
    color: var(--jp-text-dim);
    display: grid;
    place-items: center;
    font-weight: 700;
    font-size: 0.75rem;
    flex-shrink: 0;
  }
  .rank.gold { background: var(--jp-gold); color: #3a2c00; }
  .rank.silver { background: var(--jp-silver); color: #26282c; }
  .rank.bronze { background: var(--jp-bronze); color: #2e1a08; }
  .handle { color: var(--jp-text-dim); display: inline-flex; }
  .info {
    flex: 1; min-width: 0;
    display: flex; align-items: center; gap: 0.25rem;
  }
  .name {
    min-width: 0;
    overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-size: 0.86rem;
  }
  .titlelink { color: inherit; text-decoration: none; }
  .titlelink:hover { color: var(--jp-accent); text-decoration: underline; }
  .info :global(.missingicon) { color: var(--jp-text-dim); flex-shrink: 0; }
  .controls { display: inline-flex; gap: 0.1rem; }
  .controls button:disabled { opacity: 0.25; }

  .list.sorting { user-select: none; -webkit-user-select: none; }
  .touchhint { font-size: 0.75rem; line-height: 1.35; margin: 0 0 0.5rem; }
  .list.sorting .row { transition: transform 0.15s ease; }
  .list.sorting .row.lifted {
    transition: none; position: relative; z-index: 5;
    border-color: var(--jp-accent); box-shadow: var(--jp-shadow);
  }

  /* Touch: the handle reorders and a swipe removes, so the row needs no buttons. */
  @media (max-width: 700px), (pointer: coarse) {
    .share { padding: 0 0 0 0.55rem; min-height: 44px; }
    .shareinfo { min-width: 44px; justify-content: center; }
    .row { gap: 0.5rem; padding: 0.3rem 0 0.3rem 0.4rem; cursor: default; }
    .name {
      white-space: normal; overflow-wrap: anywhere; font-size: 0.9rem; line-height: 1.25;
      display: -webkit-box; -webkit-box-orient: vertical; -webkit-line-clamp: 2; line-clamp: 2;
    }
    .handle {
      order: 1; width: 44px; align-self: stretch; flex-shrink: 0;
      align-items: center; justify-content: center;
      touch-action: none; -webkit-touch-callout: none; user-select: none; -webkit-user-select: none;
    }
    /* Out of sight, but still there for screen readers and keyboards. */
    .controls:not(:focus-within) {
      position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%);
    }
  }
</style>
