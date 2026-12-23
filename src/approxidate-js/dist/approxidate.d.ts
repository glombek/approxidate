/**
 * Formats ApproxiDate values for people, and works out ages from them, in the browser or Node.js. It has no dependencies:
 * install it from this folder (see the README), or copy this file into a front end as it is.
 *
 * It takes a value as the Umbraco Delivery API returns it, or as it's stored (`["2015~","2018"]`), and writes it with the
 * browser's own date formats (`Intl`): "c. 2015", "March–August 2018", "25 July 2020 14:30". Ranges are shortened in the
 * same way as the .NET package's `ToString()`, so the two mostly agree.
 */
export type Specificity = 'year' | 'month' | 'day' | 'time';
/** One date of a value, as the Delivery API returns it. Only `value` is needed. */
export interface ApproxiDatePart {
    /** The date in ISO 8601 form, as precise as it's known: `2015`, `2018-03`, `2020-07-25` or `2020-07-25T14:30+01:00`. */
    value: string;
    specificity?: Specificity;
    /** Whether the date is approximate (circa). */
    approximate?: boolean;
}
/** A value as the Delivery API returns it. */
export interface ApproxiDateValue {
    /** The date, or the start of the range. */
    from: ApproxiDatePart;
    /** The end of the range, or `null` for a single date. */
    to?: ApproxiDatePart | null;
}
/**
 * A value from the Delivery API, or as it's stored: an array of one or two dates in EDTF form, where `~` marks an
 * approximate date, such as `["2015~","2018"]`.
 */
export type ApproxiDateInput = ApproxiDateValue | readonly string[];
export interface FormatOptions {
    /** How to write an approximate date, with `{0}` for the date. Defaults to `c. {0}`. */
    approximate?: string;
    /** How to write an approximate date that shows a day, if the language words it differently. Defaults to `approximate`. */
    approximateDay?: string;
}
/** An age, as a range of whole years and months, as the date may be partial or a range. */
export interface Age {
    /** The fewest whole years it can be. */
    minYears: number;
    /** The most whole years it can be. The same as `minYears` if the age is known. */
    maxYears: number;
    /** The fewest whole months it can be. */
    minMonths: number;
    /** The most whole months it can be. */
    maxMonths: number;
    /** Whether either date is approximate (circa). */
    approximate: boolean;
}
export interface AgeOptions {
    /**
     * The day to work out the age on, as `YYYY-MM-DD` or a `Date`. A `Date`'s day is in the time zone of the browser or
     * server, as is the default, today, so pass a string if the day should be the same everywhere.
     */
    today?: Date | string;
}
export interface FormatAgeOptions extends AgeOptions {
    /** How to write an approximate age, with `{0}` for the age. Defaults to `about {0}`. */
    approximate?: string;
    /** Ages under this many years are shown in months. Defaults to 2. Use 0 to always show years. */
    monthsUnder?: number;
}
/**
 * Writes a date or range for people, showing only what's known, with the language's own date formats: "2015–2016",
 * "March–August 2018", "August 2012", "25 July 2020", "c. May 1680 – 1681".
 *
 * Offsets aren't shown. A range shows the parts its dates share only once, unless either date is approximate.
 *
 * @param value A value from the Delivery API, or as it's stored.
 * @param locale The language, such as `en-GB`. Defaults to the browser's.
 * @throws {RangeError} The value isn't a valid ApproxiDate.
 */
export declare function formatApproxiDate(value: ApproxiDateInput, locale?: string, options?: FormatOptions): string;
/**
 * Works out an age, such as how old someone born on the date is, as a range of whole years and months that covers every
 * age they could be. On 23 December 2026, someone born in 2018 is 7 or 8, as they're still 7 if they were born after 23
 * December. A range covers everyone born from its first day to its last. Any time is ignored.
 *
 * @param value A value from the Delivery API, or as it's stored.
 * @returns The age, or `null` if the date starts after today.
 * @throws {RangeError} The value isn't a valid ApproxiDate, or `today` isn't a valid date.
 */
export declare function getAge(value: ApproxiDateInput, options?: AgeOptions): Age | null;
/**
 * Writes an age for people: "8 years", "7–8 years", "about 8 years", or "15–18 months" for a young age. The numbers and
 * units are in the given language. The word for "about" isn't, so set `approximate` for other languages.
 *
 * @param value A value from the Delivery API, or as it's stored.
 * @param locale The language, such as `en-GB`. Defaults to the browser's.
 * @returns The age, or `null` if the date starts after today.
 * @throws {RangeError} The value isn't a valid ApproxiDate, or `today` isn't a valid date.
 */
export declare function formatAge(value: ApproxiDateInput, locale?: string, options?: FormatAgeOptions): string | null;
