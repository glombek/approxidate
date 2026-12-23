# ApproxiDate

An Umbraco property editor for approximate dates: partial dates (`2015`, `March 2018`), date ranges (`March–August 2018`) and circa dates (`c. 2015`).

> **Status:** early development. Nothing has been released yet; see the [issues](https://github.com/glombek/approxidate/issues) for progress.

## Requirements

| Umbraco | .NET |
|---|---|
| 17 LTS | 10 |
| 19 | 11 |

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

## Development

You need the .NET 11 SDK, the .NET 10 runtime (including ASP.NET Core) and Node.js 24.13 or later.

Build the backoffice client first, as the .NET projects include its output:

```sh
cd src/Umbraco.Community.ApproxiDate/Client
npm ci
npm run build    # or: npm run watch
```

Then, from the repository root:

```sh
dotnet build
dotnet test
dotnet run --project demo/Umbraco.Community.ApproxiDate.Demo -f net10.0   # Umbraco 17
dotnet run --project demo/Umbraco.Community.ApproxiDate.Demo -f net11.0   # Umbraco 19
```

The demo site installs itself on first run. Sign in at <http://localhost:5317/umbraco> with `admin@example.com` and `1234567890`. Each version has its own database.

| Folder | Contents |
|---|---|
| `src/Umbraco.Community.ApproxiDate.Core` | The date model, with no Umbraco dependency |
| `src/Umbraco.Community.ApproxiDate` | The Umbraco package, with its backoffice client in `Client` |
| `tests/Umbraco.Community.ApproxiDate.Tests` | Unit tests |
| `demo/Umbraco.Community.ApproxiDate.Demo` | A demo site for trying the package |

## Licence

[MIT](LICENSE)
