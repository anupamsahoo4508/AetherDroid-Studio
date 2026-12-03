import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  UniversalSafeguardBot,
  InvisibleBotWall,
  HARDENED_SECURITY_HEADERS,
  canonicalizeInputString
} from '../safeguard-bot/src/index.mjs';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const PUBLIC_DIR = path.resolve(__dirname, '..', 'public');
const RULES_PATH = path.resolve(__dirname, '..', 'safeguard-bot', 'rules', 'safeguard-rules.json');

export const DEVICE_PROFILES = Object.freeze([
  {
    id: 'pixel8pro',
    name: 'Google Pixel 8 Pro',
    category: 'Modern Phone',
    width: 540,
    height: 1140,
    dpi: 240,
    orientation: 'portrait',
    ramMb: 1536,
    cpuCores: 4,
    tagline: 'Crisp 19.5:9 tall portrait phone for Play Store & modern apps'
  },
  {
    id: 'galaxys24',
    name: 'Samsung Galaxy S24 Ultra',
    category: 'Flagship Phone',
    width: 560,
    height: 1200,
    dpi: 250,
    orientation: 'portrait',
    ramMb: 1536,
    cpuCores: 4,
    tagline: 'High-density flagship layout with roomy mobile workspace'
  },
  {
    id: 'rog8',
    name: 'ROG Gaming Phone 8',
    category: 'Gaming Landscape',
    width: 1024,
    height: 576,
    dpi: 200,
    orientation: 'landscape',
    ramMb: 1792,
    cpuCores: 4,
    tagline: '16:9 widescreen gaming preset tuned for WASD + F1 FPS Aim'
  },
  {
    id: 'tabs9',
    name: 'Galaxy Tab S9',
    category: 'Tablet',
    width: 1024,
    height: 600,
    dpi: 136,
    orientation: 'landscape',
    ramMb: 1536,
    cpuCores: 4,
    tagline: 'Wide multi-pane tablet view for YouTube, Docs & Strategy Sim games'
  }
]);

export function generateAiKeymapPreset(scene = 'fps_shooter', orientation = 'landscape') {
  const cleanScene = canonicalizeInputString(String(scene || 'fps_shooter')).toLowerCase().trim();
  const isPortrait = String(orientation || '').toLowerCase() === 'portrait';

  if (cleanScene === 'strategy_sim' || cleanScene === 'tycoon') {
    return {
      scene: 'strategy_sim',
      genre: 'Strategy / Sim / Tycoon',
      method: 'Sobel Gradient Bar Vision + Leaf-Pruned UI (Zero Spurious Aim)',
      summary: 'Detected bottom nav icons (1-5), top menu (TAB), back (ESC), and primary CTA (SPACE). Native PgUp/PgDn/Wheel scroll works without clutter.',
      bindings: [
        { kind: 'TAP', vk: 49, label: '1', nx: 0.14, ny: 0.92 },
        { kind: 'TAP', vk: 50, label: '2', nx: 0.32, ny: 0.92 },
        { kind: 'TAP', vk: 51, label: '3', nx: 0.50, ny: 0.92 },
        { kind: 'TAP', vk: 52, label: '4', nx: 0.68, ny: 0.92 },
        { kind: 'TAP', vk: 53, label: '5', nx: 0.86, ny: 0.92 },
        { kind: 'TAP', vk: 32, label: 'SPACE', nx: 0.84, ny: 0.76 },
        { kind: 'TAP', vk: 9, label: 'TAB', nx: 0.92, ny: 0.09 },
        { kind: 'TAP', vk: 27, label: 'ESC', nx: 0.06, ny: 0.09 }
      ]
    };
  }

  if (cleanScene === 'fps_shooter' || cleanScene === 'shooter') {
    return {
      scene: 'fps_shooter',
      genre: 'Landscape Action / FPS Shooter',
      method: 'Sobel HUD Vision + Joystick Ring Rig',
      summary: 'Detected left-thumb movement ring, right-cluster fire/reload/crouch icons, and look zone -> Bound WASD + F1 FPS Aim + L-Click Fire.',
      bindings: [
        { kind: 'WASD', vk: 0, label: 'WASD', nx: 0.17, ny: 0.70, radius: 0.11 },
        { kind: 'AIM', vk: 112, label: 'F1 Aim', nx: 0.68, ny: 0.45, radius: 1.25 },
        { kind: 'FIRE', vk: 1, label: 'L-Click', nx: 0.87, ny: 0.72 },
        { kind: 'TAP', vk: 32, label: 'SPACE', nx: 0.90, ny: 0.54 },
        { kind: 'TAP', vk: 82, label: 'R', nx: 0.76, ny: 0.82 },
        { kind: 'TAP', vk: 67, label: 'C', nx: 0.83, ny: 0.86 }
      ]
    };
  }

  if (cleanScene === 'moba' || cleanScene === 'rpg') {
    return {
      scene: 'moba',
      genre: 'MOBA / Action RPG',
      method: 'Ability Arc Cluster + Combo Macro',
      summary: 'Mapped radial right-thumb skill arc (Q/E/R), basic attack (SPACE), movement (WASD), and F Combo macro.',
      bindings: [
        { kind: 'WASD', vk: 0, label: 'WASD', nx: 0.16, ny: 0.72, radius: 0.11 },
        { kind: 'TAP', vk: 32, label: 'SPACE', nx: 0.89, ny: 0.78 },
        { kind: 'TAP', vk: 81, label: 'Q', nx: 0.76, ny: 0.82 },
        { kind: 'TAP', vk: 69, label: 'E', nx: 0.80, ny: 0.64 },
        { kind: 'TAP', vk: 82, label: 'R', nx: 0.89, ny: 0.54 },
        { kind: 'MACRO', vk: 70, label: 'F Combo', nx: 0.76, ny: 0.82, extra: '0.76,0.82;0.80,0.64;0.89,0.78' }
      ]
    };
  }

  if (cleanScene === 'runner' || isPortrait) {
    return {
      scene: 'social_feed',
      genre: 'Portrait App / Social & Browser',
      method: 'Leaf-Pruned UI Tree (Clean Native Scroll)',
      summary: 'Detected search (/), ESC back, and bottom nav tabs (1-4). PgUp/PgDn/MouseWheel scroll natively along safe edge without overlay clutter.',
      bindings: [
        { kind: 'TAP', vk: 191, label: '/', nx: 0.48, ny: 0.08 },
        { kind: 'TAP', vk: 27, label: 'ESC', nx: 0.10, ny: 0.08 },
        { kind: 'TAP', vk: 49, label: '1', nx: 0.15, ny: 0.93 },
        { kind: 'TAP', vk: 50, label: '2', nx: 0.38, ny: 0.93 },
        { kind: 'TAP', vk: 51, label: '3', nx: 0.62, ny: 0.93 },
        { kind: 'TAP', vk: 52, label: '4', nx: 0.85, ny: 0.93 }
      ]
    };
  }

  return {
    scene: 'productivity',
    genre: 'Productivity / Tablet Browser',
    method: 'Leaf-Pruned UI Tree + Smart IME Shield',
    summary: 'Bound clean Search (/), Primary Action (SPACE), and Back (ESC). PC-standard PgUp/PgDn & Wheel scroll natively with zero middle-screen arrows.',
    bindings: [
      { kind: 'TAP', vk: 191, label: '/', nx: 0.45, ny: 0.10 },
      { kind: 'TAP', vk: 32, label: 'SPACE', nx: 0.50, ny: 0.52 },
      { kind: 'TAP', vk: 27, label: 'ESC', nx: 0.06, ny: 0.08 }
    ]
  };
}

export function formatKeymapTxt(bindings = []) {
  const lines = [];
  for (const it of bindings) {
    const nx = Number(it.nx ?? 0.5).toFixed(4);
    const ny = Number(it.ny ?? 0.5).toFixed(4);
    if (it.kind === 'WASD') {
      lines.push(`WASD|${nx}|${ny}|${Number(it.radius ?? 0.11).toFixed(4)}`);
    } else if (it.kind === 'SWIPE') {
      lines.push(`SWIPE|${it.vk || 34}|${it.label || 'Swipe'}|${nx}|${ny}|${Number(it.x2 ?? 0.5).toFixed(4)}|${Number(it.y2 ?? 0.3).toFixed(4)}`);
    } else if (it.kind === 'AIM') {
      lines.push(`AIM|${it.vk || 112}|${it.label || 'F1 Aim'}|${nx}|${ny}|${Number(it.radius ?? 1.25).toFixed(2)}`);
    } else if (it.kind === 'FIRE') {
      lines.push(`FIRE|${nx}|${ny}`);
    } else if (it.kind === 'MACRO') {
      lines.push(`MACRO|${it.vk || 70}|${it.label || 'Macro'}|${nx}|${ny}|${it.extra || `${nx},${ny}`}`);
    } else if (it.kind === 'ZOOM') {
      lines.push(`ZOOM|${it.vk || 187}|${nx}|${ny}|${it.label || 'Zoom+'}`);
    } else {
      lines.push(`TAP|${it.vk || 32}|${it.label || 'SPACE'}|${nx}|${ny}`);
    }
  }
  return lines.join('\n');
}

const MIME_MAP = {
  '.html': 'text/html; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.txt': 'text/plain; charset=utf-8',
  '.svg': 'image/svg+xml'
};

export function createAppServer({ rulesPath = RULES_PATH } = {}) {
  const safeguard = new UniversalSafeguardBot(rulesPath);
  const botWall = new InvisibleBotWall({
    mitigationMode: 'HARD_BLOCK',
    botRiskThreshold: 0.72,
    pow: { difficultyBits: 8 }
  });

  const server = http.createServer(async (req, res) => {
    const urlObj = new URL(req.url || '/', 'http://localhost');
    const reqPath = urlObj.pathname;

    const chunks = [];
    let totalBytes = 0;
    for await (const chunk of req) {
      totalBytes += chunk.length;
      if (totalBytes > 65536) {
        res.writeHead(413, { 'content-type': 'application/json' });
        res.end(JSON.stringify({ ok: false, error: 'PAYLOAD_TOO_LARGE' }));
        return;
      }
      chunks.push(chunk);
    }
    const rawBody = Buffer.concat(chunks).toString('utf8');
    let parsedBody = {};
    if (rawBody.trim().length > 0) {
      try {
        const decoded = JSON.parse(rawBody);
        if (!decoded || typeof decoded !== 'object' || Array.isArray(decoded)) {
          res.writeHead(400, { 'content-type': 'application/json' });
          res.end(JSON.stringify({ ok: false, error: 'INVALID_JSON_OBJECT' }));
          return;
        }
        parsedBody = decoded;
      } catch {
        res.writeHead(400, { 'content-type': 'application/json' });
        res.end(JSON.stringify({ ok: false, error: 'INVALID_JSON' }));
        return;
      }
    }

    const ip = req.headers['x-forwarded-for']?.split(',')[0]?.trim() || req.socket.remoteAddress || '127.0.0.1';
    const inspection = safeguard.inspectRequest({
      method: req.method || 'GET',
      path: reqPath,
      query: Object.fromEntries(urlObj.searchParams.entries()),
      headers: req.headers,
      body: parsedBody,
      rawBody,
      ip
    });

    const isHtmlPage = reqPath === '/' || reqPath === '/index.html';
    const baseHeaders = { ...HARDENED_SECURITY_HEADERS };
    if (isHtmlPage) {
      delete baseHeaders['X-Frame-Options'];
      baseHeaders['Content-Security-Policy'] =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob:; connect-src 'self'; frame-ancestors 'self' https://huggingface.co https://*.hf.space; base-uri 'self'; form-action 'self'";
    }

    if (!inspection.allowed) {
      res.writeHead(inspection.statusCode || 403, { ...baseHeaders, 'content-type': 'application/json; charset=utf-8' });
      res.end(JSON.stringify({ ok: false, blockedBy: 'UniversalSafeguardBot', reason: inspection.reason }));
      return;
    }

    if (reqPath.startsWith('/api/')) {
      const botVerdict = botWall.evaluateRequest({
        method: req.method || 'GET',
        path: reqPath,
        headers: req.headers,
        body: parsedBody,
        ip
      });
      if (!botVerdict.allowed) {
        res.writeHead(botVerdict.status || 403, { ...baseHeaders, 'content-type': 'application/json; charset=utf-8' });
        res.end(JSON.stringify({ ok: false, blockedBy: 'InvisibleBotWall', reason: botVerdict.reason, layers: botVerdict.triggeredLayers }));
        return;
      }
    }

    if (reqPath === '/llms.txt') {
      const llms = [
        '# AetherDroid Studio v3.0',
        '',
        '> Open-source, cyber-immune Windows Android Wrapper, Sobel AI Keymapper, 360° Smart-Fit Controller, Crashpad Guardian & Security Fortress.',
        '',
        '## Endpoints',
        '- `GET /api/health` — Live service health & Safeguard WAF status',
        '- `GET /api/device-profiles` — List supported virtual phone & tablet hardware presets',
        '- `POST /api/ai-keymap` — Generate an Auto-AI keymap JSON + config text (`strategy_sim`, `fps_shooter`, `moba`, `social_feed`, `productivity`)',
        '- `GET /.well-known/agent.json` — Machine-readable WebMCP / REST capability manifest',
        '',
        '## Source & License',
        '- GitHub: https://github.com/anupamsahoo4508/AetherDroid-Studio (MIT License)',
        '- External Google Android SDK / Play Store .img binaries are NOT bundled.'
      ].join('\n');
      res.writeHead(200, { ...baseHeaders, 'content-type': 'text/plain; charset=utf-8' });
      res.end(llms);
      return;
    }

    if (reqPath === '/.well-known/agent.json') {
      res.writeHead(200, { ...baseHeaders, 'content-type': 'application/json; charset=utf-8' });
      res.end(
        JSON.stringify({
          schemaVersion: '1.0',
          name: 'AetherDroid Studio Showcase & AI Keymap Lab',
          description: 'Interactive 360-rotatable device profile explorer, Sobel Auto-AI keymap generator, and Security showcase.',
          auth: { type: 'none', publicRead: true },
          capabilities: [
            { name: 'list_device_profiles', method: 'GET', path: '/api/device-profiles', description: 'Returns phone, gaming, and tablet hardware presets.' },
            {
              name: 'generate_ai_keymap',
              method: 'POST',
              path: '/api/ai-keymap',
              inputSchema: {
                type: 'object',
                properties: {
                  scene: { type: 'string', enum: ['strategy_sim', 'fps_shooter', 'moba', 'social_feed', 'productivity'] },
                  orientation: { type: 'string', enum: ['landscape', 'portrait'] }
                },
                required: ['scene']
              }
            }
          ]
        })
      );
      return;
    }

    if (reqPath === '/api/bot-challenge') {
      const challenge = botWall.pow.issueChallenge({ ip });
      res.writeHead(200, { ...baseHeaders, 'content-type': 'application/json; charset=utf-8' });
      res.end(JSON.stringify({ ok: true, challenge }));
      return;
    }

    if (reqPath === '/api/health') {
      res.writeHead(200, { ...baseHeaders, 'content-type': 'application/json; charset=utf-8' });
      res.end(JSON.stringify({
        ok: true,
        service: 'aetherdroid-studio-showcase',
        version: '3.0.0',
        safeguard: 'active',
        botWall: 'active',
        timestamp: new Date().toISOString()
      }));
      return;
    }

    if (reqPath === '/api/device-profiles') {
      res.writeHead(200, { ...baseHeaders, 'content-type': 'application/json; charset=utf-8' });
      res.end(JSON.stringify({ ok: true, profiles: DEVICE_PROFILES }));
      return;
    }

    if (reqPath === '/api/ai-keymap' && req.method === 'POST') {
      const body = inspection.sanitizedBody || parsedBody || {};
      const allowedScenes = new Set(['strategy_sim', 'tycoon', 'fps_shooter', 'shooter', 'moba', 'rpg', 'social_feed', 'runner', 'productivity']);
      const rawScene = canonicalizeInputString(String(body.scene || 'fps_shooter')).toLowerCase().trim();
      const scene = allowedScenes.has(rawScene) ? rawScene : 'fps_shooter';
      const orientation = String(body.orientation || '').toLowerCase() === 'portrait' ? 'portrait' : 'landscape';

      const generated = generateAiKeymapPreset(scene, orientation);
      res.writeHead(200, { ...baseHeaders, 'content-type': 'application/json; charset=utf-8' });
      res.end(JSON.stringify({
        ok: true,
        ...generated,
        aetherConfigTxt: formatKeymapTxt(generated.bindings),
        droidDeskConfigTxt: formatKeymapTxt(generated.bindings)
      }));
      return;
    }

    const rel = reqPath === '/' ? 'index.html' : reqPath.replace(/^\/+/, '');
    const resolved = path.resolve(PUBLIC_DIR, rel);
    if (!resolved.startsWith(PUBLIC_DIR + path.sep) && resolved !== path.join(PUBLIC_DIR, 'index.html')) {
      res.writeHead(403, { ...baseHeaders, 'content-type': 'application/json' });
      res.end(JSON.stringify({ ok: false, error: 'FORBIDDEN_PATH' }));
      return;
    }

    if (fs.existsSync(resolved) && fs.statSync(resolved).isFile()) {
      const ext = path.extname(resolved).toLowerCase();
      const mime = MIME_MAP[ext] || 'application/octet-stream';
      const content = fs.readFileSync(resolved);
      res.writeHead(200, {
        ...baseHeaders,
        'content-type': mime,
        'cache-control': ext === '.html' ? 'public, max-age=60' : 'public, max-age=3600'
      });
      res.end(content);
      return;
    }

    res.writeHead(404, { ...baseHeaders, 'content-type': 'application/json' });
    res.end(JSON.stringify({ ok: false, error: 'NOT_FOUND' }));
  });

  return server;
}

const isDirectRun = process.argv[1] && path.resolve(process.argv[1]) === __filename;
if (isDirectRun) {
  const port = Number(process.env.PORT || 7860);
  const srv = createAppServer();
  srv.listen(port, '0.0.0.0', () => {
    console.log(`AetherDroid Studio v3.0 Showcase listening on http://0.0.0.0:${port}`);
  });
}
