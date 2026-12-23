import assert from 'node:assert/strict';
import { test } from 'node:test';
// The built package, found by its name through package.json's exports, as another project would. `npm run typecheck`
// checks this file against the package's built types.
import { type Age, type ApproxiDateValue, formatAge, formatApproxiDate, getAge } from '@glombek/approxidate';
import * as source from '../approxidate.ts';

test('the built package works, and is the same as the source', () => {
  const value: ApproxiDateValue = { from: { value: '1680-05', approximate: true }, to: { value: '1681' } };
  assert.equal(formatApproxiDate(value, 'en-GB'), 'c. May 1680 – 1681');
  assert.equal(formatApproxiDate(['2018-03', '2018-08'], 'en-US'), source.formatApproxiDate(['2018-03', '2018-08'], 'en-US'));

  const age: Age | null = getAge(['2018'], { today: '2026-12-23' });
  assert.deepEqual(age, source.getAge(['2018'], { today: '2026-12-23' }));
  assert.equal(formatAge(['2018~', '2019'], 'en-GB', { today: '2026-12-23' }), 'about 6–8 years');
  assert.throws(() => formatApproxiDate(['2018-02-30'], 'en-GB'), RangeError);
});
