using Booknova.SharedKernel;

namespace Booknova.Domain.Clients;

public class ClientPreference : TenantEntity
{
    public Guid ClientId { get; private set; }
    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;

    protected ClientPreference() { }

    internal ClientPreference(Guid clientId, Guid tenantId, string key, string value)
        : base(tenantId)
    {
        ClientId = clientId;
        Key = key;
        Value = value;
    }

    public void Update(string value) { Value = value; SetUpdatedAt(); }
}
