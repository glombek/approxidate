import { customElement, html, property } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import type { UmbPropertyEditorUiElement } from "@umbraco-cms/backoffice/property-editor";

/** Placeholder: shows that the package is installed, but can't edit a value yet. */
@customElement("approxidate-property-editor-ui")
export class ApproxiDatePropertyEditorUiElement extends UmbLitElement implements UmbPropertyEditorUiElement {
  @property({ attribute: false })
  value?: unknown;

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
