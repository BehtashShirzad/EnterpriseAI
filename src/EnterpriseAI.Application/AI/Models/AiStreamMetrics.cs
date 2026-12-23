using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Models
{
    public sealed record AiStreamMetrics(
     double? TimeToFirstTextMs,
     double InferenceLatencyMs,
     double PersistenceLatencyMs,
     double TotalLatencyMs,
     long? InputTokens,
     long? OutputTokens,
     double? TokensPerSecond);
}
