using Jellyfin.Plugin.JellyPoll.Data;
using Jellyfin.Plugin.JellyPoll.Services;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.JellyPoll.Api;

/// <summary>
/// Read-only API for external integrations such as the JellyPoll Telegram bot.
/// Accepts a JellyPoll API key in the X-JellyPoll-Key header (created on the plugin's
/// settings page and stored in the JellyPoll database) or an administrator's session.
/// Returns no user ids, names or ballots, and honors ShowLiveStandings.
/// </summary>
[Route("JellyPoll/Integration")]
public sealed class IntegrationController : JellyPollControllerBase
{
    private readonly PollService _polls;
    private readonly ApiKeyService _apiKeys;

    public IntegrationController(IAuthorizationContext authorizationContext, PollService polls, ApiKeyService apiKeys)
        : base(authorizationContext)
    {
        _polls = polls;
        _apiKeys = apiKeys;
    }

    [HttpGet("Polls")]
    public async Task<ActionResult<IntegrationPollListDto>> ListPolls()
    {
        if (!await IsAllowedAsync().ConfigureAwait(false))
        {
            return UnauthorizedError();
        }

        return Ok(_polls.GetIntegrationPolls());
    }

    [HttpGet("Polls/{id:guid}/Standings")]
    public async Task<ActionResult<IntegrationStandingsDto>> Standings(Guid id)
    {
        if (!await IsAllowedAsync().ConfigureAwait(false))
        {
            return UnauthorizedError();
        }

        try
        {
            return Ok(_polls.GetIntegrationStandings(id));
        }
        catch (PollNotFoundException)
        {
            return NotFoundError();
        }
    }

    /// <summary>A valid JellyPoll API key, or a signed-in administrator (handy for trying the API from a browser).</summary>
    private async Task<bool> IsAllowedAsync()
    {
        if (Request.Headers.TryGetValue(ApiKeyService.HeaderName, out var key))
        {
            return _apiKeys.Validate(key.ToString());
        }

        var info = await AuthorizationContext.GetAuthorizationInfo(Request).ConfigureAwait(false);
        return info.IsAuthenticated && !info.IsApiKey && info.User is { } user && _polls.IsAdmin(user);
    }
}
