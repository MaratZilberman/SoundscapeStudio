const CHIME_SCALE_HZ = [440, 523.25, 587.33, 659.25, 783.99, 880];

function createNoiseBuffer(ctx, kind) {
  const length = ctx.sampleRate * 3;
  const buffer = ctx.createBuffer(1, length, ctx.sampleRate);
  const output = buffer.getChannelData(0);

  let lastOut = 0;
  let b0 = 0;
  let b1 = 0;
  let b2 = 0;
  let b3 = 0;
  let b4 = 0;
  let b5 = 0;
  let b6 = 0;

  for (let i = 0; i < length; i++) {
    const white = Math.random() * 2 - 1;
    if (kind === 'brown') {
      output[i] = (lastOut + 0.02 * white) / 1.02;
      lastOut = output[i];
      output[i] *= 3.2;
    } else {
      // Paul Kellet pink-noise approximation
      b0 = 0.99886 * b0 + white * 0.0555179;
      b1 = 0.99332 * b1 + white * 0.0750759;
      b2 = 0.96900 * b2 + white * 0.1538520;
      b3 = 0.86650 * b3 + white * 0.3104856;
      b4 = 0.55000 * b4 + white * 0.5329522;
      b5 = -0.7616 * b5 - white * 0.0168980;
      output[i] = (b0 + b1 + b2 + b3 + b4 + b5 + b6 + white * 0.5362) * 0.08;
      b6 = white * 0.115926;
    }
  }

  return buffer;
}

export class SoundscapeAudioEngine {
  constructor() {
    this.ctx = null;
    this.enabled = false;
    this.masterLevel = 75;
    this.masterGain = null;
    this.analyser = null;
    this.channelGains = {};
    this.levels = { rain: 65, brown: 25, drone: 40, chimes: 20, fire: 45 };
    this.muted = { rain: false, brown: false, drone: false, chimes: false, fire: false };
    this.chimeTimer = null;
    this.crackleTimer = null;
  }

  init() {
    if (this.ctx) return true;

    const AudioCtx = window.AudioContext || window.webkitAudioContext;
    if (!AudioCtx) return false;

    const ctx = new AudioCtx();
    this.ctx = ctx;

    const masterGain = ctx.createGain();
    masterGain.gain.value = (this.masterLevel / 100) * 0.8;

    const analyser = ctx.createAnalyser();
    analyser.fftSize = 256;
    analyser.smoothingTimeConstant = 0.82;

    masterGain.connect(analyser);
    analyser.connect(ctx.destination);

    this.masterGain = masterGain;
    this.analyser = analyser;

    this.#buildRainChannel(ctx, masterGain);
    this.#buildBrownChannel(ctx, masterGain);
    this.#buildDroneChannel(ctx, masterGain);
    this.#buildChimesChannel(ctx, masterGain);
    this.#buildFireChannel(ctx, masterGain);

    this.#syncGains();
    this.#startGenerativeSchedulers();
    return true;
  }

  toggleEnabled() {
    if (!this.init()) return false;

    this.enabled = !this.enabled;
    if (this.enabled && this.ctx.state === 'suspended') {
      this.ctx.resume();
    }
    this.#syncGains();
    return this.enabled;
  }

  setMasterLevel(level) {
    this.masterLevel = Math.max(0, Math.min(100, Number(level) || 0));
    if (this.ctx && this.masterGain) {
      this.masterGain.gain.setTargetAtTime(
        (this.masterLevel / 100) * 0.8,
        this.ctx.currentTime,
        0.05
      );
    }
  }

  setChannelLevel(channel, level) {
    this.levels[channel] = Math.max(0, Math.min(100, Number(level) || 0));
    this.#syncGains();
  }

  setAllLevels(levels) {
    for (const key of Object.keys(this.levels)) {
      if (typeof levels[key] === 'number') {
        this.levels[key] = Math.max(0, Math.min(100, levels[key]));
      }
    }
    this.#syncGains();
  }

  toggleChannelMute(channel) {
    this.muted[channel] = !this.muted[channel];
    this.#syncGains();
    return this.muted[channel];
  }

  getActiveAverageMix() {
    const keys = Object.keys(this.levels);
    const total = keys.reduce((sum, key) => sum + (this.muted[key] ? 0 : this.levels[key]), 0);
    return (total / (keys.length * 100)) * (this.masterLevel / 100);
  }

  #buildRainChannel(ctx, master) {
    const src = ctx.createBufferSource();
    src.buffer = createNoiseBuffer(ctx, 'pink');
    src.loop = true;

    const filter = ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.value = 1250;
    filter.Q.value = 0.55;

    const gain = ctx.createGain();
    src.connect(filter);
    filter.connect(gain);
    gain.connect(master);
    src.start();
    this.channelGains.rain = gain;
  }

  #buildBrownChannel(ctx, master) {
    const src = ctx.createBufferSource();
    src.buffer = createNoiseBuffer(ctx, 'brown');
    src.loop = true;

    const filter = ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.value = 340;

    const gain = ctx.createGain();
    src.connect(filter);
    filter.connect(gain);
    gain.connect(master);
    src.start();
    this.channelGains.brown = gain;
  }

  #buildDroneChannel(ctx, master) {
    const gain = ctx.createGain();
    const filter = ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.value = 420;

    [110, 164.81, 220.5, 277.18].forEach((freq, idx) => {
      const osc = ctx.createOscillator();
      osc.type = idx % 2 === 0 ? 'sine' : 'triangle';
      osc.frequency.value = freq;

      const oscGain = ctx.createGain();
      oscGain.gain.value = 0.12;
      osc.connect(oscGain);
      oscGain.connect(filter);
      osc.start();
    });

    filter.connect(gain);
    gain.connect(master);
    this.channelGains.drone = gain;
  }

  #buildChimesChannel(ctx, master) {
    const gain = ctx.createGain();
    gain.connect(master);
    this.channelGains.chimes = gain;
  }

  #buildFireChannel(ctx, master) {
    const gain = ctx.createGain();
    const base = ctx.createBufferSource();
    base.buffer = createNoiseBuffer(ctx, 'brown');
    base.loop = true;

    const low = ctx.createBiquadFilter();
    low.type = 'lowpass';
    low.frequency.value = 180;

    const rumbleGain = ctx.createGain();
    rumbleGain.gain.value = 0.45;

    base.connect(low);
    low.connect(rumbleGain);
    rumbleGain.connect(gain);
    base.start();
    gain.connect(master);
    this.channelGains.fire = gain;
  }

  #syncGains() {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;

    for (const [channel, gainNode] of Object.entries(this.channelGains)) {
      const active = this.enabled && !this.muted[channel];
      const target = active ? (this.levels[channel] / 100) * 0.55 : 0;
      gainNode.gain.setTargetAtTime(target, now, 0.06);
    }
  }

  #startGenerativeSchedulers() {
    this.chimeTimer = window.setInterval(() => {
      if (!this.enabled || !this.ctx || this.muted.chimes || this.levels.chimes <= 2) return;
      if (Math.random() > 0.55) return;

      const now = this.ctx.currentTime;
      const osc = this.ctx.createOscillator();
      const env = this.ctx.createGain();
      osc.type = 'sine';
      osc.frequency.value = CHIME_SCALE_HZ[Math.floor(Math.random() * CHIME_SCALE_HZ.length)];

      env.gain.setValueAtTime(0.001, now);
      env.gain.exponentialRampToValueAtTime(0.18, now + 0.04);
      env.gain.exponentialRampToValueAtTime(0.0001, now + 2.4);

      osc.connect(env);
      env.connect(this.channelGains.chimes);
      osc.start(now);
      osc.stop(now + 2.5);
    }, 1800);

    this.crackleTimer = window.setInterval(() => {
      if (!this.enabled || !this.ctx || this.muted.fire || this.levels.fire <= 2) return;
      if (Math.random() > 0.65) return;

      const now = this.ctx.currentTime;
      const osc = this.ctx.createOscillator();
      const filter = this.ctx.createBiquadFilter();
      const env = this.ctx.createGain();

      osc.type = 'sawtooth';
      osc.frequency.value = 900 + Math.random() * 1800;
      filter.type = 'bandpass';
      filter.frequency.value = 1800;

      env.gain.setValueAtTime(0.14, now);
      env.gain.exponentialRampToValueAtTime(0.001, now + 0.035);

      osc.connect(filter);
      filter.connect(env);
      env.connect(this.channelGains.fire);
      osc.start(now);
      osc.stop(now + 0.04);
    }, 260);
  }
}
