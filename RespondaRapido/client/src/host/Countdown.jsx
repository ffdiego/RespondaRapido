import React from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { Face } from '../shared/Face.jsx';
import { useCountdown } from '../shared/hooks.js';

export function Countdown({ state }) {
  const seconds = Math.max(1, useCountdown(state.remainingMs));
  return (
    <div className="countdown" role="timer">
      <h1>Vai começar!</h1>
      <div className="countdown-number">
        <AnimatePresence initial={false}>
          <motion.b key={seconds} initial={{ scale: 2.4, opacity: 0, rotate: -8 }} animate={{ scale: 1, opacity: 1, rotate: seconds % 2 ? 3 : -3 }} exit={{ scale: .3, opacity: 0 }}
            transition={{ type: 'spring', stiffness: 380, damping: 20 }}>{seconds}</motion.b>
        </AnimatePresence>
      </div>
      <ul className="lineup" data-crowded={state.players.length > 10 || undefined}>
        {state.players.map((player, i) => (
          <motion.li key={player.id} animate={{ y: [0, '-35%', 0] }} transition={{ duration: .5, repeat: Infinity, repeatDelay: .5, delay: (i % 6) * .06 }}>
            <Face seat={player.seat} mood={player.connected ? 'happy' : 'offline'} />
          </motion.li>
        ))}
      </ul>
    </div>
  );
}
