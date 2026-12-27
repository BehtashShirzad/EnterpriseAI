using EnterpriseAI.Infrastructure.AI.Tools.Security;
using EnterpriseAI.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EnterpriseAI.Tests.Integration;

public sealed class ToolChatApiFactory(
    IReadOnlyList<ChatResponse> responses)
    : WebApplicationFactory<Program>
{
    public FakeChatClient FakeClient { get; } =
        new(
            updates: [],
            responses: responses);

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IChatClient>();

            services.AddSingleton<IChatClient>(sp =>
            {
                var policy = sp.GetRequiredService<
                    ToolExecutionPolicy>();

                return new FunctionInvokingChatClient(FakeClient)
                {
                    MaximumIterationsPerRequest = 3,

                    MaximumConsecutiveErrorsPerRequest = 0,

                    AllowConcurrentInvocation = false,

                    IncludeDetailedErrors = false,

                    TerminateOnUnknownCalls = true,

                    FunctionInvoker = policy.InvokeAsync
                };
            });
        });
    }
}