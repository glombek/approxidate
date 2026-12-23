import { manifests as localization } from "./localization/manifests.js";
import { manifests as propertyEditor } from "./property-editor/manifests.js";

export const manifests: Array<UmbExtensionManifest> = [...localization, ...propertyEditor];
