import { presetApi } from './api-client.js';
import { SoundscapeAudioEngine } from './audio-engine.js';
import { SpectrumVisualizer } from './visualizer.js';

const CHANNEL_KEYS = ['rain', 'brown', 'drone', 'chimes', 'fire'];

const state = {
  presets: [],
  activePresetId: null
};

const engine = new SoundscapeAudioEngine();

const els = {
  audioToggleBtn: document.getElementById('audio-toggle-btn'),
  audioPowerLabel: document.getElementById('audio-power-label'),
  audioStatusBadge: document.getElementById('audio-status-badge'),
  audioCanvas: document.getElementById('audio-canvas'),
  masterSlider: document.getElementById('slider-master'),
  masterVal: document.getElementById('val-master'),
  presetChips: document.getElementById('preset-chips'),
  savePresetForm: document.getElementById('save-preset-form'),
  presetNameInput: document.getElementById('preset-name-input'),
  updatePresetBtn: document.getElementById('update-preset-btn'),
  randomizeBtn: document.getElementById('randomize-btn'),
  silenceBtn: document.getElementById('silence-btn'),
  themeToggleBtn: document.getElementById('theme-toggle-btn'),
  themeIcon: document.getElementById('theme-icon'),
  themeLabel: document.getElementById('theme-label'),
  toastRegion: document.getElementById('toast-region')
};

const visualizer = new SpectrumVisualizer(els.audioCanvas, engine);

function showToast(message) {
  const toast = document.createElement('div');
  toast.className = 'toast';
  toast.textContent = message;
  els.toastRegion.appendChild(toast);

  window.setTimeout(() => {
    toast.remove();
  }, 3200);
}

function getActivePreset() {
  return state.presets.find((p) => p.id === state.activePresetId) || null;
}

function syncSlidersFromEngine() {
  for (const key of CHANNEL_KEYS) {
    const slider = document.getElementById(`slider-${key}`);
    const label = document.getElementById(`val-${key}`);
    if (slider) slider.value = String(engine.levels[key]);
    if (label) label.textContent = `${engine.levels[key]}%`;
  }
}

function updateEditControls() {
  const active = getActivePreset();
  const isCustom = Boolean(active && !active.isBuiltIn);
  els.updatePresetBtn.hidden = !isCustom;
}

function applyPreset(preset, notify = true) {
  state.activePresetId = preset.id;
  engine.setAllLevels(preset.channels);
  syncSlidersFromEngine();
  renderPresets();
  updateEditControls();
  if (notify) {
    showToast(`Loaded scene: ${preset.name}`);
  }
}

function renderPresets() {
  els.presetChips.innerHTML = '';

  for (const preset of state.presets) {
    const isActive = preset.id === state.activePresetId;
    const pill = document.createElement('div');
    pill.className = `preset-pill${isActive ? ' active' : ''}`;
    pill.setAttribute('role', 'listitem');

    const loadBtn = document.createElement('button');
    loadBtn.type = 'button';
    loadBtn.className = 'preset-chip-btn';
    loadBtn.textContent = preset.name;
    loadBtn.setAttribute('aria-pressed', isActive ? 'true' : 'false');
    loadBtn.addEventListener('click', () => applyPreset(preset));
    pill.appendChild(loadBtn);

    if (!preset.isBuiltIn) {
      const delBtn = document.createElement('button');
      delBtn.type = 'button';
      delBtn.className = 'preset-del-btn';
      delBtn.textContent = '✕';
      delBtn.setAttribute('aria-label', `Delete custom scene ${preset.name}`);
      delBtn.addEventListener('click', () => deleteCustomPreset(preset));
      pill.appendChild(delBtn);
    }

    els.presetChips.appendChild(pill);
  }
}

async function deleteCustomPreset(preset) {
  try {
    await presetApi.remove(preset.id);
    state.presets = state.presets.filter((p) => p.id !== preset.id);
    if (state.activePresetId === preset.id) {
      state.activePresetId = state.presets[0]?.id || null;
    }
    renderPresets();
    updateEditControls();
    showToast(`Deleted scene "${preset.name}"`);
  } catch (err) {
    showToast(`Could not delete scene: ${err.message}`);
  }
}

function bindEvents() {
  els.audioToggleBtn.addEventListener('click', () => {
    const enabled = engine.toggleEnabled();
    els.audioToggleBtn.setAttribute('aria-pressed', enabled ? 'true' : 'false');
    els.audioPowerLabel.textContent = enabled ? 'Mute Audio' : 'Enable Audio';
    els.audioStatusBadge.textContent = enabled ? 'Live Web Audio DSP Active' : 'Synth Muted';
  });

  els.masterSlider.addEventListener('input', () => {
    const val = Number(els.masterSlider.value) || 0;
    engine.setMasterLevel(val);
    els.masterVal.textContent = `${val}%`;
  });

  document.querySelectorAll('.viz-btn').forEach((btn) => {
    btn.addEventListener('click', () => {
      visualizer.setMode(btn.dataset.viz);
      document.querySelectorAll('.viz-btn').forEach((other) => {
        const active = other === btn;
        other.classList.toggle('active', active);
        other.setAttribute('aria-pressed', active ? 'true' : 'false');
      });
    });
  });

  document.querySelectorAll('.channel-slider[data-channel]').forEach((slider) => {
    slider.addEventListener('input', () => {
      const channel = slider.dataset.channel;
      const val = Number(slider.value) || 0;
      engine.setChannelLevel(channel, val);
      const label = document.getElementById(`val-${channel}`);
      if (label) label.textContent = `${val}%`;
    });
  });

  document.querySelectorAll('.mute-btn[data-mute]').forEach((btn) => {
    btn.addEventListener('click', () => {
      const channel = btn.dataset.mute;
      const isMuted = engine.toggleChannelMute(channel);
      btn.setAttribute('aria-pressed', isMuted ? 'true' : 'false');
      btn.textContent = isMuted ? 'Muted' : 'On';
      const card = btn.closest('.channel-card');
      if (card) card.classList.toggle('is-muted', isMuted);
    });
  });

  els.randomizeBtn.addEventListener('click', () => {
    const randomLevels = {};
    for (const key of CHANNEL_KEYS) {
      randomLevels[key] = Math.round((Math.random() * 85) / 5) * 5;
    }
    engine.setAllLevels(randomLevels);
    syncSlidersFromEngine();
    showToast('Generated a fresh ambient mix');
  });

  els.silenceBtn.addEventListener('click', () => {
    const zeroLevels = { rain: 0, brown: 0, drone: 0, chimes: 0, fire: 0 };
    engine.setAllLevels(zeroLevels);
    syncSlidersFromEngine();
    showToast('Cleared all channels to 0%');
  });

  els.savePresetForm.addEventListener('submit', async (event) => {
    event.preventDefault();
    const name = els.presetNameInput.value.trim();
    if (!name) return;

    try {
      const created = await presetApi.create(name, { ...engine.levels });
      state.presets.push(created);
      state.activePresetId = created.id;
      els.presetNameInput.value = '';
      renderPresets();
      updateEditControls();
      showToast(`Saved scene "${created.name}"`);
    } catch (err) {
      showToast(`Save failed: ${err.message}`);
    }
  });

  els.updatePresetBtn.addEventListener('click', async () => {
    const active = getActivePreset();
    if (!active || active.isBuiltIn) return;

    const nextName = els.presetNameInput.value.trim() || active.name;
    try {
      const updated = await presetApi.update(active.id, nextName, { ...engine.levels });
      const idx = state.presets.findIndex((p) => p.id === updated.id);
      if (idx >= 0) state.presets[idx] = updated;
      els.presetNameInput.value = '';
      renderPresets();
      showToast(`Updated scene "${updated.name}"`);
    } catch (err) {
      showToast(`Update failed: ${err.message}`);
    }
  });

  els.themeToggleBtn.addEventListener('click', () => {
    const html = document.documentElement;
    const nextTheme = html.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
    html.setAttribute('data-theme', nextTheme);
    const isDark = nextTheme === 'dark';
    els.themeIcon.textContent = isDark ? '☀' : '☾';
    els.themeLabel.textContent = isDark ? 'Light' : 'Dark';
    els.themeToggleBtn.setAttribute(
      'aria-label',
      isDark ? 'Switch to light theme' : 'Switch to dark theme'
    );
  });
}

async function init() {
  bindEvents();
  visualizer.start();

  try {
    state.presets = await presetApi.getAll();
    if (state.presets.length > 0) {
      applyPreset(state.presets[0], false);
    } else {
      syncSlidersFromEngine();
    }
  } catch (err) {
    syncSlidersFromEngine();
    showToast(`Could not load presets: ${err.message}`);
  }
}

init();
