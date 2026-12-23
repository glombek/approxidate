import { APPROXIDATE_SCHEMA_ALIAS, APPROXIDATE_UI_ALIAS } from "../constants.js";
import { APPROXIDATE_DEFAULT_SETTINGS } from "../settings.js";

const year = { name: "#approxiDate_year", value: "Year" };
const month = { name: "#approxiDate_month", value: "Month" };
const day = { name: "#approxiDate_day", value: "Day" };
const time = { name: "#approxiDate_time", value: "Time" };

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
      settings: {
        properties: [
          {
            alias: "mostSpecific",
            label: "#approxiDate_mostSpecific",
            description: "{#approxiDate_mostSpecificDescription}",
            propertyEditorUiAlias: "Umb.PropertyEditorUi.RadioButtonList",
            config: [{ alias: "items", value: [year, month, day, time] }],
          },
          {
            alias: "leastSpecific",
            label: "#approxiDate_leastSpecific",
            description: "{#approxiDate_leastSpecificDescription}",
            propertyEditorUiAlias: "Umb.PropertyEditorUi.RadioButtonList",
            config: [{ alias: "items", value: [year, month, day] }],
          },
          {
            alias: "allowRanges",
            label: "#approxiDate_allowRanges",
            description: "{#approxiDate_allowRangesDescription}",
            propertyEditorUiAlias: "Umb.PropertyEditorUi.Toggle",
          },
          {
            alias: "allowApproximate",
            label: "#approxiDate_allowApproximate",
            description: "{#approxiDate_allowApproximateDescription}",
            propertyEditorUiAlias: "Umb.PropertyEditorUi.Toggle",
          },
          {
            alias: "utcOffset",
            label: "#approxiDate_utcOffset",
            description: "{#approxiDate_utcOffsetDescription}",
            propertyEditorUiAlias: "Umb.PropertyEditorUi.RadioButtonList",
            config: [
              {
                alias: "items",
                value: [
                  { name: "#approxiDate_utcOffsetOptional", value: "Optional" },
                  { name: "#approxiDate_utcOffsetRequired", value: "Required" },
                  { name: "#approxiDate_utcOffsetNever", value: "Never" },
                ],
              },
            ],
          },
        ],
        defaultData: Object.entries(APPROXIDATE_DEFAULT_SETTINGS).map(([alias, value]) => ({ alias, value })),
      },
    },
  },
];
