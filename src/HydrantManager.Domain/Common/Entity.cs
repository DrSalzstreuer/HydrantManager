namespace HydrantManager.Domain.Common;

public abstract class Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected Entity()
    {
    }

    protected Entity(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; protected set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string? CreatedBy { get; private set; }
    public DateTimeOffset? UpdatedAtUtc { get; private set; }
    public string? UpdatedBy { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();

    public void SetCreatedAudit(DateTimeOffset timestampUtc, string? userIdOrName)
    {
        CreatedAtUtc = timestampUtc;
        CreatedBy = userIdOrName;
    }

    public void SetUpdatedAudit(DateTimeOffset timestampUtc, string? userIdOrName)
    {
        UpdatedAtUtc = timestampUtc;
        UpdatedBy = userIdOrName;
    }
}
