import type { ApproxiDateSettings } from "../settings.js";
import {
  type ApproxiDateFields,
  type DateFields,
  daysInMonth,
  endsBefore,
  isBlank,
  isRealTime,
  isWithinDotNetRange,
  parseValue,
  readYear,
  serialiseDate,
} from "./date-fields.ts";

export type DateField = "year" | "month" | "day" | "time" | "offset" | "approximate";

/** What's wrong. Each kind has a message with the same name in the localization files. */
export type ProblemKind = keyof typeof PROBLEMS;

/** The field to correct, and whether what's been entered can still be stored. */
const PROBLEMS = {
  yearMissing: { field: "year", canStore: false },
  yearInvalid: { field: "year", canStore: false },
  monthMissing: { field: "month", canStore: false },
  dayMissing: { field: "day", canStore: false },
  dayLeftOver: { field: "day", canStore: false },
  timeMissing: { field: "time", canStore: false },
  dayInvalid: { field: "day", canStore: false },
  outOfRange: { field: "offset", canStore: false },

  // Real dates that aren't allowed. The server keeps these in a draft.
  monthRequired: { field: "month", canStore: true },
  dayRequired: { field: "day", canStore: true },
  yearOnly: { field: "month", canStore: true },
  monthOnly: { field: "day", canStore: true },
  timeNotAllowed: { field: "time", canStore: true },
  offsetRequired: { field: "offset", canStore: true },
  offsetNotAllowed: { field: "offset", canStore: true },
  approximateNotAllowed: { field: "approximate", canStore: true },
  rangeNotAllowed: { field: "year", canStore: true },
  endsBeforeStart: { field: "year", canStore: true },
} as const satisfies Record<string, { field: DateField; canStore: boolean }>;

export interface Problem {
  kind: ProblemKind;
  /** The date it's about, or undefined if it's about the range. */
  end?: "from" | "to";
  field: DateField;
  /** False if the date is unfinished or doesn't exist, as the stored format can't hold it. */
  canStore: boolean;
}

const isEmpty = (fields: ApproxiDateFields) => isBlank(fields.from) && (!fields.to || isBlank(fields.to));

/** Finds the first thing to correct. The server makes the same checks, and has the final say. */
export function findProblem(fields: ApproxiDateFields, settings: ApproxiDateSettings): Problem | undefined {
  if (isEmpty(fields)) {
    return undefined;
  }

  // Unfinished dates come first, as they decide whether anything can be stored.
  const ends = (["from", "to"] as const).filter((end) => fields[end]);
  for (const find of [findUnfinished, findDisallowed]) {
    for (const end of ends) {
      const kind = find(fields[end]!, settings);
      if (kind) {
        return { kind, end, ...PROBLEMS[kind] };
      }
    }
  }

  const kind = !fields.to ? undefined
    : !settings.allowRanges ? "rangeNotAllowed"
    : endsBefore(fields.to, fields.from) ? "endsBeforeStart"
    : undefined;
  return kind && { kind, ...PROBLEMS[kind] };
}

function findUnfinished(date: DateFields, settings: ApproxiDateSettings): ProblemKind | undefined {
  const year = readYear(date.year);
  if (year === undefined) {
    return date.year.trim() === "" ? "yearMissing" : "yearInvalid";
  }

  if (date.month === undefined && (date.day !== undefined || date.time !== undefined)) {
    // Someone correcting a full date where only a year is allowed may clear the month first.
    return settings.mostSpecific === "Year" ? "dayLeftOver" : "monthMissing";
  }

  if (date.day === undefined && date.time !== undefined) {
    return "dayMissing";
  }

  if (date.day !== undefined && date.day > daysInMonth(year, date.month!)) {
    return "dayInvalid";
  }

  if (date.time !== undefined && !isRealTime(date.time)) {
    return "timeMissing";
  }

  return isWithinDotNetRange(date) ? undefined : "outOfRange";
}

/** Must match FindDisallowed in ApproxiDateValidator.cs. */
function findDisallowed(date: DateFields, settings: ApproxiDateSettings): ProblemKind | undefined {
  if (settings.leastSpecific !== "Year" && date.month === undefined) {
    return "monthRequired";
  }

  if (settings.leastSpecific === "Day" && date.day === undefined) {
    return "dayRequired";
  }

  if (settings.mostSpecific === "Year" && date.month !== undefined) {
    return "yearOnly";
  }

  if (settings.mostSpecific === "Month" && date.day !== undefined) {
    return "monthOnly";
  }

  if (date.time !== undefined) {
    if (settings.mostSpecific !== "Time") {
      return "timeNotAllowed";
    }

    if (settings.utcOffset === "Required" && date.offset === undefined) {
      return "offsetRequired";
    }

    if (settings.utcOffset === "Never" && date.offset !== undefined) {
      return "offsetNotAllowed";
    }
  }

  return date.approximate && !settings.allowApproximate ? "approximateNotAllowed" : undefined;
}

/** An unfinished date, as the server's UnfinishedDate.cs recognises it. */
export interface UnfinishedValue {
  unfinished: ApproxiDateFields;
}

/**
 * Gets the property's value, or undefined if nothing has been entered.
 *
 * If any date is unfinished or doesn't exist, this is everything that's been entered, marked as unfinished. The server
 * won't publish that, and leaves it out of a saved draft. It never becomes a less precise date.
 */
export function toValue(fields: ApproxiDateFields, problem: Problem | undefined): string[] | UnfinishedValue | undefined {
  if (isEmpty(fields)) {
    return undefined;
  }

  if (problem?.canStore === false) {
    return { unfinished: fields };
  }

  return fields.to ? [serialiseDate(fields.from), serialiseDate(fields.to)] : [serialiseDate(fields.from)];
}

export const isUnfinished = (value: unknown): value is UnfinishedValue =>
  (value as Partial<UnfinishedValue> | null | undefined)?.unfinished?.from !== undefined;

/** Reads a property's value. Returns undefined if it can't be read, and empty fields if there's no value. */
export function readValue(value: unknown): ApproxiDateFields | undefined {
  return isUnfinished(value) ? value.unfinished : parseValue(value);
}
