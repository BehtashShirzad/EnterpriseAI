using EnterpriseAI.Application.AI.Models;
using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Infrastructure.AI.Context;
using Microsoft.Extensions.AI;
using System.Runtime;
using Xunit;

namespace EnterpriseAI.Tests;

public sealed class ConversationContextBuilderTests
{
    [Fact]
    public void Build_PreservesSystemAndUserMessages()
    {
        var settings = new AiSettings();

        var builder = new ConversationContextBuilder(
            new TokenEstimator(),
            settings);

        var messages = builder.Build(
            Array.Empty<ConversationTurn>(),
            "Hello");

        Assert.Equal(2, messages.Count);

        Assert.Equal(ChatRole.System, messages[0].Role);
        Assert.Equal(ChatRole.User, messages[1].Role);
        Assert.Equal("Hello", messages[1].Text);
    }

    [Fact]
    public void Build_PreservesChronologicalOrder()
    {
        var builder = new ConversationContextBuilder(
            new TokenEstimator(),
            new AiSettings());

        ConversationTurn[] turns =
        [
            new("Question 1", "Answer 1",
                DateTimeOffset.UtcNow),

            new("Question 2", "Answer 2",
                DateTimeOffset.UtcNow)
        ];

        var messages = builder.Build(
            turns, "Question 3");

        Assert.Equal(6, messages.Count);

        Assert.Equal("Question 1", messages[1].Text);
        Assert.Equal("Answer 1", messages[2].Text);
        Assert.Equal("Question 2", messages[3].Text);
        Assert.Equal("Answer 2", messages[4].Text);
        Assert.Equal("Question 3", messages[5].Text);
    }

    [Fact]
    public void Build_RemovesOldestCompleteTurns()
    {
        var settings = new AiSettings
        {
            ContextWindowTokens = 300,
            MaxOutputTokens = 100,
            TokenSafetyMargin = 50,
            SystemPrompt = "System"
        };

        var builder = new ConversationContextBuilder(
            new TokenEstimator(), settings);

        ConversationTurn[] turns =
        [
            new(new string('a', 1000), "Old answer",
                DateTimeOffset.UtcNow),

            new("Recent question", "Recent answer",
                DateTimeOffset.UtcNow)
        ];

        var messages = builder.Build(
            turns, "New question");

        Assert.Equal(4, messages.Count);

        Assert.Equal(
            "Recent question", messages[1].Text);

        Assert.Equal(
            "Recent answer", messages[2].Text);

        Assert.Equal(
            "New question", messages[3].Text);
    }

    [Fact]
    public void Build_RejectsOversizedUserMessage()
    {
        var settings = new AiSettings
        {
            ContextWindowTokens = 256,
            MaxOutputTokens = 100,
            TokenSafetyMargin = 50,
            SystemPrompt = "System"
        };

        var builder = new ConversationContextBuilder(
            new TokenEstimator(),
            settings);

        Assert.Throws<ArgumentException>(() =>
            builder.Build(
                Array.Empty<ConversationTurn>(),
                new string('x', 10_000)));
    }
}