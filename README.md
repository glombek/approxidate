# ApproxiDate

An Umbraco property editor for approximate dates: partial dates (`2015`, `March 2018`), date ranges (`March–August 2018`) and circa dates (`c. 2015`).

> **Status:** early development. Nothing has been released yet; see the [issues](https://github.com/glombek/approxidate/issues) for progress.

## Requirements

| Umbraco | .NET |
|---|---|
| 17 LTS | 10 |
| 19 | 11 |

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

The demo site installs itself on first run. Sign in at <http://localhost:5317/umbraco> with `admin@example.com` and `ApproxiDate123!`. Each version has its own database.

| Folder | Contents |
|---|---|
| `src/Umbraco.Community.ApproxiDate.Core` | The date model, with no Umbraco dependency |
| `src/Umbraco.Community.ApproxiDate` | The Umbraco package, with its backoffice client in `Client` |
| `tests/Umbraco.Community.ApproxiDate.Tests` | Unit tests |
| `demo/Umbraco.Community.ApproxiDate.Demo` | A demo site for trying the package |

## Licence

[MIT](LICENSE)
