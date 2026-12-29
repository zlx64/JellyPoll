<script lang="ts">
  import Poster from './Poster.svelte';
  import { auth } from '../lib/auth.svelte';
  import { t, errorMessage } from '../lib/i18n.svelte';
  import { jellypoll, detailUrl } from '../lib/api';
  import type { PollDetail, Suggestion } from '../lib/types';
  import { swipeLeft } from '../lib/swipe';
  import Icon from './Icon.svelte';

  let {
    detail,
    myBallot = [],
    onChanged,
    onAddToOrder
  }: {
    detail: PollDetail;
    myBallot?: string[];
    onChanged: () => void;
    onAddToOrder: (suggestionId: string) => void;
  } = $props();

  function canRemove(s: Suggestion): boolean {
    if (detail.Poll.Status !== 'open') return false;
    return detail.IsAdmin || detail.IsCreator || s.SuggestedById === auth.userId;
  }

  function inMyOrder(s: Suggestion): boolean {
    return myBallot.includes(s.Id);
  }

  async function remove(s: Suggestion) {
    if (!confirm(t('board.removeConfirm', { name: s.Name }))) return;
    try {
      await jellypoll.removeSuggestion(detail.Poll.Id, s.Id);
      onChanged();
    } catch (e) {
      alert(errorMessage(e));
    }
  }

  // "I don't want to watch this" — a social signal, never affects points.
  async function toggleThumbs(s: Suggestion) {
    if (detail.Poll.Status !== 'open') return;
    try {
      if (s.IHaveThumbsDown) await jellypoll.removeThumbsDown(detail.Poll.Id, s.Id);
      else await jellypoll.thumbsDown(detail.Poll.Id, s.Id);
      onChanged();
    } catch (e) {
      alert(errorMessage(e));
    }
  }
</script>

<div class="board">
  <h3 class="sechead"><Icon name="how_to_vote" size={18} /><span>{t('board.suggested')} <span class="count">({detail.Suggestions.length})</span></span></h3>

  {#if detail.Suggestions.length === 0}
    <p class="empty dim"><Icon name="movie" size={16} /> {t('board.empty')}</p>
  {:else}
    {#if detail.Suggestions.some(canRemove)}<p class="touch-only touchhint dim">{t('board.touchHint')}</p>{/if}
    <ul class="list swipelist">
      {#each detail.Suggestions as s (s.Id)}
        <li
          class="row swiperow"
          class:missing={s.ItemMissing}
          data-swipe={t('board.swipeRemove')}
          use:swipeLeft={{ enabled: canRemove(s), onSwipe: () => void remove(s) }}
        >
          <Poster itemId={s.ItemId} name={s.Name} size={40} missing={s.ItemMissing} />
          <div class="info">
            <div class="nameline">
              {#if s.ItemMissing}
                <span class="name dim">{s.Name}</span>
              {:else}
                <a class="name titlelink" href={detailUrl(s.ItemId)} target="_blank" rel="noreferrer">{s.Name}</a>
              {/if}
              {#if s.Year}<span class="year dim">{s.Year}</span>{/if}
            </div>
            <div class="by dim">
              <Icon name="group" size={11} /> {t('board.by', { name: s.SuggestedByName })}
              {#if s.ItemMissing}<Icon name="visibility_off" size={12} /> {t('board.missing')}{/if}
            </div>
            {#if s.ThumbsDownNames.length > 0}
              <div class="downnames">{t('board.thumbDownBy', { names: s.ThumbsDownNames.join(', ') })}</div>
            {/if}
          </div>
          <div class="actions">
          {#if detail.Poll.Status === 'open' || s.ThumbsDownNames.length > 0}
            <button
              class="thumbbtn"
              class:active={s.IHaveThumbsDown}
              disabled={detail.Poll.Status !== 'open'}
              title={s.IHaveThumbsDown ? t('board.thumbDownMine') : t('board.thumbDown')}
              onclick={() => toggleThumbs(s)}
            >
              <span class="thumbicon"><Icon name="thumb_down" size={14} /></span>
              {#if s.ThumbsDownNames.length > 0}
                <span class="thumbcount" title={t('board.thumbDownBy', { names: s.ThumbsDownNames.join(', ') })}>{s.ThumbsDownNames.length}</span>
              {/if}
            </button>
          {/if}
          {#if detail.Poll.Status === 'open' && !inMyOrder(s) && !s.ItemMissing}
            <button class="addbtn" title={t('board.addTitle')} onclick={() => onAddToOrder(s.Id)}>
              <Icon name="add" size={14} /> <span class="label">{t('board.order')}</span>
            </button>
          {:else if inMyOrder(s)}
            <span class="chip success" title={t('board.inOrderTitle')}><Icon name="check" size={12} /> <span class="label">{t('board.inOrder')}</span></span>
          {/if}
          {#if canRemove(s)}
            <button class="iconbtn danger remove" title={t('board.removeTitle')} onclick={() => remove(s)}>
              <Icon name="close" size={16} />
            </button>
          {/if}
          </div>
        </li>
      {/each}
    </ul>
  {/if}
</div>

<style>
  .count { color: var(--jp-text-dim); font-weight: 500; }
  .empty { display: flex; align-items: center; gap: 0.4rem; font-size: 0.85rem; margin: 0.4rem 0 0; }
  .list { list-style: none; margin: 0.4rem 0 0; padding: 0; display: flex; flex-direction: column; gap: 0.3rem; }
  .row {
    display: flex; align-items: center; gap: 0.5rem;
    padding: 0.3rem; border-radius: var(--jp-radius-sm);
    background: var(--jp-surface-2); border: 1px solid transparent;
    transition: border-color 0.12s ease;
  }
  .row:hover { border-color: var(--jp-border); }
  .row.missing { opacity: 0.6; }
  .info { flex: 1; min-width: 0; display: flex; flex-direction: column; gap: 0.1rem; }
  .nameline { display: flex; align-items: baseline; gap: 0.35rem; min-width: 0; }
  .name {
    min-width: 0;
    font-size: 0.88rem; font-weight: 500;
    overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
  }
  .year { font-size: 0.72rem; flex-shrink: 0; }
  .titlelink { color: inherit; text-decoration: none; }
  .titlelink:hover { color: var(--jp-accent); text-decoration: underline; }
  .by { font-size: 0.72rem; display: flex; align-items: center; gap: 0.25rem; }
  .addbtn {
    background: transparent; border: 1px solid var(--jp-accent);
    color: var(--jp-accent); font-size: 0.72rem; font-weight: 600;
    padding: 0.22rem 0.5rem; border-radius: 999px;
    display: inline-flex; align-items: center; gap: 0.25rem; white-space: nowrap;
  }
  .addbtn:hover { background: rgba(77, 163, 255, 0.12); }
  .thumbbtn {
    display: inline-flex; align-items: center; gap: 0.25rem; flex-shrink: 0;
    background: transparent; border: 1px solid var(--jp-border);
    color: var(--jp-text-dim); font-size: 0.72rem; font-weight: 600;
    padding: 0.22rem 0.4rem; border-radius: 999px; white-space: nowrap;
    transition: background 0.12s ease, color 0.12s ease, border-color 0.12s ease;
  }
  .thumbbtn:hover:not(:disabled) { background: rgba(211, 47, 47, 0.1); color: var(--jp-danger); border-color: var(--jp-danger); }
  .thumbbtn.active { background: rgba(211, 47, 47, 0.15); color: var(--jp-danger); border-color: var(--jp-danger); }
  .thumbbtn:disabled { opacity: 0.5; cursor: default; }
  .thumbicon { display: inline-flex; transform: scaleY(-1); }
  .thumbcount {
    font-size: 0.68rem; font-weight: 700; line-height: 1;
    background: var(--jp-surface-3); padding: 0.1rem 0.35rem; border-radius: 999px;
  }
  .thumbbtn.active .thumbcount { background: rgba(211, 47, 47, 0.28); }
  /* On wide screens the buttons sit in the row itself; the names are in the count's tooltip. */
  .actions { display: contents; }
  .downnames { display: none; }

  .touchhint { font-size: 0.75rem; line-height: 1.35; margin: 0.25rem 0 0; }

  /* Touch: small round buttons with a finger-sized tap area; a swipe removes the title. */
  @media (max-width: 700px), (pointer: coarse) {
    .row { gap: 0.6rem; padding: 0.35rem 0.5rem 0.35rem 0.35rem; }
    .nameline { flex-wrap: wrap; row-gap: 0; }
    .name {
      white-space: normal; overflow-wrap: anywhere; line-height: 1.25;
      display: -webkit-box; -webkit-box-orient: vertical; -webkit-line-clamp: 2; line-clamp: 2;
    }
    .downnames { display: block; font-size: 0.72rem; color: var(--jp-danger); overflow-wrap: anywhere; }
    .actions { display: flex; align-items: center; gap: 0.6rem; flex-shrink: 0; }
    .thumbbtn, .addbtn, .actions .chip {
      position: relative; min-width: 34px; height: 34px; min-height: 0;
      padding: 0 0.4rem; justify-content: center;
    }
    .thumbbtn::after, .addbtn::after { content: ''; position: absolute; inset: -6px -5px; }
    .label, .remove:not(:focus-visible) {
      position: absolute; width: 1px; height: 1px; min-width: 0; min-height: 0;
      padding: 0; overflow: hidden; clip-path: inset(50%);
    }
  }
</style>
