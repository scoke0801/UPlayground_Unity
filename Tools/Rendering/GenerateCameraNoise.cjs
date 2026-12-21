// 반복 경계를 포함한 64×64 void-and-cluster 순위표. 저장소 루트에서 node Tools/Rendering/GenerateCameraNoise.cjs 실행.
const size = 64, count = size * size;
const mask = new Uint8Array(count), energy = new Float64Array(count);
const ranks = new Uint8Array(count);
const kernel = [];
for (let y = -6; y <= 6; y++)
    for (let x = -6; x <= 6; x++)
        kernel.push([x, y, Math.exp(-(x*x+y*y)/(2*1.5*1.5))]);

function setPixel(i, value) {
    mask[i] = value;
    for (const [dx, dy, weight] of kernel) {
        const x = ((i % size) + dx + size) % size;
        const y = (Math.floor(i / size) + dy + size) % size;
        energy[y * size + x] += value ? weight : -weight;
    }
}

function pick(occupied) {
    let best = -1;
    for (let i = 0; i < count; i++)
        if (mask[i] === occupied && (best < 0 ||
            (occupied ? energy[i] > energy[best] : energy[i] < energy[best])))
            best = i;
    return best;
}

const seedCount = Math.floor(count / 10);
let seed = 12345;
for (let i = 0; i < seedCount;) {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
    const index = seed >>> 20;
    if (!mask[index]) { setPixel(index, 1); i++; }
}
while (true) {
    const cluster = pick(1);
    setPixel(cluster, 0);
    const hole = pick(0);
    setPixel(hole, 1);
    if (cluster === hole) break;
}
const initial = mask.slice();
for (let i = seedCount - 1; i >= 0; i--) {
    const index = pick(1);
    ranks[index] = i >> 4;
    setPixel(index, 0);
}
for (let i = 0; i < count; i++) if (initial[i]) setPixel(i, 1);
for (let i = seedCount; i < count; i++) {
    const index = pick(0);
    ranks[index] = i >> 4;
    setPixel(index, 1);
}
require('node:fs').writeFileSync('Assets/Resources/Rendering/CameraBlueNoise.bytes', ranks);
