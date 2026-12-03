const state = {
  profiles: [],
  activeProfile: null,
  scene: 'fps_shooter',
  bindings: [],
  aiSummary: 'Click "Auto AI Keymap" to inspect a scene and generate ready-to-play bindings.',
  draggingIdx: -1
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

  // Remove old keycaps cleanly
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
  const res = await fetch('/api/ai-keymap', {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ scene, orientation })
  });
  const data = await res.json();
  if (data.ok) {
    state.bindings = data.bindings || [];
    state.aiSummary = `🤖 ${data.method}: ${data.summary}`;
    renderDeviceFrame();
  }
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
  try {
    const [healthRes, profRes] = await Promise.all([
      fetch('/api/health'),
      fetch('/api/device-profiles')
    ]);
    const health = await healthRes.json();
    const profData = await profRes.json();
    if (health.ok) {
      elHealthBadge.textContent = `🛡 Safeguard WAF Active • v${health.version}`;
    }
    if (profData.ok && Array.isArray(profData.profiles)) {
      state.profiles = profData.profiles;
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
    }
  } catch (err) {
    elHealthBadge.textContent = 'Offline Preview Mode';
  }

  // Register WebMCP browser tools for AI agents (/Web_performance protocol)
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
