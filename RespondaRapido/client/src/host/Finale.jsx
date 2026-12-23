import React, { useMemo } from 'react';
import { motion } from 'motion/react';
import { Face } from '../shared/Face.jsx';
import { hits, money, seatColor } from '../shared/format.js';
import { rankOf } from './Ranking.jsx';

const finale = 4.2;
const names = new Intl.ListFormat('pt-BR');

/** Empate divide o prêmio: todos com o maior valor aparecem. Zero não vence. */
function winnersBy(players, field) {
  const best = Math.max(0, ...players.map(p => p[field]));
  return { best, winners: best > 0 ? players.filter(p => p[field] === best) : [] };
}

function Confetti() {
  const pieces = useMemo(() => Array.from({ length: 90 }, (_, i) => ({
    left: `${Math.random() * 100}%`, background: seatColor(i),
    animationDelay: `${finale + Math.random() * 2.5}s`, animationDuration: `${2.6 + Math.random() * 2.4}s`, '--giro': `${Math.random() * 1400 - 700}deg`,
  })), []);
  return <div className="confetti" aria-hidden="true">{pieces.map((style, i) => <i key={i} style={style} />)}</div>;
}

function Winner({ prize, title, value, winners, delay }) {
  const size = winners.length <= 1 ? 'solo' : winners.length <= 4 ? 'shared' : 'crowd';
  return (
    <li className="winner" data-prize={prize}>
      <motion.div initial={{ y: 80, opacity: 0, scale: .3 }} animate={{ y: 0, opacity: 1, scale: 1 }} transition={{ type: 'spring', stiffness: 220, damping: 13, delay: delay + 1.2 }}>
        <div className="winner-faces" data-size={size}>{winners.map(p => <i key={p.id}><Face seat={p.seat} mood="happy" /></i>)}</div>
        <p className="winner-names">{!winners.length ? 'Ninguém desta vez' : size === 'crowd' ? `${winners.length} empatados` : names.format(winners.map(p => p.name))}</p>
      </motion.div>
      <motion.div className="winner-block" initial={{ height: 0 }} animate={{ height: '15rem' }} transition={{ duration: .6, ease: 'easeOut', delay }}>
        <h2>{title}</h2><strong>{value}</strong>
      </motion.div>
    </li>
  );
}

export function Finale({ players, onRestart }) {
  const ordered = [...players].sort((a, b) => a.position - b.position);
  const byHits = winnersBy(ordered, 'correctCount');
  const byMoney = winnersBy(ordered, 'balance');
  return (
    <div className="finale">
      <Confetti />
      <ol className="winners">
        <Winner prize="hits" title="Mais acertos" value={hits(byHits.best)} winners={byHits.winners} delay={.5} />
        <Winner prize="money" title="Mais dinheiro" value={money(byMoney.best)} winners={byMoney.winners} delay={2.4} />
      </ol>
      <motion.aside initial={{ opacity: 0 }} animate={{ opacity: 1 }} transition={{ delay: finale }}>
        <h1>Fim de jogo!</h1>
        <ol className="rest" data-crowded={ordered.length > 9 || undefined}>
          {ordered.map(p => <li key={p.id}><span>{rankOf(players, p)}º</span><i><Face seat={p.seat} /></i><b>{p.name}</b><em>{hits(p.correctCount)}</em><em>{money(p.balance)}</em></li>)}
        </ol>
        <button className="action" onClick={onRestart}>Nova partida</button>
      </motion.aside>
    </div>
  );
}
