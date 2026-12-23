import { APPROXIDATE_SCHEMA_ALIAS, APPROXIDATE_UI_ALIAS } from "../constants.js";

export const manifests: Array<UmbExtensionManifest> = [
  {
    type: "propertyEditorSchema",
    name: "ApproxiDate Property Editor Schema",
    alias: APPROXIDATE_SCHEMA_ALIAS,
    meta: {
      defaultPropertyEditorUiAlias: APPROXIDATE_UI_ALIAS,
    },
  },
  {
    type: "propertyEditorUi",
    name: "ApproxiDate Property Editor UI",
    alias: APPROXIDATE_UI_ALIAS,
    element: () => import("./approxidate-property-editor-ui.element.js"),
    meta: {
      label: "ApproxiDate",
      icon: "icon-calendar",
      group: "date",
      propertyEditorSchemaAlias: APPROXIDATE_SCHEMA_ALIAS,
    },
  },
];
