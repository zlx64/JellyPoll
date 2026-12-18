using Jellyfin.Plugin.JellyPoll.Data;
using Jellyfin.Plugin.JellyPoll.Services;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.JellyPoll.Api;

/// <summary>Admin management of the single JellyPoll API key (settings page → "API key").</summary>
[Route("JellyPoll/Admin/ApiKey")]
public sealed class ApiKeyController : JellyPollControllerBase
{
    private readonly PollService _polls;
    private readonly ApiKeyService _apiKeys;

    public ApiKeyController(IAuthorizationContext authorizationContext, PollService polls, ApiKeyService apiKeys)
        : base(authorizationContext)
    {
        _polls = polls;
        _apiKeys = apiKeys;
    }

    [HttpGet]
    public async Task<ActionResult<ApiKeyDto>> Get()
    {
        var (_, denied) = await RequireAdminAsync().ConfigureAwait(false);
        if (denied is not null)
        {
            return denied;
        }

        return Ok(ToDto(_apiKeys.Current()));
    }

    /// <summary>Generates the key, replacing any existing one.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiKeyDto>> Generate()
    {
        var (user, denied) = await RequireAdminAsync().ConfigureAwait(false);
        if (denied is not null)
        {
            return denied;
        }

        return Ok(ToDto(_apiKeys.Generate(user!.Id)));
    }

    [HttpDelete]
    public async Task<ActionResult> Revoke()
    {
        var (_, denied) = await RequireAdminAsync().ConfigureAwait(false);
        if (denied is not null)
        {
            return denied;
        }

        return _apiKeys.Revoke() ? NoContent() : NotFoundError();
    }

    private async Task<(Jellyfin.Database.Implementations.Entities.User? User, ObjectResult? Denied)> RequireAdminAsync()
    {
        var user = await ResolveUserAsync().ConfigureAwait(false);
        if (user is null)
        {
            return (null, UnauthorizedError());
        }

        return _polls.IsAdmin(user) ? (user, null) : (user, ForbiddenError());
    }

    private static ApiKeyDto ToDto(ApiKeyRow? r)
        => r is null ? new ApiKeyDto(false, null, null, null) : new ApiKeyDto(true, r.Key, r.CreatedAt, r.LastUsedAt);
}
