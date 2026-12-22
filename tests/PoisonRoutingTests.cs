using FluentAssertions;
using VaxTrace.Functions;
using Xunit;

namespace VaxTrace.Tests;

/// <summary>
/// Which queue messages QueueProcessorFunction sends straight to the poison
/// queue (no retries) instead of processing them.
/// </summary>
public class PoisonRoutingTests
{
    [Theory]
    [InlineData("this-is-not-a-vaccination-message")]          // no separators at all
    [InlineData("invalid:data")]                               // too few parts
    [InlineData("foo:bar:baz:qux")]                            // no ID number at either end
    [InlineData("8001015009087:Charlotte Maxeke:2024-13-45:X")] // Format A, impossible date
    [InlineData("BAR-001:not-a-date:Groote Schuur:0105215359081")] // Format B, bad date
    [InlineData("")]
    [InlineData("   ")]
    public void Unparseable_message_goes_straight_to_poison(string raw)
    {
        var parsed = MessageParser.Parse(raw);

        QueueProcessorFunction.IsUnprocessable(parsed).Should().BeTrue();
    }

    [Theory]
    [InlineData("8001015009087:Charlotte Maxeke Hospital:2024-01-20:JNJ-2024-002-A")]
    [InlineData("BAR-00001:2024-02-12:Groote Schuur Hospital:0105215359081")]
    [InlineData("P12345678:Netcare Milpark:2024-05-01:PFZ-2024-050")]
    public void Valid_message_is_processed_not_poisoned(string raw)
    {
        var parsed = MessageParser.Parse(raw);

        QueueProcessorFunction.IsUnprocessable(parsed).Should().BeFalse();
    }

    [Fact]
    public void Poison_queue_matches_the_hosts_own_poison_queue_name()
    {
        // The Functions host moves a message that fails maxDequeueCount times
        // to "<trigger queue>-poison". Both failure paths must end up together.
        QueueProcessorFunction.PoisonQueueName.Should().Be("vaccination-queue" + "-poison");
    }
}
