using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Exceptions
{
    public sealed class AiProviderException(
     string message,
     Exception innerException)
     : Exception(message, innerException)
    {
    }
}
