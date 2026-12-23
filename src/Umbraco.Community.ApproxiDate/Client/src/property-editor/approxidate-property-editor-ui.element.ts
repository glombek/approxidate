import { UmbChangeEvent } from "@umbraco-cms/backoffice/event";
import { css, customElement, html, nothing, property, state } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import { UMB_PROPERTY_DATASET_CONTEXT } from "@umbraco-cms/backoffice/property";
import type { UmbPropertyEditorConfigCollection, UmbPropertyEditorUiElement } from "@umbraco-cms/backoffice/property-editor";
import { UMB_VALIDATION_EMPTY_LOCALIZATION_KEY, UmbFormControlMixin } from "@umbraco-cms/backoffice/validation";
import { type ApproxiDateSettings, readApproxiDateSettings } from "../settings.js";
import { type DateField, findProblem, isUnfinished, readValue, toValue } from "./date-check.ts";
import { type ApproxiDateFields, type DateFields, daysInMonth, emptyDate, isBlank, parseValue, readYear, serialiseDate } from "./date-fields.ts";
import { formatDate, formatOffset, getMonthNames, OFFSETS, toTimeInput } from "./date-format.ts";

type End = "from" | "to";
type Option = { name: string; value: string; selected: boolean };

/** Stands for "not known". An empty string would show the select's placeholder instead. */
const UNKNOWN = "--";
const SPECIFICITY = ["Year", "Month", "Day", "Time"] as const;

@customElement("approxidate-property-editor-ui")
export class ApproxiDatePropertyEditorUiElement
  extends UmbFormControlMixin<unknown, typeof UmbLitElement, undefined>(UmbLitElement, undefined)
  implements UmbPropertyEditorUiElement
{
  /** A list of one or two dates, or an unfinished date that can't be saved. Only changes when the editor changes something. */
  @property({ attribute: false })
  override set value(value: unknown) {
    const previous = super.value;
    super.value = value;

    // Umbraco hands back each change made here, which is on screen already.
    if (JSON.stringify(value ?? null) === JSON.stringify(previous ?? null)) {
      return;
    }

    // Saving a draft leaves out an unfinished date. Keep it on screen, so it can still be finished.
    if (!value && isUnfinished(previous) && this.#enteredIn === this.#editing) {
      return;
    }

    this.#read(value);
    this.#enteredIn = this.#editing;
  }
  override get value(): unknown {
    return super.value;
  }

  @property({ type: Boolean, reflect: true })
  readonly = false;

  @property({ type: Boolean })
  mandatory = false;

  @property({ type: String })
  mandatoryMessage: string = UMB_VALIDATION_EMPTY_LOCALIZATION_KEY;

  @property({ type: String })
  name?: string;

  /** The Data Type's settings. */
  @state()
  settings: ApproxiDateSettings = readApproxiDateSettings();

  public set config(config: UmbPropertyEditorConfigCollection | undefined) {
    this.settings = readApproxiDateSettings(config);
    this.#checkLoaded = true;
  }

  @state()
  private _fields: ApproxiDateFields = { from: emptyDate() };

  /** The fields as they were loaded. Anything the settings don't allow stays on screen, so it can be corrected. */
  @state()
  private _loaded: ApproxiDateFields = this._fields;

  @state()
  private _isUnreadable = false;

  #checkLoaded = false;

  /** The document or block being edited, and its language and segment. Umbraco can reuse this element for another. */
  #editing?: string;

  /** What was being edited when the date on screen was entered. */
  #enteredIn?: string;

  constructor() {
    super();
    this.consumeContext(UMB_PROPERTY_DATASET_CONTEXT, (context) => {
      // There's briefly no context while Umbraco moves to another language.
      const editing = context && `${context.getUnique()} ${context.getVariantId()}`;
      if (!editing || editing === this.#editing) {
        return;
      }

      const isFirst = this.#editing === undefined;
      this.#editing = editing;
      if (isFirst) {
        this.#enteredIn = editing;
      } else {
        // The value may still be the previous one, so this doesn't count as entered here.
        this.#read(this.value);
      }
    });
    this.addValidator("customError", () => this.#getMessage(), () => this._isUnreadable || this.#problem !== undefined);
    this.addValidator("valueMissing", () => this.mandatoryMessage, () => this.mandatory && this.#isEmpty);
  }

  #read(value: unknown) {
    const fields = readValue(value);
    this._isUnreadable = !fields;
    this._fields = fields ?? { from: emptyDate() };
    this._loaded = this._fields;
    this.#checkLoaded = true;
  }

  get #problem() {
    return findProblem(this._fields, this.settings);
  }

  get #isEmpty() {
    return !this._isUnreadable && isBlank(this._fields.from) && (!this._fields.to || isBlank(this._fields.to));
  }

  protected override updated(changed: Map<PropertyKey, unknown>) {
    super.updated(changed);

    // Show straight away why a stored value isn't allowed, rather than waiting for the editor to touch it.
    if (this.#checkLoaded) {
      this.#checkLoaded = false;
      if (this._isUnreadable || this.#problem) {
        this.checkValidity();
      }
    }
  }

  override focus() {
    const problem = this.#problem;
    this.#focusField(problem?.end ?? "from", problem?.field ?? "year");
  }

  async #focusField(end: End, field: DateField | "addTime") {
    await this.updateComplete;
    const element = this.shadowRoot?.querySelector<HTMLElement>(`#${end}-${field}`) ?? this.shadowRoot?.querySelector<HTMLElement>(`#${end}-year`);
    element?.focus();
  }

  #getMessage() {
    if (this._isUnreadable) {
      return this.localize.term("approxiDate_unreadable", typeof this.value === "string" ? this.value : JSON.stringify(this.value));
    }

    const problem = this.#problem;
    if (!problem) {
      return "";
    }

    const message = this.localize.term(`approxiDate_${problem.kind}`);
    const which = this._fields.to && problem.end ? `${this.localize.term(`approxiDate_${problem.end}`)}: ` : "";
    return which + message + (problem.canStore ? "" : ` ${this.localize.term("approxiDate_notSaved")}`);
  }

  #setFields(fields: ApproxiDateFields) {
    this.#enteredIn = this.#editing;
    this._fields = fields;
    this._isUnreadable = false;

    const value = toValue(fields, this.#problem);
    if (JSON.stringify(value ?? null) !== JSON.stringify(this.value ?? null)) {
      super.value = value;
      this.dispatchEvent(new UmbChangeEvent());
    }
  }

  #change(end: End, change: Partial<DateFields>) {
    this.#setFields({ ...this._fields, [end]: { ...this._fields[end]!, ...change } });
  }

  /** Whether the settings allow a part, or the stored date already has it. */
  #shows(end: End, part: "Month" | "Day") {
    const key = part.toLowerCase() as "month" | "day";
    return (
      SPECIFICITY.indexOf(part) <= SPECIFICITY.indexOf(this.settings.mostSpecific) ||
      this._loaded[end]?.[key] !== undefined ||
      this._fields[end]?.[key] !== undefined
    );
  }

  #isRequired(part: "Month" | "Day") {
    return SPECIFICITY.indexOf(part) <= SPECIFICITY.indexOf(this.settings.leastSpecific);
  }

  override render() {
    if (this.readonly) {
      return this.#renderText(this._isUnreadable ? this.#getMessage() : undefined);
    }

    const { to } = this._fields;
    return html`
      <div role="group" aria-label=${this.name ?? "ApproxiDate"}>
        ${this.#renderDate("from")} ${to ? this.#renderDate("to") : nothing}
        <div class="row">
          ${!to && this.settings.allowRanges
            ? this.#renderButton("addEnd", "approxiDate_addEnd", () => {
                this.#setFields({ ...this._fields, to: emptyDate() });
                this.#focusField("to", "year");
              })
            : nothing}
          ${this.#isEmpty && !to
            ? nothing
            : this.#renderButton("clear", "approxiDate_clear", () => {
                this.#setFields({ from: emptyDate() });
                this.#focusField("from", "year");
              })}
        </div>
        ${this.#renderText()}
      </div>
    `;
  }

  /** The value as text, which helps to catch mistakes such as typing 79 for 1979. */
  #renderText(message?: string) {
    const { from, to } = this._fields;
    const problem = this.#problem;
    if (message || this.#isEmpty || this._isUnreadable || problem?.canStore === false) {
      return message ? html`<p id="text">${message}</p>` : nothing;
    }

    const format = (date: DateFields) => {
      const text = formatDate(date, this.localize.lang());
      return date.approximate ? this.localize.term("approxiDate_circa", text) : text;
    };
    return html`<p id="text">${to ? `${format(from)} – ${format(to)}` : format(from)}</p>`;
  }

  #renderDate(end: End) {
    const date = this._fields[end]!;
    const problem = this.#problem;
    const isRange = this._fields.to !== undefined;
    const label = this.localize.term(`approxiDate_${end}`);
    const year = readYear(date.year);
    const isFullDate =
      year !== undefined && date.month !== undefined && date.day !== undefined && date.day <= daysInMonth(year, date.month);
    const hasError = (field: DateField) =>
      !this.pristine && problem?.field === field && (problem.end ?? "to") === end;

    // Always year, month, day. Browsers order their date inputs by the computer's regional format, which a page can't read.
    const parts = {
      year: this.#renderField(
        "approxiDate_year",
        this.#isRequired("Month"),
        html`<uui-input
          id="${end}-year"
          label=${this.#getLabel(end, "approxiDate_year", this.#isRequired("Month"))}
          .value=${date.year}
          inputmode="numeric"
          autocomplete="off"
          maxlength="4"
          ?error=${hasError("year")}
          @input=${(event: Event) => this.#change(end, { year: (event.target as HTMLInputElement).value })}></uui-input>`,
      ),
      month: this.#shows(end, "Month") ? this.#renderSelect(end, "month", this.#getMonthOptions(date), this.#isRequired("Month"), hasError("month")) : nothing,
      day: this.#shows(end, "Day") ? this.#renderSelect(end, "day", this.#getDayOptions(date), this.#isRequired("Day"), hasError("day")) : nothing,
    };

    return html`
      <div class="date" role="group" aria-label=${isRange ? label : nothing}>
        ${isRange ? html`<strong aria-hidden="true">${label}</strong>` : nothing}
        <div class="row">
          ${parts.year} ${parts.month} ${parts.day}
          ${this.settings.mostSpecific === "Day" || this.settings.mostSpecific === "Time" ? this.#renderCalendar(end, date, isFullDate) : nothing}
          ${this.settings.allowApproximate || this._loaded[end]?.approximate || date.approximate
            ? html`<uui-checkbox
                id="${end}-approximate"
                label=${this.#getLabel(end, "approxiDate_approximate")}
                .checked=${date.approximate}
                ?error=${hasError("approximate")}
                @change=${(event: Event) => this.#change(end, { approximate: (event.target as HTMLInputElement).checked })}
                >${this.localize.term("approxiDate_approximate")}</uui-checkbox
              >`
            : nothing}
        </div>
        <div class="row">
          ${date.time !== undefined ? this.#renderTime(end, date, hasError) : nothing}
          ${date.time === undefined && isFullDate && this.settings.mostSpecific === "Time"
            ? this.#renderButton(
                `${end}-addTime`,
                "approxiDate_addTime",
                () => {
                  this.#change(end, { time: "" });
                  this.#focusField(end, "time");
                },
                end,
              )
            : nothing}
          ${end === "to"
            ? this.#renderButton("removeEnd", "approxiDate_removeEnd", () => {
                this.#setFields({ from: this._fields.from });
                this.#focusField("from", "year");
              })
            : nothing}
        </div>
      </div>
    `;
  }

  /** The browser's own calendar. It can only pick a full date, so it fills in all three fields. */
  #renderCalendar(end: End, date: DateFields, isFullDate: boolean) {
    const value = isFullDate ? serialiseDate({ year: date.year, month: date.month, day: date.day, approximate: false }) : "";
    return html`<span class="calendar">
      <input
        type="date"
        tabindex="-1"
        aria-hidden="true"
        max="9999-12-31"
        .value=${value}
        @change=${(event: Event) => {
          const picked = parseValue([(event.target as HTMLInputElement).value])?.from;
          if (picked) {
            this.#change(end, { year: picked.year, month: picked.month, day: picked.day });
          }
        }} />
      ${this.#renderButton(
        `${end}-calendar`,
        "approxiDate_pickDate",
        (event) => (event.currentTarget as HTMLElement).parentElement!.querySelector("input")!.showPicker(),
        end,
        "icon-calendar",
      )}
    </span>`;
  }

  #renderTime(end: End, date: DateFields, hasError: (field: DateField) => boolean) {
    const shown = toTimeInput(date.time!);
    const showsOffset = this.settings.utcOffset !== "Never" || this._loaded[end]?.offset !== undefined || date.offset !== undefined;
    return html`
      ${this.#renderField(
        "approxiDate_time",
        false,
        html`<umb-input-date
          id="${end}-time"
          type="time"
          label=${this.#getLabel(end, "approxiDate_time")}
          .step=${shown.includes(".") ? 0.001 : shown.length > 5 ? 1 : 60}
          .value=${shown}
          ?error=${hasError("time")}
          @input=${(event: Event) => {
            const time = (event.target as HTMLInputElement).value;
            if (time !== shown) {
              this.#change(end, { time });
            }
          }}></umb-input-date>`,
      )}
      ${showsOffset ? this.#renderSelect(end, "offset", this.#getOffsetOptions(date), this.settings.utcOffset === "Required", hasError("offset")) : nothing}
      ${this.#renderButton(
        `${end}-removeTime`,
        "approxiDate_removeTime",
        () => {
          this.#change(end, { time: undefined, offset: undefined });
          this.#focusField(end, "addTime");
        },
        end,
      )}
    `;
  }

  #getMonthOptions(date: DateFields): Option[] {
    return getMonthNames(this.localize.lang()).map((name, i) => ({ name, value: String(i + 1), selected: date.month === i + 1 }));
  }

  #getDayOptions(date: DateFields): Option[] {
    // Always 31, so that changing the month never changes the day.
    return Array.from({ length: 31 }, (_, i) => ({ name: String(i + 1), value: String(i + 1), selected: date.day === i + 1 }));
  }

  #getOffsetOptions(date: DateFields): Option[] {
    // Older dates can have offsets that nowhere uses now.
    const offsets = date.offset === undefined || OFFSETS.includes(date.offset) ? OFFSETS : [date.offset, ...OFFSETS];
    return offsets.map((offset) => ({ name: formatOffset(offset), value: offset, selected: date.offset === offset }));
  }

  #renderSelect(end: End, field: "day" | "month" | "offset", options: Option[], isRequired: boolean, hasError: boolean) {
    const key = field === "offset" ? "approxiDate_utcOffset" : `approxiDate_${field}`;
    const unknown = field === "offset" ? this.localize.term("approxiDate_unknown") : UNKNOWN;
    const isKnown = options.some((option) => option.selected);
    return this.#renderField(
      key,
      isRequired,
      // UUI 1 only takes a new selection from the options, not from value.
      html`<uui-select
        id="${end}-${field}"
        label=${this.#getLabel(end, key, isRequired)}
        placeholder=${this.localize.term("approxiDate_choose")}
        .options=${isRequired ? options : [{ name: unknown, value: UNKNOWN, selected: !isKnown }, ...options]}
        ?error=${hasError}
        @change=${(event: Event) => {
          const { value } = event.target as HTMLSelectElement;
          this.#change(end, { [field]: value === UNKNOWN ? undefined : field === "offset" ? value : Number(value) });
        }}></uui-select>`,
    );
  }

  /** Adds a visible label. It's hidden from screen readers, as the control has its own. */
  #renderField(key: string, isRequired: boolean, control: unknown) {
    return html`<div class="field">
      <span aria-hidden="true">${this.localize.term(key)}${isRequired ? html`<span class="required"> *</span>` : nothing}</span>
      ${control}
    </div>`;
  }

  /** Says which date a control is for, if there are two. */
  #getLabel(end: End, key: string, isRequired = false) {
    const label = this._fields.to ? `${this.localize.term(`approxiDate_${end}`)}: ${this.localize.term(key)}` : this.localize.term(key);
    return isRequired ? `${label} (${this.localize.term("approxiDate_required")})` : label;
  }

  /** A button with an icon shows only that. Its label is still there for screen readers, and as a tooltip. */
  #renderButton(id: string, key: string, onClick: (event: Event) => void, end?: End, icon?: string) {
    return html`<uui-button id=${id} look=${icon ? "outline" : "default"} compact label=${end ? this.#getLabel(end, key) : this.localize.term(key)} title=${icon ? this.localize.term(key) : nothing} @click=${onClick}>
      ${icon ? html`<uui-icon name=${icon}></uui-icon>` : this.localize.term(key)}
    </uui-button>`;
  }

  static override styles = css`
    .row {
      display: flex;
      flex-wrap: wrap;
      align-items: end;
      gap: var(--uui-size-space-3);
    }

    .date {
      display: grid;
      gap: var(--uui-size-space-2);
      margin-bottom: var(--uui-size-space-3);
    }

    .field {
      display: grid;
      gap: var(--uui-size-space-1);
      font-size: var(--uui-type-small-size);
    }

    .required {
      color: var(--uui-color-invalid-standalone);
    }

    uui-input {
      width: 5em;
    }

    uui-checkbox {
      display: flex;
      align-items: center;
      height: var(--uui-size-11);
    }

    .calendar {
      position: relative;
    }

    /* Only there for its calendar, which opens next to it. */
    .calendar input {
      position: absolute;
      inset: 0;
      width: 100%;
      box-sizing: border-box;
      opacity: 0;
      pointer-events: none;
      color-scheme: var(--uui-color-scheme, normal);
    }

    #text {
      margin: var(--uui-size-space-2) 0 0;
    }
  `;
}

export default ApproxiDatePropertyEditorUiElement;

declare global {
  interface HTMLElementTagNameMap {
    "approxidate-property-editor-ui": ApproxiDatePropertyEditorUiElement;
  }
}
