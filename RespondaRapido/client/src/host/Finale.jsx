import React, { useMemo } from 'react';
import { motion } from 'motion/react';
import { Face } from '../shared/Face.jsx';
import { hits, seatColor } from '../shared/format.js';
import { tiebreakOf } from '../shared/tiebreak.js';

const finale = 4.2;
const names = new Intl.ListFormat('pt-BR');

function Confetti() {
  const pieces = useMemo(() => Array.from({ length: 90 }, (_, i) => ({
    left: `${Math.random() * 100}%`, background: seatColor(i),
    animationDelay: `${finale + Math.random() * 2.5}s`, animationDuration: `${2.6 + Math.random() * 2.4}s`, '--giro': `${Math.random() * 1400 - 700}deg`,
  })), []);
  return <div className="confetti" aria-hidden="true">{pieces.map((style, i) => <i key={i} style={style} />)}</div>;
}

function Winner({ prize, title, winners, height, delay, children }) {
  const size = winners.length <= 1 ? 'solo' : winners.length <= 4 ? 'shared' : 'crowd';
  return (
    <li className="winner" data-prize={prize}>
      <motion.div initial={{ y: 80, opacity: 0, scale: .3 }} animate={{ y: 0, opacity: 1, scale: 1 }} transition={{ type: 'spring', stiffness: 220, damping: 13, delay: delay + 1.2 }}>
        <div className="winner-faces" data-size={size}>{winners.map(p => <i key={p.id}><Face seat={p.seat} mood="happy" /></i>)}</div>
        <p className="winner-names">{!winners.length ? 'Ninguém desta vez' : size === 'crowd' ? `${winners.length} empatados` : names.format(winners.map(p => p.name))}</p>
      </motion.div>
      <motion.div className="winner-block" initial={{ height: 0 }} animate={{ height }} transition={{ duration: .6, ease: 'easeOut', delay }}>
        <h2>{title}</h2>{children}
      </motion.div>
    </li>
  );
}

/** Quem venceu é o destaque e entra por último; o mais rico (ou mais rápido) é um prêmio à parte, ao lado. */
export function Finale({ state }) {
  const { players, leaderId } = state;
  const leader = players.find(p => p.id === leaderId);
  const ordered = [...players].sort((a, b) => a.position - b.position);
  const champions = ordered.filter(p => p.rank === 1 && p.correctCount > 0);
  const best = ordered.filter(p => p.bestTiebreak);
  const { format, total, single, shared } = tiebreakOf(state);
  return (
    <div className="finale">
      <Confetti />
      <ol className="winners">
        <Winner prize="champion" title={champions.length > 1 ? 'Empate no 1º lugar' : '1º lugar'} winners={champions} height="21rem" delay={2.4}>
          <strong>{hits(champions[0]?.correctCount ?? 0)}</strong>{champions.length > 0 && <p>{format(total(champions[0]))}</p>}
        </Winner>
        <Winner prize="tiebreak" title={best.length > 1 ? shared : single} winners={best} height="9rem" delay={.5}>
          <strong>{best.length > 0 ? format(total(best[0])) : '–'}</strong>
        </Winner>
      </ol>
      <motion.aside initial={{ opacity: 0 }} animate={{ opacity: 1 }} transition={{ delay: finale }}>
        <h1>Fim de jogo!</h1>
        <ol className="rest" data-crowded={ordered.length > 9 || undefined}>
          {ordered.map(p => <li key={p.id}><span>{p.rank}º</span><i><Face seat={p.seat} /></i><b>{p.name}</b><em>{format(total(p))}</em><em>{hits(p.correctCount)}</em></li>)}
        </ol>
        {leader && <p className="leader-note"><b>{leader.name}</b> pode começar outra partida pelo celular</p>}
      </motion.aside>
    </div>
  );
}
