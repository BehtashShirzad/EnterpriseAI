using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Infrastructure.AI;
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

            services.AddScoped<IAiChatService, AiChatService>();

            return services;
        }
    }
}
