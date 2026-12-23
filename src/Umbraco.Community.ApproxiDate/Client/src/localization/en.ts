import type { UmbLocalizationDictionary } from "@umbraco-cms/backoffice/localization-api";

/** Text shown in the backoffice. Validation messages are in public/lang, as they come from the server. */
export default {
  approxiDate: {
    mostSpecific: "Most specific allowed",
    mostSpecificDescription: "The most detail a date can have.",
    leastSpecific: "Least specific allowed",
    leastSpecificDescription: "The least detail a date can have. Can't be more specific than the setting above.",
    year: "Year",
    month: "Month",
    day: "Day",
    time: "Time",
    allowRanges: "Allow ranges",
    allowRangesDescription: "Allow a start and an end, such as 2015–2018.",
    allowApproximate: "Allow approximate dates",
    allowApproximateDescription: "Allow circa dates, such as c. 2015. Applies to both ends of a range.",
    utcOffset: "UTC offset",
    utcOffsetDescription: "Whether times have a UTC offset, such as +01:00. Only used if times are allowed.",
    utcOffsetOptional: "Optional: can be left unknown",
    utcOffsetRequired: "Required: every time needs one",
    utcOffsetNever: "Never: local times only",
  },
} satisfies UmbLocalizationDictionary;
