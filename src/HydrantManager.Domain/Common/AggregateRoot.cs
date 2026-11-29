namespace HydrantManager.Domain.Common;

public abstract class AggregateRoot : Entity
{
    protected AggregateRoot()
    {
    }

    protected AggregateRoot(Guid id) : base(id)
    {
    }

    /// <summary>
    /// SQL Server optimistic concurrency token.
    /// </summary>
    public byte[] RowVersion { get; protected set; } = [];
}
