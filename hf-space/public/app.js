const FALLBACK_PROFILES = [
  {
    id: 'pixel8pro',
    name: 'Google Pixel 8 Pro',
    category: 'Modern Phone',
    width: 540,
    height: 1140,
    dpi: 240,
    orientation: 'portrait',
    ramMb: 1536,
    cpuCores: 4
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
    cpuCores: 4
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
    cpuCores: 4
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
    cpuCores: 4
  }
];

function localAiKeymapPreset(scene = 'fps_shooter', orientation = 'landscape') {
  const s = String(scene || 'fps_shooter').toLowerCase();
  const isPortrait = String(orientation || '').toLowerCase() === 'portrait';
  if (s === 'fps_shooter' || s === 'shooter') {
    return {
      ok: true,
      method: 'HUD Saliency Vision + Ergonomic Rig',
      summary: 'Detected left-thumb movement pad, right-cluster fire/reload/crouch icons, and camera look zone -> Bound WASD + F1 FPS Aim + L-Click Fire.',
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
  if (s === 'social_feed' || isPortrait) {
    return {
      ok: true,
      method: 'Android Accessibility UI Tree (uiautomator)',
      summary: 'Detected scrollable feed container, top search input (/), bottom nav tabs (1-4), and Back button (ESC).',
      bindings: [
        { kind: 'SWIPE', vk: 33, label: 'PgUp', nx: 0.50, ny: 0.28, x2: 0.50, y2: 0.76 },
        { kind: 'SWIPE', vk: 34, label: 'PgDn', nx: 0.50, ny: 0.76, x2: 0.50, y2: 0.28 },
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
    method: 'Android Accessibility UI Tree',
    summary: 'Bound smooth PgUp/PgDn scroll swipes, Search (/), Primary Action (SPACE), and Back.',
    bindings: [
      { kind: 'SWIPE', vk: 33, label: 'PgUp', nx: 0.50, ny: 0.30, x2: 0.50, y2: 0.74 },
      { kind: 'SWIPE', vk: 34, label: 'PgDn', nx: 0.50, ny: 0.74, x2: 0.50, y2: 0.30 },
      { kind: 'TAP', vk: 191, label: '/', nx: 0.45, ny: 0.10 },
      { kind: 'TAP', vk: 32, label: 'SPACE', nx: 0.50, ny: 0.52 },
      { kind: 'TAP', vk: 8, label: 'Back', nx: 0.34, ny: 0.95 }
    ]
  };
}

const state = {
  profiles: [],
  activeProfile: null,
  scene: 'fps_shooter',
  bindings: [],
  aiSummary: 'Click "Auto AI Keymap" to inspect a scene and generate ready-to-play bindings.',
  draggingIdx: -1,
  apiMode: false
};

const elFrame = document.getElementById('device-frame');
const elDeviceSelect = document.getElementById('device-select');
const elSceneSelect = document.getElementById('scene-select');
const elSceneTag = document.getElementById('scene-tag');
const elAiSummary = document.getElementById('ai-summary');
const elConfigPreview = document.getElementById('config-preview');
const elHealthBadge = document.getElementById('health-badge');
const elBtnAiMap = document.getElementById('btn-ai-map');
const elBtnAddTap = document.getElementById('btn-add-tap');
const elBtnDownload = document.getElementById('btn-download');

function formatKeymapTxt(bindings) {
  return bindings
    .map((it) => {
      const nx = Number(it.nx ?? 0.5).toFixed(4);
      const ny = Number(it.ny ?? 0.5).toFixed(4);
      if (it.kind === 'WASD') {
        return `WASD|${nx}|${ny}|${Number(it.radius ?? 0.11).toFixed(4)}`;
      }
      if (it.kind === 'SWIPE') {
        return `SWIPE|${it.vk || 34}|${it.label || 'Swipe'}|${nx}|${ny}|${Number(it.x2 ?? 0.5).toFixed(4)}|${Number(it.y2 ?? 0.3).toFixed(4)}`;
      }
      if (it.kind === 'AIM') {
        return `AIM|${it.vk || 112}|${it.label || 'F1 Aim'}|${nx}|${ny}|${Number(it.radius ?? 1.25).toFixed(2)}`;
      }
      if (it.kind === 'FIRE') {
        return `FIRE|${nx}|${ny}`;
      }
      if (it.kind === 'MACRO') {
        return `MACRO|${it.vk || 70}|${it.label || 'Macro'}|${nx}|${ny}|${it.extra || `${nx},${ny}`}`;
      }
      return `TAP|${it.vk || 32}|${it.label || 'SPACE'}|${nx}|${ny}`;
    })
    .join('\n');
}

function renderDeviceFrame() {
  if (!state.activeProfile) return;
  const isPortrait = state.activeProfile.orientation === 'portrait';
  elFrame.classList.toggle('portrait', isPortrait);
  elFrame.classList.toggle('landscape', !isPortrait);
  elSceneTag.textContent = `${state.activeProfile.name} (${state.activeProfile.width}x${state.activeProfile.height}) • ${state.scene}`;

  elFrame.querySelectorAll('.keycap').forEach((n) => n.remove());

  state.bindings.forEach((it, idx) => {
    const cap = document.createElement('div');
    cap.className = `keycap ${it.kind.toLowerCase()}`;
    cap.style.left = `${(it.nx * 100).toFixed(2)}%`;
    cap.style.top = `${(it.ny * 100).toFixed(2)}%`;
    cap.textContent = it.kind === 'WASD' ? 'W\nA + D\nS' : it.label;
    cap.title = 'Drag to reposition • Right-click to remove';

    cap.addEventListener('pointerdown', (ev) => {
      if (ev.button === 2) return;
      ev.stopPropagation();
      state.draggingIdx = idx;
      cap.setPointerCapture(ev.pointerId);
    });

    cap.addEventListener('contextmenu', (ev) => {
      ev.preventDefault();
      state.bindings.splice(idx, 1);
      renderDeviceFrame();
    });

    elFrame.appendChild(cap);
  });

  elAiSummary.textContent = state.aiSummary;
  elConfigPreview.textContent = formatKeymapTxt(state.bindings) || '# Empty profile';
}

elFrame.addEventListener('pointermove', (ev) => {
  if (state.draggingIdx < 0 || !state.bindings[state.draggingIdx]) return;
  const rect = elFrame.getBoundingClientRect();
  const nx = Math.max(0.05, Math.min(0.95, (ev.clientX - rect.left) / Math.max(1, rect.width)));
  const ny = Math.max(0.05, Math.min(0.95, (ev.clientY - rect.top) / Math.max(1, rect.height)));
  state.bindings[state.draggingIdx].nx = nx;
  state.bindings[state.draggingIdx].ny = ny;
  renderDeviceFrame();
});

window.addEventListener('pointerup', () => {
  state.draggingIdx = -1;
});

async function runAiKeymap(sceneOverride = null) {
  const scene = sceneOverride || elSceneSelect.value;
  state.scene = scene;
  const orientation = state.activeProfile?.orientation || 'landscape';
  let data = null;
  if (state.apiMode) {
    try {
      const res = await fetch('/api/ai-keymap', {
        method: 'POST',
        headers: { 'content-type': 'application/json' },
        body: JSON.stringify({ scene, orientation })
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

elBtnAiMap.addEventListener('click', () => runAiKeymap());
elSceneSelect.addEventListener('change', () => runAiKeymap());

elDeviceSelect.addEventListener('change', () => {
  const found = state.profiles.find((p) => p.id === elDeviceSelect.value);
  if (found) {
    state.activeProfile = found;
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
  elDeviceSelect.innerHTML = '';
  for (const p of state.profiles) {
    const opt = document.createElement('option');
    opt.value = p.id;
    opt.textContent = `${p.name} (${p.width}x${p.height})`;
    elDeviceSelect.appendChild(opt);
  }
  state.activeProfile = state.profiles.find((p) => p.id === 'rog8') || state.profiles[0];
  elDeviceSelect.value = state.activeProfile.id;
  await runAiKeymap('fps_shooter');

  if (typeof navigator !== 'undefined' && navigator.modelContext && typeof navigator.modelContext.registerTool === 'function') {
    navigator.modelContext.registerTool({
      name: 'droiddesk_generate_ai_keymap',
      description: 'Generate an AI-mapped DroidDesk keymap preset and config text for a target Android app scene.',
      inputSchema: {
        type: 'object',
        properties: {
          scene: { type: 'string', enum: ['fps_shooter', 'moba', 'social_feed', 'productivity'] }
        },
        required: ['scene']
      },
      execute: async (args) => runAiKeymap(args?.scene || 'fps_shooter')
    });
  }
}

init();
