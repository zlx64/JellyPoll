namespace Jellyfin.Plugin.JellyPoll.Api;

/// <summary>Error body for all non-2xx responses (doc 04 §2).</summary>
public sealed record ApiError(string Error, string Message);

/// <summary>Poll list row (doc 04 §3).</summary>
public sealed record PollSummaryDto(
    string Id,
    string Title,
    string Status,
    int SuggestionCount,
    int VoterCount,
    string CreatedAt,
    string CreatedById,
    string CreatedByName,
    string? ClosedAt,
    int MyBallotCount);

/// <summary>Suggestion card (doc 04 §3).</summary>
public sealed record SuggestionDto(
    string Id,
    string ItemId,
    string ItemType,
    string Name,
    int? Year,
    string SuggestedById,
    string SuggestedByName,
    string SuggestedAt,
    bool ItemMissing,
    IReadOnlyList<string> ThumbsDownNames,
    bool IHaveThumbsDown);

/// <summary>Standings row (doc 04 §3).</summary>
public sealed record StandingEntryDto(
    int Rank,
    string SuggestionId,
    long Points,
    int FirstPlaceCount,
    int VoterCount,
    bool ItemMissing,
    string ItemId,
    string ItemType,
    string Name,
    int? Year);

/// <summary>Full poll detail (doc 04 §3).</summary>
public sealed record PollDetailDto(
    PollMetaDto Poll,
    IReadOnlyList<SuggestionDto> Suggestions,
    IReadOnlyList<string> MyBallot,
    IReadOnlyList<StandingEntryDto> Standings,
    bool IsCreator,
    bool IsAdmin);

public sealed record PollMetaDto(
    string Id,
    string Title,
    string Status,
    string CreatedAt,
    string? ClosedAt,
    string CreatedById,
    string CreatedByName,
    bool AllowEpisodes,
    bool AllowSeries,
    int StateVersion);

/// <summary>Results endpoint payload (doc 04 §4.10).</summary>
public sealed record ResultsDto(
    IReadOnlyList<StandingEntryDto> Standings,
    StandingEntryDto? Gold,
    StandingEntryDto? Silver,
    StandingEntryDto? Bronze);

public sealed record CreatePollRequest(string Title, bool? AllowEpisodes, bool? AllowSeries);

/// <summary>Collection (BoxSet) browse row for the suggest picker.</summary>
public sealed record CollectionInfoDto(string Id, string Name, int? Year, int MovieCount);

public sealed record AddSuggestionRequest(string ItemId);

public sealed record SaveBallotRequest(IReadOnlyList<string> SuggestionIds);

public sealed record MenuLinkRequest(bool Install);

/// <summary>One voter's contribution to a suggestion's points (ranking breakdown).</summary>
public sealed record VoterBreakdownDto(string Name, int Position, long Points);

/// <summary>GET /JellyPoll/Items/{id}/ImdbRating payload: 1–10, left out of the JSON when no IMDb score is known.</summary>
public sealed record ImdbRatingDto(double? ImdbRating);

/// <summary>Body for PUT /JellyPoll/Preferences.</summary>
public sealed record SetPreferencesRequest(bool ShareRanking);

// ---------- integration API (read-only, for API keys; e.g. the Telegram bot) ----------

/// <summary>Poll row for integrations: no user ids, no per-user data.</summary>
public sealed record IntegrationPollDto(
    string Id,
    string Title,
    string Status,
    string CreatedAt,
    string? ClosedAt,
    int SuggestionCount,
    int VoterCount);

/// <summary>GET /JellyPoll/Integration/Polls payload.</summary>
public sealed record IntegrationPollListDto(
    IReadOnlyList<IntegrationPollDto> Polls,
    bool ShowLiveStandings);

/// <summary>One standings row; items whose media is gone are left out. ItemId is the Jellyfin library item id (for /web/#/details?id=).</summary>
public sealed record IntegrationStandingDto(
    int Position,
    string Name,
    int? Year,
    string ItemType,
    long Points,
    int FirstPlaceCount,
    string ItemId);

/// <summary>
/// GET /JellyPoll/Integration/Polls/{id}/Standings payload. StandingsHidden is true
/// (and Standings empty) while the poll is open and live standings are off.
/// </summary>
public sealed record IntegrationStandingsDto(
    IntegrationPollDto Poll,
    bool StandingsHidden,
    IReadOnlyList<IntegrationStandingDto> Standings);

/// <summary>GET/POST /JellyPoll/Admin/ApiKey (admin only): the key, so it can be copied, and its timestamps.</summary>
public sealed record ApiKeyDto(bool Exists, string? Key, string? CreatedAt, string? LastUsedAt);
