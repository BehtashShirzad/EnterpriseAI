using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Infrastructure.AI.Context;
using EnterpriseAI.Infrastructure.AI.Persistence;
using EnterpriseAI.Infrastructure.AI.Services;
using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using EnterpriseAI.Infrastructure.AI.Tools.Registry;
using EnterpriseAI.Infrastructure.AI.Tools.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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

            services
     .AddChatClient(_ => new OllamaApiClient(
         endpoint.AbsoluteUri,
         settings.Model))
     .Use((innerClient, serviceProvider) =>
     {
         var policy = serviceProvider
             .GetRequiredService<ToolExecutionPolicy>();

         return new FunctionInvokingChatClient(innerClient)
         {
             MaximumIterationsPerRequest = 3,

             MaximumConsecutiveErrorsPerRequest = 0,

             AllowConcurrentInvocation = false,

             IncludeDetailedErrors = false,

             TerminateOnUnknownCalls = true,

             FunctionInvoker = policy.InvokeAsync
         };
     });
            services.AddSingleton<ToolExecutionPolicy>();
            services.AddSingleton<IConversationStore,
    InMemoryConversationStore>();

            services.AddSingleton<TokenEstimator>();

            services.AddSingleton<ConversationContextBuilder>();

            services.AddScoped<IConversationService,
                ConversationService>();
            services.AddScoped<
    ISupportTicketAnalyzer,
    SupportTicketAnalyzer>();


            services.TryAddSingleton<TimeProvider>(
    TimeProvider.System);

            services.AddSingleton<SystemTimeTool>();
  

            services.AddScoped<AIFunction>(sp =>
                SystemTimeToolDefinition.Create(
                    sp.GetRequiredService<SystemTimeTool>()));

            services.AddScoped<
                IAiToolRegistry,
                AiToolRegistry>();
            services.AddScoped<
    IToolChatService,
    AutomaticToolChatService>();
            services.AddSingleton<CalculatorTool>();

            services.AddScoped<AIFunction>(sp =>
                CalculatorToolDefinition.Create(
                    sp.GetRequiredService<CalculatorTool>()));

            var embeddingSettings = configuration
    .GetRequiredSection(EmbeddingSettings.SectionName)
    .Get<EmbeddingSettings>()
    ?? throw new InvalidOperationException(
        "Embedding configuration is missing.");

            ArgumentException.ThrowIfNullOrWhiteSpace(
                embeddingSettings.Model);

            services.AddSingleton(embeddingSettings);
            services.AddEmbeddingGenerator<string, Embedding<float>>(
    _ => new OllamaApiClient(
        endpoint.AbsoluteUri,
        embeddingSettings.Model));
            services.AddScoped<IEmbeddingService, EmbeddingService>();
            services.AddScoped<
    ISemanticSimilarityService,
    SemanticSimilarityService>();
            return services;
        }
    }
}
