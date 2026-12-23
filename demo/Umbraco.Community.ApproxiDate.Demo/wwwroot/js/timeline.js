const API = "/umbraco/delivery/api/v2/content";
const PAGE_SIZE = 10;
const HOUR = 3_600_000;
const DAY = 24 * HOUR;

const STRINGS = {
  "en-GB": {
    language: "Language",
    loading: "Loading events…",
    failed: "The events couldn’t be loaded.",
    retry: "Try again",
    empty: "There are no events to show.",
    inView: (count, total) => `${count} of ${total} dated events in view`,
    controls: "Period",
    all: "All",
    earlier: "Earlier",
    later: "Later",
    zoomIn: "Zoom in",
    zoomOut: "Zoom out",
    axis: "Timeline",
    help: "Drag the timeline, or focus it and use the arrow keys to move, + and − to zoom, and Home to show everything.",
    key: "A dashed end marked ~ is approximate.",
    choose: "Choose an event to see its details.",
    details: "Details",
    approximate: "approximate",
    moments: "Key moments",
    open: "Open the page",
    list: "All dated events",
    undated: "Undated",
  },
  "fr-FR": {
    language: "Langue",
    loading: "Chargement des événements…",
    failed: "Impossible de charger les événements.",
    retry: "Réessayer",
    empty: "Aucun événement à afficher.",
    inView: (count, total) => `Événements datés visibles : ${count} sur ${total}`,
    controls: "Période",
    all: "Tout",
    earlier: "Plus tôt",
    later: "Plus tard",
    zoomIn: "Zoom avant",
    zoomOut: "Zoom arrière",
    axis: "Chronologie",
    help: "Faites glisser la chronologie, ou placez-y le focus et utilisez les flèches pour vous déplacer, + et − pour zoomer et Début pour tout afficher.",
    key: "Une extrémité en pointillés marquée ~ est approximative.",
    choose: "Choisissez un événement pour afficher ses détails.",
    details: "Détails",
    approximate: "approximatif",
    moments: "Moments clés",
    open: "Ouvrir la page",
    list: "Tous les événements datés",
    undated: "Sans date",
  },
};

const PERIODS = [
  ["1600–1900", "1600", "1899"],
  ["1883–1885", "1883", "1885"],
  ["1900–2020", "1900", "2020"],
];

const root = document.getElementById("explorer");
let culture = root.dataset.culture in STRINGS ? root.dataset.culture : "en-GB";
let text = STRINGS[culture];
let events = [];
let selectedId = null;
let full = null;
let view = null;
let request = null;

function el(tag, props = {}, ...children) {
  const node = document.createElement(tag);
  for (const [name, value] of Object.entries(props)) {
    if (name === "onclick") node.addEventListener("click", value);
    else if (value !== undefined) node.setAttribute(name, value);
  }
  node.append(...children.filter((child) => child !== null));
  return node;
}

function utc(year, month, day, hour = 0, minute = 0, second = 0) {
  // Date.UTC reads the years 0 to 99 as 1900 to 1999.
  const date = new Date(0);
  date.setUTCFullYear(year, month, day);
  return date.setUTCHours(hour, minute, second);
}

/** The first and last moment a value covers. An unknown offset is treated as UTC, as the package does when sorting. */
function toPeriod(value) {
  const match = /^(\d{4})(?:-(\d\d)(?:-(\d\d)(?:T(\d\d):(\d\d)(?::(\d\d)(?:\.\d+)?)?(Z|[+-]\d\d:\d\d)?)?)?)?$/.exec(value);
  if (!match) throw new Error(`Unexpected date: ${value}`);
  const [, y, m, d, hour, minute, second, offset] = match;
  const year = Number(y);
  const month = Number(m ?? 1) - 1;
  const day = Number(d ?? 1);
  if (hour !== undefined) {
    let time = utc(year, month, day, Number(hour), Number(minute), Number(second ?? 0));
    if (offset && offset !== "Z") {
      const minutes = Number(offset.slice(1, 3)) * 60 + Number(offset.slice(4));
      time -= (offset[0] === "-" ? -minutes : minutes) * 60_000;
    }
    return { start: time, end: time };
  }
  const start = utc(year, month, day);
  const end = d ? start + DAY : m ? utc(year, month + 1, 1) : utc(year + 1, 0, 1);
  return { start, end };
}

async function fetchEvents(signal) {
  const items = [];
  let total;
  do {
    const query = new URLSearchParams({ filter: "contentType:event", skip: items.length, take: PAGE_SIZE });
    const response = await fetch(`${API}?${query}`, { headers: { "Accept-Language": culture }, signal });
    if (!response.ok) throw new Error(`The Delivery API returned ${response.status}`);
    const page = await response.json();
    total = page.total;
    if (page.items.length === 0 && items.length < total) throw new Error("The Delivery API returned too few events");
    items.push(...page.items);
  } while (items.length < total);
  return items.map((item) => {
    const { date, summary, moments } = item.properties;
    return {
      id: item.id,
      title: item.name,
      path: item.route.path,
      date,
      summary,
      moments: (moments?.items ?? []).map((block) => block.content.properties),
      start: date && toPeriod(date.from.value).start,
      end: date && toPeriod((date.to ?? date.from).value).end,
    };
  });
}

async function load() {
  request?.abort();
  request = new AbortController();
  const { signal } = request;
  text = STRINGS[culture];
  root.lang = culture;
  renderShell(el("p", { role: "status" }, text.loading));
  try {
    const loaded = await fetchEvents(signal);
    if (signal.aborted) return;
    events = loaded.sort((a, b) => (a.start ?? Infinity) - (b.start ?? Infinity) || a.end - b.end);
  } catch (error) {
    if (signal.aborted) return;
    console.error(error);
    renderShell(
      el("div", { role: "alert", class: "message" }, el("p", {}, text.failed), el("button", { type: "button", onclick: load }, text.retry)),
    );
    return;
  }
  if (events.length === 0) renderShell(el("p", { role: "status", class: "message" }, text.empty));
  else renderEvents();
}

function renderShell(...content) {
  const hadFocus = root.querySelector(".languages")?.contains(document.activeElement);
  const languages = el(
    "div",
    { class: "languages toolbar", role: "group", "aria-label": text.language },
    ...Object.keys(STRINGS).map((name) =>
      el(
        "button",
        {
          type: "button",
          lang: name,
          "aria-pressed": name === culture,
          onclick: () => {
            culture = name;
            load();
          },
        },
        new Intl.DisplayNames(name, { type: "language" }).of(name.slice(0, 2)),
      ),
    ),
  );
  root.replaceChildren(languages, ...content);
  if (hadFocus) languages.querySelector("[aria-pressed=true]").focus();
}

function renderEvents() {
  const dated = events.filter((event) => event.date);
  const undated = events.filter((event) => !event.date);
  const content = [];

  if (dated.length > 0) {
    const first = Math.min(...dated.map((event) => event.start));
    const last = Math.max(...dated.map((event) => event.end));
    const margin = Math.max((last - first) * 0.04, DAY);
    full = { from: first - margin, to: last + margin };
    view ??= { ...full };
    content.push(renderAxis(dated));
  }

  content.push(
    el("section", { id: "details", class: "details", "aria-live": "polite", "aria-label": text.details }),
    ...(dated.length > 0 ? [el("h2", {}, text.list), renderList("ol", dated)] : []),
    ...(undated.length > 0 ? [el("h2", {}, text.undated), renderList("ul", undated)] : []),
  );
  renderShell(...content);
  renderSelection();
  position();
}

function renderAxis(dated) {
  const button = (label, action) => el("button", { type: "button", onclick: action }, label);
  const track = el(
    "div",
    { id: "track", class: "track", role: "group", tabindex: "0", "aria-label": text.axis, "aria-describedby": "track-help" },
    el("div", { class: "ticks", "aria-hidden": "true" }),
    ...dated.map((event) =>
      el(
        "button",
        { type: "button", class: "marker", "data-id": event.id, onclick: () => select(event.id) },
        el("span", { class: "bar" }),
        el("span", { class: "label" }, el("span", { class: "date" }, event.date.formatted), " ", event.title),
      ),
    ),
  );
  track.addEventListener("keydown", onKey);
  track.addEventListener("pointerdown", onDrag);
  return el(
    "div",
    {},
    el(
      "div",
      { class: "toolbar", role: "group", "aria-label": text.controls },
      button(text.all, () => show(full.from, full.to)),
      ...PERIODS.map(([label, from, to]) => button(label, () => show(toPeriod(from).start, toPeriod(to).end))),
      button(text.earlier, () => pan(-0.5)),
      button(text.later, () => pan(0.5)),
      button(text.zoomIn, () => zoom(0.5)),
      button(text.zoomOut, () => zoom(2)),
    ),
    el("p", { id: "track-help", class: "hint" }, `${text.help} ${text.key}`),
    track,
    el("p", { id: "in-view", role: "status", class: "hint" }),
  );
}

function renderList(tag, items) {
  return el(
    tag,
    { class: "events" },
    ...items.map((event) =>
      el(
        "li",
        {},
        el(
          "button",
          { type: "button", "data-id": event.id, onclick: () => select(event.id, true) },
          event.date ? el("span", { class: "date" }, event.date.formatted) : null,
          event.date ? " " : null,
          event.title,
        ),
      ),
    ),
  );
}

function select(id, reveal = false) {
  selectedId = id;
  const event = events.find((item) => item.id === id);
  if (reveal && event.date && (event.end < view.from || event.start > view.to)) {
    const half = (view.to - view.from) / 2;
    const middle = (event.start + event.end) / 2;
    show(middle - half, middle + half);
  }
  renderSelection();
}

function renderSelection() {
  for (const button of root.querySelectorAll("[data-id]")) {
    button.setAttribute("aria-pressed", button.dataset.id === selectedId);
  }
  const event = events.find((item) => item.id === selectedId);
  const panel = document.getElementById("details");
  if (!event) {
    panel.replaceChildren(el("p", {}, text.choose));
    return;
  }
  const raw = (part) => [el("code", {}, part.value), part.approximate ? ` (${text.approximate})` : ""];
  panel.replaceChildren(
    ...[
      el("h2", {}, event.title),
      el("p", { class: "date" }, event.date?.formatted ?? text.undated),
      event.date ? el("p", { class: "hint" }, ...raw(event.date.from), ...(event.date.to ? [" → ", ...raw(event.date.to)] : [])) : null,
      el("p", {}, event.summary ?? ""),
      event.moments.length > 0 ? el("h3", {}, text.moments) : null,
      event.moments.length > 0
        ? el("ul", {}, ...event.moments.map(({ date, title }) => el("li", {}, el("span", { class: "date" }, date?.formatted ?? text.undated), " ", title)))
        : null,
      el("p", {}, el("a", { href: event.path }, text.open)),
    ].filter((node) => node !== null),
  );
}

function show(from, to) {
  const span = Math.min(Math.max(to - from, HOUR), full.to - full.from);
  const start = Math.min(Math.max((from + to - span) / 2, full.from), full.to - span);
  view = { from: start, to: start + span };
  position();
}

function pan(fraction) {
  const distance = (view.to - view.from) * fraction;
  show(view.from + distance, view.to + distance);
}

function zoom(factor) {
  // Keep a selected event that's in view in the middle, so that zooming in doesn't lose it.
  const event = events.find((item) => item.id === selectedId);
  const inView = event?.date && event.end >= view.from && event.start <= view.to;
  const middle = inView ? (event.start + event.end) / 2 : (view.from + view.to) / 2;
  const half = ((view.to - view.from) * factor) / 2;
  show(middle - half, middle + half);
}

function onKey(event) {
  if (event.ctrlKey || event.altKey || event.metaKey) return;
  const actions = {
    ArrowLeft: () => pan(-0.2),
    ArrowRight: () => pan(0.2),
    "+": () => zoom(0.5),
    "=": () => zoom(0.5),
    "-": () => zoom(2),
    Home: () => show(full.from, full.to),
  };
  if (!(event.key in actions)) return;
  event.preventDefault();
  actions[event.key]();
}

function onDrag(event) {
  if (event.button !== 0 || event.target.closest(".marker")) return;
  const track = event.currentTarget;
  const from = { x: event.clientX, ...view };
  track.setPointerCapture(event.pointerId);
  const move = (moved) => {
    const distance = ((from.x - moved.clientX) / track.clientWidth) * (from.to - from.from);
    show(from.from + distance, from.to + distance);
  };
  track.addEventListener("pointermove", move);
  track.addEventListener("lostpointercapture", () => track.removeEventListener("pointermove", move), { once: true });
}

function position() {
  const track = document.getElementById("track");
  if (!track) return;
  const width = track.clientWidth;
  const toX = (time) => ((time - view.from) / (view.to - view.from)) * width;
  track.style.setProperty("--track-width", `${width}px`);
  const lanes = [];
  let count = 0;

  renderTicks(track.querySelector(".ticks"), toX, width);
  for (const event of events.filter((item) => item.date)) {
    const marker = track.querySelector(`.marker[data-id="${event.id}"]`);
    const startX = toX(event.start);
    const endX = toX(event.end);
    const visible = endX >= 0 && startX <= width;
    if (!visible && marker === document.activeElement) track.focus();
    marker.hidden = !visible;
    if (!visible) continue;
    count++;

    const left = Math.min(Math.max(startX, 0), width - 14);
    const barWidth = Math.max(Math.min(endX, width) - left, 14);
    const labelWidth = marker.querySelector(".label").offsetWidth;
    const markerLeft = Math.max(Math.min(left, width - labelWidth), 0);
    const right = Math.max(left + barWidth, markerLeft + labelWidth);
    let lane = lanes.findIndex((end) => end + 12 < markerLeft);
    if (lane < 0) lane = lanes.length;
    lanes[lane] = right;

    const bar = marker.querySelector(".bar");
    marker.style.left = `${markerLeft}px`;
    marker.style.top = `calc(${lane} * var(--lane) + 2rem)`;
    bar.style.marginLeft = `${left - markerLeft}px`;
    bar.style.width = `${barWidth}px`;
    // An end that's out of view is cut off, so it can't be marked.
    bar.classList.toggle("circa-start", event.date.from.approximate && startX >= 0);
    bar.classList.toggle("circa-end", (event.date.to ?? event.date.from).approximate && endX <= width);
  }
  track.style.height = `calc(${Math.max(lanes.length, 3)} * var(--lane) + 2.5rem)`;
  document.getElementById("in-view").textContent = text.inView(count, events.filter((item) => item.date).length);
}

function renderTicks(container, toX, width) {
  const maximum = Math.max(Math.floor(width / 150), 2);
  const span = view.to - view.from;
  const year = 365.25 * DAY;
  const yearStep = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000].find((step) => span / (step * year) <= maximum);
  const monthStep = [1, 3].find((step) => span / ((step * year) / 12) <= maximum);
  const timeStep = [HOUR / 4, HOUR, 6 * HOUR, DAY, 2 * DAY, 7 * DAY].find((step) => span / step <= maximum);
  const times = [];
  let format;

  if (timeStep) {
    format = timeStep < DAY ? { day: "numeric", month: "short", hour: "2-digit", minute: "2-digit", timeZoneName: "short" } : { day: "numeric", month: "short", year: "numeric" };
    for (let time = Math.ceil(view.from / timeStep) * timeStep; time <= view.to; time += timeStep) times.push(time);
  } else {
    const step = monthStep ?? yearStep * 12;
    format = monthStep ? { month: "short", year: "numeric" } : { year: "numeric" };
    let month = Math.floor((new Date(view.from).getUTCFullYear() * 12) / step) * step;
    for (let time; (time = utc(Math.floor(month / 12), month % 12, 1)) <= view.to; month += step) {
      if (time >= view.from) times.push(time);
    }
  }

  const formatter = new Intl.DateTimeFormat(culture, { ...format, timeZone: "UTC" });
  container.replaceChildren(
    ...times.map((time) => {
      const tick = el("span", {}, formatter.format(time));
      tick.style.left = `${toX(time)}px`;
      return tick;
    }),
  );
}

new ResizeObserver(position).observe(root);
load();
