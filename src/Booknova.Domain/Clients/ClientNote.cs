using Booknova.SharedKernel;

namespace Booknova.Domain.Clients;

public class ClientNote : TenantEntity
{
    public Guid ClientId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Content { get; private set; } = string.Empty;

    protected ClientNote() { }

    internal ClientNote(Guid clientId, Guid tenantId, Guid authorId, string content)
        : base(tenantId)
    {
        ClientId = clientId;
        AuthorId = authorId;
        Content = content;
    }

    public void Edit(string content) { Content = content; SetUpdatedAt(); }
}
