const test = require('node:test');
const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');
const { createInterface } = require('node:readline');
const namespace = require('node:crypto').randomUUID();
const config = require('../../.mcp.json').mcpServers.agent_bridge;
function session(t, cli) {
  const proc = spawn(config.command, [config.args[0], cli, namespace], { stdio: ['pipe', 'pipe', 'inherit'] });
  t.after(() => proc.kill());
  const pending = new Map();
  let id = 0;
  createInterface({ input: proc.stdout }).on('line', line => {
    const data = JSON.parse(line);
    pending.get(data.id)(data.result);
    pending.delete(data.id);
  });
  function rpc(method, params) {
    const next = ++id;
    return new Promise(resolve => {
      pending.set(next, resolve);
      proc.stdin.write(JSON.stringify({ jsonrpc: '2.0', id: next, method, params }) + '\n');
    });
  }
  async function call(name, args) {
    const result = await rpc('tools/call', { name, arguments: args });
    return JSON.parse(result.content[0].text);
  }
  call.proc = proc;
  call.rpc = rpc;
  call.cancelLast = () => proc.stdin.write(JSON.stringify({
    jsonrpc: '2.0', method: 'notifications/cancelled', params: { requestId: id }
  }) + '\n');
  return call;
}
test('독립 MCP 연결 간 사용권과 메시지 전달', { timeout: 12000 }, async t => {
  const a = session(t, 'codex'), b = session(t, config.args[1]), c = session(t, 'codex');
  await Promise.all([a,b,c].map(async client => {
    const init = await client.rpc('initialize', { protocolVersion: '2025-06-18' });
    assert.equal(init.serverInfo.name, 'agent_bridge');
    const { tools } = await client.rpc('tools/list');
    assert.equal(tools.length, 5);
    const timeout = name => tools.find(tool => tool.name === name).inputSchema.properties.timeout;
    assert.equal(timeout('acquire').default, 1800);
    assert.equal(timeout('acquire').maximum, 1800);
    assert.equal(timeout('wait').default, 45);
    assert.equal(timeout('wait').maximum, 90);
  }));
  const { self, sessions, clientAcquireSeconds, brokerAcquireSeconds } = await a('status');
  assert.equal(clientAcquireSeconds, 1800);
  assert.equal(brokerAcquireSeconds, 1800);
  assert.equal(sessions.length, 3);
  const unity = { resource: 'unity' }, blender = { resource: 'blender' };
  assert.equal((await a('acquire', {...unity, timeout: 1801})).error, 'invalid_argument');
  assert.equal((await b('wait', {timeout: 91})).error, 'invalid_argument');
  assert.equal((await a('acquire', unity)).state, 'acquired');
  assert.equal((await b('release', unity)).state, 'not_owned');
  assert.equal((await c('acquire', blender)).state, 'acquired');
  await c('release', blender);
  assert.deepEqual(await b('acquire', {...unity, timeout: 0}), {
    state: 'waiting', position: 1, reserveSeconds: 600, timeoutSeconds: 0, elapsedSeconds: 0
  });
  const third = c('acquire', {...unity, timeout: 1800});
  assert.equal((await c('status')).resources.unity.queue.length, 2);
  const second = b('acquire', unity);
  await a('release', {...unity, note: '확인 완료'});
  assert.deepEqual(await second, {state:'acquired', note:'확인 완료'});
  const receive = a('wait');
  const peer = (await b('status')).self;
  await b('send', {to:self, message:'요청'});
  assert.deepEqual(await receive, {state:'received', from:peer, message:'요청'});
  await a('send', {to:peer, message:'응답'});
  assert.equal((await b('wait')).message,'응답');
  b.proc.kill();
  assert.match((await third).note, /연결 종료/);
  assert.equal((await a('status')).resources.unity.owner, (await c('status')).self);
  await c('release', unity);
  await a('acquire', blender);
  const pending = c('acquire', blender);
  assert.equal((await c('release', blender)).state, 'released');
  assert.equal((await pending).state, 'cancelled');
  const interrupted = c('acquire', blender);
  c.cancelLast();
  assert.equal((await interrupted).state, 'cancelled');
  assert.deepEqual((await a('status')).resources.blender.queue, []);
  await a('release', blender);
  a.proc.stdin.end();
  c.proc.stdin.end();
});
test('순번만 잡아 둔 세션은 뒤 대기자를 막지 않고 다른 자원을 쓸 수 있다', { timeout: 12000 }, async t => {
  const a = session(t, 'codex'), b = session(t, 'codex'), c = session(t, 'claude');
  const unity = { resource: 'unity' }, blender = { resource: 'blender' };
  await a('acquire', unity);
  assert.equal((await b('acquire', {...unity, timeout: 0})).position, 1);
  const waiting = c('acquire', unity);
  assert.equal((await b('acquire', blender)).state, 'acquired');
  await a('release', unity);
  assert.equal((await waiting).state, 'acquired');
  const self = (await b('status')).self;
  assert.deepEqual((await a('status')).resources.unity.queue, [self]);
  // 소유한 자원이 있으면 예약해 둔 자원도 받지 못한다.
  assert.equal((await b('acquire', unity)).error, 'release_first');
  await b('release', blender);
  const later = a('acquire', unity);
  await a('status');
  const resumed = b('acquire', unity);
  // 대기 호출 중에는 다른 자원을 새로 잡지 못한다.
  assert.equal((await b('acquire', blender)).error, 'release_first');
  await c('release', unity);
  assert.equal((await resumed).state, 'acquired');
  assert.deepEqual((await c('status')).resources.unity.queue, [(await a('status')).self]);
  await b('release', unity);
  assert.equal((await later).state, 'acquired');
  await a('release', unity);
});
test('Play는 다음 대기자가 이어받을 때만 켠 채 넘어간다', { timeout: 12000 }, async t => {
  const a = session(t, 'claude'), b = session(t, 'codex'), c = session(t, 'codex');
  const unity = { resource: 'unity' }, blender = { resource: 'blender' };
  assert.equal((await a('acquire', {...unity, needs: '플레이'})).error, 'invalid_argument');
  assert.equal((await a('release', {...unity, keepPlay: 'true'})).error, 'invalid_argument');
  await a('acquire', {...unity, needs: 'play'});
  const self = (await a('status')).self;
  // 받을 세션이 없으면 Play만 남으므로 거부하고 사용권을 유지한다.
  assert.equal((await a('release', {...unity, keepPlay: true})).error, 'stop_play_first');
  // 순번만 잡아 둔 세션은 바로 받지 못하므로 넘길 대상이 아니다.
  await b('acquire', {...unity, needs: 'play', timeout: 0});
  assert.equal((await a('release', {...unity, keepPlay: true})).error, 'stop_play_first');
  await b('release', unity);
  const editing = b('acquire', {...unity, needs: 'edit'});
  await b('status');
  const playing = c('acquire', {...unity, needs: 'play'});
  await c('status');
  assert.equal((await a('status')).resources.unity.nextNeeds, 'edit');
  assert.equal((await a('release', {...unity, keepPlay: true})).error, 'stop_play_first');
  assert.equal((await a('status')).resources.unity.owner, self);
  await a('release', {...unity, note: '편집 모드'});
  assert.deepEqual(await editing, { state: 'acquired', note: '편집 모드' });
  assert.equal((await b('release', {...unity, note: '리버', keepPlay: true})).state, 'released');
  assert.deepEqual(await playing, { state: 'acquired', note: '리버', playKept: true });
  // 넘겨받은 표시는 한 번만 전달된다. 연결이 끊겨 넘어온 사용권에는 붙지 않는다.
  const after = a('acquire', {...unity, needs: 'play'});
  await a('status');
  c.proc.kill();
  assert.equal((await after).playKept, undefined);
  await a('release', unity);
  await a('acquire', blender);
  assert.equal((await a('release', {...blender, keepPlay: true})).error, 'stop_play_first');
  await a('release', blender);
});
