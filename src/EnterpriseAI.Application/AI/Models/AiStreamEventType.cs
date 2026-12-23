using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Models
{
    public enum AiStreamEventType
    {
        Delta,
        Usage,
        Completed,
        Error
    }
}
