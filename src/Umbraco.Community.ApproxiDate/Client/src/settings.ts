import type { UmbPropertyEditorConfigCollection } from "@umbraco-cms/backoffice/property-editor";

export type ApproxiDateSpecificity = "Year" | "Month" | "Day" | "Time";
export type ApproxiDateUtcOffsetMode = "Optional" | "Required" | "Never";

/** The Data Type's settings. Must match ApproxiDateConfiguration on the server. */
export interface ApproxiDateSettings {
  mostSpecific: ApproxiDateSpecificity;
  leastSpecific: Exclude<ApproxiDateSpecificity, "Time">;
  allowRanges: boolean;
  allowApproximate: boolean;
  /** Only matters if mostSpecific is "Time". */
  utcOffset: ApproxiDateUtcOffsetMode;
}

export const APPROXIDATE_DEFAULT_SETTINGS: Readonly<ApproxiDateSettings> = {
  mostSpecific: "Time",
  leastSpecific: "Year",
  allowRanges: true,
  allowApproximate: true,
  utcOffset: "Optional",
};

/** Reads the settings the backoffice gives a property editor, using the defaults for any that are missing. */
export function readApproxiDateSettings(config?: UmbPropertyEditorConfigCollection): ApproxiDateSettings {
  // The server only saves valid settings, so there's no need to check the values.
  return { ...APPROXIDATE_DEFAULT_SETTINGS, ...(config?.toObject() as Partial<ApproxiDateSettings> | undefined) };
}
