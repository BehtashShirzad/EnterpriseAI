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
    }
}
