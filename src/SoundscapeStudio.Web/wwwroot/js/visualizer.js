export class SpectrumVisualizer {
  constructor(canvas, engine) {
    this.canvas = canvas;
    this.ctx = canvas.getContext('2d');
    this.engine = engine;
    this.mode = 'bars';
    this.phase = 0;
    this.freqData = new Uint8Array(128);
    this.waveData = new Uint8Array(128);
    this.reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  }

  setMode(mode) {
    this.mode = mode === 'wave' ? 'wave' : 'bars';
  }

  start() {
    const drawFrame = () => {
      this.#render();
      window.requestAnimationFrame(drawFrame);
    };
    window.requestAnimationFrame(drawFrame);
  }

  #render() {
    const c = this.ctx;
    const w = this.canvas.width;
    const h = this.canvas.height;
    c.clearRect(0, 0, w, h);

    if (!this.engine.enabled && !this.reducedMotion) {
      this.phase += 0.03;
    }

    if (this.mode === 'wave') {
      this.#drawWave(c, w, h);
    } else {
      this.#drawBars(c, w, h);
    }
  }

  #drawBars(c, w, h) {
    const barCount = 48;
    const gap = 5;
    const barWidth = (w - gap * (barCount - 1)) / barCount;
    const active = this.engine.enabled && Boolean(this.engine.analyser);

    if (active) {
      this.engine.analyser.getByteFrequencyData(this.freqData);
    }

    const avgMix = Math.max(0.18, this.engine.getActiveAverageMix());

    for (let i = 0; i < barCount; i++) {
      let magnitude;
      if (active) {
        magnitude = this.freqData[i] / 255;
      } else {
        const wave = Math.sin(this.phase + i * 0.28) * 0.5 + 0.5;
        magnitude = (0.1 + wave * 0.36) * avgMix;
      }

      const barHeight = Math.max(6, magnitude * (h - 46));
      const x = i * (barWidth + gap);
      const y = h - barHeight - 8;

      c.fillStyle = active ? '#38bdf8' : 'rgba(56, 189, 248, 0.42)';
      c.fillRect(x, y, barWidth, barHeight);
    }
  }

  #drawWave(c, w, h) {
    const active = this.engine.enabled && Boolean(this.engine.analyser);
    const midY = h * 0.62;
    const avgMix = Math.max(0.2, this.engine.getActiveAverageMix());

    c.beginPath();
    c.lineWidth = 2.5;
    c.strokeStyle = active ? '#38bdf8' : 'rgba(56, 189, 248, 0.55)';

    if (active) {
      this.engine.analyser.getByteTimeDomainData(this.waveData);
      const slice = w / (this.waveData.length - 1);
      for (let i = 0; i < this.waveData.length; i++) {
        const v = (this.waveData[i] - 128) / 128;
        const y = midY + v * (h * 0.32);
        if (i === 0) c.moveTo(0, y);
        else c.lineTo(i * slice, y);
      }
    } else {
      const points = 96;
      for (let i = 0; i <= points; i++) {
        const x = (i / points) * w;
        const y = midY + Math.sin(this.phase * 1.4 + i * 0.2) * (18 * avgMix);
        if (i === 0) c.moveTo(x, y);
        else c.lineTo(x, y);
      }
    }

    c.stroke();
  }
}
