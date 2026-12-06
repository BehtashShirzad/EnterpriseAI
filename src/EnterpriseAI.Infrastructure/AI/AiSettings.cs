using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Infrastructure.AI
{
    public sealed class AiSettings
    {
        public const string SectionName = "AI";

        public string Endpoint { get; set; }
            = "http://localhost:11434";

        public string Model { get; set; }
            = "qwen3:4b";

        public float Temperature { get; set; } = 0.3f;

        public int MaxOutputTokens { get; set; } = 1024;
        public int ContextWindowTokens { get; set; } = 4096;

        public int TokenSafetyMargin { get; set; } = 256;

        public string SystemPrompt { get; set; } =
            """
    You are an enterprise AI assistant.
    Provide accurate, concise and professional answers.
    If you do not know the answer, say so.
    """;
    }
}
