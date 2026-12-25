import React, { useEffect, useRef } from 'react';
import { animate, motion } from 'motion/react';
import { Face } from '../shared/Face.jsx';
import { hits, seatColor } from '../shared/format.js';
import { tiebreakOf } from '../shared/tiebreak.js';
import { useCountdown, useTimeline } from '../shared/hooks.js';

function Total({ from, to, counting, format }) {
  const element = useRef(null);
  useEffect(() => {
    if (!counting) { element.current.textContent = format(from); return; }
    const run = animate(from, to, { duration: from === to ? 0 : 1.1, ease: 'easeOut', onUpdate: value => { if (element.current) element.current.textContent = format(Math.round(value)); } });
    return () => run.stop();
  }, [from, to, counting, format]);
  return <span className="row-balance" ref={element} />;
}

function Upcoming({ remainingMs, last }) {
  const seconds = useCountdown(remainingMs);
  return <p className="upcoming">{last ? 'Resultado final' : 'Próxima pergunta'} em <b>{seconds}</b></p>;
}

/** Começa na ordem anterior, soma os prêmios ou os tempos e só então leva cada um ao novo lugar. */
export function Ranking({ state }) {
  const { players } = state;
  const { format, total, previous } = tiebreakOf(state);
  const step = useTimeline([900, 2400]);
  const counting = step >= 1;
  const moved = step >= 2;
  const columns = players.length <= 8 ? 1 : players.length <= 20 ? 2 : 3;
  const perColumn = Math.max(Math.ceil(players.length / columns), 5);
  // Antes do primeiro acerto da partida todos estariam empatados em 1º: melhor não mostrar colocação.
  const hadRanks = players.some(p => p.previousCorrectCount > 0);
  const hasRanks = moved ? players.some(p => p.correctCount > 0) : hadRanks;
  const last = state.questionNumber === state.totalQuestions;

  return (
    <div className="ranking">
      <header>
        <h1>Placar</h1>
        <p>{last ? 'Depois da última pergunta' : `Pergunta ${state.questionNumber} de ${state.totalQuestions}`}</p>
        <Upcoming remainingMs={state.remainingMs} last={last} />
      </header>
      <ol className="rows" data-columns={columns} style={{ '--altura': `${100 / perColumn}%`, '--largura': `${100 / columns}%` }}>
        {players.map(player => {
          const slot = moved ? player.position : player.previousPosition;
          const climb = player.previousPosition - player.position;
          const gained = hadRanks ? player.previousRank - player.rank : 0;
          const place = { left: `${Math.floor(slot / perColumn) * 100 / columns}%`, top: `${(slot % perColumn) * 100 / perColumn}%` };
          return (
            <motion.li key={player.id} className="row" initial={place} style={{ zIndex: climb > 0 ? 100 + climb : 50 - player.position, '--cor': seatColor(player.seat) }}
              animate={place} transition={{ type: 'spring', stiffness: 62, damping: 13, delay: moved ? (players.length - 1 - player.position) * .07 : 0 }}>
              <motion.div className="row-body" data-leader={(moved && hasRanks && player.rank === 1) || undefined}
                animate={moved && climb > 0 ? { scale: [1, 1.07, 1.07, 1] } : { scale: 1 }} transition={{ duration: 1.3 }}>
                <span className="row-rank">{hasRanks ? `${moved ? player.rank : player.previousRank}º` : '–'}</span>
                <i className="row-face"><Face seat={player.seat} mood={!player.connected ? 'offline' : player.correct ? 'happy' : moved && gained < 0 ? 'sad' : 'idle'} /></i>
                <span className="row-name">{player.name}</span>
                {moved && gained !== 0 && <motion.span className="row-climb" initial={{ scale: 0 }} animate={{ scale: 1 }} transition={{ delay: .9 }}>{gained > 0 ? `▲ ${gained}` : `▼ ${-gained}`}</motion.span>}
                {counting && !moved && total(player) > previous(player) && (
                  <motion.span className="row-gain" initial={{ x: 40, opacity: 0 }} animate={{ x: 0, opacity: 1 }}>+{format(total(player) - previous(player))}</motion.span>
                )}
                <Total from={previous(player)} to={total(player)} counting={counting} format={format} />
                <motion.b className="row-hits" animate={counting && player.correct ? { scale: [1, 1.35, 1] } : { scale: 1 }}>{hits(counting ? player.correctCount : player.previousCorrectCount)}</motion.b>
              </motion.div>
            </motion.li>
          );
        })}
      </ol>
    </div>
  );
}
