const PLACES = {
  FoggyMountains: [15.5, 25], CatsIsland: [58, 43], PortWindy: [43.5, 17], TropicalDunes: [88, 18],
  Hazelton: [71, 79], CrescentBay: [17, 68], SunnyShores: [67, 14],
};
const GRIDS = [[4, 112], [3, 230], [8, 122]];
const page = document.getElementById("page");
const tabs = document.getElementById("tabs");
const map = document.getElementById("map");
const remove = document.getElementById("remove");
const sections = [...document.querySelectorAll("section")];
let words = {};
let state = { stamps: [] };
let shown = 0;

function open(tab) {
  shown = tab;
  sections.forEach((section, k) => section.classList.toggle("shown", k === tab));
  [...tabs.children].forEach((button, k) => button.setAttribute("aria-selected", k === tab));
}

function stamp(name, category, place) {
  const button = document.createElement("button");
  const picture = document.createElement("img");
  picture.src = `pictures/${name}.png`;
  button.className = "stamp";
  button.dataset.name = name;
  button.append(picture);
  button.addEventListener("click", () => state.stamping && game.tell(`pick ${category} ${place}`));
  return button;
}

function drawMap(names) {
  map.replaceChildren();
  names.forEach((name, k) => {
    const place = state.places[k];
    const [x, y] = PLACES[place];
    const box = document.createElement("div");
    const label = document.createElement("span");
    box.className = "place";
    box.style.left = `${x / 100 * 1172 - 91}px`;
    box.style.top = `${y / 100 * 765 - 68}px`;
    box.style.setProperty("--stamp", "120px");
    label.textContent = words[place];
    box.append(stamp(name, 0, k), label);
    map.append(box);
  });
  const here = document.createElement("div");
  here.className = "here";
  here.textContent = words.here;
  map.append(here);
}

function drawWords() {
  document.querySelectorAll("[data-word]").forEach(part => part.textContent = words[part.dataset.word]);
  tabs.replaceChildren(...[0, 1, 2, 3].map(k => {
    const button = document.createElement("button");
    button.textContent = words[`tab${k}`];
    button.addEventListener("click", () => open(k));
    return button;
  }));
  open(shown);
}

function drawGrid(grid, k) {
  const names = state.stamps[k + 1];
  const [width, height] = k === 0 ? [492, 573] : [1070, 573];
  let [columns, size] = GRIDS[k];
  while (Math.ceil(names.length / columns) * size > height) size = Math.min(size, width / ++columns * 0.92);
  grid.style.setProperty("--columns", columns);
  grid.style.setProperty("--stamp", `${size}px`);
  grid.replaceChildren(...names.map((name, place) => stamp(name, k + 1, place)));
}

function drawStamps() {
  drawMap(state.stamps[0]);
  document.querySelectorAll(".grid").forEach(drawGrid);
}

function heard(text) {
  const news = JSON.parse(text);
  if (news.words) {
    words = news.words;
    drawWords();
    if (state.playing) drawStamps();
    return;
  }
  const before = state;
  state = news;
  page.hidden = !state.playing;
  if (!state.playing) return;
  if (JSON.stringify(before.stamps) !== JSON.stringify(state.stamps)) drawStamps();
  page.classList.toggle("stamping", state.stamping);
  page.classList.toggle("removing", state.removing);
  remove.textContent = state.removing ? words.stop : words.remove;
  document.getElementById("wheel").style.transform = `rotate(${state.clock}deg)`;
  document.querySelectorAll(".stamp").forEach(one => one.classList.toggle("picked", one.dataset.name === state.picked));
}

document.querySelectorAll("[data-wish]").forEach(button => button.addEventListener("click", () => game.tell(button.dataset.wish)));
document.querySelectorAll("[data-hold]").forEach(button => {
  let way = null;
  button.addEventListener("pointerdown", event => {
    button.setPointerCapture(event.pointerId);
    way = [0, 0];
    game.tell(`${button.dataset.hold} 1`);
  });
  button.addEventListener("pointermove", event => {
    if (!way || button.dataset.hold !== "parcel") return;
    if (!way[0] && !way[1]) requestAnimationFrame(() => {
      if (way) game.tell(`drag ${way[0]} ${way[1]}`);
      if (way) way = [0, 0];
    });
    way[0] += event.movementX;
    way[1] += event.movementY;
  });
  for (const end of ["pointerup", "pointercancel"]) button.addEventListener(end, () => {
    way = null;
    game.tell(`${button.dataset.hold} 0`);
  });
});
game.tell("hello");
