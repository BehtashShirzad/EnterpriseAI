using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Infrastructure.AI.Context;
using EnterpriseAI.Infrastructure.AI.Persistence;
using EnterpriseAI.Infrastructure.AI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OllamaSharp;
using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var settings = configuration
                .GetRequiredSection(AiSettings.SectionName)
                .Get<AiSettings>()
                ?? throw new InvalidOperationException(
                    "AI configuration is missing.");
            if (settings.ContextWindowTokens <= 0
    || settings.MaxOutputTokens <= 0
    || settings.TokenSafetyMargin < 0
    || settings.ContextWindowTokens
        <= (long)settings.MaxOutputTokens
           + settings.TokenSafetyMargin)
            {
                throw new InvalidOperationException(
                    "Invalid AI token budget configuration.");
            }

            ArgumentException.ThrowIfNullOrWhiteSpace(
                settings.SystemPrompt);
            if (!Uri.TryCreate(
                    settings.Endpoint,
                    UriKind.Absolute,
                    out var endpoint))
            {
                throw new InvalidOperationException(
                    "AI endpoint is invalid.");
            }

            ArgumentException.ThrowIfNullOrWhiteSpace(
                settings.Model);

            services.AddSingleton(settings);

            services.AddChatClient(
                _ => new OllamaApiClient(
                    endpoint.AbsoluteUri,
                    settings.Model));

            services.AddSingleton<IConversationStore,
    InMemoryConversationStore>();

            services.AddSingleton<TokenEstimator>();

            services.AddSingleton<ConversationContextBuilder>();

            services.AddScoped<IConversationService,
                ConversationService>();
            services.AddScoped<
    ISupportTicketAnalyzer,
    SupportTicketAnalyzer>();
            return services;
        }
    }
}
