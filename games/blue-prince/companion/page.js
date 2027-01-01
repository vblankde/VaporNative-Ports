const COLUMNS = 5, ROWS = 9, CELL = 104.3, PAST_CELL = 102, ROOM = 10, FIRST = 15, NOWHERE = -1, WIDE = 308;
const PAPER_LEFT = -0.107, PAPER_RIGHT = 1.21, PAPER_TOP = -0.108, PAPER_BOTTOM = 1.124;
const COUNTS = ["Total Rooms:", "Rank Reached:", "Steps Taken:", "Items Found:"];
const at = id => document.getElementById(id);
const pages = ["blueprint", "directory", "past"].map(at);
let fonts, titles, state, added, here = 2;
let room = NOWHERE, item = NOWHERE, chapter = 0;
let turn = Promise.resolve();

function show(name) {
  pages.forEach(page => page.hidden = page.id !== name);
}

function place(box, tile, cell) {
  box.style.left = `${tile % COLUMNS * cell}px`;
  box.style.top = `${(ROWS - 1 - Math.floor(tile / COLUMNS)) * cell}px`;
  return box;
}

function image(name, kind = "") {
  const box = new Image();
  box.className = kind;
  box.src = `pictures/${name}.png`;
  return box;
}

async function swap(box, inside) {
  const images = inside.flatMap(one => one instanceof Image ? [one] : [...one.querySelectorAll("img")]);
  await Promise.all(images.map(one => one.decode().catch(() => {})));
  box.replaceChildren(...inside);
}

function element(kind, style = {}) {
  const box = document.createElement("div");
  box.className = kind;
  Object.assign(box.style, style);
  return box;
}

const words = (text, font, size, color, more = {}) => write(text, { font: fonts[font], size, color, ...more });

async function label(kind, text, font, size, color, style) {
  const box = element(`words ${kind}`, style);
  box.append(await words(text, font, size, color));
  return box;
}

async function writeWords(inside) {
  await Promise.all([...inside.querySelectorAll(".words[data-font]")].map(async box => {
    const { font, size, gap = 0, line = 0 } = box.dataset;
    const text = box.textContent;
    box.replaceChildren(await words(text, font, +size, getComputedStyle(box).color, { gap: +gap, line: +line }));
  }));
}

async function arrow() {
  const box = element("words arrow");
  box.append(await sign("0", fonts.sign, 64, "#000"));
  return box;
}

async function setUp(news) {
  titles = news.titles;
  fonts = news.fonts;
  for (const font of Object.values(fonts)) font.letters = Object.fromEntries(font.letters.map(([code, ...rest]) => [code, rest]));
  await Promise.all(pages.map(writeWords));
  at("me").replaceChildren(await sign("9", fonts.sign, 84, "#ebff00"));
}

async function drawMap() {
  const plan = state.plan;
  const rooms = state.rooms.flatMap((name, tile) => name ? [place(image(name, tile === room && !plan ? "picked" : ""), tile, CELL)] : []);
  if (plan && plan.tile !== NOWHERE) {
    const box = place(image(plan.picture, "drafted"), plan.tile, CELL);
    box.style.transform = `rotate(${plan.turned}deg)`;
    rooms.push(box);
  }
  const large = plan ? plan.picture : state.rooms[room] || state.rooms[here];
  await Promise.all([swap(at("map"), rooms), swap(at("card"), large ? [image(large)] : [])]);
}

async function drawCounters() {
  const shown = await Promise.all(state.counters.flatMap((number, k) => number === null ? [] : [(async () => {
    const row = element("");
    row.append(element("icon", { backgroundImage: `url(pictures/counter${k}.png)` }), await words(number, "counter", 46, "#fff"));
    return row;
  })()]));
  at("counters").classList.toggle("many", shown.length > 4);
  at("counters").replaceChildren(...shown);
}

function pickItem(which) {
  item = which;
  at("items").classList.toggle("asked", item !== NOWHERE);
  [...at("items").children].forEach((one, k) => one.classList.toggle("picked", k === item));
  if (item === NOWHERE) at("about").replaceChildren(...added ? [added] : []);
  else game.tell(`item ${item}`);
}

async function drawItems() {
  at("items").classList.toggle("many", state.items.length > 4);
  at("items").scrollTop = 0;
  await swap(at("items"), state.items.map((name, k) => {
    const one = image(name);
    one.addEventListener("click", () => pickItem(k === item ? NOWHERE : k));
    return one;
  }));
  pickItem(NOWHERE);
}

async function drawBlueprint(news) {
  const before = state ?? {};
  state = news;
  const changed = part => JSON.stringify(before[part]) !== JSON.stringify(state[part]);
  if (!state.rooms[room]) room = NOWHERE;
  const work = [];
  if (changed("rooms") || changed("plan")) work.push(drawMap());
  if (changed("counters")) work.push(drawCounters());
  if (changed("items")) work.push(drawItems());
  if (changed("outer")) work.push(swap(at("outer"), state.outer ? [image(state.outer)] : []));
  if (changed("day")) work.push(words(state.day.replace(/<[^>]*>/g, ""), "day", 42, "#d9ebf5").then(day => at("today").replaceChildren(day)));
  await Promise.all(work);
  if (pages.every(page => page.hidden)) show("blueprint");
}

async function drawAdded(all, sign) {
  if (!all.length) return null;
  const box = element("added"), plate = element("words plate");
  plate.append(await trimmed(sign, 176, 15));
  const icons = await Promise.all(all.map(one => trimmed(one, 63, 76)));
  icons.forEach(one => one.className = "icon");
  box.append(...icons, plate);
  box.addEventListener("click", () => openAdditions(all));
  return box;
}

async function drawNote(view, width) {
  const wide = width / (PAPER_RIGHT - PAPER_LEFT), high = wide / 1.05;
  const left = -PAPER_LEFT * wide, top = -PAPER_TOP * high;
  const canvas = surface(width, (PAPER_BOTTOM - PAPER_TOP) * high);
  const pen = canvas.getContext("2d");
  const at = (x, y) => [left + x * wide, top + y * high];
  pen.beginPath();
  pen.moveTo(...at(PAPER_LEFT, -0.045));
  pen.lineTo(...at(1.038, PAPER_TOP));
  pen.lineTo(...at(1.122, 0.738));
  pen.quadraticCurveTo(...at(1.15, 0.9), ...at(PAPER_RIGHT, 1.059));
  pen.quadraticCurveTo(...at(0.6, 1.075), ...at(0, PAPER_BOTTOM));
  pen.closePath();
  const shine = pen.createLinearGradient(...at(1, 0), ...at(0.2, 1));
  shine.addColorStop(0, "#67c068");
  shine.addColorStop(1, "#7bda7c");
  pen.fillStyle = shine;
  pen.fill();
  pen.lineWidth = Math.max(1.5, width / 200);
  pen.strokeStyle = "#16301c";
  pen.stroke();
  pen.drawImage(await trimmed(view, wide, high), left, top, wide, high);
  canvas.className = "note";
  return canvas;
}

function put(box, left, top) {
  box.style.left = `${left}px`;
  box.style.top = `${top}px`;
  return box;
}

async function drawEffects({ blessing, curse, cursedToo, note }) {
  const main = blessing || curse;
  const card = note ? 156 : cursedToo ? 170 : main ? 208 : WIDE;
  const below = main || cursedToo;
  const parts = [];
  if (note) {
    const paper = put(await drawNote(note, WIDE - card - 2), card + 9, below ? 4 : (WIDE - card) / 2 + 4);
    paper.addEventListener("click", () => openNote(note));
    parts.push(paper);
  }
    if (main) {
    const high = cursedToo ? 76 : Math.min(WIDE - card - 14, 110);
    const one = put(await trimmed(main, WIDE, high), 0, card + 14);
    if (blessing) one.addEventListener("click", () => game.tell("blessing"));
    parts.push(one);
  }
  if (cursedToo) parts.push(put(await trimmed(cursedToo, WIDE, 42), 0, card + 14 + (main ? 80 : 30)));
  const page = at("blueprint");
  page.classList.toggle("marked", parts.length > 0);
  page.style.setProperty("--card", `${card}px`);
  page.style.setProperty("--down", `${below ? 0 : (WIDE - card) / 2}px`);
  page.style.setProperty("--right", `${note ? 0 : (WIDE - card) / 2}px`);
  at("effects").replaceChildren(...parts);
}

async function drawMarks(news) {
  const [pieces, signs, figure, icons] = await Promise.all([
    Promise.all(Array.from({ length: news.letters }, () => trimmed(news.letter, 40, 22))),
    Promise.all(news.sigils.map(one => trimmed(one, 22, 40))),
    news.chess ? trimmed(news.chess, 168, 44) : null,
    drawAdded(news.additions, news.sign),
  ]);
  await drawEffects(news);
  added = icons;
  at("letters").replaceChildren(...pieces);
  at("sigils").replaceChildren(...signs);
  at("chess").replaceChildren(...figure ? [figure] : []);
  if (news.dares) at("dares").replaceChildren(await trimmed(news.dares, 152, 26));
  at("dares").hidden = !news.dares;
  if (item === NOWHERE) at("about").replaceChildren(...added ? [added] : []);
}

function open(box) {
  at("sheet").replaceChildren(box);
  at("sheet").hidden = false;
}

async function openSheet(kind, view, width, height) {
  const box = element(kind);
  box.append(await trimmed(view, width, height));
  open(box);
}

async function openNote(view) { open(await drawNote(view, 510)); }

async function openAdditions(all) {
  const box = element("additions");
  box.append(...await Promise.all(all.map(one => trimmed(one, 200, 200))));
  open(box);
}

async function drawDirectory({ chapter: now, first, outer, rooms }) {
  chapter = now;
  const strips = titles.flatMap((title, k) => k < titles.length - 1 || outer ? [[title, k]] : []).map(async ([title, k]) => {
    const strip = document.createElement("button");
    strip.className = k === chapter ? "strip picked" : "strip";
    strip.append(await label("", title, "serif", 30, "#000"));
    if (k === chapter) strip.append(await arrow());
    strip.addEventListener("click", () => game.tell(`chapter ${k}`));
    return strip;
  });
  const plans = rooms.map(async (name, k) => {
    if (name) return image(name);
    const number = first + k;
    const box = element("unknown");
    if (number <= 46) box.append(await words(String(number).padStart(3, "0"), "serif", 62, "#151c21"));
    return box;
  });
  const [all, cards] = await Promise.all([Promise.all(strips), Promise.all(plans)]);
  await swap(at("plans"), cards);
  at("chapters").replaceChildren(...all);
  show("directory");
}

async function drawPast({ day, name, counts, rooms, empty, house }) {
  const button = async (sign, left, action) => {
    const box = document.createElement("button");
    box.style.left = `${left}px`;
    box.append(await label("", sign, "back", 62, "#fff"));
    box.addEventListener("click", action);
    return box;
  };
  const building = await draw(house, 580, 280, 172, true);
  building.className = "house";
  const grid = element("grid");
  rooms.forEach((plan, tile) => grid.append(place(image(plan, plan === empty ? "empty" : ""), tile, PAST_CELL)));
  const parts = [building, element("rule", { top: "493px" }), element("rule", { top: "784px" }), grid];
  parts.push(...await Promise.all([
    label("title", day ? `Day ${day + 1}` : "Day One", "day", 62, "#fff"),
    label("name", "MT. HOLLY", "modern", 50, "#d1d1d1"),
    label("subtitle", name.toUpperCase(), "note", 42, "#5ca3c2"),
    ...COUNTS.map((text, k) => label("count", text, "modern", 30, "#bababa", { top: `${526 + k * 45}px` })),
    ...counts.map((number, k) => label("data", String(number), "data", 36, "#5ca3c2", { top: `${526 + k * 45}px` })),
    button(">>", 1060, () => day + 1 < state.days ? game.tell(`day ${day + 1}`) : show("blueprint")),
    ...day ? [button("<<", 720, () => game.tell(`day ${day - 1}`))] : [],
  ]));
  await swap(at("past"), parts);
  show("past");
}

async function drawAbout(which, about) {
  const text = await draw(about, 406, 84, 27 / about.size);
  if (which === item) at("about").replaceChildren(text);
}

function point([x, y, facing, tile]) {
  at("me").hidden = tile === NOWHERE;
  const across = CELL / ROOM, down = Math.min(ROWS * CELL - 22, (ROWS - 0.5) * CELL - (y - FIRST) * across);
  at("me").style.transform = `translate(${CELL / 2 + (x - FIRST) * across}px, ${down}px) rotate(${facing - 90}deg)`;
  if (tile === NOWHERE || tile === here) return;
  here = tile;
  if (state) turn = turn.then(drawMap);
}

function heard(text) {
  const news = JSON.parse(text);
  if (news.me) return point(news.me);
  turn = turn.then(async () => {
    if (news.setup) await setUp(news.setup);
    if (news.blueprint) await drawBlueprint(news.blueprint);
    if (news.directory) await drawDirectory(news.directory);
    if (news.past) await drawPast(news.past);
    if (news.marks) await drawMarks(news.marks);
    if (news.sheet) await openSheet(news.sheet.kind, news.sheet.view, 470, news.sheet.kind === "dares" ? 640 : 420);
    if (news.about) await drawAbout(news.item, news.about);
  });
}

at("map").addEventListener("click", event => {
  const edge = at("map").getBoundingClientRect();
  const tile = (ROWS - 1 - Math.floor((event.clientY - edge.top) / CELL)) * COLUMNS + Math.floor((event.clientX - edge.left) / CELL);
  room = state.rooms[tile] && tile !== room ? tile : NOWHERE;
  turn = turn.then(drawMap);
});
at("earlier").addEventListener("click", () => state.days && game.tell(`day ${state.days - 1}`));
at("toRooms").addEventListener("click", () => game.tell(`chapter ${chapter}`));
at("dares").addEventListener("click", () => game.tell("dares"));
at("sheet").addEventListener("click", () => at("sheet").hidden = true);
at("leave").addEventListener("click", () => show("blueprint"));
game.tell("hello");
