import assert from "node:assert/strict";
import { test } from "node:test";
import { parseDate } from "../src/property-editor/date-fields.ts";
import { formatDate, getFieldOrder, getMonthNames, toTimeInput } from "../src/property-editor/date-format.ts";

const format = (text: string, language = "en-GB") => formatDate(parseDate(text)!, language);

test("fields follow the language", () => {
  assert.deepEqual(getFieldOrder("en-GB"), ["day", "month", "year"]);
  assert.deepEqual(getFieldOrder("en-US"), ["month", "day", "year"]);
  assert.deepEqual(getFieldOrder("ja-JP"), ["year", "month", "day"]);
  assert.equal(getMonthNames("fr-FR")[7], "août");
  // Persian and Thai have other calendars, but dates are always Gregorian here.
  assert.equal(getFieldOrder("fa-IR").length, 3);
  assert.equal(format("2018", "th-TH").includes("2561"), false);
});

test("shows only what's known", () => {
  assert.equal(format("2018"), "2018");
  assert.equal(format("0079"), "79");
  assert.equal(format("2018-03"), "March 2018");
  assert.equal(format("0079-08-24"), "24 August 79");
  assert.equal(format("2020-07-25", "en-US"), "July 25, 2020");
  assert.equal(format("2020-07-25T14:30"), "25 July 2020 14:30");
  assert.equal(format("2020-07-25T14:30:05Z"), "25 July 2020 14:30:05 (UTC)");
  assert.equal(format("2020-07-25T14:30+05:45"), "25 July 2020 14:30 (UTC+05:45)");
});

test("time inputs get as much of the time as they can show", () => {
  assert.equal(toTimeInput("14:30"), "14:30");
  assert.equal(toTimeInput("14:30:05.1234567"), "14:30:05.123");
});
