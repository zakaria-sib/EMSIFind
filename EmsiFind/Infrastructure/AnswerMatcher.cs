using System.Globalization;
using System.Text;

namespace EmsiFind.Infrastructure;

/// <summary>
/// Compares a claimant's answer with the expected verification answer, ignoring case, accents,
/// surrounding spaces and repeated inner spaces ("  BARCELONE " matches "Barcelone",
/// "Éléphant" matches "elephant"). Only an indicator: the poster still decides.
/// </summary>
public static class AnswerMatcher
{
    public static bool Matches(string? expected, string? given)
    {
        if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrWhiteSpace(given))
        {
            return false;
        }
        return Normalize(expected) == Normalize(given);
    }

    public static string Normalize(string text)
    {
        // Split letters from their accents (é -> e + ´), then drop the accents.
        var decomposed = text.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var previousWasSpace = false;

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }
            if (char.IsWhiteSpace(c))
            {
                if (!previousWasSpace)
                {
                    builder.Append(' ');
                }
                previousWasSpace = true;
                continue;
            }
            builder.Append(char.ToLowerInvariant(c));
            previousWasSpace = false;
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
