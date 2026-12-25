// 기록과 씬 참조의 일치만 확인한다. 플레이 판정은 현장 검수에 남긴다.
import {readFileSync, existsSync} from "node:fs";
import {join, resolve} from "node:path";
import assert from "node:assert/strict";

const folder = "docs/work-status/evidence/river-basin-settlements/life";
const world = "Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34";
const read = file => readFileSync(file, "utf8");
const scene = read(join(world, "Preview/RiverBasin4km.unity"));
const page = read(join(folder, "index.html"));
const rows = name => read(join(folder, name+".csv")).trim().split(/\r?\n/).slice(1).map(s=>s.split(","));
const links = Array.from(page.matchAll(/(?:href|src)="([^"#]+)/g), m=>m[1]);
for (const link of links) assert.ok(existsSync(resolve(folder, link)), link);
const doors = rows("doors");
assert.equal(doors.length,61);
for (const [,name,,closed,opened,hit] of doors) {
  assert.ok(closed==="True" && opened==="True" && !hit, name);
}
const nav = rows("nav");
assert.equal(nav.length,7);
for (const [,id,complete,n] of nav) assert.ok(complete==="True" && +n>1,id);
const people = rows("residents");
assert.equal(people.length,27);
assert.equal(people.filter(a=>a[1]==="True").length,24);
assert.equal((scene.match(/_joinFromCurrentPosition: 1/g)||[]).length,people.filter(a=>+a[3]>0).length);
const guid = file => read(join(world,"Authoring/LakeNext",file+".meta")).match(/^guid: (\w+)/m)[1];
for (const file of ["CatchRack.prefab","EastWalk.asset","MooringLine.asset","WashLine_LOD0.asset","WashLine_LOD1.asset"])
  assert.ok(scene.includes(guid(file)),file);
const rack = read(join(world,"Authoring/LakeNext/CatchRack.prefab"));
for(let i=0;i<3;i++) assert.ok(rack.includes(guid("CatchRack_LOD"+i+".asset")));
for(const file of ["distance","frame"]) assert.equal(rows(file).length,54);
console.log("저장 참조·검사 기록 확인", {문:doors.length,경로:nav.length,일과:people.length,링크:links.length});
