using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Exceptions
{
    public sealed class InvalidStructuredOutputException()
      : Exception(
          "The AI provider returned an invalid structured response.")
    {
    }
}
