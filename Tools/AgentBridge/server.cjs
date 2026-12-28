'use strict';
const net = require('node:net');
const { createInterface } = require('node:readline');
const { spawn } = require('node:child_process');
const { createHash, randomUUID } = require('node:crypto');
const { userInfo } = require('node:os');

const key = createHash('sha256').update(JSON.stringify([__dirname.toLowerCase(), userInfo().username, process.argv[3] ?? 'default'])).digest('hex');
const pipe = '\\\\.\\pipe\\uplay-bridge-' + key;
const write = (stream, data) => stream.write(JSON.stringify(data) + '\n');
function lines(stream, fn) {
  createInterface({ input: stream }).on('line', line => {
    let data;
    try { data = JSON.parse(line); } catch { return; }
    if (data && typeof data === 'object') fn(data);
  }).on('error', () => stream.destroy());
}

const resource = { type: 'string', enum: ['unity', 'blender'] };
const string = { type: 'string', maxLength: 2000 };
const messageTimeout = { type: 'integer', minimum: 0, maximum: 90, default: 45 };
const acquireTimeout = { type: 'integer', minimum: 0, maximum: 1800, default: 1800 };
const needs = { type: 'string', enum: ['play', 'edit'], description: 'unity에서 할 일. play면 앞 세션이 켜 둔 Play를 그대로 넘겨받을 수 있다. 편집 모드 작업·테스트는 edit.' };
const keepPlay = { type: 'boolean', description: 'true면 내가 시작한 uplay Play를 켠 채 넘긴다. 다음 대기자가 needs=play일 때만 되고, 아니면 stop_play_first를 돌려주며 사용권은 그대로다.' };
const reserveSeconds = 600;
function tool(name, description, properties, required = []) {
  return { name, description, inputSchema: { type: 'object', properties, required, additionalProperties: false } };
}
const tools = [
  tool('status', '세션과 소유자, 대기열, 내 미수신 메시지 수를 확인한다.', {}),
  tool('acquire', '이 MCP 도구를 직접 호출한다. 기다리는 동안 할 일이 있으면 timeout=0으로 순번만 잡는다. 응답의 reserveSeconds(초) 안에 재호출하면 순번이 유지되며, 이 값이 없으면 구형 중계기이므로 timeout을 생략하고 기다린다. 할 일이 없으면 timeout을 생략한다(기본 1800초, 반환 즉시 인계). Codex functions.exec에서는 첫 줄에 // @exec: {"yield_time_ms":1860000} 을 지정한다.', { resource, task: string, needs, timeout: acquireTimeout }, ['resource']),
  tool('release', '사용권과 인계 메모를 넘기거나 대기를 취소한다.', { resource, note: string, keepPlay }, ['resource']),
  tool('send', '세션 ID로 참고 메시지를 보낸다.', { to: string, message: string }, ['to', 'message']),
  tool('wait', '내 메시지를 한 건 받는다. timeout 단위는 초이며 0이면 즉시 확인한다.', { timeout: messageTimeout })
];

function broker() {
  const sessions = new Map();
  const locks = new Map(resource.enum.map(name => [name, { queue: [], note: '' }]));
  // 순번만 잡아 둔 세션(reply 없음)은 자리를 지키되, 지금 기다리는 첫 세션에 먼저 넘긴다.
  const nextOf = lock => lock.queue.find(e => e.reply);
  function grant(lock, playKept) {
    const next = nextOf(lock);
    if (lock.owner || !next) return;
    lock.owner = next;
    lock.queue.splice(lock.queue.indexOf(next), 1);
    next.reply({ state: 'acquired', note: lock.note, ...(playKept && { playKept }) });
  }
  function leave(lock, client, note, playKept) {
    if (lock.owner?.client === client) {
      lock.owner = null;
      lock.note = note;
    } else {
      const entry = lock.queue.find(e => e.client === client);
      if (!entry) return 'not_owned';
      entry.reply?.({ state: 'cancelled' });
      clearTimeout(entry.expiry);
      lock.queue.splice(lock.queue.indexOf(entry), 1);
    }
    grant(lock, playKept);
    return 'released';
  }
  function call(client, id, name, args) {
    const reply = result => write(client.socket, { id, result });
    const fail = error => reply({ error });
    const spec = tools.find(t => t.name === name)?.inputSchema;
    if (!spec || !args || typeof args !== 'object') return fail('invalid_call');
    for (const k of spec.required) if (!args[k]) return fail('missing_argument');
    for (const [k, v] of Object.entries(args)) {
      const prop = spec.properties[k];
      if (!Object.hasOwn(spec.properties, k) || (prop.type === 'integer' ?
        !Number.isInteger(v) || v < prop.minimum || v > prop.maximum :
        prop.type === 'boolean' ? typeof v !== 'boolean' :
        typeof v !== 'string' || v.length > 2000 || (prop.enum && !prop.enum.includes(v)))) return fail('invalid_argument');
    }
    function park(entry, expired) {
      const timer = setTimeout(expired, (args.timeout ?? spec.properties.timeout.default) * 1000);
      entry.reply = result => {
        clearTimeout(timer);
        delete entry.reply;
        client.pending.delete(id);
        reply(result);
      };
    }
    const lock = locks.get(args.resource);
    switch (name) {
      case 'status':
        return reply({ self: client.id, sessions: [...sessions.keys()], unread: client.mail.length,
          brokerAcquireSeconds: acquireTimeout.default,
          resources: Object.fromEntries([...locks].map(([key, l]) => [key, {
            owner: l.owner?.client.id ?? null, task: l.owner?.task, queue: l.queue.map(e => e.client.id), nextNeeds: nextOf(l)?.needs
          }])) });
      case 'send': {
        const peer = sessions.get(args.to);
        if (!peer) return fail('offline');
        const msg = { state: 'received', from: client.id, message: args.message };
        if (peer.reply) peer.reply(msg);
        else if (peer.mail.length < 100) peer.mail.push(msg);
        else return fail('mailbox_full');
        return reply({ state: 'sent' });
      }
      case 'wait':
        if (client.reply) return fail('already_waiting');
        if (client.mail.length) return reply(client.mail.shift());
        park(client, () => client.reply({ state: 'waiting' }));
        return client.pending.set(id, () => client.reply({ state: 'cancelled' }));
      case 'release':
        // 받을 세션이 없거나 편집 모드가 필요하면 Play만 남아 다음 작업을 막는다. 넘기는 순간에 한 번에 판정한다.
        const playKept = args.keepPlay && lock.owner?.client === client;
        if (playKept && (args.resource !== 'unity' || nextOf(lock)?.needs !== 'play')) return fail('stop_play_first');
        return reply({ state: leave(lock, client, args.note ?? '', playKept) });
      case 'acquire': {
        if (lock.owner?.client === client) return reply({ state: 'acquired', note: lock.note });
        // 소유하거나 대기 호출 중인 자원이 있으면 거절해 교착을 막는다. 순번만 잡아 둔 자원은 허용한다.
        for (const other of locks.values()) {
          if (other !== lock && (other.owner?.client === client || other.queue.some(e => e.client === client && e.reply))) return fail('release_first');
        }
        let entry = lock.queue.find(e => e.client === client);
        if (entry?.reply) return fail('already_waiting');
        if (!entry) {
          entry = { client, task: args.task ?? '' };
          lock.queue.push(entry);
        }
        entry.needs = args.needs ?? entry.needs;
        clearTimeout(entry.expiry);
        park(entry, () => {
          entry.reply({ state: 'waiting', position: lock.queue.indexOf(entry) + 1, reserveSeconds });
          entry.expiry = setTimeout(() => leave(lock, client), reserveSeconds * 1000);
        });
        client.pending.set(id, () => leave(lock, client));
        grant(lock);
      }
    }
  }
  let idle;
  const stopLater = () => { idle = setTimeout(() => process.exit(), 10000); };
  const server = net.createServer(socket => {
    clearTimeout(idle);
    const client = { socket, mail: [], pending: new Map() };
    socket.on('error', () => socket.destroy());
    socket.on('close', () => {
      sessions.delete(client.id);
      client.reply?.({ state: 'cancelled' });
      for (const lock of locks.values()) leave(lock, client, '이전 연결 종료. 실제 작업 상태 확인 필요');
      if (!sessions.size) stopLater();
    });
    lines(socket, req => {
      if (!client.id) {
        client.id = (req.cli === 'claude' ? 'claude-' : 'codex-') + randomUUID().slice(0, 12);
        sessions.set(client.id, client);
      } else if (Object.hasOwn(req, 'cancel')) client.pending.get(req.cancel)?.();
      else call(client, req.id, req.name, req.args);
    });
  });
  server.on('error', e => process.exit(e.code === 'EADDRINUSE' ? 0 : 1));
  server.listen(pipe, stopLater);
}

function connect(attempt = 0) {
  const socket = net.connect(pipe);
  socket.once('error', () => {
    if (socket.connectedToBroker || attempt >= 60) process.exit(1);
    if (!attempt) {
      const child = spawn(process.execPath, [__filename, '--broker', process.argv[3] ?? 'default'],
        { detached: true, stdio: 'ignore', windowsHide: true });
      child.unref();
    }
    setTimeout(() => connect(attempt + 1), 100);
  });
  socket.once('connect', () => {
    socket.connectedToBroker = true;
    socket.on('close', () => process.exit(1));
    write(socket, { cli: process.argv[2] });
    const respond = (id, result) => write(process.stdout, { jsonrpc: '2.0', id, result });
    const acquisitions = new Map();
    const keeping = new Set();
    lines(socket, ({ id, result }) => {
      const request = acquisitions.get(id);
      // 먼저 떠 있던 구형 중계기는 새 인자를 모른다. 순번은 인자 없이 잡고, Play는 넘기지 않게 한다.
      if (needs.enum.includes(request?.args.needs) && result.error === 'invalid_argument') {
        delete request.args.needs;
        return write(socket, { id, name: 'acquire', args: request.args });
      }
      if (keeping.delete(id) && result.error === 'invalid_argument') result.error = 'stop_play_first';
      if (request) {
        if (result.state === 'waiting') {
          const elapsed = (performance.now() - request.start) / 1000;
          const limit = request.args.timeout ?? acquireTimeout.default;
          const remaining = Math.floor(limit - elapsed);
          // 구형 중계기가 45초마다 응답해도 같은 연결과 순번으로 대기를 이어간다.
          if (remaining > 0 && !request.cancelled && !socket.writableEnded) {
            return write(socket, { id, name: 'acquire', args: {
              ...request.args, timeout: Math.min(remaining, 90)
            } });
          }
          result.timeoutSeconds = limit;
          result.elapsedSeconds = Math.round(elapsed);
        }
        acquisitions.delete(id);
      }
      if (result.sessions) result.clientAcquireSeconds = acquireTimeout.default;
      respond(id, { content: [{ type: 'text', text: JSON.stringify(result) }], isError: !!result.error });
    });
    lines(process.stdin, ({ id, method, params = {} }) => {
      if (method === 'notifications/cancelled') {
        const request = acquisitions.get(params.requestId);
        if (request) request.cancelled = true;
        return write(socket, { cancel: params.requestId });
      }
      if (id === undefined) return;
      switch (method) {
        case 'initialize':
          return respond(id, { protocolVersion: params.protocolVersion, capabilities: { tools: {} },
            serverInfo: { name: 'agent_bridge', version: '1.0.0' } });
        case 'ping': return respond(id, {});
        case 'tools/list': return respond(id, { tools });
        case 'tools/call': {
          const args = params.arguments ?? {};
          if (params.name === 'acquire') acquisitions.set(id, { args, start: performance.now() });
          if (params.name === 'release' && args.keepPlay === true) keeping.add(id);
          return write(socket, { id, name: params.name, args });
        }
        default: write(process.stdout, { jsonrpc: '2.0', id, error: { code: -32601, message: '지원하지 않는 요청' } });
      }
    });
    process.stdin.on('end', () => socket.end());
  });
}
if (process.argv[2] === '--broker') broker();
else connect();
