import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { type ApproxiDatePart, type ApproxiDateValue, formatAge, formatApproxiDate, getAge } from '../approxidate.ts';

// The .NET tests check the same cases, so the two give the same text.
const readCases = <T>(file: string): T[] =>
  JSON.parse(readFileSync(new URL(`../../../tests/shared/${file}`, import.meta.url), 'utf8'));

const formattingCases = readCases<{ value: string[]; culture: string; expected: string }>('formatting-cases.json');
const ageCases = readCases<{ value: string[]; today: string; age: [number, number, number | null, number | null, boolean] | null; text: string | null }>('age-cases.json');

/** The value as the Delivery API returns it, without the parts the formatter doesn't use. */
function toApiValue(value: string[]): ApproxiDateValue {
  const toPart = (date: string): ApproxiDatePart => ({ value: date.replace('~', ''), approximate: date.endsWith('~') });
  return { from: toPart(value[0]), to: value[1] === undefined ? null : toPart(value[1]) };
}

test('formats as the .NET package does', () => {
  for (const { value, culture, expected } of formattingCases) {
    assert.equal(formatApproxiDate(value, culture), expected, JSON.stringify(value));
    assert.equal(formatApproxiDate(toApiValue(value), culture), expected, JSON.stringify(value));
  }
});

test('reads a value from the Delivery API', () => {
  const value = {
    from: { value: '1680-05', specificity: 'month', approximate: true, formatted: 'c. May 1680' },
    to: { value: '1681', specificity: 'year', approximate: false, formatted: '1681' },
    start: '1680-05-01',
    end: '1681-12-31',
    formatted: 'c. May 1680 – 1681',
  } as const;
  assert.equal(formatApproxiDate(value, 'en-GB'), 'c. May 1680 – 1681');
  assert.equal(formatApproxiDate({ from: { value: '2015' } }, 'en-GB'), '2015');
});

test('follows the language', () => {
  assert.equal(formatApproxiDate(['2018-03', '2018-08'], 'de-DE'), 'März–August 2018');
  assert.equal(formatApproxiDate(['2020-07-25', '2020-07-27'], 'de-DE'), '25.–27. Juli 2020');
  assert.equal(formatApproxiDate(['2020-07-25', '2020-07-27'], 'hu-HU'), '2020. július 25–27.');
  assert.equal(formatApproxiDate(['2020-07-25', '2020-08-03'], 'hu-HU'), '2020. július 25. – augusztus 3.');
  assert.equal(formatApproxiDate(['2020-07-25', '2020-07-27'], 'ja-JP'), '2020年7月25日–27日');
  assert.equal(formatApproxiDate(['2018-03-05'], 'pl-PL'), '5 marca 2018');
  assert.equal(formatApproxiDate(['2018-03'], 'pl-PL'), 'marzec 2018');
  assert.equal(formatApproxiDate(['2018~'], 'ja-JP'), 'c. 2018');
  assert.equal(formatApproxiDate(['2018', '2019'], 'hu-HU'), '2018–2019');
  // Newer versions of ICU have a narrow space before PM.
  const time = formatApproxiDate(['2020-07-25T14:30', '2020-07-25T16:00'], 'en-US').replaceAll('\u202f', ' ');
  assert.equal(time, 'July 25, 2020 2:30 PM – 4:00 PM');
});

test('uses the Gregorian calendar, apart from in Thai, as .NET does', () => {
  assert.equal(formatApproxiDate(['2018-03'], 'ar-SA'), formatApproxiDate(['2018-03'], 'ar-EG'));
  assert.equal(formatApproxiDate(['2018-03'], 'ar-SA'), 'مارس 2018');
  assert.equal(formatApproxiDate(['0079'], 'th-TH'), '622');
  assert.equal(formatApproxiDate(['0500'], 'th-TH'), '1043');
  assert.equal(formatApproxiDate(['2018', '2019'], 'th-TH'), '2561–2562');
  // ICU's other calendars switch to the Julian calendar before 1582.
  assert.equal(formatApproxiDate(['1000-03-01'], 'th-TH'), '1 มีนาคม 1543');
});

test('the circa text can be changed', () => {
  assert.equal(formatApproxiDate(['2015~'], 'fr-FR', { approximate: 'vers {0}' }), 'vers 2015');
  const french = { approximate: 'vers {0}', approximateDay: 'vers le {0}' };
  assert.equal(formatApproxiDate(['1883-08-26~'], 'fr-FR', french), 'vers le 26 août 1883');
  assert.equal(formatApproxiDate(['1883-08~'], 'fr-FR', french), 'vers août 1883');
});

test('rejects values that aren\'t dates', () => {
  for (const value of [[], ['2015', '2016', '2017'], ['15'], ['2015-3'], ['March 2015']]) {
    assert.throws(() => formatApproxiDate(value, 'en-GB'), RangeError, JSON.stringify(value));
  }

  assert.throws(() => getAge(['2015'], { today: '23/12/2026' }), RangeError);
});

test('works out ages as the .NET package does', () => {
  for (const { value, today, age, text } of ageCases) {
    const expected = age && { minYears: age[0], maxYears: age[1], minMonths: age[2], maxMonths: age[3], approximate: age[4] };
    assert.deepEqual(getAge(value, { today }), expected, `${JSON.stringify(value)} on ${today}`);
    assert.equal(formatAge(toApiValue(value), 'en-GB', { today }), text, `${JSON.stringify(value)} on ${today}`);
  }
});

test('ages can be in other languages, and always in years', () => {
  const today = '2026-12-23';
  assert.equal(formatAge(['2018~', '2019'], 'fr-FR', { today, approximate: 'environ {0}' }), 'environ 7–8 ans');
  assert.equal(formatAge(['2025-06'], 'en-GB', { today, monthsUnder: 0 }), '1 year');
  assert.equal(formatAge(['2025-06'], 'en-GB', { today, monthsUnder: 1 }), '1 year');
  assert.equal(formatAge(['2025-06'], 'en-GB', { today, monthsUnder: 3 }), '18 months');
});

test('ages default to today', () => {
  const now = new Date();
  assert.equal(formatAge([String(now.getFullYear() - 8).padStart(4, '0')], 'en-GB'), '8 years');
  assert.equal(getAge([String(now.getFullYear() + 1)]), null);
});
