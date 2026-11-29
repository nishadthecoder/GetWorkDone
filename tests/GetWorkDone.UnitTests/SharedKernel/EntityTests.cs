using FluentAssertions;
using GetWorkDone.Domain.SharedKernel;

namespace GetWorkDone.UnitTests.SharedKernel;

public sealed class EntityTests
{
    [Fact]
    public void Entities_WithSameIdAndType_AreEqual()
    {
        var id = Guid.CreateVersion7();

        new TestAggregate(id).Should().Be(new TestAggregate(id));
    }

    [Fact]
    public void Entities_WithDifferentIds_AreNotEqual()
    {
        new TestAggregate(Guid.CreateVersion7())
            .Should().NotBe(new TestAggregate(Guid.CreateVersion7()));
    }

    [Fact]
    public void Entities_OfDifferentTypes_WithSameId_AreNotEqual()
    {
        var id = Guid.CreateVersion7();

        new TestAggregate(id).Equals(new OtherAggregate(id)).Should().BeFalse();
    }

    [Fact]
    public void AggregateRoot_CollectsRaisedEvents()
    {
        var aggregate = new TestAggregate(Guid.CreateVersion7());

        aggregate.DoSomething();

        aggregate.DomainEvents.Should().HaveCount(1);
        aggregate.DomainEvents.Single().Should().BeOfType<SomethingHappened>();
    }

    [Fact]
    public void ClearDomainEvents_EmptiesCollection()
    {
        var aggregate = new TestAggregate(Guid.CreateVersion7());
        aggregate.DoSomething();

        aggregate.ClearDomainEvents();

        aggregate.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void DomainEvent_HasUniqueIdAndUtcTimestamp()
    {
        var first = new SomethingHappened();
        var second = new SomethingHappened();

        first.EventId.Should().NotBe(second.EventId);
        first.OccurredAt.Offset.Should().Be(TimeSpan.Zero);
    }

    private sealed class TestAggregate(Guid id) : AggregateRoot<Guid>(id)
    {
        public void DoSomething() => Raise(new SomethingHappened());
    }

    private sealed class OtherAggregate(Guid id) : AggregateRoot<Guid>(id);

    private sealed record SomethingHappened : DomainEvent;
}
