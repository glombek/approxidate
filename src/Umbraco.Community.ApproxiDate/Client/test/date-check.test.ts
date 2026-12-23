import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";
import { findProblem, readValue, toValue } from "../src/property-editor/date-check.ts";
import { type DateFields, parseValue } from "../src/property-editor/date-fields.ts";
import type { ApproxiDateSettings } from "../src/settings.ts";

const everything: ApproxiDateSettings = { mostSpecific: "Time", leastSpecific: "Year", allowRanges: true, allowApproximate: true, utcOffset: "Optional" };

const fields = (date: Partial<DateFields>): DateFields => ({ year: "", approximate: false, ...date });

const check = (from: Partial<DateFields>, to?: Partial<DateFields>, settings: Partial<ApproxiDateSettings> = {}) => {
  const all = { from: fields(from), to: to && fields(to) };
  const problem = findProblem(all, { ...everything, ...settings });
  return { kind: problem?.kind, end: problem?.end, value: toValue(all, problem) };
};

// ApproxiDateValidatorCasesTests.cs checks the server against the same file.
test("agrees with the server", () => {
  const cases: { value: string[]; settings: Partial<ApproxiDateSettings>; valid: boolean }[] = JSON.parse(
    readFileSync(new URL("../../../../tests/shared/validation-cases.json", import.meta.url), "utf8"),
  );
  assert.ok(cases.length > 50);
  for (const { value, settings, valid } of cases) {
    const parsed = parseValue(value);
    const isValid = parsed !== undefined && findProblem(parsed, { ...everything, ...settings }) === undefined;
    assert.equal(isValid, valid, JSON.stringify({ value, settings }));
  }
});

test("nothing entered is not a problem", () => {
  assert.deepEqual(check({}), { kind: undefined, end: undefined, value: undefined });
  assert.deepEqual(check({}, {}), { kind: undefined, end: undefined, value: undefined });
  assert.equal(check({ approximate: true }).value, undefined);
});

test("unfinished and impossible dates say what to correct, and are never stored as a date", () => {
  const assertUnfinished = (from: Partial<DateFields>, to: Partial<DateFields> | undefined, kind: string, end: string) => {
    const unfinished = { from: fields(from), to: to && fields(to) };
    assert.deepEqual(check(from, to), { kind, end, value: { unfinished } });
    // The editor can be closed and opened again before it's finished.
    assert.deepEqual(readValue(JSON.parse(JSON.stringify({ unfinished }))), JSON.parse(JSON.stringify(unfinished)));
  };

  const cases: [Partial<DateFields>, string][] = [
    [{ month: 3 }, "yearMissing"],
    [{ day: 5 }, "yearMissing"],
    [{ year: "0" }, "yearInvalid"],
    [{ year: "20x8" }, "yearInvalid"],
    [{ year: "2018", day: 5 }, "monthMissing"],
    [{ year: "2018", month: 3, time: "10:00" }, "dayMissing"],
    [{ year: "2018", month: 3, day: 5, time: "" }, "timeMissing"],
    [{ year: "2018", month: 2, day: 31 }, "dayInvalid"],
    [{ year: "9999", month: 12, day: 31, time: "23:59", offset: "-01:00" }, "outOfRange"],
  ];
  for (const [date, kind] of cases) {
    assertUnfinished(date, undefined, kind, "from");
    // The other date isn't stored on its own, as that would turn a range into a single date.
    assertUnfinished({ year: "2000" }, date, kind, "to");
  }

  assertUnfinished({}, { year: "2018" }, "yearMissing", "from");
  assertUnfinished({ year: "2018" }, {}, "yearMissing", "to");
});

test("real dates that aren't allowed keep their value", () => {
  assert.deepEqual(check({ year: "2018", month: 3 }, undefined, { mostSpecific: "Year" }), { kind: "yearOnly", end: "from", value: ["2018-03"] });
  assert.deepEqual(check({ year: "2018" }, { year: "2015" }), { kind: "endsBeforeStart", end: undefined, value: ["2018", "2015"] });
  assert.deepEqual(check({ year: "2018" }, { year: "2019" }, { allowRanges: false }), { kind: "rangeNotAllowed", end: undefined, value: ["2018", "2019"] });
});

test("an unfinished date is reported before one that isn't allowed", () =>
  assert.equal(check({ year: "2018", month: 3 }, { month: 1 }, { mostSpecific: "Year" }).kind, "yearMissing"));

test("clearing the month first where only a year is allowed asks for the day to go too", () =>
  assert.equal(check({ year: "2018", day: 5 }, undefined, { mostSpecific: "Year" }).kind, "dayLeftOver"));
