using EnterpriseAI.Api.Endpoints;
using EnterpriseAI.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

builder.Services.AddInfrastructure(
    builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI();


app.MapConversationEndpoints();
app.MapSupportTicketEndpoints();
app.MapToolChatEndpoints();
app.MapEmbeddingEndpoints();
app.Run();

public partial class Program
{
}