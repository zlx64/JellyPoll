// DTOs mirroring the live Jellyfin 12.1 wire format (PascalCase — verified against a
// production 12.1 server; the camelCase assumption from docs/04 was wrong).

export type ItemType = 'Movie' | 'Episode' | 'Series';

export interface PollMeta {
  Id: string;
  Title: string;
  Status: 'open' | 'closed';
  CreatedAt: string;
  ClosedAt: string | null;
  CreatedById: string;
  CreatedByName: string;
  AllowEpisodes: boolean;
  AllowSeries: boolean;
  StateVersion: number;
}

export interface PollSummary {
  Id: string;
  Title: string;
  Status: 'open' | 'closed';
  SuggestionCount: number;
  VoterCount: number;
  CreatedAt: string;
  CreatedById: string;
  CreatedByName: string;
  ClosedAt: string | null;
  MyBallotCount: number;
}

export interface Suggestion {
  Id: string;
  ItemId: string;
  ItemType: ItemType;
  Name: string;
  Year: number | null;
  SuggestedById: string;
  SuggestedByName: string;
  SuggestedAt: string;
  ItemMissing: boolean;
  ThumbsDownNames: string[];
  IHaveThumbsDown: boolean;
}

export interface StandingEntry {
  Rank: number;
  SuggestionId: string;
  Points: number;
  FirstPlaceCount: number;
  VoterCount: number;
  ItemMissing: boolean;
  ItemId: string;
  ItemType: string;
  Name: string;
  Year: number | null;
}

export interface PollDetail {
  Poll: PollMeta;
  Suggestions: Suggestion[];
  MyBallot: string[];
  Standings: StandingEntry[];
  IsCreator: boolean;
  IsAdmin: boolean;
}

export interface Results {
  Standings: StandingEntry[];
  Gold: StandingEntry | null;
  Silver: StandingEntry | null;
  Bronze: StandingEntry | null;
}

/** One voter's contribution to a suggestion's points (standings tooltip). */
export interface VoterBreakdown {
  Name: string;
  Position: number;
  Points: number;
}

/** Per-suggestion voter breakdown, keyed by suggestion id. Empty when sharing is off. */
export type RankingBreakdown = Record<string, VoterBreakdown[]>;

export interface JellyfinSearchItem {
  Id: string;
  Name: string;
  Type: string;
  ProductionYear?: number;
}

export interface JellyfinSearchResult {
  Items: JellyfinSearchItem[];
}

/** Subset of Jellyfin's BaseItemDto shown in the poster hover popup. */
export interface ItemInfo {
  Id: string;
  Name: string;
  SeriesName?: string | null;
  ProductionYear?: number | null;
  RunTimeTicks?: number | null;
  Genres?: string[] | null;
  Overview?: string | null;
  ProviderIds?: Record<string, string> | null;
  /** 0–10. Not a BaseItemDto field: added from the plugin's own ImdbRating endpoint. */
  ImdbRating?: number;
  /** 0–100, Rotten Tomatoes critics score. */
  CriticRating?: number | null;
}
