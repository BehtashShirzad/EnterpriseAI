using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EnterpriseAI.Tests.Integration;

public sealed class EnterpriseAiApiFactory(
    IReadOnlyList<ChatResponseUpdate> updates,
    int? failAfterUpdates = null,
    AiSettings? aiSettings = null, Task? waitAfterFirstUpdate = null, ChatResponse? response = null,
    Exception? responseException = null)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IChatClient>();
            services.AddSingleton<IChatClient>(_ =>
    new FakeChatClient(
        updates,
        failAfterUpdates,
        waitAfterFirstUpdate,
        response,
        responseException));

            if (aiSettings is not null)
            {
                services.RemoveAll<AiSettings>();
                services.AddSingleton(aiSettings);
            }
        });
    }
}