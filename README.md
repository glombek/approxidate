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

## Translations

Only English is included, but you can add other languages with an [Umbraco language file](https://docs.umbraco.com/umbraco-cms/extend-your-project/server-side-extensions/language-files/net-localization) in your site. There are two kinds of text:

- **Approximate dates**, shown as "c. 2015" in templates and the Delivery API. `%0%` is the date, and can go anywhere in the text. If your language words it differently when there's a day, add `circaDay` as well as `circa`.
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
| `tests/Umbraco.Community.ApproxiDate.Tests` | Unit tests |
| `demo/Umbraco.Community.ApproxiDate.Demo` | A demo site for trying the package |

## Licence

[MIT](LICENSE)
