import { customElement, html, property, state } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import type { UmbPropertyEditorConfigCollection, UmbPropertyEditorUiElement } from "@umbraco-cms/backoffice/property-editor";
import { type ApproxiDateSettings, readApproxiDateSettings } from "../settings.js";

/** Placeholder: shows that the package is installed, but can't edit a value yet. */
@customElement("approxidate-property-editor-ui")
export class ApproxiDatePropertyEditorUiElement extends UmbLitElement implements UmbPropertyEditorUiElement {
  @property({ attribute: false })
  value?: unknown;

  /** The Data Type's settings, for the date editor to use. */
  @state()
  settings: ApproxiDateSettings = readApproxiDateSettings();

  public set config(config: UmbPropertyEditorConfigCollection | undefined) {
    this.settings = readApproxiDateSettings(config);
  }

  override render() {
    return html`<em>ApproxiDate is installed. The date editor hasn't been built yet.</em>`;
  }
}

export default ApproxiDatePropertyEditorUiElement;

declare global {
  interface HTMLElementTagNameMap {
    "approxidate-property-editor-ui": ApproxiDatePropertyEditorUiElement;
  }
}
