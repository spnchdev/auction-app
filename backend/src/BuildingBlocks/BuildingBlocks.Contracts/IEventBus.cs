namespace BuildingBlocks.Contracts.Events;

/// <summary>
/// Publishes integration events to the asynchronous message broker.
/// </summary>
public interface IEventBus
{
    Task PublishAsync<TEvent>(string routingKey, TEvent @event, CancellationToken ct = default)
        where TEvent : class;
}
