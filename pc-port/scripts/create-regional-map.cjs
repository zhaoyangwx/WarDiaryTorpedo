// Rasterize Natural Earth v5.1.2 1:10m land, ports and populated places. Coastal
// depth tiers are a gameplay approximation based on distance to land.
const fs = require('node:fs');
const path = require('node:path');
const { createHash } = require('node:crypto');
const global = process.argv.includes('--global');
const globalSourceHashes = {
  land: '5d81dd021de972c1d3a9e3528c310b5b8949180576110b9669401f08877bb8f4',
  populated_places_simple: '10f56a05651e35c695f3001d7b2fe0208404e0104e0ab89c99853f35cda7f451',
  populated_places: '9b8e3de09048ef00dfc70357dbb9fa324493f214b5e0ae4daf1aa79a8d10116b',
  ports: '5d0a2426d78a1ae584827e0bf9c5a64c621206540bc6d4eb3347395920081da2',
};
function source(name) {
  const bytes = fs.readFileSync(path.resolve(__dirname, '../../work/ne-' + name + '.geojson'));
  if (global && createHash('sha256').update(bytes).digest('hex') !== globalSourceHashes[name])
    throw new Error(`Natural Earth v5.1.2 input hash mismatch: ${name}`);
  return JSON.parse(bytes);
}
const doubling = global || process.argv.includes('--double-southeast');
const extending = doubling || process.argv.includes('--southeast');
const directory = path.resolve(__dirname, '../content/regions');
const oldStem = 'bay-andaman-malacca';
const stem = global ? 'world' : extending ? 'bay-andaman-southeast' : oldStem;
const baseStem = doubling ? 'bay-andaman-southeast' : oldStem;
const outputDirectory = process.argv.find(arg => arg.startsWith('--output='))?.slice(9) ?? directory;
const chineseCities = global ? new Map(source('populated_places').features
  .map(({ properties: p }) => p)
  .filter(p => ['CHN', 'TWN', 'HKG', 'MAC'].includes(p.ADM0_A3))
  .map(p => [p.NE_ID, p.NAME_ZH])) : new Map();
const chinesePorts = new Map(Object.entries({
  Tianjin: '天津', Dalian: '大连', Qingdao: '青岛', Shanghai: '上海', Ningbo: '宁波',
  Yantai: '烟台', Lianyungang: '连云港', Qinhuangdao: '秦皇岛', Yingkou: '营口',
}));
// The upper St. Lawrence is too narrow at this scale for naval patrol loops.
const inlandPorts = new Set(['Montreal', 'Trois-Rivieres (Three Rivers)', 'Sorel']);
const prior = extending ? fs.readFileSync(path.join(directory, baseStem + '.dat')) : null;
const priorHeader = global ? 5 : 3;
const priorColumns = (global ? prior.readUInt16BE(1) : prior?.[0]) ?? 0, priorRows = prior?.readUInt16BE(priorHeader - 2) ?? 0;
const columns = global ? 2401 : doubling ? 351 : extending ? 236 : 176;
const rows = global ? 1201 : doubling ? 353 : extending ? 226 : 152, w = columns * 2, h = rows * 2;
const westColumns = global ? 1727 : 0, priorLeft = westColumns * 2;
const northRows = global ? 403 : doubling ? 50 : 0, priorTop = northRows * 2;
if (prior && (prior.length !== priorHeader + priorColumns * priorRows || priorColumns + westColumns >= columns || priorRows + northRows >= rows))
  throw new Error('Invalid source chart for the southeast extension.');
const west = 79 - westColumns * .15, north = (global ? 29.5 : 22) + northRows * .15, sampleDegrees = .075;
const depth = new Uint8Array(w * h);
// Scanline fill: intersect each coastline ring with the sample latitude,
// then fill alternating intervals. Interior rings retain their holes.
for (const feature of source('land').features) {
  const polygons = feature.geometry.type === 'Polygon' ? [feature.geometry.coordinates] : feature.geometry.coordinates;
  for (const rings of polygons) {
    if (!rings[0].some(([x]) => x >= west) || !rings[0].some(([x]) => x <= west + w * sampleDegrees) ||
        !rings[0].some(([, y]) => y <= north) || !rings[0].some(([, y]) => y >= north - h * sampleDegrees)) continue;
    let minLatitude = Infinity, maxLatitude = -Infinity;
    for (const [, latitude] of rings[0]) {
      minLatitude = Math.min(minLatitude, latitude);
      maxLatitude = Math.max(maxLatitude, latitude);
    }
    for (let y = Math.max(0, Math.floor((north - maxLatitude) / sampleDegrees));
      y <= Math.min(h - 1, Math.ceil((north - minLatitude) / sampleDegrees)); y++) {
      const latitude = north - y * sampleDegrees;
      const cross = [];
      for (const ring of rings) for (let i = 1; i < ring.length; i++) {
        const [a, b] = ring[i - 1], [c, d] = ring[i];
        if ((b > latitude) !== (d > latitude)) cross.push(a + (c - a) * (latitude - b) / (d - b));
      }
      cross.sort((a,b) => a-b);
      for (let i = 0; i + 1 < cross.length; i += 2) {
        const start = Math.max(0, Math.ceil((cross[i] - west) / sampleDegrees));
        const end = Math.min(w, Math.ceil((cross[i+1] - west) / sampleDegrees));
        for (let x = start; x < end; x++) depth[x * h + y] = 3;
      }
    }
  }
}
// Register the original chart at whole tiles. It uses a compressed local
// geography, so preservation takes priority over exact longitude alignment.
const original = fs.readFileSync(path.resolve(__dirname, '../content/original/be.dat'));
const originalColumns = original[0], originalRows = original.readUInt16BE(1);
const left = 86 * 2 + priorLeft, top = (36 + (global ? 50 : 0)) * 2 + priorTop;
const right = left + originalColumns * 2 - 1, bottom = top + originalRows * 2 - 1;
function originalDepth(x, y) {
  x -= left;
  y -= top;
  const packed = original[3 + Math.floor(x / 2) * originalRows + Math.floor(y / 2)];
  return packed >> (6 - (y % 2) * 4 - (x % 2) * 2) & 3;
}
function signedDistance(sample, x, y, radius) {
  const value = sample(x, y);
  let best = radius * radius;
  for (let dx = -radius; dx <= radius; dx++) for (let dy = -radius; dy <= radius; dy++) {
    const square = dx * dx + dy * dy;
    if (square < best && sample(x + dx, y + dy) !== value) best = square;
  }
  return (value ? 1 : -1) * Math.sqrt(best);
}
const schematic = depth.slice();
const schematicLand = (x, y) => schematic[Math.max(0, Math.min(w - 1, x)) * h + Math.max(0, Math.min(h - 1, y))] === 3;
const insetLand = (x, y) => originalDepth(Math.max(left, Math.min(right, x)), Math.max(top, Math.min(bottom, y))) === 3;
const seam = 24;
for (let x = Math.max(0, left - seam); x <= Math.min(w - 1, right + seam); x++)
  for (let y = Math.max(0, top - seam); y <= Math.min(h - 1, bottom + seam); y++) {
    const dx = Math.max(left - x, 0, x - right), dy = Math.max(top - y, 0, y - bottom);
    const distance = Math.hypot(dx, dy);
    if (distance === 0) depth[x * h + y] = originalDepth(x, y) === 3 ? 3 : 0;
    else if (distance < seam) {
      const t = distance / seam;
      const blend = t * t * (3 - 2 * t);
      const edge = signedDistance(insetLand, x, y, 10);
      const outer = signedDistance(schematicLand, x, y, 10);
      depth[x * h + y] = edge * (1 - blend) + outer * blend > 0 ? 3 : 0;
    }
  }
const inOriginal = (x, y) => x >= left && x <= right && y >= top && y <= bottom;
// Remove one-sample spikes and close tiny notches on the imported coastline.
const rawLand = depth.slice();
for (let x = 1; x < w - 1; x++) for (let y = 1; y < h - 1; y++) {
  if (inOriginal(x, y)) continue;
  let neighbours = 0;
  for (let dx = -1; dx <= 1; dx++) for (let dy = -1; dy <= 1; dy++)
    if ((dx || dy) && rawLand[(x + dx) * h + y + dy]) neighbours++;
  if (neighbours <= 2) depth[x * h + y] = 0;
  if (neighbours >= 6) depth[x * h + y] = 3;
}
if (!doubling) {
// Keep Singapore distinct from Johor, with a navigable strait on both sides.
// Rasterized at 0.075°, the surrounding shoals and islets are too fragmented.
for (let x = 325; x <= 348; x++) for (let y = 276; y <= 285; y++)
  depth[x * h + y] = 0;
for (const [y, start, end] of [[277, 329, 331], [278, 327, 334], [279, 327, 335],
  [280, 328, 334], [281, 330, 332], [279, 341, 344], [280, 340, 346],
  [281, 340, 346], [282, 341, 345], [283, 342, 344]])
  for (let x = start; x <= end; x++) depth[x * h + y] = 3;
// Round the northeastern point of Sumatra where the Singapore inset was
// cleared. Define a continuous bank across the cut instead of a one-cell spur.
const sumatraPoint = [318, 319, 321, 322, 324, 326, 327, 328, 328, 327, 326, 326, 327, 328, 329, 329];
for (const [row, edge] of sumatraPoint.entries())
  for (let x = 315; x <= 332; x++) depth[x * h + 283 + row] = x <= edge ? 3 : 0;
// Simplify the Chao Phraya mouth at the Bangkok dock. Keep a continuous
// bank behind the quay and leave its southern mouth open.
for (let x = 291; x <= 293; x++) depth[x * h + 114] = 3;
for (let x = 289; x <= 293; x++) depth[x * h + 115] = 3;
// Keep the southeast harbour entrance clear of the old bank.
for (let y = 56; y <= 57; y++)
  for (let x = 57; x <= 59; x++) depth[x * h + y] = 0;
// Cut entrances into the existing shores for the two four-tile harbour plans.
// Colombo opens west, Chennai is the mirrored plan and opens east.
for (let y = 201; y <= 203; y++) {
  depth[12 * h + y] = 0;
  depth[13 * h + y] = 0;
}
for (let y = 119; y <= 121; y++) depth[16 * h + y] = 0;
// Open Trincomalee's bay to the east of the new two-tile-wide quay.
for (let y = 179; y <= 182; y++)
  for (let x = 31; x <= 34; x++) depth[x * h + y] = 0;
for (let y = 180; y <= 181; y++) depth[30 * h + y] = 0;
for (let y = 219; y <= 221; y++) depth[286 * h + y] = 0;
// Make the shore continuous behind the northwest corner of each dock.
for (const [x, y] of [[13, 210], [14, 211], [306, 262], [308, 263]])
  depth[x * h + y] = 3;
// The southwest dock tile is deliberately absent. Cut away the shore
// samples that would otherwise project into this opening from the east.
for (const [left, top] of [[14, 212], [308, 264]])
  for (let x = left; x <= left + 2; x++)
    for (let y = top; y <= top + 2; y++) depth[x * h + y] = 0;
// Remove the little point of land beneath Galle's southeast quay.
for (const x of [20, 21]) depth[x * h + 214] = 0;
// A fully land-covered tile has no shore overlay in the original renderer.
// Close sub-tile water gaps before such a tile is drawn as solid ground.
for (let x = 0; x < w - 2; x += 2) for (let y = 0; y < h - 2; y += 2) {
  if (![0, 2].every(dx => [0, 2].every(dy => depth[(x + dx) * h + y + dy] === 3))) continue;
  for (let dx = 0; dx <= 2; dx++) for (let dy = 0; dy <= 2; dy++)
    if (!inOriginal(x + dx, y + dy)) depth[(x + dx) * h + y + dy] = 3;
}
}
if (prior) {
  const edgeX = priorColumns * 2 - 1, edgeY = priorRows * 2 - 1;
  const oldLand = (x, y) => {
    x = Math.max(0, Math.min(edgeX, x - priorLeft)); y = Math.max(0, Math.min(edgeY, y - priorTop));
    return (prior[priorHeader + (x >> 1) * priorRows + (y >> 1)] >> (6 - (x % 2) * 2 - (y % 2) * 4) & 3) === 3;
  };
  const unsigned = depth.slice(), newLand = (x, y) => {
    x = Math.max(0, Math.min(w - 1, x)); y = Math.max(0, Math.min(h - 1, y));
    return unsigned[x * h + y] === 3;
  };
  for (let x = Math.max(0, priorLeft - 10); x < Math.min(w, priorLeft + edgeX + 11); x++)
    for (let y = Math.max(0, priorTop - 10); y < Math.min(h, priorTop + edgeY + 11); y++) {
    const distance = Math.hypot(Math.max(0, priorLeft - x, x - priorLeft - edgeX), Math.max(0, priorTop - y, y - priorTop - edgeY));
    if (distance === 0) depth[x * h + y] = oldLand(x, y) ? 3 : 0;
    else if (distance < 10) {
      const blend = distance / 10;
      depth[x * h + y] = signedDistance(oldLand, x, y, 6) * (1 - blend) +
        signedDistance(newLand, x, y, 6) * blend > 0 ? 3 : 0;
    }
  }
}
const land = depth.slice();
for (let x = 0; x < w; x++) for (let y = 0; y < h; y++) {
  if (land[x * h + y]) continue;
  let nearest = 10;
  for (let dx = -3; dx <= 3; dx++) for (let dy = -3; dy <= 3; dy++)
    if (x + dx >= 0 && x + dx < w && y + dy >= 0 && y + dy < h && land[(x + dx) * h + y + dy])
      nearest = Math.min(nearest, dx * dx + dy * dy);
  depth[x * h + y] = nearest <= 1 ? 2 : nearest <= 9 ? 1 : 0;
}
const header = columns > 255 ? 5 : 3;
const output = Buffer.alloc(header + columns * rows);
if (header === 5) output.writeUInt16BE(columns, 1);
else output[0] = columns;
output.writeUInt16BE(rows, header - 2);
for (let x = 0; x < columns; x++) for (let y = 0; y < rows; y++) {
  const i = 2 * x * h + 2 * y;
  output[header + x * rows + y] = depth[i] << 6 | depth[i + h] << 4 | depth[i + 1] << 2 | depth[i + h + 1];
}
// Restore the exact packed depth values, including the original shallows.
for (let x = 0; x < originalColumns; x++)
  original.copy(output, header + (left / 2 + x) * rows + top / 2,
    3 + x * originalRows, 3 + (x + 1) * originalRows);
if (prior)
  for (let x = 0; x < priorColumns; x++)
    prior.copy(output, header + (x + westColumns) * rows + northRows,
      priorHeader + x * priorRows, priorHeader + (x + 1) * priorRows);
fs.mkdirSync(outputDirectory, { recursive: true });
fs.writeFileSync(path.join(outputDirectory, stem + '.dat'), output);
const previousPlaces = prior ? JSON.parse(fs.readFileSync(path.join(directory, baseStem + '.places.json'), 'utf8').replace(/^\uFEFF/, ''))
  .map(p => ({ ...p, Position: { X: p.Position.X + westColumns * 24, Y: p.Position.Y + northRows * 24 }})) : [];
const places = previousPlaces.filter(p => !p.TileSprite);
const decorations = previousPlaces.filter(p => p.TileSprite);
const occupiedTiles = new Set(decorations.map(p => p.Position.Y / 24 * columns + p.Position.X / 24));
function addTile(name, x, y, sprite, overlayOnly = false, quarterTurns = 0, mirrorX = false) {
  const tile = { Name: name, Position: { X: x * 24, Y: y * 24 }, Port: false, TileSprite: sprite };
  if (overlayOnly) tile.OverlayOnly = true;
  if (quarterTurns) tile.QuarterTurns = quarterTurns;
  if (mirrorX) tile.MirrorX = true;
  decorations.push(tile);
  occupiedTiles.add(y * columns + x);
}
const landCorner = (x, y) => output[header + x * rows + y] >> 6 === 3;
function landMask(x, y) {
  return Number(landCorner(x, y)) + 2 * Number(landCorner(x + 1, y)) +
    4 * Number(landCorner(x, y + 1)) + 8 * Number(landCorner(x + 1, y + 1));
}
const originalLeft = left / 2, originalTop = top / 2;
const insideOriginal = (x, y) => x >= originalLeft && x < originalLeft + originalColumns &&
  y >= originalTop && y < originalTop + originalRows;
const insidePrior = (x, y) => prior && x >= westColumns && x < westColumns + priorColumns - 1 &&
  y >= northRows && y < northRows + priorRows - 1;
if (!prior) for (let x = 0; x < originalColumns - 1; x++)
  for (let y = 0; y < originalRows - 1; y++)
    if (x * y % 9 === 8 && landMask(originalLeft + x, originalTop + y) === 15)
      addTile('原版营地', originalLeft + x, originalTop + y, 337);
const originalHarbours = [
  [33, 3, 386], [34, 3, 387], [33, 4, 388], [34, 4, 389],
  [47, 44, 392], [48, 44, 391], [47, 45, 393], [48, 45, 390],
  [31, 88, 388], [32, 88, 390],
];
if (!prior) for (const [x, y, sprite] of originalHarbours)
  addTile('原版港口图块', originalLeft + x, originalTop + y, sprite);

// Choose a pier with the land on the same side as the rasterized shoreline.
// Port coordinates can lie in a bay or a river too narrow for this grid.
const pierByLandMask = new Map([[1, 387], [2, 390], [3, 392], [4, 389], [5, 387],
  [7, 387], [8, 390], [10, 390], [11, 390], [12, 393], [13, 389], [14, 393]]);
function locateTile(x, y, port) {
  let best, distance = port ? 3.5 : 2.5;
  for (let column = Math.max(0, Math.floor(x - distance)); column <= Math.min(columns - 2, x + distance); column++)
    for (let row = Math.max(0, Math.floor(y - distance)); row <= Math.min(rows - 2, y + distance); row++) {
      if (insideOriginal(column, row) || insidePrior(column, row) ||
          occupiedTiles.has(row * columns + column)) continue;
      const mask = landMask(column, row);
      const sprite = port ? pierByLandMask.get(mask) : mask === 15 ? 337 : undefined;
      const offset = Math.hypot(column + 0.5 - x, row + 0.5 - y);
      if (sprite && offset < distance) { distance = offset; best = { column, row, sprite }; }
    }
  return best;
}
const myeikTiles = [[392, 391], [393, 390]];
const yangonTiles = [[386, 387], [388, 389]];
const myeikUpperRight = [myeikTiles[0], [null, 390]];
const yangonUpperLeft = [yangonTiles[0], [388]];
// Anchor each harbour on its own shore. Full tiles are used for basins,
// while small exposed docks blend into the natural bank beneath them.
const portPlans = new Map([
  ['Singapore', { column: 164, row: 140, tiles: [yangonTiles[0]] }],
  ['Bangkok', { column: 144, row: 57, tiles: [yangonTiles[0]] }],
  ['Visakhapatnam', { column: 27, row: 27, tiles: yangonTiles }],
  ['Colombo', { column: 6, row: 100, tiles: myeikTiles }],
  ['Pondicherry', { column: 4, row: 67, tiles: yangonTiles }],
  ['Trincomalee', { column: 14, row: 89, tiles: [[386, null], yangonTiles[1]] }],
  ['Bassein', { column: 104, row: 34, tiles: myeikTiles }],
  ['Malacca', { column: 154, row: 131, tiles: myeikUpperRight, trimBase: true }],
  ['Songkhla', { column: 143, row: 98, tiles: yangonTiles }],
  ['Chennai', { column: 7, row: 59, tiles: yangonTiles }],
  ['Pulau Pinang', { column: 143, row: 109, tiles: myeikTiles }],
  ['Kakinada', { column: 21, row: 33, tiles: yangonTiles }],
  ['Galle', { column: 7, row: 105, tiles: myeikUpperRight, trimBase: true }],
  ['Kemaman', { column: 162, row: 118, tiles: yangonUpperLeft }],
]);
for (const [layer, port] of [['ports', true], ['populated_places_simple', false]]) {
  const features = source(layer).features.sort((a,b) => port
    ? a.properties.scalerank - b.properties.scalerank : b.properties.pop_max - a.properties.pop_max);
  for (const feature of features) {
    const [longitude, latitude] = feature.geometry.coordinates;
    const x = (longitude - west) / sampleDegrees, y = (north - latitude) / sampleDegrees;
    if (x < 1 || y < 1 || x >= w - 2 || y >= h - 2 ||
        insideOriginal(x / 2, y / 2) || insidePrior(x / 2, y / 2)) continue;
    if (!port && feature.properties.pop_max < 25000 && feature.properties.scalerank > 6) continue;
    const name = feature.properties.name;
    if (port && (name === 'Yangon' || name === 'Phnom Penh' || global && inlandPorts.has(name))) continue;
    const localized = global ? (port ? chinesePorts.get(name) : chineseCities.get(feature.properties.ne_id)) : null;
    const Name = localized || (name === 'Madras' ? 'Chennai' : name);
    const Position = Name === 'Singapore' && port ? { X: 331 * 12, Y: 281 * 12 } :
      { X: Math.round(x * 12), Y: Math.round(y * 12) };
    if (places.some(p => Math.hypot(p.Position.X - Position.X, p.Position.Y - Position.Y) <
      (port ? 100 : p.Port ? 42 : 36) || p.Name === Name && p.Port)) continue;
    const plan = port && !doubling && portPlans.get(Name);
    if (plan) {
      for (const [dy, row] of plan.tiles.entries())
        for (let dx = 0; dx < row.length; dx++) {
          const sprite = row[plan.mirror ? row.length - 1 - dx : dx];
          if (sprite == null) continue;
          const column = plan.column + dx, y = plan.row + dy;
          if (insideOriginal(column, y) || occupiedTiles.has(y * columns + column))
            throw new Error(`Port layout overlaps an existing tile: ${Name}`);
          addTile(Name, column, y, sprite, plan.overlay || plan.trimBase && sprite === 390, plan.turns, plan.mirror);
        }
      places.push({ Name, Position, Port: true });
      continue;
    }
    const tile = locateTile(x / 2, y / 2, port);
    if (port && !tile) continue;
    if (tile) {
      addTile(Name, tile.column, tile.row, tile.sprite, true);
    }
    places.push({ Name, Position, Port: port });
  }
}
if (!prior) for (const [Name, x, y] of [['仰光港',34,3],['墨吉港',47,44],['棉兰港',32,88]])
  places.push({ Name, Position: { X: (left / 2 + x) * 24, Y: (top / 2 + y) * 24 }, Port: true });
fs.writeFileSync(path.join(outputDirectory, stem + '.places.json'), JSON.stringify(places.concat(decorations), null, 2) + '\n');
console.log(`区域地名：港口 ${places.filter(p => p.Port).length}、城市 ${places.filter(p => !p.Port).length}、图块 ${decorations.length}`);
