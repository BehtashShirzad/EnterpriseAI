namespace EnterpriseAI.Application.AI.Similarity;

public static class CosineSimilarity
{
    public static double Calculate(
        ReadOnlySpan<float> left,
        ReadOnlySpan<float> right)
    {
        if (left.IsEmpty || right.IsEmpty)
        {
            throw new ArgumentException(
                "Vectors must not be empty.");
        }

        if (left.Length != right.Length)
        {
            throw new ArgumentException(
                "Vector dimensions must match.");
        }

        double dotProduct = 0;
        double leftMagnitudeSquared = 0;
        double rightMagnitudeSquared = 0;

        for (int i = 0; i < left.Length; i++)
        {
            double a = left[i];
            double b = right[i];

            if (!double.IsFinite(a) || !double.IsFinite(b))
            {
                throw new ArgumentException(
                    "Vectors contain invalid values.");
            }

            dotProduct += a * b;

            leftMagnitudeSquared += a * a;
            rightMagnitudeSquared += b * b;
        }

        if (leftMagnitudeSquared == 0
            || rightMagnitudeSquared == 0)
        {
            throw new ArgumentException(
                "Cosine similarity requires non-zero vectors.");
        }

        double similarity =
            dotProduct /
            (
                Math.Sqrt(leftMagnitudeSquared) *
                Math.Sqrt(rightMagnitudeSquared)
            );

        return Math.Clamp(similarity, -1.0, 1.0);
    }
}