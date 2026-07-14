using System;
using System.Linq;
using System.Security.Principal;
using System.Text.RegularExpressions;
using EDMS_Scheduler.Infrastructure; // EDMSDbContext

public static class IdentityExtensions
{
    public static string FullName(this IIdentity identity)
    {
        if (identity == null || !identity.IsAuthenticated) return null;

        var username = identity.Name;
        if (string.IsNullOrWhiteSpace(username)) return null;

        using (var ctx = new EDMSDbContext())
        {
            return ctx.Utenti
                .Where(u => u.UserName == username)
                .Select(u => u.FullName)
                .FirstOrDefault();
        }
    }
    public static string ToStandardWriting(this string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var cleaned = Regex.Replace(input.Trim(), @"\s+", " ");
        var words = cleaned.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        return string.Join(" ", words.Select(NormalizeWord));
    }

    // Normalizes a single word and capitalizes sub-parts separated by apostrophes or hyphens.
    private static string NormalizeWord(string word)
    {
        var lower = word.ToLowerInvariant();

        var apostropheParts = lower.Split('\'');
        for (int i = 0; i < apostropheParts.Length; i++)
        {
            var hyphenParts = apostropheParts[i].Split('-');

            for (int j = 0; j < hyphenParts.Length; j++)
            {
                hyphenParts[j] = Capitalize(hyphenParts[j]);
            }

            apostropheParts[i] = string.Join("-", hyphenParts);
        }

        return string.Join("'", apostropheParts); ;
    }

    // Capitalizes the first character of a string and keeps the remaining characters lowercase.
    private static string Capitalize(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        if (value.Length == 1)
            return value.ToUpperInvariant();

        return char.ToUpperInvariant(value[0]) + value.Substring(1);
    }
}
