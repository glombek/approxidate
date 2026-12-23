/** What's in the fields for one date. Any of it can be unfinished, so it isn't always a real date. */
export interface DateFields {
  /** As typed, so it may not be a number. */
  year: string;
  /** 1 to 12 */
  month?: number;
  day?: number;
  /** HH:mm, with seconds and up to 7 decimal places if it has them. Empty if a time was added but not filled in. */
  time?: string;
  /** "Z" or ±HH:mm. A time without one has an unknown offset. */
  offset?: string;
  approximate: boolean;
}

/** A single date, or a range if there's an end. */
export interface ApproxiDateFields {
  from: DateFields;
  to?: DateFields;
}

const DATE = /^(\d{4})(?:-(\d\d)(?:-(\d\d)(?:T(\d\d:\d\d(?::\d\d(?:\.\d{1,7})?)?)(Z|[+-]\d\d:\d\d)?)?)?)?(~)?$/;

export const emptyDate = (): DateFields => ({ year: "", approximate: false });

export const isBlank = (date: DateFields) =>
  date.year.trim() === "" && date.month === undefined && date.day === undefined && date.time === undefined;

/** The year as a number, or undefined if it isn't one from 1 to 9999. */
export function readYear(year: string): number | undefined {
  const text = year.trim();
  return /^\d{1,4}$/.test(text) && Number(text) > 0 ? Number(text) : undefined;
}

export function daysInMonth(year: number, month: number) {
  // Date reads years below 100 as 19xx unless they're set separately.
  const date = new Date(0);
  date.setUTCFullYear(year, month, 0);
  return date.getUTCDate();
}

/** Reads one stored date. Returns undefined if the server wouldn't accept it as a date. */
export function parseDate(text: unknown): DateFields | undefined {
  const match = typeof text === "string" ? DATE.exec(text) : null;
  if (!match) {
    return undefined;
  }

  const [, year, month, day, time, offset, approximate] = match;
  const fields: DateFields = {
    year: String(Number(year)),
    month: month ? Number(month) : undefined,
    day: day ? Number(day) : undefined,
    time,
    offset: offset === "+00:00" ? "Z" : offset,
    approximate: approximate !== undefined,
  };
  return isRealDate(fields) ? fields : undefined;
}

/** Reads a stored value. Returns undefined if it can't be read, and empty fields if there's no value. */
export function parseValue(value: unknown): ApproxiDateFields | undefined {
  if (value === undefined || value === null || value === "" || (Array.isArray(value) && value.length === 0)) {
    return { from: emptyDate() };
  }

  if (!Array.isArray(value) || value.length > 2) {
    return undefined;
  }

  const [from, to] = value.map(parseDate);
  return !from || (value.length === 2 && !to) ? undefined : { from, to };
}

/** Whether the fields are complete, and make a date and time that exist. */
export function isRealDate(date: DateFields) {
  const year = readYear(date.year);
  if (
    year === undefined ||
    (date.month === undefined && date.day !== undefined) ||
    (date.day === undefined && date.time !== undefined) ||
    (date.time === undefined && date.offset !== undefined)
  ) {
    return false;
  }

  return (
    (date.month === undefined || (date.month >= 1 && date.month <= 12)) &&
    (date.day === undefined || (date.day >= 1 && date.day <= daysInMonth(year, date.month!))) &&
    (date.time === undefined || isRealTime(date.time)) &&
    (date.offset === undefined || isRealOffset(date.offset)) &&
    isWithinDotNetRange(date)
  );
}

export function isRealTime(time: string) {
  const match = /^(\d\d):(\d\d)(?::(\d\d)(?:\.\d{1,7})?)?$/.exec(time);
  return match !== null && Number(match[1]) < 24 && Number(match[2]) < 60 && Number(match[3] ?? 0) < 60;
}

function isRealOffset(offset: string) {
  // -00:00 is too unclear to accept: some standards use it for an unknown offset.
  return offset === "Z" || (offset !== "-00:00" && Number(offset.slice(4)) < 60 && Math.abs(offsetMinutes(offset)) <= 14 * 60);
}

function offsetMinutes(offset: string | undefined) {
  if (!offset || offset === "Z") {
    return 0;
  }

  const minutes = Number(offset.slice(1, 3)) * 60 + Number(offset.slice(4));
  return offset.startsWith("-") ? -minutes : minutes;
}

/** Writes one date in the stored form. Only for real dates. */
export function serialiseDate(date: DateFields) {
  const pad = (value: number, length: number) => String(value).padStart(length, "0");
  let text = pad(readYear(date.year)!, 4);
  text += date.month === undefined ? "" : `-${pad(date.month, 2)}`;
  text += date.day === undefined ? "" : `-${pad(date.day, 2)}`;
  // The server leaves out zero seconds too.
  text += date.time === undefined ? "" : `T${date.time.replace(/(\.\d*?)0+$/, "$1").replace(/\.$/, "").replace(/^(\d\d:\d\d):00$/, "$1")}`;
  text += date.offset ?? "";
  return date.approximate ? `${text}~` : text;
}

// .NET counts time in ticks of 100 nanoseconds. There are too many for a number to hold exactly.
const TICKS_PER_SECOND = 10_000_000n;
const TICKS_PER_DAY = 86_400n * TICKS_PER_SECOND;

function startOfDay(year: number, month: number, day: number) {
  const date = new Date(0);
  date.setUTCFullYear(year, month - 1, day);
  return BigInt(date.getTime() / 86_400_000) * TICKS_PER_DAY;
}

function timeTicks(time: string | undefined) {
  if (!time) {
    return 0n;
  }

  const [hours, minutes, seconds = "0"] = time.split(":");
  const [whole, fraction = ""] = seconds.split(".");
  return BigInt(Number(hours) * 3600 + Number(minutes) * 60 + Number(whole)) * TICKS_PER_SECOND + BigInt(fraction.padEnd(7, "0"));
}

const startTicks = (date: DateFields) => startOfDay(readYear(date.year)!, date.month ?? 1, date.day ?? 1) + timeTicks(date.time);

function endTicks(date: DateFields) {
  const year = readYear(date.year)!;
  return date.time !== undefined ? startTicks(date)
    : date.day !== undefined ? startTicks(date) + TICKS_PER_DAY - 1n
    // Month 13 is January of the next year.
    : (date.month !== undefined ? startOfDay(year, date.month + 1, 1) : startOfDay(year + 1, 1, 1)) - 1n;
}

const utcTicks = (date: DateFields) => startTicks(date) - BigInt(offsetMinutes(date.offset) * 60) * TICKS_PER_SECOND;

/** An offset can push a time on the first or last day outside the years 1 to 9999, which .NET can't store. */
export function isWithinDotNetRange(date: DateFields) {
  return date.offset === undefined || (utcTicks(date) >= startOfDay(1, 1, 1) && utcTicks(date) < startOfDay(10_000, 1, 1));
}

/** Whether one date is over before the other starts. Must match PartialDate.EndsBefore. */
export const endsBefore = (date: DateFields, other: DateFields) =>
  date.offset !== undefined && other.offset !== undefined ? utcTicks(date) < utcTicks(other) : endTicks(date) < startTicks(other);
