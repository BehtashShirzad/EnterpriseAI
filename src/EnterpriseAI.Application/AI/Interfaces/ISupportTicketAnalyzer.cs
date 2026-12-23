using EnterpriseAI.Application.AI.Models.SupportTickets;
using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Interfaces
{

    public interface ISupportTicketAnalyzer
    {
        Task<SupportTicketAnalysis> AnalyzeAsync(
            string text,
            CancellationToken cancellationToken = default);
    }
}
