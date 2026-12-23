import assert from "node:assert/strict";
import { test } from "node:test";
import { parseDate, parseValue, readYear, serialiseDate } from "../src/property-editor/date-fields.ts";

test("a stored date is the same after reading and writing it", () => {
  for (const text of [
    "2015", "2015~", "0079", "2018-03", "2020-07-25~", "2020-07-25T14:30", "2020-07-25T14:30Z", "1912-04-15T02:20-03:27",
    "2020-07-25T14:30:05", "2020-07-25T14:30:00.5", "2020-07-25T14:30:05.1234567+01:00~",
  ]) {
    assert.equal(serialiseDate(parseDate(text)!), text);
  }
});

test("writes times the way the server does", () => {
  const write = (time: string) => serialiseDate({ year: "2020", month: 7, day: 25, time, approximate: false });
  assert.equal(write("14:30:00"), "2020-07-25T14:30");
  assert.equal(write("14:30:00.000"), "2020-07-25T14:30");
  assert.equal(write("14:30:10"), "2020-07-25T14:30:10");
  assert.equal(write("14:30:10.120"), "2020-07-25T14:30:10.12");
  assert.equal(serialiseDate(parseDate("2020-07-25T14:30+00:00")!), "2020-07-25T14:30Z");
});

test("missing parts stay missing", () => {
  assert.deepEqual(parseDate("2020-07-25T14:30"), { year: "2020", month: 7, day: 25, time: "14:30", offset: undefined, approximate: false });
  assert.deepEqual(parseDate("0079"), { year: "79", month: undefined, day: undefined, time: undefined, offset: undefined, approximate: false });
});

test("a year is read as typed", () => {
  assert.equal(readYear("79"), 79);
  assert.equal(readYear("0079"), 79);
  assert.equal(readYear(" 2018 "), 2018);
  for (const text of ["", "0", "0000", "-5", "2018.5", "1e3", "x"]) {
    assert.equal(readYear(text), undefined);
  }
  assert.equal(serialiseDate({ year: "79", approximate: false }), "0079");
});

test("tells no value apart from one that can't be read", () => {
  for (const value of [undefined, null, "", []]) {
    assert.deepEqual(parseValue(value), { from: { year: "", approximate: false } });
  }
  for (const value of ["2018", {}, 2018, ["nonsense"], [2018], ["2018", null], ["2018", "2019", "2020"]]) {
    assert.equal(parseValue(value), undefined);
  }
});
