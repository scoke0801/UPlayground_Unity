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
    state: 'waiting', position: 1, timeoutSeconds: 0, elapsedSeconds: 0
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
