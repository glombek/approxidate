# ApproxiDate

An Umbraco property editor for approximate dates: partial dates (`2015`, `March 2018`), date ranges (`March–August 2018`) and circa dates (`c. 2015`).

> **Status:** early development. Nothing has been released yet; see the [issues](https://github.com/glombek/approxidate/issues) for progress.

## Entering dates

Editors fill in only the parts of a date they know: a year, a month and year, or a full date with an optional time and UTC offset. The calendar button opens the browser's own calendar, for picking a full date. The fields are always in the order year, month, day, time, and the Data Type settings decide which of them appear.

A date that's unfinished, such as a day with no month, or that doesn't exist, such as 31 February, can't be published. **It isn't kept in a saved draft either**, and nor is the other end of its range. A message tells the editor what to correct.

## Requirements

| Umbraco | .NET |
|---|---|
| 17 LTS | 10 |
| 19 | 11 |

## Data Type settings

| Setting | Options | Default |
|---|---|---|
| Most specific allowed | Year, Month, Day or Time | Time |
| Least specific allowed | Year, Month or Day. Can't be more specific than the setting above. | Year |
| Allow ranges | On or off | On |
| Allow approximate dates | On or off, for both ends of a range | On |
| UTC offset | Optional, required or never. Only used if times are allowed. | Optional |

For example:

| Field | Most specific | Least specific | Ranges | Approximate |
|---|---|---|---|---|
| Historical event | Time | Year | On | On |
| Date of birth, exact | Day | Day | Off | Off |
| Date of birth, may be partial | Day | Year | Off | On |

The settings are checked when content is saved or published. Changing them doesn't alter or hide values already stored, but a value that's no longer allowed has to be corrected before its page can be published again.

In C#, read them with `propertyType.DataType.ConfigurationAs<ApproxiDateConfiguration>()`.

## Showing dates in templates

`@Model.EventDate` shows the date in the page's language. For other formats, use `@Model.EventDate.ToString("MMM yyyy")` with any .NET date format. Parts that aren't known are left out.

| Value | British English | US English |
| --- | --- | --- |
| About 2015 | c. 2015 | c. 2015 |
| 2015 to 2018 | 2015–2018 | 2015–2018 |
| March to August 2018 | March–August 2018 | March–August 2018 |
| 25 to 27 July 2020 | 25–27 July 2020 | July 25–27, 2020 |
| About May 1680 to 1681 | c. May 1680 – 1681 | c. May 1680 – 1681 |

A range shows the parts its dates share only once, unless either date is approximate or you ask for a format.

### Ages

`GetAge` works out how old something is, such as an animal born on the date, as a range of whole years and months that covers every age it could be. On 23 December 2026, something born in 2018 is 7 or 8, as it's still 7 if it was born after 23 December. A range covers everything born from its first day to its last. The age shows as text in the page's language:

```cshtml
<dd>@(Model.DateOfBirth?.GetAge(DateOnly.FromDateTime(DateTime.Today)))</dd>
```

| Stored value | Shows, on 23 December 2026 | `MinYears`–`MaxYears` | `MinMonths`–`MaxMonths` | `IsApproximate` |
|---|---|---|---|---|
| `["2018"]` | 7–8 years | 7–8 | 95–107 | `false` |
| `["2018~"]` | about 7–8 years | 7–8 | 95–107 | `true` |
| `["2018-03","2018-08"]` | 8 years | 8–8 | 99–105 | `false` |
| `["2018-12-24"]` | 7 years | 7–7 | 95–95 | `false` |
| `["2025-06"]` | 17–18 months | 1–1 | 17–18 | `false` |
| `["2025-12-01"]` | 12 months | 1–1 | 12–12 | `false` |
| `["2027"]` | Nothing, as `GetAge` returns `null` | | | |

Ages under 2 years are in months. "about" is only added for an approximate date. To change either, pass options:

```cshtml
@(Model.DateOfBirth?.GetAge(DateOnly.FromDateTime(DateTime.Today))?.ToString(null, new AgeFormatOptions { MonthsUnder = 0, ApproximateFormat = "roughly {0}" }))
```

The words come from the package's [translations](#translations), so they can be in the page's language. Without a translation they're in English.

## Delivery API

"c. May 1680 – 1681" is returned as:

```json
{
  "from": { "value": "1680-05", "specificity": "month", "approximate": true, "formatted": "c. May 1680" },
  "to": { "value": "1681", "specificity": "year", "approximate": false, "formatted": "1681" },
  "start": "1680-05-01",
  "end": "1681-12-31",
  "formatted": "c. May 1680 – 1681"
}
```

- `to` is `null` for a single date.
- `specificity` is `year`, `month`, `day` or `time`.
- `start` and `end` are the first and last days covered, for sorting or placing on a timeline. Approximate dates aren't widened.
- `formatted` is in the requested language.

## Headless front ends

[`src/approxidate-js`](src/approxidate-js) is a small npm package, `@glombek/approxidate`, that formats a value from the Delivery API with the browser's own date formats (`Intl`) and works out ages. It has no dependencies. It isn't published to npm: install it from a clone of this repository. The built files are in the repository, so nothing needs building first:

```sh
npm install ../approxidate/src/approxidate-js
```

That adds `"@glombek/approxidate": "file:../approxidate/src/approxidate-js"` to your `package.json`. Or make a file to install with `npm pack` in that folder, or copy [`approxidate.ts`](src/approxidate-js/approxidate.ts) into your project.

```ts
import { formatAge, formatApproxiDate } from '@glombek/approxidate';

formatApproxiDate(content.properties.eventDate, 'en-US'); // "July 25–27, 2020"
formatApproxiDate(['1680-05~', '1681'], 'en-GB');           // "c. May 1680 – 1681", from a stored value
formatAge(animal.properties.dateOfBirth, 'en-GB');          // "7–8 years"
```

| Value | `formatApproxiDate(value, 'en-GB')` | `formatApproxiDate(value, 'en-US')` | `formatAge(value, 'en-GB')` on 23 December 2026 |
|---|---|---|---|
| `["2015","2016"]` | 2015–2016 | 2015–2016 | 9–11 years |
| `["2018-03","2018-08"]` | March–August 2018 | March–August 2018 | 8 years |
| `["2012-08"]` | August 2012 | August 2012 | 14 years |
| `["2020-07-25"]` | 25 July 2020 | July 25, 2020 | 6 years |
| `["2020-07-25T14:30","2020-07-25T16:00"]` | 25 July 2020 14:30–16:00 | July 25, 2020 2:30 PM – 4:00 PM | 6 years |
| `["2018~","2019"]` | c. 2018 – 2019 | c. 2018 – 2019 | about 6–8 years |
| `["2025-06"]` | June 2025 | June 2025 | 17–18 months |

- The value can be the Delivery API's object or the stored array. Only `from.value`, `from.approximate` and the same for `to` are read.
- `formatApproxiDate(value, locale, { approximate: 'vers {0}', approximateDay: 'vers le {0}' })` changes the circa text, which is "c. {0}" by default.
- `formatAge(value, locale, { today, approximate: 'environ {0}', monthsUnder: 2 })`: the numbers and units are in the language, but "about" has to be set for languages other than English. Ages under `monthsUnder` years are in months. `getAge` gives the numbers instead, as the .NET `GetAge` does.
- `today` defaults to today in the time zone of the browser or server running the code, so an age can change at a different moment for each visitor. Pass `today: '2026-12-23'` to use the same day everywhere.
- A value that ApproxiDate wouldn't store, such as `["2018-02-30"]`, throws a `RangeError`.

The text follows the browser's standards, so in some languages it differs from the .NET package's. Ranges are shortened the same way in both, and the two are checked against the cases in [`tests/shared`](tests/shared) where they agree.

- The language's own digits, such as "مارس ٢٠١٨" in Arabic.
- The language's own calendar, with its era where `Intl` shows one, such as "พ.ศ. 2561" in Thai. Only calendars with the same months as the Gregorian one are used, so Arabic, Persian and Hebrew dates are Gregorian. Dates before 1583 are always Gregorian, as the browser's other calendars switch to the Julian calendar before then.
- A year on its own keeps the language's ending, such as "2018年" in Japanese and "2018." in Hungarian.

## Translations

Only English is included, but you can add other languages with an [Umbraco language file](https://docs.umbraco.com/umbraco-cms/extend-your-project/server-side-extensions/language-files/net-localization) in your site. There are two kinds of text:

- **Approximate dates**, shown as "c. 2015" in templates and the Delivery API. `%0%` is the date, and can go anywhere in the text. If your language words it differently when there's a day, add `circaDay` as well as `circa`.
- **Ages**, shown as "7–8 years" in templates. `ageYear` is for exactly one year and `ageYears` for any other number or range, and the same for months. `ageApproximate` is "about %0%". Languages with more than one plural form, such as Polish, get only these two.
- **Validation messages**, shown in the language each editor uses for the backoffice.

[`en.xml`](src/Umbraco.Community.ApproxiDate/Client/public/lang/en.xml) has all the text. Anything you don't translate stays in English.

For example, `App_Plugins/ApproxiDate/lang/fr.xml` makes French dates read "vers 2015" and "vers le 26 août 1883", and translates one of the messages:

```xml
<?xml version="1.0" encoding="utf-8" standalone="yes"?>
<language alias="fr" intName="French" localName="français" lcid="" culture="fr-FR">
  <area alias="approxiDate">
    <key alias="circa">vers %0%</key>
    <key alias="circaDay">vers le %0%</key>
    <key alias="invalidDate">« %0% » n'est pas une date valide.</key>
  </area>
</language>
```

To change the English text, put the same `area` in `config/lang/en-GB.user.xml`, or `en-US.user.xml` for US English. Restart the site after changing a language file.

The text in the date editor and the Data Type settings comes from the backoffice client instead. Translate them with a [`localization` extension](https://docs.umbraco.com/umbraco-cms/customizing/foundation/localization) that has the same keys as [`en.ts`](src/Umbraco.Community.ApproxiDate/Client/src/localization/en.ts).

## Development

You need the .NET 11 SDK, the .NET 10 runtime (including ASP.NET Core) and Node.js 24.13 or later.

Build the backoffice client first, as the .NET projects include its output:

```sh
cd src/Umbraco.Community.ApproxiDate/Client
npm ci
npm run build    # or: npm run watch
npm test
```

The package for headless front ends has its own tests. Its built files in `dist` are committed, so after changing `approxidate.ts`, run `npm run build` and commit `dist` too. CI checks that it matches a fresh build.

```sh
cd src/approxidate-js
npm ci
npm run build
npm run typecheck
npm test   # also tests the built package, through its exports and types
```

Then, from the repository root:

```sh
dotnet build
dotnet test
dotnet run --project demo/Umbraco.Community.ApproxiDate.Demo -f net10.0   # Umbraco 17
dotnet run --project demo/Umbraco.Community.ApproxiDate.Demo -f net11.0   # Umbraco 19
```

The demo site installs itself on first run. Sign in at <http://localhost:5317/umbraco> with `admin@example.com` and `1234567890`. Each version has its own database.

### What to look at

The demo is a history of Krakatoa, where some dates are known to the minute and others only roughly. [uSync](https://jumoo.co.uk/usync/) imports its settings and content from `demo/Umbraco.Community.ApproxiDate.Demo/uSync/Demo` on first run.

| URL | Shows |
|---|---|
| <http://localhost:5317/en/> | Every event, sorted by date in the template, with undated events last |
| <http://localhost:5317/fr/> | The same page with French dates, using `App_Plugins/ApproxiDate/lang/fr.xml` |
| <http://localhost:5317/en/the-eruption-of-1680/> and <http://localhost:5317/fr/l-eruption-de-1680/> | One date in several formats: a range with circa and mixed precision |
| <http://localhost:5317/en/the-eruption-of-1883/> | Dates inside a block list |
| <http://localhost:5317/en/interactive-timeline/> | A timeline you can zoom, built in the browser from the Delivery API, with a language switch |
| <http://localhost:5317/umbraco/delivery/api/v2/content?filter=contentType:event&take=50> | The Delivery API output |

To get French text from the Delivery API, send `Accept-Language: fr-FR`. It has to be exactly that: Umbraco doesn't understand a browser's usual list, such as `fr-FR,fr;q=0.9`.

```sh
curl -H "Accept-Language: fr-FR" "http://localhost:5317/umbraco/delivery/api/v2/content?filter=contentType:event&take=50"
```

Changes you make in the backoffice aren't written back to the uSync files. To start again from the files, stop the site and delete `demo/Umbraco.Community.ApproxiDate.Demo/umbraco`.

| Folder | Contents |
|---|---|
| `src/Umbraco.Community.ApproxiDate.Core` | The date model, with no Umbraco dependency |
| `src/Umbraco.Community.ApproxiDate` | The Umbraco package, with its backoffice client in `Client` |
| `src/approxidate-js` | The npm package for headless front ends |
| `tests/Umbraco.Community.ApproxiDate.Tests` | Unit tests |
| `tests/shared` | Cases that both the .NET and TypeScript tests check |
| `demo/Umbraco.Community.ApproxiDate.Demo` | A demo site for trying the package |

## Licence

[MIT](LICENSE)
