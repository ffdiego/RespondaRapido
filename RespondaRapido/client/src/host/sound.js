/**
 * Sons sintetizados na hora pelo Web Audio: nenhum arquivo, nenhuma licença, funciona sem internet.
 * Cada som recebe a mesa (`desk`) e o instante em que deve tocar.
 */
const note = semitones => 440 * 2 ** (semitones / 12); // 0 = lá 440
const pentatonic = [-9, -7, -5, -2, 0, 3, 5, 7, 10, 12, 15, 17];

function tone({ ctx, out }, at, { freq, to = freq, type = 'sine', length = .2, volume = .3, attack = .005, cutoff }) {
  const osc = ctx.createOscillator();
  const gain = ctx.createGain();
  osc.type = type;
  osc.frequency.setValueAtTime(freq, at);
  if (to !== freq) osc.frequency.exponentialRampToValueAtTime(to, at + length);
  gain.gain.setValueAtTime(0, at);
  gain.gain.linearRampToValueAtTime(volume, at + attack);
  gain.gain.exponentialRampToValueAtTime(.0001, at + length);
  let tail = osc.connect(gain);
  if (cutoff) {
    const filter = ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.value = cutoff;
    tail = tail.connect(filter);
  }
  tail.connect(out);
  osc.start(at);
  osc.stop(at + length + .05);
  return osc;
}

function noise({ ctx, out, hiss }, at, { length = .1, volume = .2, attack = .002, filter = 'bandpass', freq = 1000, to = freq, q = 1 }) {
  const source = ctx.createBufferSource();
  source.buffer = hiss;
  source.loop = true;
  const shape = ctx.createBiquadFilter();
  shape.type = filter;
  shape.Q.value = q;
  shape.frequency.setValueAtTime(freq, at);
  if (to !== freq) shape.frequency.exponentialRampToValueAtTime(to, at + length);
  const gain = ctx.createGain();
  gain.gain.setValueAtTime(0, at);
  gain.gain.linearRampToValueAtTime(volume, at + attack);
  gain.gain.exponentialRampToValueAtTime(.0001, at + length);
  source.connect(shape).connect(gain).connect(out);
  source.start(at, Math.random());
  source.stop(at + length + .05);
}

const brass = (desk, at, semitones, length, volume = .16) => semitones.forEach(s => {
  tone(desk, at, { freq: note(s), type: 'sawtooth', length, volume, attack: .025, cutoff: 2400 });
  tone(desk, at, { freq: note(s) * 1.006, type: 'sawtooth', length, volume: volume * .6, attack: .03, cutoff: 1800 });
});
const cymbal = (desk, at, length = 1.6, volume = .16) => noise(desk, at, { length, volume, filter: 'highpass', freq: 5200 });

export const sounds = {
  join(desk, at, index) {
    const base = note(pentatonic[index % pentatonic.length]);
    tone(desk, at, { freq: base * .6, to: base * 1.2, length: .16, volume: .35 });
    tone(desk, at + .09, { freq: base * 1.5, length: .25, volume: .18, type: 'triangle' });
  },
  /** Sobe uma nota a cada resposta: dá para ouvir que está quase todo mundo. */
  answer(desk, at, index) {
    const freq = note(pentatonic[index % pentatonic.length]);
    tone(desk, at, { freq, length: .45, volume: .4 });
    tone(desk, at, { freq: freq * 4, length: .12, volume: .14 });
    noise(desk, at, { length: .03, volume: .12, freq: 3000 });
  },
  tick(desk, at, strong) {
    tone(desk, at, { freq: strong ? 1320 : 990, to: strong ? 1100 : 820, type: 'triangle', length: .09, volume: .4 });
    noise(desk, at, { length: .025, volume: .16, freq: 2600 });
  },
  beat(desk, at, remaining) {
    tone(desk, at, { freq: 150, to: 55, length: .3, volume: .7 });
    tone(desk, at, { freq: note(-9 + (remaining === 1 ? 7 : 0)), type: 'square', length: .22, volume: .13, cutoff: 2200 });
  },
  question(desk, at) {
    [-5, 0, 4, 7].forEach((s, i) => tone(desk, at + i * .07, { freq: note(s + 3), type: 'square', length: .28, volume: .13, cutoff: 2600 }));
    noise(desk, at, { length: .35, volume: .1, attack: .12, freq: 700, to: 4200 });
  },
  /** Rufar que cresce, coração batendo e uma nota que sobe, até a hora da resposta. */
  suspense(desk, at, seconds) {
    const start = .7;
    tone(desk, at, { freq: 110, to: 42, length: .9, volume: .6 });
    for (let t = start, stroke = 0; t < seconds; t += .042, stroke++) {
      const growth = (t - start) / Math.max(.1, seconds - start);
      noise(desk, at + t, { length: .07, volume: (.05 + .17 * growth ** 1.6) * (stroke % 2 ? .75 : 1), freq: 210 + 130 * growth, q: .7 });
    }
    for (let t = start; t < seconds; t += Math.max(.34, .85 - t * .09)) {
      tone(desk, at + t, { freq: 75, to: 45, length: .16, volume: .6 });
      tone(desk, at + t + .15, { freq: 65, to: 40, length: .16, volume: .4 });
    }
    if (seconds > start + .5) tone(desk, at + start, { freq: note(-24), to: note(-5), type: 'sawtooth', length: seconds - start + 1.5, volume: .1, attack: seconds - start, cutoff: 900 });
  },
  right(desk, at) {
    cymbal(desk, at);
    [3, 7, 10].forEach((s, i) => brass(desk, at + i * .09, [s - 12], .22));
    brass(desk, at + .27, [-9, -5, -2, 3], 1.1, .13);
    [15, 19, 22, 27].forEach((s, i) => tone(desk, at + .3 + i * .07, { freq: note(s), length: .5, volume: .12 }));
  },
  nobody(desk, at) {
    [-11, -12, -13].forEach((s, i) => brass(desk, at + i * .3, [s], .3, .2));
    const last = tone(desk, at + .9, { freq: note(-14), to: note(-17), type: 'sawtooth', length: 1.2, volume: .26, attack: .03, cutoff: 1300 });
    const shake = desk.ctx.createOscillator();
    const depth = desk.ctx.createGain();
    shake.frequency.value = 6;
    depth.gain.value = 7;
    shake.connect(depth).connect(last.frequency);
    shake.start(at + .9);
    shake.stop(at + 2.2);
  },
  coins(desk, at) {
    for (let i = 0; i < 12; i++) tone(desk, at + i * .085, { freq: note(15 + (i % 3) * 4 + Math.floor(i / 3) * 2), type: 'square', length: .09, volume: .11, cutoff: 6000 });
    tone(desk, at + 1.05, { freq: note(27), length: .5, volume: .14 });
  },
  swap(desk, at) {
    noise(desk, at, { length: .75, volume: .26, attack: .3, freq: 350, to: 2600, q: 1.4 });
    tone(desk, at + .1, { freq: 220, to: 520, length: .6, volume: .1, attack: .2, type: 'triangle' });
  },
  reveal(desk, at) {
    tone(desk, at, { freq: 140, to: 50, length: .4, volume: .6 });
    brass(desk, at + .05, [-9, -5, -2], .6, .1);
  },
  fanfare(desk, at) {
    [0, .16, .32].forEach(t => brass(desk, at + t, [-9, -5, -2], .15, .13));
    brass(desk, at + .5, [-4, 0, 3], .35, .13);
    brass(desk, at + .88, [-2, 2, 5], .35, .13);
    brass(desk, at + 1.26, [-9, -5, -2, 3, 7], 2.2, .12);
    cymbal(desk, at + 1.26, 2.6, .2);
    [15, 19, 22, 27, 31, 34].forEach((s, i) => tone(desk, at + 1.35 + i * .08, { freq: note(s), length: .7, volume: .09 }));
  },
};

/** Mesa de som: compressor e um pouco de sala, para a TV não estourar nem soar seca. */
export function createDesk(ctx, destination = ctx.destination) {
  const out = ctx.createGain();
  const limiter = ctx.createDynamicsCompressor();
  limiter.threshold.value = -16;
  limiter.ratio.value = 8;
  limiter.attack.value = .001;
  // O compressor do navegador devolve volume por conta própria; aqui sobra folga para não distorcer.
  const master = ctx.createGain();
  master.gain.value = .55;
  const echo = ctx.createConvolver();
  const wet = ctx.createGain();
  wet.gain.value = .16;
  const room = ctx.createBuffer(2, ctx.sampleRate * .9, ctx.sampleRate);
  for (let c = 0; c < 2; c++) room.getChannelData(c).forEach((_, i, data) => { data[i] = (Math.random() * 2 - 1) * (1 - i / data.length) ** 3; });
  echo.buffer = room;
  const hiss = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate);
  hiss.getChannelData(0).forEach((_, i, data) => { data[i] = Math.random() * 2 - 1; });
  out.connect(limiter);
  out.connect(echo).connect(wet).connect(limiter);
  limiter.connect(master).connect(destination);
  return { ctx, out, hiss };
}
