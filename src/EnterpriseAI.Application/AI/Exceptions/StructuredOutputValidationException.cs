using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Exceptions
{
    public sealed class StructuredOutputValidationException(
     IReadOnlyList<string> errors)
     : Exception(
         "The structured response failed business validation.")
    {
        public IReadOnlyList<string> Errors { get; } =
            Array.AsReadOnly(errors.ToArray());
    }
}
