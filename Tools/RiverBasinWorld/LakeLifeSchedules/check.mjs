// 실행: node Tools/RiverBasinWorld/LakeLifeSchedules/check.mjs
// 저작 단계 참조 검사. 실제 작업점의 위치·차폐·이동·소품 접촉은 Unity에서 따로 검사한다.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';

const read = path => readFileSync(new URL(path, import.meta.url), 'utf8');
const assets = '../../../Assets/';
const world = assets + 'WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/';
const scene = read(world + 'Preview/RiverBasin4km.unity');
const {residents, points, _mapId, _isPlacementReady} = JSON.parse(read('routines.json'));
assert.equal(_mapId, 'RiverBasin4km');
assert.ok(scene.includes('_mapId: ' + _mapId));
assert.equal(_isPlacementReady, false, '실제 이동 경로 확인 전에는 일과를 켜지 않는다');
const unique = values => assert.equal(new Set(values).size, values.length, '중복 ID 또는 자리');
unique(residents.map(r => r.id));
for (const role of ['어부','생선상인','그물수리공','선박수리공','주막주인','요리사','운반인','경비','촌장','주민','구호소관리인','물신당관리인']) {
  assert.ok(residents.some(r => r.role === role), role);
}
unique(residents.map(r => r._startDelaySeconds));
unique(points.map(p => p.id));
unique(points.map(p => p.building + '/' + p.slot));
const sourceGuid = path => read(path + '.meta').match(/^guid: (\w+)/m)[1];
const instances = new Map();
for (const match of scene.matchAll(/^--- !u!1001 &(\d+)\r?\n([\s\S]*?m_SourcePrefab: [^\r\n]+)/gm)) {
  const body = match[2];
  const name = body.match(/propertyPath: m_Name\s+value: (LakeHouse_\d\d_\d\d)\s/);
  if (!name && !residents.some(r => r.sceneInstanceId === Number(match[1]))) continue;
  const key = name ? name[1] : Number(match[1]);
  assert.ok(!instances.has(key), key);
  instances.set(key, body.match(/m_SourcePrefab: .*guid: (\w+)/)[1]);
}
const buildings = new Set(points.map(p => p.building));
assert.equal(buildings.size, 31);
for (const building of buildings) {
  const path = world + 'Authoring/LakeNext/' + building + '.prefab';
  assert.equal(instances.get(building), sourceGuid(path), building);
}
const motions = new Set(points.map(p => p.motion));
for (const motion of motions) {
  const path = assets + '10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/LivingWorld/' + motion + '.asset';
  assert.equal(read(path).match(/^  m_Name: (.+)$/m)[1], motion);
}
const actors = new Map([
  ['NPC_Gen_S01_M_03', 'GeneratedNpcAppearances'],
  ['Npc_Yeonmok', 'ScenarioResidents']
]);
const bound = residents.filter(r => r.actorId || r.sceneInstanceId);
assert.deepEqual(new Set(bound.map(r => r.actorId)), new Set(actors.keys()));
unique(bound.map(r => r.sceneInstanceId));
for (const {actorId, sceneInstanceId} of bound) {
  const path = assets + '03.Prefabs/Characters/' + actors.get(actorId) + '/Npc/' + actorId + '/' + actorId + '.prefab';
  assert.equal(instances.get(sceneInstanceId), sourceGuid(path), actorId);
  assert.equal(read(path).match(/^  _actorId: (.+)$/m)[1], actorId);
}
const byId = new Map(points.map(p => [p.id, p]));
const reserved = new Set();
for (const r of residents) {
  const times = [-1, r._prepareMinute, r._workMinute, r._restMinute, r._nightMinute, 1440];
  assert.ok(times.every((t,i) => Number.isInteger(t) && (!i || times[i-1] < t)), r.id);
  assert.ok(Number.isFinite(r._startDelaySeconds) && r._startDelaySeconds >= 0, r.id);
  assert.ok(r._steps.length >= 2, r.id);
  // 준비 중 첫 단계, 근무 중 모든 단계와 휴식, 위험 시 전원 동시 대피까지 독점한다.
  for (const {point, seconds} of [...r._steps, r._rest]) {
    assert.ok(byId.has(point) && !reserved.has(point), point);
    assert.ok(Number.isFinite(seconds) && seconds >= 0.1, point);
    reserved.add(point);
  }
  assert.equal(byId.get(r._rest.point).isSheltered, true, r.id);
}
assert.equal(reserved.size, points.length);
console.log('정적 참조 통과', {주민: residents.length, 기존인물: bound.length, 건물과우물: buildings.size,
  작업점: reserved.size, 모션: motions.size});
