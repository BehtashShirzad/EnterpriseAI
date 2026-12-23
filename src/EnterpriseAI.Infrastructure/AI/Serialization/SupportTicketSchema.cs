using EnterpriseAI.Application.AI.Models.SupportTickets;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;

namespace EnterpriseAI.Infrastructure.AI.Serialization
{

    public static class SupportTicketSchema
    {
        public static JsonNode Create()
        {
            var options = SupportTicketJson.CreateOptions();

            var exporterOptions = new JsonSchemaExporterOptions
            {
                TreatNullObliviousAsNonNullable = true
            };

            return options.GetJsonSchemaAsNode(
                typeof(SupportTicketAnalysis),
                exporterOptions);
        }
    }
}
