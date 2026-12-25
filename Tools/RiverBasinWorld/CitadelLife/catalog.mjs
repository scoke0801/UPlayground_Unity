// node Tools/RiverBasinWorld/CitadelLife/catalog.mjs [CSV 디렉터리]
// Unity 조사본의 렌더러 행 수와 고유 원본 수를 구분한다. 입력 CSV는 보존한다.
import { createReadStream, createWriteStream } from 'node:fs';
import { rename, stat, writeFile } from 'node:fs/promises';
import { createHash } from 'node:crypto';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createInterface } from 'node:readline';
import { pipeline } from 'node:stream/promises';
import { createGzip, createGunzip } from 'node:zlib';
import assert from 'node:assert/strict';

const dir = process.argv[2] ?? fileURLToPath(new URL('../../../docs/work-status/evidence/citadel/', import.meta.url));
const guid = /^[0-9a-f]{32}$/i;

function stats() {
    return { rows: 0, grades: { A: 0, B: 0, C: 0, D: 0, '보류': 0 }, prefabs: new Set(), legacyRows: 0, legacy: new Set() };
}

function summary({ rows, grades, prefabs, legacyRows, legacy }) {
    return { rows, grades, uniquePrefabs: prefabs.size, legacyRows, uniqueLegacyGuids: legacy.size, legacyGuids: [...legacy].sort() };
}

// 헤더 뒤 모든 필드는 CitadelAssetAudit.Row가 따옴표로 감싼다. 내부의 쉼표, 개행, 이중 따옴표를 보존한다.
async function countRows(stream, file, totals) {
    const lines = createInterface({ input: stream, crlfDelay: Infinity });
    const local = stats();
    let header, record = '', quoted = false;
    for await (const line of lines) {
        if (!header) {
            header = line.replace(/^\uFEFF/, '').split(',');
            assert.equal(header.length, 22, file);
            assert.equal(header[1], '원본GUID', file);
            assert.equal(header[19], '구형GUID', file);
            assert.equal(header[20], '기술후보', file);
            continue;
        }
        record += line;
        for (let i = 0; i < line.length; i++) if (line[i] === '"') quoted = !quoted;
        if (quoted) {
            record += '\n';
            continue;
        }
        const fields = record.match(/"(?:[^"]|"")*"(?=,|$)/g);
        const location = file + ' 데이터 행 ' + (local.rows + 1);
        assert.equal(fields?.length, header.length, location);
        assert.equal(fields.join(','), record, location);
        const source = fields[1].slice(1, -1);
        const old = fields[19].slice(1, -1);
        const grade = fields[20].slice(1, -1);
        assert.match(source, guid, location);
        if (old) assert.match(old, guid, location);
        assert.ok(Object.hasOwn(local.grades, grade), location);
        for (const s of [local, totals]) {
            s.rows++;
            s.grades[grade]++;
            s.prefabs.add(source);
            if (old) {
                s.legacyRows++;
                s.legacy.add(old);
            }
        }
        record = '';
    }
    assert.ok(header && !quoted && record === '', file + ' CSV가 완결되지 않음');
    return summary(local);
}

async function compress(file, totals) {
    const input = join(dir, file);
    const archive = input + '.gz';
    const pending = archive + '.part';
    const before = await stat(input);
    const original = createHash('sha256');
    const restored = createHash('sha256');
    let result;
    await pipeline(createReadStream(input), async function* (source) {
        for await (const chunk of source) {
            original.update(chunk);
            yield chunk;
        }
    }, createGzip(), createWriteStream(pending));
    await pipeline(createReadStream(pending), createGunzip(), async stream => {
        stream.on('data', chunk => restored.update(chunk));
        result = await countRows(stream, file, totals);
    });
    const sha256 = original.digest('hex');
    assert.equal(restored.digest('hex'), sha256, file + ' 압축 복원 불일치');
    const after = await stat(input);
    assert.ok(before.size === after.size && before.mtimeMs === after.mtimeMs, file + ' 검사 중 입력 변경');
    await rename(pending, archive);
    return { file: file + '.gz', originalBytes: before.size, gzipBytes: (await stat(archive)).size, sha256, ...result };
}

const totals = stats();
const files = [];
for (let i = 0; i < 5; i++) {
    const result = await compress('catalog' + i + '.csv', totals);
    console.log(result.file, result.rows, '행 검증');
    files.push(result);
}
const target = join(dir, 'catalog.json');
await writeFile(target + '.part', JSON.stringify({ totals: summary(totals), files }, null, 2) + '\n');
await rename(target + '.part', target);
console.log(summary(totals));
