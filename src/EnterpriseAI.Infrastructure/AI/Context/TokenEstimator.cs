using System.Text;

namespace EnterpriseAI.Infrastructure.AI.Context;

public sealed class TokenEstimator
{
    private const int MessageOverhead = 8;

    public int Estimate(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        int bytes = Encoding.UTF8.GetByteCount(text);

        return (int)Math.Ceiling(bytes / 3.0);
    }

    public int EstimateMessage(string text)
    {
        return Estimate(text) + MessageOverhead;
    }
}