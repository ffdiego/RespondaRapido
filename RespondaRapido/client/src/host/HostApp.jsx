import React from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { useGameSocket } from '../shared/hooks.js';
import { Countdown } from './Countdown.jsx';
import { Finale } from './Finale.jsx';
import { Lobby } from './Lobby.jsx';
import { QuestionStage } from './QuestionStage.jsx';
import { Ranking } from './Ranking.jsx';
import { useSound } from './useSound.js';
import './host.css';

const hello = { type: 'host' };

function sceneOf(state, joinHost) {
  switch (state?.phase) {
    case undefined: return null;
    case 'Lobby': return { key: 'lobby', view: <Lobby state={state} joinHost={joinHost} /> };
    case 'Countdown': return { key: 'countdown', view: <Countdown state={state} /> };
    case 'Ranking': return { key: `r${state.questionNumber}`, view: <Ranking state={state} /> };
    case 'Finished': return { key: 'finale', view: <Finale state={state} /> };
    default: return { key: `q${state.questionNumber}`, view: <QuestionStage state={state} /> };
  }
}

/** A tela grande só mostra: quem comanda é o celular de quem lidera a sala. */
export function HostApp() {
  const { data, status, notice } = useGameSocket(hello);
  const soundReady = useSound(data?.state);
  const scene = sceneOf(data?.state, data?.joinHost);

  return (
    <main className="stage" data-phase={data?.state.phase}>
      <div className="lights" />
      <AnimatePresence mode="wait">
        {scene && (
          <motion.div key={scene.key} className="scene" initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }} transition={{ duration: .25 }}>
            {scene.view}
          </motion.div>
        )}
      </AnimatePresence>
      {!soundReady && <p className="sound-hint">Clique em qualquer lugar para ligar o som</p>}
      {status === 'reconnecting' && (
        <div className="offline" role="alert"><h1>{notice || 'Sem conexão com o servidor.'}</h1><p>Tentando de novo…</p></div>
      )}
    </main>
  );
}
