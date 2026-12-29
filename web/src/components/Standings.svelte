<script lang="ts">
  import type { RankingBreakdown, StandingEntry } from '../lib/types';
  import { t } from '../lib/i18n.svelte';
  import { detailUrl } from '../lib/api';
  import Poster from './Poster.svelte';
  import Icon from './Icon.svelte';

  let {
    standings,
    closed = false,
    breakdown = {},
    canSee = false
  }: {
    standings: StandingEntry[];
    closed?: boolean;
    breakdown?: RankingBreakdown;
    canSee?: boolean;
  } = $props();

  // A vote breakdown is hoverable only when the viewer opted in (canSee) and the
  // suggestion is scored (not missing) — missing rows have no voters.
  function votersFor(entry: StandingEntry) {
    if (!canSee || entry.ItemMissing) return null;
    return breakdown[entry.SuggestionId] ?? [];
  }

  // Without hover, a tap opens the breakdown under the row (see the hover: none rules).
  let openId = $state<string | null>(null);
</script>

{#snippet voterList(voters: RankingBreakdown[string])}
  <span class="tiphead">{t('standings.breakdownTitle')}</span>
  {#if voters.length === 0}
    <span class="tipempty">{t('standings.breakdownEmpty')}</span>
  {:else}
    {#each voters as v (v.Name + v.Position)}
      <span class="tiprow">
        <span class="tipname">{v.Name}</span>
        <span class="tippos">{t('standings.place', { position: v.Position })}</span>
        <span class="tipts">{t('standings.points', { count: v.Points })}</span>
      </span>
    {/each}
  {/if}
{/snippet}

{#if standings.length === 0}
  <p class="empty dim"><Icon name="group" size={16} /> {t('standings.empty')}</p>
{:else}
  <ol class="list">
    {#each standings as entry, i (entry.SuggestionId)}
      {@const voters = votersFor(entry)}
      <li class="row">
        <span class="rankcell">
          {#if i < 3}
            <Icon name="trophy" size={i === 0 ? 20 : 15} class={i === 0 ? 'gold' : i === 1 ? 'silver' : 'bronze'} />
          {:else}
            <span class="num">{i + 1}</span>
          {/if}
        </span>
        <Poster itemId={entry.ItemId} name={entry.Name} size={32} missing={entry.ItemMissing} />
        <div class="info">
          {#if entry.ItemMissing}
            <span class="name dim">{entry.Name}</span>
          {:else}
            <a class="name titlelink" href={detailUrl(entry.ItemId)} target="_blank" rel="noreferrer">{entry.Name}</a>
          {/if}
          <span class="sub dim">
            <Icon name="group" size={11} /> {t('standings.votes', { count: entry.VoterCount })}
            {#if entry.FirstPlaceCount > 0} · {t('standings.firstPlaces', { count: entry.FirstPlaceCount })}{/if}
          </span>
        </div>
        <span class="ptswrap">
          {#if voters === null}
            <span class="pts">{t('standings.points', { count: entry.Points })}</span>
          {:else}
            <button
              class="pts hoverable"
              aria-expanded={openId === entry.SuggestionId}
              onclick={() => (openId = openId === entry.SuggestionId ? null : entry.SuggestionId)}
            >{t('standings.points', { count: entry.Points })}</button>
            <span class="tip" role="tooltip">{@render voterList(voters)}</span>
          {/if}
        </span>
        {#if voters !== null && openId === entry.SuggestionId}
          <div class="voters">{@render voterList(voters)}</div>
        {/if}
      </li>
    {/each}
  </ol>
{/if}

<style>
  .empty { display: flex; align-items: center; gap: 0.4rem; font-size: 0.85rem; margin: 0.2rem 0; }
  .list { list-style: none; margin: 0.4rem 0 0; padding: 0; display: flex; flex-direction: column; gap: 0.3rem; }
  .row {
    display: flex; align-items: center; gap: 0.5rem;
    padding: 0.3rem; border-radius: var(--jp-radius-sm);
    background: var(--jp-surface-2); border: 1px solid transparent;
    transition: border-color 0.12s ease;
  }
  .row:hover { border-color: var(--jp-border); }
  .rankcell { width: 1.5rem; display: inline-flex; justify-content: center; flex-shrink: 0; }
  .rankcell :global(.gold) { color: var(--jp-gold); }
  .rankcell :global(.silver) { color: var(--jp-silver); }
  .rankcell :global(.bronze) { color: var(--jp-bronze); }
  .num { font-size: 0.8rem; font-weight: 700; color: var(--jp-text-dim); }
  .info { flex: 1; min-width: 0; display: flex; flex-direction: column; gap: 0.08rem; }
  .name {
    font-size: 0.86rem; font-weight: 500;
    overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
  }
  .titlelink { color: inherit; text-decoration: none; }
  .titlelink:hover { color: var(--jp-accent); text-decoration: underline; }
  .sub { font-size: 0.72rem; display: inline-flex; align-items: center; gap: 0.25rem; }
  .ptswrap { position: relative; flex-shrink: 0; }
  .pts {
    font-size: 0.75rem; font-weight: 700; color: var(--jp-text-dim);
    background: var(--jp-surface-3); padding: 0.15rem 0.5rem; border-radius: 999px;
    white-space: nowrap; transition: color 0.12s ease, background 0.12s ease;
  }
  .pts.hoverable { cursor: pointer; display: inline; border: none; min-height: 0; line-height: inherit; }
  .pts.hoverable:hover { color: var(--jp-text); background: var(--jp-surface-3); box-shadow: 0 0 0 1px var(--jp-border); }
  .tip {
    display: none;
    position: absolute; right: 0; top: calc(100% + 6px); z-index: 40;
    min-width: 190px; max-width: 260px;
    flex-direction: column; gap: 0.25rem;
    background: var(--jp-surface-2); border: 1px solid var(--jp-border);
    border-radius: var(--jp-radius-sm); box-shadow: var(--jp-shadow);
    padding: 0.55rem 0.65rem;
  }
  .ptswrap:hover .tip { display: flex; }
  .tiphead {
    font-size: 0.68rem; font-weight: 700; text-transform: uppercase;
    letter-spacing: 0.04em; color: var(--jp-text-dim);
    padding-bottom: 0.25rem; border-bottom: 1px solid var(--jp-border);
  }
  .tipempty { font-size: 0.78rem; color: var(--jp-text-dim); }
  .tiprow {
    display: flex; align-items: center; gap: 0.5rem;
    font-size: 0.8rem; white-space: nowrap;
  }
  .tipname { flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; }
  .tippos {
    font-size: 0.72rem; font-weight: 700; color: var(--jp-accent);
    background: var(--jp-surface-3); padding: 0.05rem 0.4rem; border-radius: 999px;
  }
  .tipts { font-size: 0.72rem; font-weight: 600; color: var(--jp-text-dim); min-width: 3.2rem; text-align: right; }
  .voters { display: none; }

  @media (max-width: 700px), (pointer: coarse) {
    .name { white-space: normal; overflow-wrap: anywhere; }
  }

  @media (hover: none) {
    .ptswrap:hover .tip { display: none; }
    .row { flex-wrap: wrap; }
    .info { flex-basis: 0; }
    .pts.hoverable { position: relative; box-shadow: 0 0 0 1px var(--jp-border); }
    /* Finger-sized tap area around the small pill. */
    .pts.hoverable::after { content: ''; position: absolute; inset: -12px -6px; }
    .voters {
      display: flex; flex-direction: column; gap: 0.35rem;
      width: 100%; padding: 0.3rem 0.4rem 0.4rem;
    }
  }
</style>
