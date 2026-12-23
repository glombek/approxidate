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

// Newer versions of ICU have a narrow space before AM and PM, and in other places.
const withSpaces = (text: string | null) => text?.replaceAll('\u202f', ' ');

test('formats as the .NET package does', () => {
  for (const { value, culture, expected } of formattingCases) {
    assert.equal(withSpaces(formatApproxiDate(value, culture)), expected, `${JSON.stringify(value)} in ${culture}`);
    assert.equal(withSpaces(formatApproxiDate(toApiValue(value), culture)), expected, `${JSON.stringify(value)} in ${culture}`);
  }
});

// ApproxiDateDataValueEditorTests.cs and the backoffice client check the same file.
test('accepts only the values .NET accepts', () => {
  const cases: { value: string[]; settings: object; valid: boolean }[] = JSON.parse(
    readFileSync(new URL('../../../tests/shared/validation-cases.json', import.meta.url), 'utf8'),
  );
  const checked = cases.filter(({ value, settings }) => value.length > 0 && Object.keys(settings).length === 0);
  assert.ok(checked.length > 40);
  for (const { value, valid } of checked) {
    const accepts = (input: Parameters<typeof formatApproxiDate>[0]) => {
      try {
        formatApproxiDate(input, 'en-GB');
        getAge(input, { today: '2026-12-23' });
        return true;
      } catch (error) {
        assert.ok(error instanceof RangeError, String(error));
        return false;
      }
    };
    assert.equal(accepts(value), valid, JSON.stringify(value));
    // The Delivery API's object can't hold three dates.
    if (value.length <= 2) {
      assert.equal(accepts(toApiValue(value)), valid, `${JSON.stringify(value)} from the Delivery API`);
    }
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
});

// Where Intl and .NET differ, this follows Intl, so these aren't in the shared cases.
const intlCases: [value: string[], locale: string, expected: string][] = [
  // .NET leaves the unit or full stop off a year on its own.
  [['2018~'], 'ja-JP', 'c. 2018年'],
  [['2018', '2019'], 'ja-JP', '2018年–2019年'],
  [['2018'], 'hu-HU', '2018.'],
  [['2018', '2019'], 'hu-HU', '2018–2019.'],
  // The language's own digits, where .NET always uses 0 to 9.
  [['2018-03'], 'ar-SA', 'مارس ٢٠١٨'],
  [['2018-03'], 'fa-IR', 'مارس ۲۰۱۸'],
  // The language's own calendar if it has the Gregorian months, with the era where Intl shows it.
  [['2018'], 'th-TH', 'พ.ศ. 2561'],
  [['2018', '2019'], 'th-TH', 'พ.ศ. 2561–2562'],
  [['2018-03', '2018-08'], 'th-TH', 'มีนาคม–สิงหาคม 2561'],
  [['2020-07-25'], 'ja-JP-u-ca-japanese', '令和2年7月25日'],
  // ICU's calendars other than the Gregorian one switch to the Julian calendar before 15 October 1582, which would change
  // the day, so earlier dates are always Gregorian.
  [['1000-03-01'], 'th-TH', '1 มีนาคม 1000'],
  // The calendar is chosen once, from the start, so a range doesn't change calendar part way.
  [['1582', '1583'], 'th-TH', '1582–1583'],
  [['1582-12-31', '1583-01-01'], 'th-TH', '31 ธันวาคม 1582 – 1 มกราคม 1583'],
  [['1583', '1584'], 'th-TH', 'พ.ศ. 2126–2127'],
];

test('follows Intl where .NET differs', () => {
  for (const [value, locale, expected] of intlCases) {
    assert.equal(formatApproxiDate(value, locale), expected, `${JSON.stringify(value)} in ${locale}`);
  }
});

test('uses the Gregorian months in languages whose calendar has others', () => {
  // March 2018 isn't any one month of the Hijri, Persian or Hebrew calendars.
  assert.equal(formatApproxiDate(['2018-03'], 'ar-SA'), formatApproxiDate(['2018-03'], 'ar-SA-u-ca-gregory'));
  assert.equal(formatApproxiDate(['2018-03'], 'fa-IR'), formatApproxiDate(['2018-03'], 'fa-IR-u-ca-gregory'));
  assert.equal(formatApproxiDate(['2018-03'], 'he-IL'), 'מרץ 2018');
});

test('the circa text can be changed', () => {
  assert.equal(formatApproxiDate(['2015~'], 'fr-FR', { approximate: 'vers {0}' }), 'vers 2015');
  const french = { approximate: 'vers {0}', approximateDay: 'vers le {0}' };
  assert.equal(formatApproxiDate(['1883-08-26~'], 'fr-FR', french), 'vers le 26 août 1883');
  assert.equal(formatApproxiDate(['1883-08~'], 'fr-FR', french), 'vers août 1883');
});

test('rejects values that aren\'t dates', () => {
  const values = [
    [], ['2015', '2016', '2017'], ['15'], ['2015-3'], ['March 2015'], ['2018-02-30'], ['2018-13'], ['2018-03-05T24:00'],
    ['0000'], ['2018-03-05T10:00+14:30'], ['2018-03-05T10:00:00.12345678'], ['2016', '2015'],
  ];
  for (const value of values) {
    assert.throws(() => formatApproxiDate(value, 'en-GB'), RangeError, JSON.stringify(value));
    assert.throws(() => getAge(value, { today: '2026-12-23' }), RangeError, JSON.stringify(value));
  }

  assert.throws(() => formatApproxiDate({ from: { value: '2018-02-30' } }, 'en-GB'), RangeError);
  assert.throws(() => formatApproxiDate({ from: { value: '2018' }, to: { value: '2017' } }, 'en-GB'), RangeError);
  for (const today of ['23/12/2026', '2026-02-31', '2026-13-01', '0000-01-01']) {
    assert.throws(() => getAge(['2015'], { today }), RangeError, today);
  }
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
  assert.equal(formatAge(['2018~', '2019'], 'fr-FR', { today, approximate: 'environ {0}' }), 'environ 6–8 ans');
  assert.equal(formatAge(['2025-12-01'], 'en-GB', { today, monthsUnder: 0 }), '1 year');
  assert.equal(formatAge(['2025-06'], 'en-GB', { today, monthsUnder: 1 }), '1 year');
  assert.equal(formatAge(['2025-06'], 'en-GB', { today, monthsUnder: 3 }), '17–18 months');
});

test('ages default to today', () => {
  const now = new Date();
  const year = String(now.getFullYear() - 8).padStart(4, '0');
  assert.equal(formatAge([year], 'en-GB'), now.getMonth() === 11 && now.getDate() === 31 ? '8 years' : '7–8 years');
  assert.equal(getAge([String(now.getFullYear() + 1)]), null);
});
