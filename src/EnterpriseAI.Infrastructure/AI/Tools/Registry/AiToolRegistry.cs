using Microsoft.Extensions.AI;
using System.Diagnostics.CodeAnalysis;

namespace EnterpriseAI.Infrastructure.AI.Tools.Registry;

public sealed class AiToolRegistry : IAiToolRegistry
{
    private readonly Dictionary<string, AIFunction> _functions;

    private readonly IReadOnlyList<AIFunction> _registeredFunctions;

    public AiToolRegistry(IEnumerable<AIFunction> functions)
    {
        ArgumentNullException.ThrowIfNull(functions);

        _functions = new Dictionary<string, AIFunction>(StringComparer.Ordinal);

        foreach (var function in functions)
        {
            if (!_functions.TryAdd(
                    function.Name,
                    function))
            {
                throw new InvalidOperationException(
                    $"A tool named '{function.Name}' is already registered.");
            }
        }

        _registeredFunctions = Array.AsReadOnly(_functions.Values.ToArray());
    }

    public IReadOnlyList<AIFunction> GetAll()
    {
        return _registeredFunctions;
    }

    public bool TryGet(string name,[NotNullWhen(true)] out AIFunction? function)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            function = null;

            return false;
        }

        return _functions.TryGetValue(name,out function);
    }
}