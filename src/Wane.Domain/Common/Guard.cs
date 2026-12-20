using System.Runtime.CompilerServices;

namespace Wane.Domain.Common;

/// <summary>
/// Reusable checks for the rules of the entities. Each method throws if its condition does not hold.
/// The name of the argument in the exception is taken from the call site.
/// </summary>
internal static class Guard
{
    /// <summary>Requires a value that is not null, empty or whitespace only.</summary>
    public static void NotBlank(
        string? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
    }

    /// <summary>Requires a length from <paramref name="min"/> to <paramref name="max"/>, both included.</summary>
    public static void LengthBetween(
        string value,
        int min,
        int max,
        [CallerArgumentExpression(nameof(value))] string? paramName = null
    )
    {
        if (value.Length < min || value.Length > max)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value.Length,
                $"The value must be between {min} and {max} characters."
            );
        }
    }

    /// <summary>Requires at most <paramref name="max"/> characters.</summary>
    public static void MaxLength(
        string value,
        int max,
        [CallerArgumentExpression(nameof(value))] string? paramName = null
    )
    {
        if (value.Length > max)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value.Length,
                $"The value must have at most {max} characters."
            );
        }
    }

    /// <summary>Requires at least <paramref name="min"/> characters.</summary>
    public static void MinLength(
        string value,
        int min,
        [CallerArgumentExpression(nameof(value))] string? paramName = null
    )
    {
        if (value.Length < min)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value.Length,
                $"The value must have at least {min} characters."
            );
        }
    }

    /// <summary>Requires exactly <paramref name="length"/> characters.</summary>
    public static void ExactLength(
        string value,
        int length,
        [CallerArgumentExpression(nameof(value))] string? paramName = null
    )
    {
        if (value.Length != length)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value.Length,
                $"The value must have exactly {length} characters."
            );
        }
    }

    /// <summary>Requires a date that is not before <paramref name="min"/>.</summary>
    public static void MinDate(
        DateTime date,
        DateTime min,
        [CallerArgumentExpression(nameof(date))] string? paramName = null
    )
    {
        if (date < min)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                date,
                $"The date must be at least {min}."
            );
        }
    }

    /// <summary>Requires only ASCII digits (0-9).</summary>
    public static void OnlyDigits(
        string value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null
    )
    {
        foreach (char c in value)
        {
            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException(
                    "The value may only contain digits (0-9).",
                    paramName
                );
            }
        }
    }

    /// <summary>Requires only ASCII letters and digits.</summary>
    public static void OnlyLettersAndDigits(
        string value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null
    )
    {
        foreach (char c in value)
        {
            if (!char.IsAsciiLetterOrDigit(c))
            {
                throw new ArgumentException(
                    "The value may only contain letters (a-z, A-Z) and digits (0-9).",
                    paramName
                );
            }
        }
    }
}
