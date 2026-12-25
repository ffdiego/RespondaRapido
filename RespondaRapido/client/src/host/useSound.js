import { useEffect, useRef, useState } from 'react';
import { createDesk, sounds } from './sound.js';

/** Toca o que mudou entre um estado e o seguinte. Devolve se o navegador já liberou o áudio. */
export function useSound(state) {
  const desk = useRef(null);
  const scene = useRef(null);
  const previous = useRef(null);
  const [ready, setReady] = useState(false);

  // O navegador pode exigir um toque na página antes de deixar tocar.
  useEffect(() => {
    const ctx = new AudioContext();
    desk.current = createDesk(ctx);
    const update = () => setReady(ctx.state === 'running');
    const unlock = () => ctx.resume();
    ctx.addEventListener('statechange', update);
    addEventListener('pointerdown', unlock);
    addEventListener('keydown', unlock);
    unlock();
    update();
    return () => { removeEventListener('pointerdown', unlock); removeEventListener('keydown', unlock); ctx.close(); };
  }, []);

  useEffect(() => {
    const before = previous.current;
    previous.current = state;
    const main = desk.current;
    if (!state || !before || main.ctx.state !== 'running') return;
    const now = main.ctx.currentTime + .02;

    if (state.phase === 'Lobby') {
      const known = new Map(before.players.map(p => [p.id, p.seat]));
      // Entrou ou trocou de personagem.
      if (before.phase === 'Lobby') state.players.filter(p => known.get(p.id) !== p.seat).forEach(p => sounds.join(main, now, p.seat));
    }
    const sameQuestion = before.questionNumber === state.questionNumber;
    const answered = list => list.filter(p => p.answered).length;
    if (sameQuestion && before.phase === 'QuestionOpen') {
      for (let i = answered(before.players); i < answered(state.players); i++) sounds.answer(main, now, i);
    }
    if (before.phase === state.phase && sameQuestion) return;

    // Cada fase tem seu canal: ao trocar de fase, o que sobrou da anterior some.
    scene.current?.gain.setTargetAtTime(0, now, .05);
    const channel = main.ctx.createGain();
    channel.connect(main.out);
    scene.current = channel;
    playPhase({ ...main, out: channel }, state, now);
  }, [state]);

  return ready;
}

function playPhase(desk, state, now) {
  const remaining = (state.remainingMs ?? 0) / 1000;
  const eachSecond = (from, play) => {
    for (let second = Math.min(from, Math.ceil(remaining)); second >= 1; second--) if (remaining - second >= -.05) play(now + Math.max(0, remaining - second), second);
  };
  switch (state.phase) {
    case 'Countdown': eachSecond(15, (at, second) => sounds.beat(desk, at, second)); break;
    case 'QuestionOpen': sounds.question(desk, now); eachSecond(5, (at, second) => sounds.tick(desk, at, second <= 2)); break;
    case 'Suspense': sounds.suspense(desk, now, state.suspenseSeconds); break;
    case 'Reveal': (state.players.some(p => p.correct) ? sounds.right : sounds.nobody)(desk, now); break;
    // Os instantes acompanham as animações de Ranking.jsx e Finale.jsx.
    case 'Ranking':
      if (state.players.some(p => p.correct)) sounds.coins(desk, now + .9);
      if (state.players.some(p => p.position !== p.previousPosition)) sounds.swap(desk, now + 2.4);
      break;
    case 'Finished': sounds.reveal(desk, now + .7); sounds.fanfare(desk, now + 2.6); break;
  }
}
