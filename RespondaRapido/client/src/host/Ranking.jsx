import React, { useEffect, useRef } from 'react';
import { animate, motion } from 'motion/react';
import { Face } from '../shared/Face.jsx';
import { hits, money, seatColor } from '../shared/format.js';
import { useTimeline } from '../shared/hooks.js';

export const rankOf = (players, player, field = 'balance') => players.filter(p => p[field] > player[field]).length + 1;

function Balance({ from, to, counting }) {
  const element = useRef(null);
  useEffect(() => {
    if (!counting) { element.current.textContent = money(from); return; }
    const run = animate(from, to, { duration: from === to ? 0 : 1.1, ease: 'easeOut', onUpdate: value => { if (element.current) element.current.textContent = money(Math.round(value)); } });
    return () => run.stop();
  }, [from, to, counting]);
  return <b className="row-balance" ref={element} />;
}

/** Começa na ordem anterior, soma os prêmios e só então leva cada um ao novo lugar. */
export function Ranking({ state, onAdvance }) {
  const { players } = state;
  const step = useTimeline([900, 2400]);
  const counting = step >= 1;
  const moved = step >= 2;
  const columns = players.length <= 8 ? 1 : players.length <= 20 ? 2 : 3;
  const perColumn = Math.max(Math.ceil(players.length / columns), 5);
  const field = moved ? 'balance' : 'previousBalance';
  const last = state.questionNumber === state.totalQuestions;

  return (
    <div className="ranking">
      <header>
        <h1>Placar</h1>
        <p>{last ? 'Depois da última pergunta' : `Pergunta ${state.questionNumber} de ${state.totalQuestions}`}</p>
        <button className="action small" onClick={onAdvance}>{last ? 'Ver os vencedores' : 'Próxima pergunta'}</button>
      </header>
      <ol className="rows" data-columns={columns} style={{ '--altura': `${100 / perColumn}%`, '--largura': `${100 / columns}%` }}>
        {players.map(player => {
          const slot = moved ? player.position : player.previousPosition;
          const climb = player.previousPosition - player.position;
          const place = { left: `${Math.floor(slot / perColumn) * 100 / columns}%`, top: `${(slot % perColumn) * 100 / perColumn}%` };
          return (
            <motion.li key={player.id} className="row" initial={place} style={{ zIndex: climb > 0 ? 100 + climb : 50 - player.position, '--cor': seatColor(player.seat) }}
              animate={place} transition={{ type: 'spring', stiffness: 62, damping: 13, delay: moved ? (players.length - 1 - player.position) * .07 : 0 }}>
              <motion.div className="row-body" data-leader={(moved && player.balance > 0 && rankOf(players, player) === 1) || undefined}
                animate={moved && climb > 0 ? { scale: [1, 1.07, 1.07, 1] } : { scale: 1 }} transition={{ duration: 1.3 }}>
                <span className="row-rank">{player[field] > 0 ? `${rankOf(players, player, field)}º` : '–'}</span>
                <i className="row-face"><Face seat={player.seat} mood={!player.connected ? 'offline' : player.correct ? 'happy' : moved && climb < 0 ? 'sad' : 'idle'} /></i>
                <span className="row-name">{player.name}</span>
                {moved && climb !== 0 && <motion.span className="row-climb" initial={{ scale: 0 }} animate={{ scale: 1 }} transition={{ delay: .9 }}>{climb > 0 ? `▲ ${climb}` : `▼ ${-climb}`}</motion.span>}
                {counting && !moved && player.balance > player.previousBalance && (
                  <motion.span className="row-gain" initial={{ x: 40, opacity: 0 }} animate={{ x: 0, opacity: 1 }}>+{money(player.balance - player.previousBalance)}</motion.span>
                )}
                <span className="row-hits">{hits(player.correctCount - (player.correct && !counting ? 1 : 0))}</span>
                <Balance from={player.previousBalance} to={player.balance} counting={counting} />
              </motion.div>
            </motion.li>
          );
        })}
      </ol>
    </div>
  );
}
