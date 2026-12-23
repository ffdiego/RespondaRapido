import React, { useMemo } from 'react';
import { motion } from 'motion/react';
import { Face } from '../shared/Face.jsx';
import { money, seatColor } from '../shared/format.js';
import { rankOf } from './Ranking.jsx';

const steps = [{ height: 25, delay: 2.6 }, { height: 18, delay: 1.5 }, { height: 12, delay: .5 }];
const finale = 3.4;

function Confetti() {
  const pieces = useMemo(() => Array.from({ length: 90 }, (_, i) => ({
    left: `${Math.random() * 100}%`, background: seatColor(i),
    animationDelay: `${finale + Math.random() * 2.5}s`, animationDuration: `${2.6 + Math.random() * 2.4}s`, '--giro': `${Math.random() * 1400 - 700}deg`,
  })), []);
  return <div className="confetti" aria-hidden="true">{pieces.map((style, i) => <i key={i} style={style} />)}</div>;
}

export function Podium({ players, onRestart }) {
  const ordered = [...players].sort((a, b) => a.position - b.position);
  const rest = ordered.slice(3);
  return (
    <div className="podium">
      <Confetti />
      <ol className="blocks">
        {ordered.slice(0, 3).map((player, place) => (
          <li key={player.id} data-place={place + 1} style={{ '--cor': seatColor(player.seat) }}>
            <motion.div className="champion" initial={{ y: 80, opacity: 0, scale: .3 }} animate={{ y: 0, opacity: 1, scale: 1 }} transition={{ type: 'spring', stiffness: 220, damping: 13, delay: steps[place].delay + .5 }}>
              <i><Face seat={player.seat} mood="happy" /></i><b>{player.name}</b><span>{money(player.balance)}</span>
            </motion.div>
            <motion.div className="block" initial={{ height: 0 }} animate={{ height: `${steps[place].height}rem` }} transition={{ duration: .6, ease: 'easeOut', delay: steps[place].delay }}>{rankOf(players, player)}º</motion.div>
          </li>
        ))}
      </ol>
      <motion.aside initial={{ opacity: 0 }} animate={{ opacity: 1 }} transition={{ delay: finale }}>
        <h1>Fim de jogo!</h1>
        {rest.length > 0 && <ol className="rest" data-crowded={rest.length > 9 || undefined}>{rest.map(p => <li key={p.id}><span>{rankOf(players, p)}º</span><i><Face seat={p.seat} /></i><b>{p.name}</b><em>{money(p.balance)}</em></li>)}</ol>}
        <button className="action" onClick={onRestart}>Nova partida</button>
      </motion.aside>
    </div>
  );
}
