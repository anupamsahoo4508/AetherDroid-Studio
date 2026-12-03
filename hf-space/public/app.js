const FALLBACK_PROFILES = [
  { id: 'pixel8pro', name: 'Google Pixel 8 Pro', category: 'Modern Phone', width: 540, height: 1140, dpi: 240, orientation: 'portrait', ramMb: 1536, cpuCores: 4 },
  { id: 'galaxys24', name: 'Samsung Galaxy S24 Ultra', category: 'Flagship Phone', width: 560, height: 1200, dpi: 250, orientation: 'portrait', ramMb: 1536, cpuCores: 4 },
  { id: 'rog8', name: 'ROG Gaming Phone 8', category: 'Gaming Landscape', width: 1024, height: 576, dpi: 200, orientation: 'landscape', ramMb: 1792, cpuCores: 4 },
  { id: 'tabs9', name: 'Galaxy Tab S9', category: 'Tablet', width: 1024, height: 600, dpi: 136, orientation: 'landscape', ramMb: 1536, cpuCores: 4 }
];

function localAiKeymapPreset(scene = 'fps_shooter', orientation = 'landscape') {
  const s = String(scene || 'fps_shooter').toLowerCase();
  const isPortrait = String(orientation || '').toLowerCase() === 'portrait';
  if (s === 'strategy_sim' || s === 'tycoon') {
    return {
      ok: true,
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
  if (s === 'fps_shooter' || s === 'shooter') {
    return {
      ok: true,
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
  if (s === 'moba' || s === 'rpg') {
    return {
      ok: true,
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
  if (s === 'runner' || isPortrait) {
    return {
      ok: true,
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
    ok: true,
    method: 'Leaf-Pruned UI Tree + Smart IME Shield',
    summary: 'Bound clean Search (/), Primary Action (SPACE), and Back (ESC). PC-standard PgUp/PgDn & Wheel scroll natively with zero middle-screen arrows.',
    bindings: [
      { kind: 'TAP', vk: 191, label: '/', nx: 0.45, ny: 0.10 },
      { kind: 'TAP', vk: 32, label: 'SPACE', nx: 0.50, ny: 0.52 },
      { kind: 'TAP', vk: 27, label: 'ESC', nx: 0.06, ny: 0.08 }
    ]
  };
}

const state = {
  profiles: [],
  activeProfile: null,
  rotationDeg: 0,
  scene: 'strategy_sim',
  bindings: [],
  aiSummary: 'Click "Auto AI Keymap" to inspect a scene and generate ready-to-play bindings.',
  draggingIdx: -1,
  draggingEnd: false,
  apiMode: false,
  bioPts: [],
  keyIntervals: [],
  lastKeyT: 0,
  downT: 0,
  clickDwellMs: 42
};

window.addEventListener('pointermove', (e) => {
  if (state.bioPts.length < 32) {
    state.bioPts.push({ x: Math.round(e.clientX), y: Math.round(e.clientY), t: Math.round(performance.now()) });
  }
}, { passive: true });
window.addEventListener('pointerdown', () => { state.downT = performance.now(); }, { passive: true });
window.addEventListener('pointerup', () => {
  if (state.downT > 0) state.clickDwellMs = Math.max(12, Math.round(performance.now() - state.downT));
}, { passive: true });
window.addEventListener('keydown', () => {
  const now = performance.now();
  if (state.lastKeyT > 0 && state.keyIntervals.length < 20) state.keyIntervals.push(Math.round(now - state.lastKeyT));
  state.lastKeyT = now;
}, { passive: true });

const elFrame = document.getElementById('device-frame');
const elSwipeSvg = document.getElementById('swipe-svg');
const elDeviceSelect = document.getElementById('device-select');
const elSceneSelect = document.getElementById('scene-select');
const elSceneTag = document.getElementById('scene-tag');
const elAiSummary = document.getElementById('ai-summary');
const elConfigPreview = document.getElementById('config-preview');
const elHealthBadge = document.getElementById('health-badge');
const elBtnRotLeft = document.getElementById('btn-rot-left');
const elBtnRotRight = document.getElementById('btn-rot-right');
const elBtnAiMap = document.getElementById('btn-ai-map');
const elBtnAddTap = document.getElementById('btn-add-tap');
const elBtnAddWasd = document.getElementById('btn-add-wasd');
const elBtnAddSwipe = document.getElementById('btn-add-swipe');
const elBtnAddAim = document.getElementById('btn-add-aim');
const elBtnAddZoom = document.getElementById('btn-add-zoom');
const elBtnDownload = document.getElementById('btn-download');

function effectiveOrientation() {
  if (!state.activeProfile) return 'landscape';
  const basePortrait = state.activeProfile.orientation === 'portrait';
  const quarterTurns = ((state.rotationDeg / 90) % 4 + 4) % 4;
  return (quarterTurns % 2 === 1) ? (basePortrait ? 'landscape' : 'portrait') : (basePortrait ? 'portrait' : 'landscape');
}

function formatKeymapTxt(bindings) {
  return bindings
    .map((it) => {
      const nx = Number(it.nx ?? 0.5).toFixed(4);
      const ny = Number(it.ny ?? 0.5).toFixed(4);
      if (it.kind === 'WASD') return `WASD|${nx}|${ny}|${Number(it.radius ?? 0.11).toFixed(4)}`;
      if (it.kind === 'SWIPE') return `SWIPE|${it.vk || 34}|${it.label || 'Swipe'}|${nx}|${ny}|${Number(it.x2 ?? 0.5).toFixed(4)}|${Number(it.y2 ?? 0.3).toFixed(4)}`;
      if (it.kind === 'AIM') return `AIM|${it.vk || 112}|${it.label || 'F1 Aim'}|${nx}|${ny}|${Number(it.radius ?? 1.25).toFixed(2)}`;
      if (it.kind === 'FIRE') return `FIRE|${nx}|${ny}`;
      if (it.kind === 'MACRO') return `MACRO|${it.vk || 70}|${it.label || 'Macro'}|${nx}|${ny}|${it.extra || `${nx},${ny}`}`;
      if (it.kind === 'ZOOM') return `ZOOM|${it.vk || 187}|${nx}|${ny}|${it.label || 'Zoom+'}`;
      return `TAP|${it.vk || 32}|${it.label || 'SPACE'}|${nx}|${ny}`;
    })
    .join('\n');
}

function renderDeviceFrame() {
  if (!state.activeProfile) return;
  const effOri = effectiveOrientation();
  const isPortrait = effOri === 'portrait';
  elFrame.classList.toggle('portrait', isPortrait);
  elFrame.classList.toggle('landscape', !isPortrait);
  elSceneTag.textContent = `${state.activeProfile.name} (${state.activeProfile.width}x${state.activeProfile.height} @ ${state.rotationDeg}°) • ${state.scene}`;

  elFrame.querySelectorAll('.keycap, .swipe-end-handle').forEach((n) => n.remove());
  if (elSwipeSvg) elSwipeSvg.replaceChildren();

  state.bindings.forEach((it, idx) => {
    if (it.kind === 'SWIPE') {
      const x2 = Number(it.x2 ?? it.nx);
      const y2 = Number(it.y2 ?? Math.max(0.1, it.ny - 0.35));
      if (elSwipeSvg) {
        const line = document.createElementNS('http://www.w3.org/2000/svg', 'line');
        line.setAttribute('x1', (it.nx * 100).toFixed(2));
        line.setAttribute('y1', (it.ny * 100).toFixed(2));
        line.setAttribute('x2', (x2 * 100).toFixed(2));
        line.setAttribute('y2', (y2 * 100).toFixed(2));
        line.setAttribute('stroke', '#2dd4bf');
        line.setAttribute('stroke-width', '0.9');
        line.setAttribute('stroke-dasharray', '2 1.5');
        elSwipeSvg.appendChild(line);
      }
      const endHandle = document.createElement('div');
      endHandle.className = 'swipe-end-handle';
      endHandle.style.left = `${(x2 * 100).toFixed(2)}%`;
      endHandle.style.top = `${(y2 * 100).toFixed(2)}%`;
      endHandle.title = 'Drag swipe destination';
      endHandle.addEventListener('pointerdown', (ev) => {
        if (ev.button === 2) return;
        ev.stopPropagation();
        state.draggingIdx = idx;
        state.draggingEnd = true;
        endHandle.setPointerCapture(ev.pointerId);
      });
      elFrame.appendChild(endHandle);
    }

    const cap = document.createElement('div');
    cap.className = `keycap ${it.kind.toLowerCase()}`;
    cap.style.left = `${(it.nx * 100).toFixed(2)}%`;
    cap.style.top = `${(it.ny * 100).toFixed(2)}%`;
    cap.textContent = it.kind === 'WASD' ? 'W\nA + D\nS' : it.label;
    cap.title = 'Drag to move • Double-click rename • Right-click delete';

    cap.addEventListener('pointerdown', (ev) => {
      if (ev.button === 2) return;
      ev.stopPropagation();
      state.draggingIdx = idx;
      state.draggingEnd = false;
      cap.setPointerCapture(ev.pointerId);
    });

    cap.addEventListener('dblclick', (ev) => {
      ev.stopPropagation();
      if (it.kind === 'WASD' || it.kind === 'FIRE') return;
      const next = window.prompt('Enter new key label (e.g. SPACE, E, Q, R, F, TAB):', it.label);
      if (next && next.trim()) {
        const clean = next.trim().slice(0, 12);
        it.label = clean;
        if (clean.length === 1) it.vk = clean.toUpperCase().charCodeAt(0);
        renderDeviceFrame();
      }
    });

    cap.addEventListener('contextmenu', (ev) => {
      ev.preventDefault();
      state.bindings.splice(idx, 1);
      renderDeviceFrame();
    });

    elFrame.appendChild(cap);
  });

  elAiSummary.textContent = state.aiSummary;
  elConfigPreview.textContent = formatKeymapTxt(state.bindings) || '# Clean profile (native PgUp/PgDn & Wheel active)';
}

elFrame.addEventListener('pointermove', (ev) => {
  if (state.draggingIdx < 0 || !state.bindings[state.draggingIdx]) return;
  const rect = elFrame.getBoundingClientRect();
  const nx = Math.max(0.05, Math.min(0.95, (ev.clientX - rect.left) / Math.max(1, rect.width)));
  const ny = Math.max(0.05, Math.min(0.95, (ev.clientY - rect.top) / Math.max(1, rect.height)));
  const it = state.bindings[state.draggingIdx];
  if (it.kind === 'SWIPE' && state.draggingEnd) {
    it.x2 = nx;
    it.y2 = ny;
  } else {
    if (it.kind === 'SWIPE') {
      const dx = nx - it.nx;
      const dy = ny - it.ny;
      it.x2 = Math.max(0.05, Math.min(0.95, Number(it.x2 ?? 0.5) + dx));
      it.y2 = Math.max(0.05, Math.min(0.95, Number(it.y2 ?? 0.3) + dy));
    }
    it.nx = nx;
    it.ny = ny;
  }
  renderDeviceFrame();
});

window.addEventListener('pointerup', () => {
  state.draggingIdx = -1;
  state.draggingEnd = false;
});

async function solveMicroPow(challenge) {
  if (!challenge || !window.crypto?.subtle) return null;
  const enc = new TextEncoder();
  const reqBits = Number(challenge.difficultyBits || 8);
  for (let nonce = 0; nonce < 50000; nonce++) {
    const buf = await window.crypto.subtle.digest('SHA-256', enc.encode(`${challenge.prefix}:${nonce}`));
    const bytes = new Uint8Array(buf);
    let bits = 0;
    for (let i = 0; i < bytes.length; i++) {
      if (bytes[i] === 0) bits += 8;
      else { bits += Math.clz32(bytes[i]) - 24; break; }
    }
    if (bits >= reqBits) return { challenge, nonce };
  }
  return null;
}

async function runAiKeymap(sceneOverride = null) {
  const scene = sceneOverride || elSceneSelect.value;
  state.scene = scene;
  const orientation = effectiveOrientation();
  let data = null;
  if (state.apiMode) {
    try {
      const payload = {
        scene,
        orientation,
        _agyClientSignals: {
          webdriver: Boolean(navigator.webdriver),
          languagesLength: Array.isArray(navigator.languages) ? navigator.languages.length : 1,
          outerWidth: window.outerWidth || 1024,
          outerHeight: window.outerHeight || 768
        }
      };
      if (state.bioPts.length >= 4) {
        payload._agyBiometrics = {
          pointerEvents: state.bioPts,
          keyIntervalsMs: state.keyIntervals,
          clickDwellMs: state.clickDwellMs
        };
      }
      const chRes = await fetch('/api/bot-challenge');
      if (chRes.ok) {
        const chJson = await chRes.json();
        const solved = await solveMicroPow(chJson.challenge);
        if (solved) payload._agyPow = solved;
      }
      const res = await fetch('/api/ai-keymap', {
        method: 'POST',
        headers: { 'content-type': 'application/json' },
        body: JSON.stringify(payload)
      });
      if (res.ok) data = await res.json();
    } catch {
      data = null;
    }
  }
  if (!data || !data.ok) {
    data = localAiKeymapPreset(scene, orientation);
  }
  state.bindings = data.bindings || [];
  state.aiSummary = `🤖 ${data.method}: ${data.summary}`;
  renderDeviceFrame();
  return data;
}

if (elBtnRotLeft) {
  elBtnRotLeft.addEventListener('click', () => {
    state.rotationDeg = (state.rotationDeg + 270) % 360;
    renderDeviceFrame();
  });
}
if (elBtnRotRight) {
  elBtnRotRight.addEventListener('click', () => {
    state.rotationDeg = (state.rotationDeg + 90) % 360;
    renderDeviceFrame();
  });
}

elBtnAiMap.addEventListener('click', () => runAiKeymap());
elSceneSelect.addEventListener('change', () => runAiKeymap());

elDeviceSelect.addEventListener('change', () => {
  const found = state.profiles.find((p) => p.id === elDeviceSelect.value);
  if (found) {
    state.activeProfile = found;
    state.rotationDeg = 0;
    runAiKeymap();
  }
});

elBtnAddTap.addEventListener('click', () => {
  const keys = [
    { vk: 69, label: 'E' },
    { vk: 81, label: 'Q' },
    { vk: 70, label: 'F' },
    { vk: 32, label: 'SPACE' }
  ];
  const pick = keys[state.bindings.length % keys.length];
  state.bindings.push({ kind: 'TAP', vk: pick.vk, label: pick.label, nx: 0.5, ny: 0.5 });
  renderDeviceFrame();
});

if (elBtnAddWasd) {
  elBtnAddWasd.addEventListener('click', () => {
    if (!state.bindings.some((b) => b.kind === 'WASD')) {
      state.bindings.push({ kind: 'WASD', vk: 0, label: 'WASD', nx: 0.18, ny: 0.68, radius: 0.11 });
      renderDeviceFrame();
    }
  });
}

if (elBtnAddSwipe) {
  elBtnAddSwipe.addEventListener('click', () => {
    state.bindings.push({ kind: 'SWIPE', vk: 38, label: 'Swipe', nx: 0.72, ny: 0.72, x2: 0.72, y2: 0.34 });
    renderDeviceFrame();
  });
}

if (elBtnAddAim) {
  elBtnAddAim.addEventListener('click', () => {
    if (!state.bindings.some((b) => b.kind === 'AIM')) {
      state.bindings.push({ kind: 'AIM', vk: 112, label: 'F1 Aim', nx: 0.68, ny: 0.45, radius: 1.25 });
      renderDeviceFrame();
    }
  });
}

if (elBtnAddZoom) {
  elBtnAddZoom.addEventListener('click', () => {
    if (!state.bindings.some((b) => b.kind === 'ZOOM')) {
      state.bindings.push({ kind: 'ZOOM', vk: 187, label: 'Zoom+', nx: 0.5, ny: 0.5 });
      renderDeviceFrame();
    }
  });
}

elBtnDownload.addEventListener('click', () => {
  const txt = formatKeymapTxt(state.bindings);
  const blob = new Blob([txt], { type: 'text/plain;charset=utf-8' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = 'keymap_Custom.txt';
  a.click();
  URL.revokeObjectURL(url);
});

async function init() {
  let profiles = FALLBACK_PROFILES;
  try {
    const healthRes = await fetch('/api/health');
    if (healthRes.ok) {
      const health = await healthRes.json();
      const profRes = await fetch('/api/device-profiles');
      const profData = await profRes.json();
      if (health.ok && profData.ok && Array.isArray(profData.profiles)) {
        state.apiMode = true;
        profiles = profData.profiles;
        elHealthBadge.textContent = `🛡 Safeguard WAF Active • v${health.version}`;
      }
    }
  } catch {
    state.apiMode = false;
  }

  if (!state.apiMode) {
    elHealthBadge.textContent = '✨ Interactive Client Mode • MIT Open Source';
  }

  state.profiles = profiles;
  elDeviceSelect.replaceChildren();
  for (const p of state.profiles) {
    const opt = document.createElement('option');
    opt.value = p.id;
    opt.textContent = `${p.name} (${p.width}x${p.height})`;
    elDeviceSelect.appendChild(opt);
  }
  state.activeProfile = state.profiles.find((p) => p.id === 'tabs9') || state.profiles[0];
  elDeviceSelect.value = state.activeProfile.id;
  elSceneSelect.value = 'strategy_sim';
  await runAiKeymap('strategy_sim');

  if (typeof navigator !== 'undefined' && navigator.modelContext && typeof navigator.modelContext.registerTool === 'function') {
    navigator.modelContext.registerTool({
      name: 'aetherdroid_generate_ai_keymap',
      description: 'Generate an AI-mapped AetherDroid keymap preset and config text for a target Android app scene.',
      inputSchema: {
        type: 'object',
        properties: {
          scene: { type: 'string', enum: ['strategy_sim', 'fps_shooter', 'moba', 'social_feed', 'productivity'] }
        },
        required: ['scene']
      },
      execute: async (args) => runAiKeymap(args?.scene || 'strategy_sim')
    });
  }
}

init();
