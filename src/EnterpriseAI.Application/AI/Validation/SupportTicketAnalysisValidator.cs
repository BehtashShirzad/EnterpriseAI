using EnterpriseAI.Application.AI.Models.SupportTickets;

namespace EnterpriseAI.Application.AI.Validation;

public static class SupportTicketAnalysisValidator
{
    public static IReadOnlyList<string> Validate(
        SupportTicketAnalysis analysis)
    {
        ArgumentNullException.ThrowIfNull(analysis);

        var errors = new List<string>();

        if (!Enum.IsDefined(analysis.Category))
        {
            errors.Add("INVALID_CATEGORY");
        }

        if (!Enum.IsDefined(analysis.Issue))
        {
            errors.Add("INVALID_ISSUE");
        }

        if (string.IsNullOrWhiteSpace(analysis.Summary))
        {
            errors.Add("SUMMARY_REQUIRED");
        }

        if (analysis.Product is not null &&
            string.IsNullOrWhiteSpace(analysis.Product))
        {
            errors.Add("INVALID_PRODUCT");
        }

        if (analysis.Amount is < 0)
        {
            errors.Add("INVALID_AMOUNT");
        }

        if (analysis.Currency is not null &&
            !IsValidCurrencyFormat(analysis.Currency))
        {
            errors.Add("INVALID_CURRENCY");
        }

        return errors.AsReadOnly();
    }

    private static bool IsValidCurrencyFormat(string currency)
    {
        return currency.Length == 3 &&
               currency.All(c => c is >= 'A' and <= 'Z');
    }
}