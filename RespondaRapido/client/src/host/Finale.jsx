import React, { useMemo } from 'react';
import { motion } from 'motion/react';
import { Face } from '../shared/Face.jsx';
import { hits, money, seatColor } from '../shared/format.js';

const finale = 4.2;
const names = new Intl.ListFormat('pt-BR');

/** Mais dinheiro, com os acertos no desempate. Zero não vence. */
function richestOf(players) {
  const balance = Math.max(0, ...players.map(p => p.balance));
  const richest = players.filter(p => balance > 0 && p.balance === balance);
  const correct = Math.max(0, ...richest.map(p => p.correctCount));
  return richest.filter(p => p.correctCount === correct);
}

function Confetti() {
  const pieces = useMemo(() => Array.from({ length: 90 }, (_, i) => ({
    left: `${Math.random() * 100}%`, background: seatColor(i),
    animationDelay: `${finale + Math.random() * 2.5}s`, animationDuration: `${2.6 + Math.random() * 2.4}s`, '--giro': `${Math.random() * 1400 - 700}deg`,
  })), []);
  return <div className="confetti" aria-hidden="true">{pieces.map((style, i) => <i key={i} style={style} />)}</div>;
}

function Winner({ prize, title, value, winners, height, delay }) {
  const size = winners.length <= 1 ? 'solo' : winners.length <= 4 ? 'shared' : 'crowd';
  return (
    <li className="winner" data-prize={prize}>
      <motion.div initial={{ y: 80, opacity: 0, scale: .3 }} animate={{ y: 0, opacity: 1, scale: 1 }} transition={{ type: 'spring', stiffness: 220, damping: 13, delay: delay + 1.2 }}>
        <div className="winner-faces" data-size={size}>{winners.map(p => <i key={p.id}><Face seat={p.seat} mood="happy" /></i>)}</div>
        <p className="winner-names">{!winners.length ? 'Ninguém desta vez' : size === 'crowd' ? `${winners.length} empatados` : names.format(winners.map(p => p.name))}</p>
      </motion.div>
      <motion.div className="winner-block" initial={{ height: 0 }} animate={{ height }} transition={{ duration: .6, ease: 'easeOut', delay }}>
        <h2>{title}</h2><strong>{value}</strong>
      </motion.div>
    </li>
  );
}

export function Finale({ players, onRestart }) {
  const ordered = [...players].sort((a, b) => a.position - b.position);
  const champions = ordered.filter(p => p.rank === 1 && p.correctCount > 0);
  const richest = richestOf(ordered);
  return (
    <div className="finale">
      <Confetti />
      <ol className="winners">
        <Winner prize="money" title="Mais dinheiro" value={money(richest[0]?.balance)} winners={richest} height="12rem" delay={.5} />
        <Winner prize="champion" title="Mais acertos" value={hits(champions[0]?.correctCount ?? 0)} winners={champions} height="22rem" delay={2.4} />
      </ol>
      <motion.aside initial={{ opacity: 0 }} animate={{ opacity: 1 }} transition={{ delay: finale }}>
        <h1>Fim de jogo!</h1>
        <ol className="rest" data-crowded={ordered.length > 9 || undefined}>
          {ordered.map(p => <li key={p.id}><span>{p.rank}º</span><i><Face seat={p.seat} /></i><b>{p.name}</b><em>{money(p.balance)}</em><em>{hits(p.correctCount)}</em></li>)}
        </ol>
        <button className="action" onClick={onRestart}>Nova partida</button>
      </motion.aside>
    </div>
  );
}
