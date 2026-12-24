using System.Text.RegularExpressions;

namespace UserService.Core.Services;

/// <summary>
/// What someone typed to identify themselves: an email address or a phone number, never both.
/// This checks the shape only. It does not prove the person owns the address or number.
/// </summary>
public sealed partial record LoginIdentifier(string? Email, string? PhoneNumber)
{
    public static LoginIdentifier? Parse(string? input)
    {
        var text = input?.Trim() ?? "";
        if (text.Contains('@'))
            return text.Length <= 256 && EmailShape().IsMatch(text) ? new(text, null) : null;

        var phone = NormalizePhone(text);
        return phone is null ? null : new(null, phone);
    }

    /// <summary>
    /// Stored as +countrycode and digits, so the same number typed two ways is one account.
    /// A number without "+" is read as a US or Canadian one.
    /// </summary>
    private static string? NormalizePhone(string text)
    {
        if (!PhoneCharacters().IsMatch(text)) return null;
        var digits = new string(text.Where(char.IsAsciiDigit).ToArray());

        if (text.StartsWith('+'))
            return digits.Length is >= 8 and <= 15 && digits[0] != '0' ? "+" + digits : null;

        if (digits.Length == 11 && digits[0] == '1') digits = digits[1..];
        return digits.Length == 10 && digits[0] is >= '2' and <= '9' ? "+1" + digits : null;
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailShape();

    [GeneratedRegex(@"^\+?[0-9 ().-]+$")]
    private static partial Regex PhoneCharacters();
}
