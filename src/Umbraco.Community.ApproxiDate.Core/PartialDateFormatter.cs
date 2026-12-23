using System.Globalization;
using System.Text;

namespace Umbraco.Community.ApproxiDate;

/// <summary>
/// Applies .NET date format strings to a <see cref="PartialDate"/>, by rewriting the format so that it only asks for parts
/// that are known.
/// </summary>
internal static class PartialDateFormatter
{
    private const string Placeholder = "--";

    public static string Format(PartialDate date, string? format, IFormatProvider? provider, PartialFormatOptions options) =>
        Format(date, format, provider, options, out _);

    // showsDay is whether the text includes a day, as "circa" can be worded differently with one.
    internal static string Format(PartialDate date, string? format, IFormatProvider? provider, PartialFormatOptions options, out bool showsDay)
    {
        showsDay = false;
        if (format is "O" or "o")
        {
            return date.ToEdtfString();
        }

        var culture = GetFormatInfo(provider);
        var text = string.IsNullOrEmpty(format) || format.Length == 1
            ? FormatStandard(date, format, ref culture, options, out showsDay)
            : FormatCustom(date, format, culture, options, out showsDay);

        return date.IsApproximate && text.Length > 0 ? options.FormatApproximate(text, showsDay, provider) : text;
    }

    /// <summary>
    /// Writes a range in the default format with the parts that both dates share shown once, such as "March–August 2018" or
    /// "July 25–27, 2020". Returns <c>null</c> if it has to be written in full.
    /// </summary>
    public static string? FormatShortRange(PartialDate from, PartialDate to, IFormatProvider? provider)
    {
        // "c. March–August 2018" wouldn't say which of the dates is approximate.
        if (from.IsApproximate || to.IsApproximate || from.Specificity != to.Specificity)
        {
            return null;
        }

        var sharesMonth = from.Year == to.Year && from.Month == to.Month;
        var sharesDay = sharesMonth && from.Day == to.Day;
        var culture = GetFormatInfo(provider);
        string pattern;
        switch (from.Specificity)
        {
            case DateSpecificity.Year:
                pattern = "yyyy";
                break;
            case DateSpecificity.Month when from.Year == to.Year:
                pattern = culture.YearMonthPattern;
                break;
            case DateSpecificity.Day when from.Year == to.Year:
                pattern = WithoutWeekday(culture.LongDatePattern);
                break;
            // The text doesn't show offsets, so times with different ones could seem to go backwards.
            case DateSpecificity.Time when sharesDay && from.Offset == to.Offset:
                pattern = $"{WithoutWeekday(culture.LongDatePattern)} {culture.ShortTimePattern}";
                break;
            default:
                return null;
        }

        var (fields, literals) = Tokenise(pattern);
        var first = fields.FindIndex(field => !IsShared(field));
        var last = fields.FindLastIndex(field => !IsShared(field));
        if (first < 0)
        {
            return null;
        }

        // The start has everything up to the last part that differs, and the end has everything from the first.
        var middle = Join(first, last, GetEnding());
        var start = Join(0, last, GetEnding());
        var end = Join(first, fields.Count - 1, literals[^1]);

        // As in English: "25–27 July", but "25 July – 3 August".
        var hasSpace = (Format(from, middle) + Format(to, middle)).Any(char.IsWhiteSpace);
        return $"{Format(from, start)}{(hasSpace ? " – " : "–")}{Format(to, end)}";

        bool IsShared(string field) => field[0] switch
        {
            'y' or 'g' => from.Year == to.Year,
            'M' => sharesMonth,
            'd' => sharesDay,
            _ => false,
        };

        // The text after the last part that differs, if the start needs it too.
        string GetEnding()
        {
            var after = literals[last + 1];
            var (unit, rest) = SplitUnit(after);
            if (last == fields.Count - 1)
            {
                // Hungarian has "július 25–27.", but "július 25. – augusztus 3."
                return first < last ? after : unit;
            }

            // The day is an ordinal in languages such as German: "25.–27. Juli 2020".
            return fields[last][0] == 'd' && rest.StartsWith('.') ? unit + '.' : unit;
        }

        string Join(int firstField, int lastField, string ending)
        {
            var result = new StringBuilder();
            if (firstField == 0)
            {
                AppendLiteral(result, literals[0]);
            }

            for (var i = firstField; i <= lastField; i++)
            {
                result.Append(fields[i]);
                AppendLiteral(result, i == lastField ? ending : literals[i + 1]);
            }

            return result.ToString();
        }

        string Format(PartialDate date, string part) =>
            FormatCustom(date, WriteYearAndMonth(part, date, culture), culture, PartialFormatOptions.Default, out _);
    }

    private static string FormatStandard(PartialDate date, string? format, ref DateTimeFormatInfo culture, PartialFormatOptions options, out bool showsDay)
    {
        if (string.IsNullOrEmpty(format))
        {
            // The default is the long date and short time, without the day of the week.
            var longDate = WithoutWeekday(culture.LongDatePattern);
            var defaultPattern = FallBack($"{longDate} {culture.ShortTimePattern}", longDate, culture);
            return FormatCustom(date, WriteYearAndMonth(defaultPattern, date, culture), culture, options, out showsDay);
        }

        if (format == "s")
        {
            culture = DateTimeFormatInfo.InvariantInfo;
        }

        var pattern = format switch
        {
            "d" => FallBack(culture.ShortDatePattern, culture.ShortDatePattern, culture),
            "D" => FallBack(culture.LongDatePattern, culture.LongDatePattern, culture),
            "f" => FallBack($"{culture.LongDatePattern} {culture.ShortTimePattern}", culture.LongDatePattern, culture),
            "F" => FallBack(culture.FullDateTimePattern, culture.LongDatePattern, culture),
            "g" => FallBack($"{culture.ShortDatePattern} {culture.ShortTimePattern}", culture.ShortDatePattern, culture),
            "G" => FallBack($"{culture.ShortDatePattern} {culture.LongTimePattern}", culture.ShortDatePattern, culture),
            "y" or "Y" => FallBack(culture.YearMonthPattern, culture.YearMonthPattern, culture),
            "m" or "M" => culture.MonthDayPattern,
            "t" => culture.ShortTimePattern,
            "T" => culture.LongTimePattern,
            "s" => culture.SortableDateTimePattern,
            "r" or "R" or "u" or "U" => throw new FormatException($"The format '{format}' needs a date and time in UTC, which a partial date may not have. Use 'O' for a form that can be parsed again."),
            _ => throw new FormatException($"'{format}' isn't a date format."),
        };

        return FormatCustom(date, pattern, culture, options, out showsDay);

        // The culture has its own patterns for less specific dates, which read better than a longer one with parts removed.
        string FallBack(string dateAndTime, string dateOnly, DateTimeFormatInfo info) => options.Missing != MissingPartHandling.Strip
            ? dateAndTime
            : date.Specificity switch
            {
                DateSpecificity.Year => "yyyy",
                DateSpecificity.Month => info.YearMonthPattern,
                DateSpecificity.Day => dateOnly,
                _ => dateAndTime,
            };
    }

    private static string FormatCustom(PartialDate date, string pattern, DateTimeFormatInfo culture, PartialFormatOptions options, out bool showsDay)
    {
        var (fields, literals) = Tokenise(pattern);
        var isKnown = fields.ConvertAll(field => IsKnown(date, field));
        showsDay = date.Day is not null && fields.Exists(field => field[0] == 'd');

        if (isKnown.Contains(false))
        {
            pattern = options.Missing switch
            {
                MissingPartHandling.Throw => throw new FormatException($"The format needs '{fields[isKnown.IndexOf(false)]}', but the date is only known as '{date.ToEdtfString()}'."),
                MissingPartHandling.Placeholder => ReplaceMissing(fields, literals, isKnown),
                _ => StripMissing(fields, literals, isKnown),
            };
        }

        if (pattern.Length == 0)
        {
            return string.Empty;
        }

        // .NET reads a single character as a standard format unless it has a % in front.
        if (pattern.Length == 1)
        {
            pattern = "%" + pattern;
        }

        // Formatting the whole pattern at once lets .NET pick the right form of the month name next to a day.
        var local = date.GetStartDate().ToDateTime(date.Time ?? TimeOnly.MinValue);
        return new DateTimeOffset(local, date.Offset ?? TimeSpan.Zero).ToString(pattern, culture);
    }

    /// <summary>
    /// Writes the parts that .NET would get wrong in the default format into the pattern as text: a year before 1000, which
    /// <c>yyyy</c> shows with leading zeros, and a month without a day, as .NET takes the d in Catalan's "MMMM 'del' yyyy" for
    /// a day and shows "de març del 2018".
    /// </summary>
    private static string WriteYearAndMonth(string pattern, PartialDate date, DateTimeFormatInfo culture)
    {
        // The culture's year, which is 543 later in Thailand.
        var year = culture.Calendar.GetYear(date.GetStartDate().ToDateTime(TimeOnly.MinValue));
        var (fields, literals) = Tokenise(pattern);
        var writesMonth = culture.YearMonthPattern.Contains('d') && !fields.Exists(field => field[0] == 'd');
        var result = new StringBuilder();
        AppendLiteral(result, literals[0]);
        for (var i = 0; i < fields.Count; i++)
        {
            if (writesMonth && fields[i] == "MMMM" && date.Month is { } month)
            {
                AppendLiteral(result, GetMonthName(month));
            }
            else if (year < 1000 && fields[i].StartsWith("yyy", StringComparison.Ordinal))
            {
                AppendLiteral(result, year.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                result.Append(fields[i]);
            }

            AppendLiteral(result, literals[i + 1]);
        }

        return result.ToString();

        string GetMonthName(int month)
        {
            // In Peru the form next to a day only differs in having no capital, and is right here too: "marzo de 2018".
            var name = culture.GetMonthName(month);
            var nameWithDay = culture.MonthGenitiveNames[month - 1];
            return string.Equals(name, nameWithDay, StringComparison.OrdinalIgnoreCase) ? nameWithDay : name;
        }
    }

    private static string ReplaceMissing(List<string> fields, List<string> literals, List<bool> isKnown)
    {
        var result = new StringBuilder();
        AppendLiteral(result, literals[0]);
        for (var i = 0; i < fields.Count; i++)
        {
            result.Append(isKnown[i] ? fields[i] : Placeholder);
            AppendLiteral(result, literals[i + 1]);
        }

        return result.ToString();
    }

    // Spaces, commas (Latin, Arabic, Chinese, Japanese and Burmese) and opening brackets.
    private static readonly char[] WeekdayJoiners = [' ', '\u00A0', '\u202F', ',', '\u060C', '\u3001', '\uFF0C', '\u104A', '(', '\uFF08'];

    private static string WithoutWeekday(string pattern)
    {
        var (fields, literals) = Tokenise(pattern);
        if (fields.Count > 1 && IsWeekday(fields[^1]))
        {
            // Only the text that joins the weekday on goes with it. The rest belongs to the date, such as the last . in
            // Hungarian's "yyyy. MMMM d., dddd".
            fields.RemoveAt(fields.Count - 1);
            literals.RemoveAt(literals.Count - 1);
            literals[^1] = literals[^1].TrimEnd(WeekdayJoiners);
        }

        return StripMissing(fields, literals, fields.ConvertAll(field => !IsWeekday(field)));

        static bool IsWeekday(string field) => field.StartsWith("ddd", StringComparison.Ordinal);
    }

    private static string StripMissing(List<string> fields, List<string> literals, List<bool> isKept)
    {
        var result = new StringBuilder();
        var previous = -1;
        for (var i = 0; i < fields.Count; i++)
        {
            if (!isKept[i])
            {
                continue;
            }

            if (previous < 0)
            {
                // Text before the whole date isn't a separator, so it stays even if the first field goes.
                AppendLiteral(result, literals[0]);
            }
            else
            {
                // Keep one of the separators either side of the gap.
                var (unit, separator) = SplitUnit(literals[previous + 1]);
                AppendLiteral(result, unit);
                AppendLiteral(result, i == previous + 1 || separator.Length > 0 ? separator : SplitUnit(literals[i]).Separator);
            }

            result.Append(fields[i]);
            previous = i;
        }

        if (previous < 0)
        {
            return string.Empty;
        }

        var last = literals[previous + 1];
        AppendLiteral(result, previous == fields.Count - 1 ? last : SplitUnit(last).Unit);
        return result.ToString();
    }

    /// <summary>
    /// Splits off a unit that belongs to the field before it, such as 年, 月 and 日 in Chinese and Japanese, or 년, 월 and
    /// 일 in Korean.
    /// </summary>
    private static (string Unit, string Separator) SplitUnit(string literal)
    {
        var length = 0;
        while (length < literal.Length && char.GetUnicodeCategory(literal[length]) == UnicodeCategory.OtherLetter)
        {
            length++;
        }

        return (literal[..length], literal[length..]);
    }

    /// <summary>
    /// Splits a pattern into its fields and the literal text around them. There's always one more literal than there are
    /// fields. Unquoted <c>/</c> and <c>:</c> are kept as <see cref="DateSeparator"/> and <see cref="TimeSeparator"/>, as
    /// the culture decides how they're shown.
    /// </summary>
    private static (List<string> Fields, List<string> Literals) Tokenise(string pattern)
    {
        var fields = new List<string>();
        var literals = new List<string>();
        var literal = new StringBuilder();

        for (var i = 0; i < pattern.Length;)
        {
            var c = pattern[i];
            switch (c)
            {
                case '\\':
                    literal.Append(CharAt(i + 1));
                    i += 2;
                    break;
                case '\'' or '"':
                    for (i++; CharAt(i) != c; i++)
                    {
                        if (pattern[i] == '\\')
                        {
                            i++;
                        }

                        literal.Append(CharAt(i));
                    }

                    i++;
                    break;
                case '%':
                    // Only marks a single character as a custom format. .NET doesn't allow two together.
                    if (CharAt(i + 1) == '%')
                    {
                        throw Invalid();
                    }

                    i++;
                    break;
                case 'd' or 'f' or 'F' or 'g' or 'h' or 'H' or 'K' or 'm' or 'M' or 's' or 't' or 'y' or 'z':
                    var start = i;
                    while (i < pattern.Length && pattern[i] == c)
                    {
                        i++;
                    }

                    literals.Add(literal.ToString());
                    literal.Clear();
                    fields.Add(pattern[start..i]);
                    break;
                default:
                    literal.Append(c switch { '/' => DateSeparator, ':' => TimeSeparator, _ => c });
                    i++;
                    break;
            }
        }

        literals.Add(literal.ToString());
        return (fields, literals);

        char CharAt(int index) => index < pattern.Length ? pattern[index] : throw Invalid();

        FormatException Invalid() => new($"'{pattern}' isn't a valid date format.");
    }

    // Private use characters, so they can't be confused with a quoted / or :.
    private const char DateSeparator = '\uE000';
    private const char TimeSeparator = '\uE001';

    private static void AppendLiteral(StringBuilder pattern, string literal)
    {
        foreach (var c in literal)
        {
            _ = c switch
            {
                DateSeparator => pattern.Append('/'),
                TimeSeparator => pattern.Append(':'),
                // Not escaped, because .NET leaves out a . before an F that has nothing to show.
                '.' => pattern.Append('.'),
                _ => pattern.Append('\\').Append(c),
            };
        }
    }

    private static bool IsKnown(PartialDate date, string field) => field[0] switch
    {
        'y' or 'g' => true,
        'M' => date.Month is not null,
        'd' => date.Day is not null,
        'z' or 'K' => date.Offset is not null,
        _ => date.Time is not null,
    };

    /// <summary>
    /// Gets the culture's format, switched to the Gregorian calendar if its own has different months. "March 2018" doesn't
    /// match any one month of the Hijri calendar, for example.
    /// </summary>
    private static DateTimeFormatInfo GetFormatInfo(IFormatProvider? provider)
    {
        var info = DateTimeFormatInfo.GetInstance(provider);
        if (info.Calendar is GregorianCalendar or ThaiBuddhistCalendar)
        {
            return info;
        }

        try
        {
            info = (DateTimeFormatInfo)info.Clone();
            info.Calendar = new GregorianCalendar();
            return info;
        }
        catch (ArgumentException)
        {
            // The culture has no Gregorian option.
            return DateTimeFormatInfo.InvariantInfo;
        }
    }
}
