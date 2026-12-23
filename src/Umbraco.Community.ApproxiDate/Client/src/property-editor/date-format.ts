import { type DateFields, readYear } from "./date-fields.ts";

export type DatePart = "day" | "month" | "year";

const GREGORIAN = { calendar: "gregory", timeZone: "UTC" } as const;

/** The order a language writes a date in, e.g. month, day, year for US English. */
export function getFieldOrder(language: string): DatePart[] {
  return new Intl.DateTimeFormat(language, { ...GREGORIAN, day: "numeric", month: "numeric", year: "numeric" })
    .formatToParts(0)
    .map((part) => part.type)
    .filter((type): type is DatePart => type === "day" || type === "month" || type === "year");
}

export function getMonthNames(language: string) {
  const format = new Intl.DateTimeFormat(language, { ...GREGORIAN, month: "long" });
  return Array.from({ length: 12 }, (_, month) => format.format(Date.UTC(2000, month, 1)));
}

/** Offsets in use around the world today. */
export const OFFSETS = [
  "-12:00", "-11:00", "-10:00", "-09:30", "-09:00", "-08:00", "-07:00", "-06:00", "-05:00", "-04:00", "-03:30", "-03:00",
  "-02:30", "-02:00", "-01:00", "Z", "+01:00", "+02:00", "+03:00", "+03:30", "+04:00", "+04:30", "+05:00", "+05:30",
  "+05:45", "+06:00", "+06:30", "+07:00", "+08:00", "+08:45", "+09:00", "+09:30", "+10:00", "+10:30", "+11:00", "+12:00",
  "+12:45", "+13:00", "+13:45", "+14:00",
];

export const formatOffset = (offset: string) => (offset === "Z" ? "UTC" : `UTC${offset}`);

/** A browser's time input holds 3 decimal places at most, and shows nothing if there are more. */
export const toTimeInput = (time: string) => time.replace(/(\.\d{3})\d+$/, "$1");

/** Writes a date for people, showing only what's known. Only for real dates. */
export function formatDate(date: DateFields, language: string) {
  const [hours, minutes, seconds] = (date.time ?? "0:0").split(":").map(Number);
  const moment = new Date(0);
  // Set separately, as Date reads years below 100 as 19xx.
  moment.setUTCFullYear(readYear(date.year)!, (date.month ?? 1) - 1, date.day ?? 1);
  moment.setUTCHours(hours, minutes, Math.floor(seconds ?? 0), Math.floor(((seconds ?? 0) % 1) * 1000));

  const text = new Intl.DateTimeFormat(language, {
    ...GREGORIAN,
    year: "numeric",
    month: date.month === undefined ? undefined : "long",
    day: date.day === undefined ? undefined : "numeric",
  }).format(moment);
  if (date.time === undefined) {
    return text;
  }

  const time = new Intl.DateTimeFormat(language, {
    ...GREGORIAN,
    hour: "numeric",
    minute: "2-digit",
    second: seconds ? "2-digit" : undefined,
  }).format(moment);
  return `${text} ${time}${date.offset ? ` (${formatOffset(date.offset)})` : ""}`;
}
