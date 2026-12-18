using Jellyfin.Plugin.JellyPoll.Data;
using Jellyfin.Plugin.JellyPoll.Services;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Entities.Movies;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jellyfin.Plugin.JellyPoll.Tests;

/// <summary>Read-only integration API (used by the Telegram bot): projection and the ShowLiveStandings rule.</summary>
public class IntegrationApiTests
{
    private readonly FakePollRepository _repo = new();
    private readonly FakeLibrary _lib = new();
    private readonly FakeConfigAccessor _config = new();
    private readonly PollService _svc;
    private readonly User _user;

    public IntegrationApiTests()
    {
        _svc = new PollService(_repo, _lib, new FakeUserNames(), _config, NullLogger<PollService>.Instance);
        _user = new User("alice", "p", "p") { Id = Guid.NewGuid() };
    }

    /// <summary>A poll whose movies are ranked in the given order by one ballot.</summary>
    private PollRow Poll(string title, string createdAt, params string[] movies)
    {
        var poll = new PollRow { Id = Guid.NewGuid(), Title = title, CreatedBy = _user.Id };
        _repo.CreatePoll(poll);
        poll.CreatedAt = createdAt;
        var ids = new List<Guid>();
        for (var i = 0; i < movies.Length; i++)
        {
            var itemId = Guid.NewGuid();
            _lib.Items[itemId] = new Movie { Id = itemId, Name = movies[i], ProductionYear = 2000 + i };
            _lib.AccessibleToAllUsers.Add(itemId);
            ids.Add(_svc.AddSuggestion(_user, poll.Id, itemId).Id);
        }

        if (ids.Count > 0)
        {
            _repo.UpsertBallot(poll.Id, _user.Id, ids);
        }

        return poll;
    }

    [Fact]
    public void Polls_NewestFirst_WithCountsAndLiveFlag()
    {
        Poll("Old", "2026-11-01T10:00:00Z", "A");
        var newer = Poll("New", "2026-12-01T10:00:00Z", "B", "C");
        _repo.ClosePoll(newer.Id, _user.Id);
        _config.Current.ShowLiveStandings = false;

        var list = _svc.GetIntegrationPolls();

        Assert.False(list.ShowLiveStandings);
        Assert.Equal(new[] { "New", "Old" }, list.Polls.Select(p => p.Title));
        Assert.Equal("closed", list.Polls[0].Status);
        Assert.Equal(2, list.Polls[0].SuggestionCount);
        Assert.Equal(1, list.Polls[0].VoterCount);
        Assert.Equal("open", list.Polls[1].Status);
    }

    [Fact]
    public void Standings_RankedWithPositionsAndMetadata()
    {
        var poll = Poll("Friday", "2026-12-01T10:00:00Z", "A", "B", "C");

        var result = _svc.GetIntegrationStandings(poll.Id);

        Assert.False(result.StandingsHidden);
        Assert.Equal("Friday", result.Poll.Title);
        Assert.Equal(new[] { "A", "B", "C" }, result.Standings.Select(s => s.Name));
        Assert.Equal(new[] { 1, 2, 3 }, result.Standings.Select(s => s.Position));
        Assert.Equal(2000, result.Standings[0].Year);
        Assert.Equal("Movie", result.Standings[0].ItemType);
        Assert.True(result.Standings[0].Points > result.Standings[1].Points);
        var a = _repo.ListSuggestions(poll.Id).Single(x => x.ItemName == "A");
        Assert.Equal(a.ItemId.ToString(), result.Standings[0].ItemId);
    }

    [Fact]
    public void Standings_LiveOff_OpenPollHidden_ClosedPollShown()
    {
        _config.Current.ShowLiveStandings = false;
        var poll = Poll("Friday", "2026-12-01T10:00:00Z", "A", "B");

        var open = _svc.GetIntegrationStandings(poll.Id);
        Assert.True(open.StandingsHidden);
        Assert.Empty(open.Standings);
        Assert.Equal(1, open.Poll.VoterCount);

        _repo.ClosePoll(poll.Id, _user.Id);
        var closed = _svc.GetIntegrationStandings(poll.Id);
        Assert.False(closed.StandingsHidden);
        Assert.Equal("A", closed.Standings[0].Name);
    }

    [Fact]
    public void Standings_SkipMissingItems_AndRenumber()
    {
        var poll = Poll("Friday", "2026-12-01T10:00:00Z", "A", "B", "C");
        var first = _repo.ListSuggestions(poll.Id).Single(s => s.ItemName == "A");
        _lib.Items.Remove(first.ItemId);

        var result = _svc.GetIntegrationStandings(poll.Id);

        Assert.Equal(new[] { "B", "C" }, result.Standings.Select(s => s.Name));
        Assert.Equal(1, result.Standings[0].Position);
    }

    [Fact]
    public void Standings_UnknownPoll_Throws()
        => Assert.Throws<PollNotFoundException>(() => _svc.GetIntegrationStandings(Guid.NewGuid()));
}
