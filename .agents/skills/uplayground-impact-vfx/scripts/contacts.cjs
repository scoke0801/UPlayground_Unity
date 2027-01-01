// 저장소의 텍스트 직렬화 파일만 읽는다. GUID와 긴 fileID는 문자열로 유지한다.
const fs = require('node:fs');
const path = require('node:path');
const project = path.resolve(__dirname, '../../../..');
const read = file => fs.readFileSync(file, 'utf8');
const problems = [];
const lab = path.join(project, 'Assets/03.Prefabs/Effects/ImpactLab');
const contactDir = path.join(project, 'Assets/10.Datas/Combat/Contact');
const abilityDir = path.join(project, 'Assets/10.Datas/Ability/Player/Signature');
const filter = process.argv[2]?.toLowerCase();
const files = (dir, ext) => fs.readdirSync(dir).filter(f => f.endsWith(ext)).sort().map(f => path.join(dir, f));

function guid(file) {
    const id = read(file + '.meta').match(/^guid: ([0-9a-f]{32})\s*$/m)?.[1];
    if (!id) throw new Error('GUID 확인 필요 ' + file);
    return id;
}

function field(text, key) {
    return text.match(new RegExp('^  ' + key + ': *([^\\r\\n]*)', 'm'))?.[1]?.trim();
}

const prefabs = new Map();
for (const file of files(lab, '.prefab')) {
    const name = path.basename(file, '.prefab');
    const nodes = read(file).split(/^--- !u!/m);
    const root = nodes.find(s => s.startsWith('4 &') && /^  m_Father: \{fileID: 0\}/m.test(s));
    const id = root?.match(/^  m_GameObject: \{fileID: (-?\d+)\}/m)?.[1];
    const key = guid(file);
    if (prefabs.has(key)) problems.push(name + ' 프리팹 GUID 중복');
    if (!id || !nodes.some(s => s.startsWith('198 &') && field(s, 'm_GameObject') === '{fileID: ' + id + '}'))
        problems.push(name + ' 루트 ParticleSystem 확인 필요');
    prefabs.set(key, { name, id, used: false });
}

const contacts = new Map();
for (const file of files(contactDir, '.asset')) {
    const data = read(file);
    const name = path.basename(file, '.asset');
    function resolve(slot) {
        const ref = field(data, slot);
        if (!ref || ref === '{fileID: 0}') return '-';
        const fx = prefabs.get(ref.match(/guid: ([a-f0-9]{32})/)?.[1]);
        if (!fx) return '폴더 외 또는 미확인';
        if (ref.match(/fileID: (-?\d+)/)?.[1] !== fx.id) problems.push(name + ' ' + slot + ' 루트 fileID 불일치');
        fx.used = true;
        return fx.name;
    }
    const base = resolve('particles');
    const haft = resolve('haftParticles');
    if (base === '-') problems.push(name + ' 기본 효과 없음');
    const key = guid(file);
    if (contacts.has(key)) problems.push(name + ' 접촉 설정 GUID 중복');
    contacts.set(key, { name, base, haft, scale: field(data, 'particleScale'), ground: field(data, 'groundImpact') === '1',
        camera: field(data, 'faceCamera') === '1', abilities: new Set() });
}
for (const file of files(abilityDir, '.asset')) {
    for (const hit of read(file).matchAll(/^ +contactFeedback: \{[^}]*guid: ([a-f0-9]{32})/gm))
        contacts.get(hit[1])?.abilities.add(path.basename(file, '.asset'));
}

console.log(['설정', '기본', '창대', '배율', '정렬', 'Ability 파일 수'].join('\t'));
let matches = 0;
for (const c of contacts.values()) {
    const names = [c.name, c.base, c.haft, ...c.abilities];
    if (filter && !names.some(v => v.toLowerCase().includes(filter))) continue;
    ++matches;
    const flags = [c.ground && '발 높이', c.camera && '카메라 정렬'].filter(Boolean).join(' · ');
    console.log([c.name, c.base, c.haft, c.scale, flags, c.abilities.size].join('\t'));
    if (filter && c.abilities.size) console.log('  ' + [...c.abilities].join(', '));
}
const unused = [...prefabs.values()].filter(p => !p.used);
console.log('전체 Contact에서 참조된 ImpactLab 프리팹 ' + (prefabs.size - unused.length) + '/' + prefabs.size);
if (unused.length) console.log('Contact 직접 참조 없음  ' + unused.map(p => p.name).join(', '));
if (!matches) problems.push('일치하는 접촉 설정 없음');
for (const problem of problems) console.error(problem);
if (problems.length) process.exitCode = 1;
