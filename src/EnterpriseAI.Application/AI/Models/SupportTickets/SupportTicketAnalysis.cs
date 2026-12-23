using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Models.SupportTickets
{
    public sealed record SupportTicketAnalysis(SupportTicketCategory Category, SupportTicketIssue Issue, string Summary, string? Product, decimal? Amount, string? Currency);
}
