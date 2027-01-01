const pictures = {};

function picture(name) {
  return pictures[name] ??= new Promise(done => {
    const image = new Image();
    image.onload = () => done(image);
    image.onerror = () => done(null);
    image.src = `pictures/${name}.png`;
  });
}

function surface(width, height) {
  const canvas = document.createElement("canvas");
  canvas.width = Math.max(1, Math.ceil(width));
  canvas.height = Math.max(1, Math.ceil(height));
  return canvas;
}

function letter(sheet, depth, [x, y, width, height], [left, top, wide, high], color, line = 0, weight = 0) {
  const canvas = surface(wide + left % 1, high + top % 1);
  const pen = canvas.getContext("2d", { willReadFrequently: true });
  pen.drawImage(sheet, x, y, width, height, left % 1, top % 1, wide, high);
  const seen = pen.getImageData(0, 0, canvas.width, canvas.height);
  const sharp = wide / width * depth * 1.6;
  const inside = (distance, edge) => Math.min(1, Math.max(0, (distance - edge) * sharp + 0.5));
  for (let k = 3; k < seen.data.length; k += 4) {
    const distance = seen.data[k] / 255 + weight;
    seen.data[k] = 255 * (line ? inside(distance, 0.5 - line / 2) * (1 - inside(distance, 0.5 + line / 2)) : inside(distance, 0.5));
  }
  pen.putImageData(seen, 0, 0);
  pen.globalCompositeOperation = "source-in";
  pen.fillStyle = color;
  pen.fillRect(0, 0, canvas.width, canvas.height);
  return canvas;
}

async function write(text, { font, size, color, gap = 0, line = 0 }) {
  const sheet = await picture(font.picture);
  const scale = size / font.size, edge = font.depth;
  let at = edge * scale;
  const placed = [];
  for (const one of text) {
    const [x, y, width, height, left, top, advance] = font.letters[one.codePointAt(0)] ?? font.letters[32] ?? [0, 0, 0, 0, 0, 0, font.size / 4];
    if (width) placed.push([[x - edge, sheet.height - y - height - edge, width + 2 * edge, height + 2 * edge], [at + (left - edge) * scale, (font.top - top) * scale, (width + 2 * edge) * scale, (height + 2 * edge) * scale]]);
    at += advance * scale + gap;
  }
  const canvas = surface(at - gap + edge * scale, (font.top - font.bottom + 2 * edge) * scale);
  const pen = canvas.getContext("2d");
  for (const [from, to] of placed) pen.drawImage(letter(sheet, edge, from, to, color, line, font.weight), Math.floor(to[0]), Math.floor(to[1]));
  canvas.className = "written";
  return canvas;
}

async function sign(text, font, size, color) {
  const sheet = await picture(font.picture);
  const [x, y, width, height] = font.letters[text.codePointAt(0)];
  const edge = font.depth, scale = size / font.size, wide = width + 2 * edge, high = height + 2 * edge;
  return letter(sheet, edge, [x - edge, sheet.height - y - height - edge, wide, high], [0, 0, wide * scale, high * scale], color, 0, font.weight);
}

function tinted(sheet, color) {
  const canvas = surface(sheet.width, sheet.height);
  const pen = canvas.getContext("2d");
  pen.drawImage(sheet, 0, 0);
  pen.globalCompositeOperation = "multiply";
  pen.fillStyle = color;
  pen.fillRect(0, 0, canvas.width, canvas.height);
  pen.globalCompositeOperation = "destination-in";
  pen.drawImage(sheet, 0, 0);
  return canvas;
}

async function draw({ pictures: shapes = [], texts = [] }, width, height, most, low = false) {
  const points = shapes.flatMap(([, x, y, ax, ay, bx, by]) => [[x, y], [ax, ay], [bx, by], [ax + bx - x, ay + by - y]]);
  for (const { glyphs } of texts) for (const [, , , , x, y, ax, ay] of glyphs) points.push([x, y], [ax, ay]);
  const canvas = surface(width, height);
  if (!points.length) return canvas;
  const sides = [0, 1].flatMap(k => [Math.min(...points.map(p => p[k])), Math.max(...points.map(p => p[k]))]);
  const [left, right, top, bottom] = sides;
  const scale = Math.min(most, width / (right - left), height / (bottom - top));
  const x0 = (width - (left + right) * scale) / 2, y0 = low ? height - bottom * scale : (height - (top + bottom) * scale) / 2;
  const sheets = await Promise.all([...shapes.map(one => one[0] && picture(one[0])), ...texts.map(one => picture(one.picture))]);
  const pen = canvas.getContext("2d");
  shapes.forEach(([name, x, y, ax, ay, bx, by, tint = "#ffffff"], k) => {
    if (name && !sheets[k]) return;
    pen.setTransform((ax - x) * scale, (ay - y) * scale, (bx - x) * scale, (by - y) * scale, x0 + x * scale, y0 + y * scale);
    pen.fillStyle = tint;
    if (!name) pen.fillRect(0, 0, 1, 1);
    else pen.drawImage(tint === "#ffffff" ? sheets[k] : tinted(sheets[k], tint), 0, 0, 1, 1);
  });
  pen.resetTransform();
  texts.forEach(({ depth, color, glyphs }, k) => {
    const sheet = sheets[shapes.length + k];
    for (const [u, v, u1, v1, x, y, x1, y1] of glyphs) {
      const from = [u * sheet.width, (1 - v) * sheet.height, (u1 - u) * sheet.width, (v - v1) * sheet.height];
      const to = [x0 + x * scale, y0 + y * scale, (x1 - x) * scale, (y1 - y) * scale];
      pen.drawImage(letter(sheet, depth, from, to, color), Math.floor(to[0]), Math.floor(to[1]));
    }
  });
  return canvas;
}

function edges(canvas) {
  const { width, height } = canvas;
  const seen = canvas.getContext("2d").getImageData(0, 0, width, height).data;
  let left = width, right = 0, top = height, bottom = 0;
  for (let k = 3; k < seen.length; k += 4) {
    if (seen[k] < 24) continue;
    const x = (k >> 2) % width, y = Math.floor((k >> 2) / width);
    left = Math.min(left, x);
    right = Math.max(right, x + 1);
    top = Math.min(top, y);
    bottom = Math.max(bottom, y + 1);
  }
  return [left, top, right - left, bottom - top];
}

async function trimmed(view, width, height) {
  const [, , wide, high] = edges(await draw(view, width, height, Infinity));
  const grown = Math.max(1, Math.min(width / wide, height / high));
  const whole = await draw(view, width * grown, height * grown, Infinity);
  const [left, top, across, down] = edges(whole);
  const canvas = surface(width, height);
  canvas.getContext("2d").drawImage(whole, left, top, across, down, (width - across) / 2, (height - down) / 2, across, down);
  return canvas;
}
