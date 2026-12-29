using Jellyfin.Plugin.JellyPoll.Library;
using MediaBrowser.Controller.Net;
using MediaBrowser.Model.Entities;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.JellyPoll.Api;

/// <summary>Title details that Jellyfin's own item endpoint doesn't provide.</summary>
[Route("JellyPoll")]
public sealed class ItemsController : JellyPollControllerBase
{
    private readonly ILibraryAccessValidator _library;
    private readonly ImdbRatingLookup _imdbRatings;

    public ItemsController(
        IAuthorizationContext authorizationContext,
        ILibraryAccessValidator library,
        ImdbRatingLookup imdbRatings)
        : base(authorizationContext)
    {
        _library = library;
        _imdbRatings = imdbRatings;
    }

    /// <summary>IMDb score for the poster popup; null without the optional IMDb Ratings plugin.</summary>
    [HttpGet("Items/{itemId:guid}/ImdbRating")]
    public async Task<ActionResult<ImdbRatingDto>> GetImdbRating(Guid itemId)
    {
        var user = await ResolveUserAsync().ConfigureAwait(false);
        if (user is null)
        {
            return UnauthorizedError();
        }

        if (!_library.CanAccess(user, itemId) || _library.ResolveItem(itemId) is not { } item)
        {
            return NotFoundError();
        }

        return Ok(new ImdbRatingDto(_imdbRatings.GetRating(item.GetProviderId(nameof(MediaBrowser.Model.Entities.MetadataProvider.Imdb)))));
    }
}
