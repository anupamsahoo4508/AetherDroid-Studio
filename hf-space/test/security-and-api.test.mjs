import test from 'node:test';
import assert from 'node:assert/strict';
import { createAppServer, formatKeymapTxt, generateAiKeymapPreset } from '../src/server.mjs';
import { InvisibleMicroPoW } from '../safeguard-bot/src/index.mjs';

async function withServer(fn) {
  const srv = createAppServer();
  await new Promise((resolve) => srv.listen(0, '127.0.0.1', resolve));
  const addr = srv.address();
  const baseUrl = `http://127.0.0.1:${addr.port}`;
  try {
    await fn(baseUrl);
  } finally {
    await new Promise((resolve) => srv.close(resolve));
  }
}

test('API health, device profiles, and agentic endpoints respond cleanly', async () => {
  await withServer(async (baseUrl) => {
    const health = await fetch(`${baseUrl}/api/health`);
    assert.equal(health.status, 200);
    const hJson = await health.json();
    assert.equal(hJson.ok, true);
    assert.equal(hJson.safeguard, 'active');
    assert.equal(health.headers.get('x-content-type-options'), 'nosniff');

    const prof = await fetch(`${baseUrl}/api/device-profiles`);
    assert.equal(prof.status, 200);
    const pJson = await prof.json();
    assert.ok(Array.isArray(pJson.profiles) && pJson.profiles.length >= 4);

    const llms = await fetch(`${baseUrl}/llms.txt`);
    assert.equal(llms.status, 200);
    assert.match(await llms.text(), /DroidDesk Studio/);

    const agent = await fetch(`${baseUrl}/.well-known/agent.json`);
    assert.equal(agent.status, 200);
    const aJson = await agent.json();
    assert.ok(Array.isArray(aJson.capabilities) && aJson.capabilities.length >= 2);
  });
});

test('POST /api/ai-keymap generates valid DroidDesk configs for all scenes', async () => {
  await withServer(async (baseUrl) => {
    for (const [scene, orientation] of [
      ['fps_shooter', 'landscape'],
      ['moba', 'landscape'],
      ['social_feed', 'portrait'],
      ['productivity', 'landscape']
    ]) {
      const res = await fetch(`${baseUrl}/api/ai-keymap`, {
        method: 'POST',
        headers: { 'content-type': 'application/json' },
        body: JSON.stringify({ scene, orientation })
      });
      assert.equal(res.status, 200);
      const data = await res.json();
      assert.equal(data.ok, true);
      assert.ok(data.bindings.length >= 4);
      assert.ok(data.droidDeskConfigTxt.includes('|'));
    }
  });
});

test('UniversalSafeguardBot blocks honeypot, prototype pollution, XSS/SQLi, and path traversal', async () => {
  await withServer(async (baseUrl) => {
    const xss = await fetch(`${baseUrl}/api/ai-keymap`, {
      method: 'POST',
      headers: { 'content-type': 'application/json', 'x-forwarded-for': '198.51.100.10' },
      body: JSON.stringify({ scene: '<script>alert(1)</script>' })
    });
    assert.equal(xss.status, 403);

    const proto = await fetch(`${baseUrl}/api/ai-keymap`, {
      method: 'POST',
      headers: { 'content-type': 'application/json', 'x-forwarded-for': '198.51.100.11' },
      body: '{"__proto__":{"isAdmin":true},"scene":"moba"}'
    });
    assert.equal(proto.status, 403);

    const trav = await fetch(`${baseUrl}/../../../etc/passwd`, {
      headers: { 'x-forwarded-for': '198.51.100.12' }
    });
    assert.equal(trav.status, 403);

    const honeypot = await fetch(`${baseUrl}/.env`, {
      headers: { 'x-forwarded-for': '198.51.100.13' }
    });
    assert.equal(honeypot.status, 403);

    // Verify honeypot IP is quarantined on follow-up request
    const followUp = await fetch(`${baseUrl}/api/health`, {
      headers: { 'x-forwarded-for': '198.51.100.13' }
    });
    assert.equal(followUp.status, 403);
  });
});

test('HTML index serves strict script-src self CSP and HF frame-ancestors', async () => {
  await withServer(async (baseUrl) => {
    const res = await fetch(`${baseUrl}/`);
    assert.equal(res.status, 200);
    const csp = res.headers.get('content-security-policy') || '';
    assert.match(csp, /script-src 'self'/);
    assert.match(csp, /https:\/\/huggingface\.co/);
    const html = await res.text();
    assert.match(html, /DroidDesk Studio/);
    assert.doesNotMatch(html, /<script>[^<]+<\/script>/i);
  });
});

test('InvisibleBotWall issues/verifies micro-PoW and blocks bots, honeypots, and replays', async () => {
  await withServer(async (baseUrl) => {
    const chRes = await fetch(`${baseUrl}/api/bot-challenge`, {
      headers: { 'x-forwarded-for': '198.51.100.20' }
    });
    assert.equal(chRes.status, 200);
    const chJson = await chRes.json();
    assert.equal(chJson.ok, true);
    assert.ok(chJson.challenge && chJson.challenge.signature);

    const solver = new InvisibleMicroPoW();
    const solved = solver.solveChallenge(chJson.challenge);
    assert.equal(solved.solved, true);

    const validRes = await fetch(`${baseUrl}/api/ai-keymap`, {
      method: 'POST',
      headers: { 'content-type': 'application/json', 'x-forwarded-for': '198.51.100.20' },
      body: JSON.stringify({
        scene: 'fps_shooter',
        orientation: 'landscape',
        _agyPow: { challenge: chJson.challenge, nonce: solved.nonce }
      })
    });
    assert.equal(validRes.status, 200);

    // Replay of same challenge must be blocked
    const replayRes = await fetch(`${baseUrl}/api/ai-keymap`, {
      method: 'POST',
      headers: { 'content-type': 'application/json', 'x-forwarded-for': '198.51.100.20' },
      body: JSON.stringify({
        scene: 'fps_shooter',
        orientation: 'landscape',
        _agyPow: { challenge: chJson.challenge, nonce: solved.nonce }
      })
    });
    assert.equal(replayRes.status, 403);

    // Automation User-Agent blocked
    const botUa = await fetch(`${baseUrl}/api/ai-keymap`, {
      method: 'POST',
      headers: { 'content-type': 'application/json', 'user-agent': 'Playwright/1.45', 'x-forwarded-for': '198.51.100.21' },
      body: JSON.stringify({ scene: 'moba' })
    });
    assert.equal(botUa.status, 403);

    // Hidden honeypot trap field triggers instant block + quarantine
    const hpRes = await fetch(`${baseUrl}/api/ai-keymap`, {
      method: 'POST',
      headers: { 'content-type': 'application/json', 'x-forwarded-for': '198.51.100.22' },
      body: JSON.stringify({ scene: 'moba', _agy_hp_website: 'http://spam.example' })
    });
    assert.equal(hpRes.status, 403);

    // Non-object JSON body rejected cleanly
    const arrRes = await fetch(`${baseUrl}/api/ai-keymap`, {
      method: 'POST',
      headers: { 'content-type': 'application/json', 'x-forwarded-for': '198.51.100.23' },
      body: '["bad"]'
    });
    assert.equal(arrRes.status, 400);
  });
});

test('formatKeymapTxt produces valid DroidDesk line syntax', () => {
  const preset = generateAiKeymapPreset('fps_shooter', 'landscape');
  const txt = formatKeymapTxt([...preset.bindings, { kind: 'ZOOM', vk: 187, label: 'Zoom+', nx: 0.5, ny: 0.5 }]);
  assert.match(txt, /^WASD\|/m);
  assert.match(txt, /^AIM\|/m);
  assert.match(txt, /^FIRE\|/m);
  assert.match(txt, /^ZOOM\|/m);
});
