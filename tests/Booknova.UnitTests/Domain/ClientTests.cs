using Booknova.Domain.Clients;
using Booknova.Domain.Clients.Enums;
using Booknova.Domain.Shared.ValueObjects;

namespace Booknova.UnitTests.Domain;

public class ClientTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    private static Client MakeClient() =>
        new(TenantId, "Jane", "Doe", new Email("jane@example.com"), null);

    // ── Initial state ──────────────────────────────────────────────

    [Fact]
    public void NewClient_HasRegularVipLevel()
    {
        var client = MakeClient();
        Assert.Equal(VipLevel.Regular, client.VipLevel);
    }

    [Fact]
    public void NewClient_IsNotBlacklisted()
    {
        var client = MakeClient();
        Assert.False(client.IsBlacklisted);
    }

    [Fact]
    public void NewClient_HasZeroNoShows()
    {
        var client = MakeClient();
        Assert.Equal(0, client.NoShowCount);
    }

    [Fact]
    public void NewClient_RaisesDomainEvent()
    {
        var client = MakeClient();
        Assert.Single(client.DomainEvents);
    }

    // ── NoShow ────────────────────────────────────────────────────

    [Fact]
    public void RecordNoShow_IncrementsCount()
    {
        var client = MakeClient();
        client.RecordNoShow();
        client.RecordNoShow();
        Assert.Equal(2, client.NoShowCount);
    }

    // ── VipLevel ─────────────────────────────────────────────────

    [Fact]
    public void SetVipLevel_UpdatesLevel()
    {
        var client = MakeClient();
        client.SetVipLevel(VipLevel.Gold);
        Assert.Equal(VipLevel.Gold, client.VipLevel);
    }

    [Fact]
    public void SetVipLevel_RaisesTaggedEvent()
    {
        var client = MakeClient();
        client.ClearDomainEvents();
        client.SetVipLevel(VipLevel.Platinum);
        Assert.Single(client.DomainEvents);
    }

    // ── Blacklist ────────────────────────────────────────────────

    [Fact]
    public void Blacklist_SetsIsBlacklistedAndReason()
    {
        var client = MakeClient();
        client.Blacklist("Repeated no-shows");
        Assert.True(client.IsBlacklisted);
        Assert.Equal("Repeated no-shows", client.BlacklistReason);
    }

    [Fact]
    public void RemoveFromBlacklist_ClearsFlag()
    {
        var client = MakeClient();
        client.Blacklist("reason");
        client.RemoveFromBlacklist();
        Assert.False(client.IsBlacklisted);
        Assert.Null(client.BlacklistReason);
    }

    // ── Notes ────────────────────────────────────────────────────

    [Fact]
    public void AddNote_AppearsInNotesList()
    {
        var client   = MakeClient();
        var authorId = Guid.NewGuid();
        var note     = client.AddNote(authorId, "Prefers fragrance-free products");
        Assert.Single(client.Notes);
        Assert.Equal("Prefers fragrance-free products", note.Content);
        Assert.Equal(authorId, note.AuthorId);
    }

    [Fact]
    public void AddNote_MultipleNotesAccumulate()
    {
        var client = MakeClient();
        client.AddNote(Guid.NewGuid(), "Note 1");
        client.AddNote(Guid.NewGuid(), "Note 2");
        Assert.Equal(2, client.Notes.Count);
    }

    // ── Preference ───────────────────────────────────────────────

    [Fact]
    public void SetPreference_NewKey_AddsEntry()
    {
        var client = MakeClient();
        client.SetPreference("music", "jazz");
        Assert.Single(client.Preferences);
        Assert.Equal("jazz", client.Preferences[0].Value);
    }

    [Fact]
    public void SetPreference_ExistingKey_UpdatesValue()
    {
        var client = MakeClient();
        client.SetPreference("music", "jazz");
        client.SetPreference("music", "classical");
        Assert.Single(client.Preferences);
        Assert.Equal("classical", client.Preferences[0].Value);
    }

    // ── FullName ─────────────────────────────────────────────────

    [Fact]
    public void FullName_ConcatenatesFirstAndLast()
    {
        var client = MakeClient();
        Assert.Equal("Jane Doe", client.FullName);
    }
}
