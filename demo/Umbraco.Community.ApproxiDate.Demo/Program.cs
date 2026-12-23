WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Each Umbraco version gets its own database, so running 19 doesn't upgrade the one 17 uses.
builder.Configuration["ConnectionStrings:umbracoDbDSN"] =
    $"Data Source=|DataDirectory|/Umbraco-net{Environment.Version.Major}.sqlite.db;Foreign Keys=True;Pooling=True";
builder.Configuration["ConnectionStrings:umbracoDbDSN_ProviderName"] = "Microsoft.Data.Sqlite";

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddDeliveryApi()
    .AddComposers()
    .Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();
