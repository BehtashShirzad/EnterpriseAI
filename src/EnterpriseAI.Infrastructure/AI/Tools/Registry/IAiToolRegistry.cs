using Microsoft.Extensions.AI;
using System.Diagnostics.CodeAnalysis;

namespace EnterpriseAI.Infrastructure.AI.Tools.Registry;

public interface IAiToolRegistry
{
    IReadOnlyList<AIFunction> GetAll();

    bool TryGet(string name,[NotNullWhen(true)] out AIFunction? function);
}