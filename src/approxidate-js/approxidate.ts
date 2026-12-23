/**
 * Formats ApproxiDate values for people, and works out ages from them, in the browser or Node.js. It has no dependencies,
 * so it can be copied into a front end as it is.
 *
 * It takes a value as the Umbraco Delivery API returns it, or as it's stored (`["2015~","2018"]`), and gives the same text
 * as the .NET package's `ToString()`: "c. 2015", "March–August 2018", "25 July 2020 14:30".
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

/** An age, as a range of whole years (and months, if they're known), as the date may be partial or a range. */
export interface Age {
  /** The fewest whole years it can be. */
  minYears: number;
  /** The most whole years it can be. The same as `minYears` if the age is known. */
  maxYears: number;
  /** The fewest whole months it can be, or `null` if the month isn't known. */
  minMonths: number | null;
  /** The most whole months it can be, or `null` if the month isn't known. */
  maxMonths: number | null;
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
  /** Ages under this many years are shown in months, if the month is known. Defaults to 2. Use 0 to always show years. */
  monthsUnder?: number;
}

interface DateParts {
  year: number;
  month?: number;
  day?: number;
  hour?: number;
  minute?: number;
  /** The seconds, with up to 7 decimal places, as written. */
  seconds?: string;
  /** ±HH:mm, with Z written as +00:00. */
  offset?: string;
  specificity: Specificity;
  approximate: boolean;
}

const PATTERN = /^(\d{4})(?:-(\d{2})(?:-(\d{2})(?:T(\d{2}):(\d{2})(?::(\d{2}(?:\.\d{1,7})?))?(Z|[+-]\d{2}:\d{2})?)?)?)?(~)?$/;
const DATE_TOKEN = '{0}';

function daysInMonth(year: number, month: number) {
  // Date reads years below 100 as 19xx unless they're set separately.
  const date = new Date(0);
  date.setUTCFullYear(year, month, 0);
  return date.getUTCDate();
}

const offsetMinutes = (offset: string | undefined) =>
  offset ? (offset.startsWith('-') ? -1 : 1) * (Number(offset.slice(1, 3)) * 60 + Number(offset.slice(4))) : 0;

/** Reads a date. Throws a `RangeError` if it isn't one that ApproxiDate stores or returns, as .NET would. */
function parsePart(part: ApproxiDatePart | string): DateParts {
  const text = typeof part === 'string' ? part : part?.value;
  const match = typeof text === 'string' ? PATTERN.exec(text) : null;
  const invalid = () => new RangeError(`"${text}" isn't an ApproxiDate date.`);
  const [, year, month, day, hour, minute, seconds, offset, circa] = match ?? [];
  // The Delivery API says whether a date is approximate separately.
  if (!match || (circa && typeof part !== 'string')) {
    throw invalid();
  }

  const toNumber = (value: string | undefined) => (value === undefined ? undefined : Number(value));
  const date: DateParts = {
    year: Number(year),
    month: toNumber(month),
    day: toNumber(day),
    hour: toNumber(hour),
    minute: toNumber(minute),
    seconds,
    // Z and +00:00 are the same offset.
    offset: offset === 'Z' ? '+00:00' : offset,
    specificity: hour ? 'time' : day ? 'day' : month ? 'month' : 'year',
    approximate: Boolean(circa) || (typeof part !== 'string' && Boolean(part.approximate)),
  };

  const isReal = date.year >= 1
    && (date.month === undefined || (date.month >= 1 && date.month <= 12))
    && (date.day === undefined || (date.day >= 1 && date.day <= daysInMonth(date.year, date.month!)))
    && (date.hour === undefined || (date.hour < 24 && date.minute! < 60 && Number(seconds ?? 0) < 60))
    // -00:00 is too unclear to accept, as some standards use it for an unknown offset.
    && (offset === undefined || offset === 'Z' || (offset !== '-00:00' && Number(offset.slice(4)) < 60 && Math.abs(offsetMinutes(offset)) <= 14 * 60))
    // .NET can't store a moment that an offset moves outside the years 1 to 9999.
    && (offset === undefined || (utcTicks(date) >= startOfDay(1, 1, 1) && utcTicks(date) < startOfDay(10_000, 1, 1)));
  if (!isReal) {
    throw invalid();
  }

  return date;
}

// .NET counts time in ticks of 100 nanoseconds. There are too many for a number to hold exactly.
const TICKS_PER_SECOND = 10_000_000n;
const TICKS_PER_DAY = 86_400n * TICKS_PER_SECOND;

function startOfDay(year: number, month: number, day: number) {
  const date = new Date(0);
  date.setUTCFullYear(year, month - 1, day);
  return BigInt(date.getTime() / 86_400_000) * TICKS_PER_DAY;
}

function startTicks(date: DateParts) {
  const [whole, fraction = ''] = (date.seconds ?? '0').split('.');
  const time = BigInt((date.hour ?? 0) * 3600 + (date.minute ?? 0) * 60 + Number(whole)) * TICKS_PER_SECOND + BigInt(fraction.padEnd(7, '0'));
  return startOfDay(date.year, date.month ?? 1, date.day ?? 1) + time;
}

function endTicks(date: DateParts) {
  return date.hour !== undefined ? startTicks(date)
    : date.day !== undefined ? startTicks(date) + TICKS_PER_DAY - 1n
    // Month 13 is January of the next year.
    : (date.month !== undefined ? startOfDay(date.year, date.month + 1, 1) : startOfDay(date.year + 1, 1, 1)) - 1n;
}

const utcTicks = (date: DateParts) => startTicks(date) - BigInt(offsetMinutes(date.offset) * 60) * TICKS_PER_SECOND;

/** Whether one date is over before the other starts, as .NET's PartialDate.EndsBefore works it out. */
const endsBefore = (date: DateParts, other: DateParts) =>
  date.offset !== undefined && other.offset !== undefined ? utcTicks(date) < utcTicks(other) : endTicks(date) < startTicks(other);

function parse(value: ApproxiDateInput): [DateParts, DateParts | undefined] {
  let dates: [DateParts, DateParts | undefined];
  if (Array.isArray(value)) {
    if (value.length < 1 || value.length > 2) {
      throw new RangeError('An ApproxiDate has one or two dates.');
    }

    dates = [parsePart(value[0]), value.length === 2 ? parsePart(value[1]) : undefined];
  } else {
    const { from, to } = (value ?? {}) as ApproxiDateValue;
    dates = [parsePart(from), to ? parsePart(to) : undefined];
  }

  if (dates[1] && endsBefore(dates[1], dates[0])) {
    throw new RangeError('The end of a range can\'t be before its start.');
  }

  return dates;
}

function toDate(date: DateParts) {
  const moment = new Date(0);
  // Set separately, as Date reads years below 100 as 19xx.
  moment.setUTCFullYear(date.year, (date.month ?? 1) - 1, date.day ?? 1);
  moment.setUTCHours(date.hour ?? 0, date.minute ?? 0);
  return moment;
}

/** The formats for a language. */
function getFormats(locale: string | undefined) {
  // Dates are Gregorian, as in .NET. ICU's Gregorian calendar has no gap before 1582, unlike its other calendars.
  const base = { calendar: 'gregory', timeZone: 'UTC', numberingSystem: 'latn' } as const;
  return {
    // .NET counts years from the Buddha's birth in Thai, 543 years before the Gregorian calendar.
    yearOffset: new Intl.DateTimeFormat(locale).resolvedOptions().calendar === 'buddhist' ? 543 : 0,
    year: new Intl.DateTimeFormat(locale, { ...base, year: 'numeric' }),
    month: new Intl.DateTimeFormat(locale, { ...base, year: 'numeric', month: 'long' }),
    day: new Intl.DateTimeFormat(locale, { ...base, year: 'numeric', month: 'long', day: 'numeric' }),
    // The short time, which .NET gets from the same place: 14:30 in British English, 9:05 in Spanish, 2:30 PM in US English.
    time: new Intl.DateTimeFormat(locale, { ...base, timeStyle: 'short' }),
  };
}

type Formats = ReturnType<typeof getFormats>;

/** The text of a date, in parts. A time comes after the date, as in .NET's default format. */
function toParts(date: DateParts, formats: Formats): Intl.DateTimeFormatPart[] {
  const moment = toDate(date);
  const dateParts = formats[date.specificity === 'time' ? 'day' : date.specificity].formatToParts(moment)
    .map((part) => (part.type === 'year' && formats.yearOffset ? { ...part, value: String(date.year + formats.yearOffset) } : part));
  if (date.specificity === 'year') {
    // Just the number, as in .NET, rather than "2015." in Hungarian or "2015年" in Japanese.
    return dateParts.filter((part) => part.type === 'year');
  }

  return date.specificity === 'time'
    ? [...dateParts, { type: 'literal', value: ' ' }, ...formats.time.formatToParts(moment)]
    : dateParts;
}

const join = (parts: Intl.DateTimeFormatPart[]) => parts.map((part) => part.value).join('');

function formatPart(date: DateParts, formats: Formats, options: FormatOptions) {
  const text = join(toParts(date, formats));
  if (!date.approximate) {
    return text;
  }

  const format = (date.specificity === 'day' || date.specificity === 'time' ? options.approximateDay : undefined)
    ?? options.approximate
    ?? `c. ${DATE_TOKEN}`;
  return format.replace(DATE_TOKEN, text);
}

/** Splits off a unit that belongs to the field before it, such as 年, 月 and 日 in Chinese and Japanese. */
function splitUnit(literal: string): [unit: string, rest: string] {
  const unit = /^\p{Lo}*/u.exec(literal)![0];
  return [unit, literal.slice(unit.length)];
}

/**
 * Writes a range with the parts that both dates share shown once, such as "March–August 2018" or "July 25–27, 2020",
 * in the same way as the .NET package. Returns `undefined` if it has to be written in full.
 */
function formatShortRange(from: DateParts, to: DateParts, formats: Formats): string | undefined {
  // "c. March–August 2018" wouldn't say which of the dates is approximate.
  if (from.approximate || to.approximate || from.specificity !== to.specificity) {
    return undefined;
  }

  const sharesMonth = from.year === to.year && from.month === to.month;
  const sharesDay = sharesMonth && from.day === to.day;
  switch (from.specificity) {
    case 'year': {
      return `${join(toParts(from, formats))}–${join(toParts(to, formats))}`;
    }
    case 'month':
    case 'day':
      if (from.year !== to.year) {
        return undefined;
      }
      break;
    case 'time':
      // The text doesn't show offsets, so times with different ones could seem to go backwards.
      if (!sharesDay || from.offset !== to.offset) {
        return undefined;
      }
      break;
  }

  const fromParts = toParts(from, formats);
  const toPartsList = toParts(to, formats);
  if (fromParts.length !== toPartsList.length || fromParts.some((part, i) => part.type !== toPartsList[i].type)) {
    return undefined;
  }

  // The fields, and the literal text around them. There's always one more literal than there are fields.
  const fields: number[] = [];
  const literals = [''];
  fromParts.forEach((part, i) => {
    if (part.type === 'literal') {
      literals[literals.length - 1] += part.value;
    } else {
      fields.push(i);
      literals.push('');
    }
  });

  const isShared = (field: number) => {
    // relatedYear is missing from TypeScript's types.
    switch (fromParts[fields[field]].type as string) {
      case 'year':
      case 'relatedYear':
      case 'era':
        return from.year === to.year;
      case 'month':
        return sharesMonth;
      case 'day':
        return sharesDay;
      default:
        return false;
    }
  };

  const indexes = fields.map((_, i) => i).filter((i) => !isShared(i));
  if (indexes.length === 0) {
    return undefined;
  }

  const first = indexes[0];
  const last = indexes[indexes.length - 1];

  // The text after the last part that differs, if the start needs it too.
  const after = literals[last + 1];
  const [unit, rest] = splitUnit(after);
  const ending = last === fields.length - 1
    // Hungarian has "július 25–27.", but "július 25. – augusztus 3."
    ? (first < last ? after : unit)
    // The day is an ordinal in languages such as German: "25.–27. Juli 2020".
    : (fromParts[fields[last]].type === 'day' && rest.startsWith('.') ? `${unit}.` : unit);

  const write = (parts: Intl.DateTimeFormatPart[], firstField: number, lastField: number, end: string) => {
    let text = firstField === 0 ? literals[0] : '';
    for (let i = firstField; i <= lastField; i++) {
      text += parts[fields[i]].value + (i === lastField ? end : literals[i + 1]);
    }

    return text;
  };

  // As in English: "25–27 July", but "25 July – 3 August".
  const hasSpace = /\s/u.test(write(fromParts, first, last, ending) + write(toPartsList, first, last, ending));
  const start = write(fromParts, 0, last, ending);
  const end = write(toPartsList, first, fields.length - 1, literals[fields.length]);
  return `${start}${hasSpace ? ' – ' : '–'}${end}`;
}

/**
 * Writes a date or range for people, showing only what's known, in the same way as the .NET package's `ToString()`:
 * "2015–2016", "March–August 2018", "August 2012", "25 July 2020", "c. May 1680 – 1681".
 *
 * Offsets aren't shown. A range shows the parts its dates share only once, unless either date is approximate.
 *
 * @param value A value from the Delivery API, or as it's stored.
 * @param locale The language, such as `en-GB`. Defaults to the browser's.
 * @throws {RangeError} The value isn't a valid ApproxiDate.
 */
export function formatApproxiDate(value: ApproxiDateInput, locale?: string, options: FormatOptions = {}): string {
  const [from, to] = parse(value);
  const formats = getFormats(locale);
  const fromText = formatPart(from, formats, options);
  if (!to) {
    return fromText;
  }

  const toText = formatPart(to, formats, options);
  return fromText === toText ? fromText : formatShortRange(from, to, formats) ?? `${fromText} – ${toText}`;
}

function parseToday(today: Date | string | undefined) {
  if (typeof today === 'string') {
    const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(today);
    if (!match) {
      throw new RangeError(`"${today}" isn't a date in the form YYYY-MM-DD.`);
    }

    const [year, month, day] = [Number(match[1]), Number(match[2]), Number(match[3])];
    if (year < 1 || month < 1 || month > 12 || day < 1 || day > daysInMonth(year, month)) {
      throw new RangeError(`"${today}" isn't a date that exists.`);
    }

    return { year, month, day };
  }

  const date = today ?? new Date();
  return { year: date.getFullYear(), month: date.getMonth() + 1, day: date.getDate() };
}

/** Whole years and months since a date, counted only as precisely as the date is known. */
function since(date: DateParts, today: { year: number; month: number; day: number }) {
  if (date.month === undefined) {
    // As people count: someone born in 2018 is 8 in 2026.
    return { years: today.year - date.year, months: null };
  }

  let months = (today.year - date.year) * 12 + today.month - date.month;
  if (date.day !== undefined && today.day < date.day) {
    months--;
  }

  return { years: Math.floor(months / 12), months };
}

/**
 * Works out an age, such as how old someone born on the date is, as a range of whole years and months. A date is only
 * counted as precisely as it's known: someone born in 2018 is 8 in 2026, all year. A range gives the ages of both ends,
 * and any between.
 *
 * @param value A value from the Delivery API, or as it's stored.
 * @returns The age, or `null` if the date starts after today.
 * @throws {RangeError} The value isn't a valid ApproxiDate, or `today` isn't a valid date.
 */
export function getAge(value: ApproxiDateInput, options: AgeOptions = {}): Age | null {
  const [from, to] = parse(value);
  const today = parseToday(options.today);
  const start = since(from, today);
  if ((start.months ?? start.years) < 0) {
    return null;
  }

  // The start isn't always the oldest: in 2026-02, March 2018 is 7 years ago, but 2018 is 8.
  const end = since(to ?? from, today);
  const hasMonths = start.months !== null && end.months !== null;
  return {
    minYears: Math.max(Math.min(start.years, end.years), 0),
    maxYears: Math.max(start.years, end.years),
    minMonths: hasMonths ? Math.max(Math.min(start.months!, end.months!), 0) : null,
    maxMonths: hasMonths ? Math.max(start.months!, end.months!) : null,
    approximate: from.approximate || Boolean(to?.approximate),
  };
}

/**
 * Writes an age for people: "8 years", "7–8 years", "about 8 years", or "18 months" for a young age if the month is
 * known. The numbers and units are in the given language. The word for "about" isn't, so set `approximate` for other
 * languages.
 *
 * @param value A value from the Delivery API, or as it's stored.
 * @param locale The language, such as `en-GB`. Defaults to the browser's.
 * @returns The age, or `null` if the date starts after today.
 * @throws {RangeError} The value isn't a valid ApproxiDate, or `today` isn't a valid date.
 */
export function formatAge(value: ApproxiDateInput, locale?: string, options: FormatAgeOptions = {}): string | null {
  const age = getAge(value, options);
  if (!age) {
    return null;
  }

  const inMonths = age.maxMonths !== null && age.maxMonths < 12 * (options.monthsUnder ?? 2);
  const [min, max] = inMonths ? [age.minMonths!, age.maxMonths!] : [age.minYears, age.maxYears];
  const format = new Intl.NumberFormat(locale, { style: 'unit', unit: inMonths ? 'month' : 'year', unitDisplay: 'long' });
  const text = min === max ? format.format(min) : format.formatRange(min, max);
  return age.approximate ? (options.approximate ?? `about ${DATE_TOKEN}`).replace(DATE_TOKEN, text) : text;
}
