import React, { useEffect } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { useGameSocket } from '../shared/hooks.js';
import { Lobby } from './Lobby.jsx';
import { QuestionStage } from './QuestionStage.jsx';
import { Ranking } from './Ranking.jsx';
import { Finale } from './Finale.jsx';
import './host.css';

const hello = { type: 'host' };
const questionPhases = ['QuestionOpen', 'Suspense', 'Reveal'];

export function HostApp() {
  const { data, status, notice, send } = useGameSocket(hello);
  const state = data?.state;
  const phase = state?.phase;
  const canAdvance = phase === 'Reveal' || phase === 'Ranking';
  // A fase vai junto para um toque atrasado não pular a etapa seguinte.
  const advance = () => send({ type: 'next', phase });

  useEffect(() => {
    if (!canAdvance) return;
    const onKey = event => {
      if (event.repeat || !['Space', 'ArrowRight', 'PageDown'].includes(event.code)) return;
      if (event.code === 'Space' && event.target.closest?.('button')) return;
      event.preventDefault();
      advance();
    };
    addEventListener('keydown', onKey);
    return () => removeEventListener('keydown', onKey);
  }, [canAdvance, phase]);

  const scene = !state ? null
    : phase === 'Lobby' ? { key: 'lobby', view: <Lobby state={state} joinHost={data.joinHost} onStart={(subjects, timings) => send({ type: 'start', subjects, timings })} /> }
    : questionPhases.includes(phase) ? { key: `q${state.questionNumber}`, view: <QuestionStage state={state} onAdvance={advance} /> }
    : phase === 'Ranking' ? { key: `r${state.questionNumber}`, view: <Ranking state={state} onAdvance={advance} /> }
    : { key: 'finale', view: <Finale players={state.players} onRestart={() => send({ type: 'restart' })} /> };

  return (
    <main className="stage" data-phase={phase}>
      <div className="lights" />
      <AnimatePresence mode="wait">
        {scene && (
          <motion.div key={scene.key} className="scene" initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }} transition={{ duration: .25 }}>
            {scene.view}
          </motion.div>
        )}
      </AnimatePresence>
      {(status === 'closed' || status === 'rejected') && (
        <div className="offline" role="alert">
          <h1>{status === 'rejected' ? notice : 'A tela perdeu a conexão com o servidor.'}</h1>
          <button className="action" onClick={() => location.reload()}>Conectar de novo</button>
        </div>
      )}
      {status === 'open' && notice && <p key={notice} className="toast" role="alert">{notice}</p>}
    </main>
  );
}
