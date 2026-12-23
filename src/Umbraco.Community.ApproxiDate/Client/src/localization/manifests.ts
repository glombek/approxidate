export const manifests: Array<UmbExtensionManifest> = [
  {
    // Umbraco falls back to "en" for any language without its own text.
    type: "localization",
    name: "ApproxiDate English Localization",
    alias: "Umbraco.Community.ApproxiDate.Localization.En",
    meta: { culture: "en" },
    js: () => import("./en.js"),
  },
];
