import React, { useEffect, useState } from 'react';
import { AnimatePresence, LayoutGroup, motion } from 'motion/react';
import { Face } from '../shared/Face.jsx';
import { letters, seatColor } from '../shared/format.js';
import { tiebreakOf } from '../shared/tiebreak.js';
import { useCountdown, useTimeline } from '../shared/hooks.js';

const jump = { type: 'spring', stiffness: 420, damping: 15 };
const questionSize = text => (text.length <= 40 ? 5 : text.length <= 65 ? 4.2 : text.length <= 100 ? 3.4 : text.length <= 140 ? 3 : 2.6);

function moodOf(player, phase) {
  if (phase === 'Reveal') return player.correct ? 'happy' : 'sad';
  if (!player.connected && !player.answered) return 'offline';
  if (phase === 'Suspense') return 'tense';
  return player.answered ? 'locked' : 'thinking';
}

/** Refletor que passeia pelas alternativas, cada vez mais rápido. É só teatro: a tela ainda não sabe a resposta. */
function useSpotlight(active) {
  const [lit, setLit] = useState(null);
  useEffect(() => {
    if (!active) { setLit(null); return; }
    let id;
    let wait = 480;
    const hop = () => {
      setLit(current => (current === null ? Math.floor(Math.random() * 4) : (current + 1 + Math.floor(Math.random() * 3)) % 4));
      id = setTimeout(hop, wait);
      wait = Math.max(130, wait * .88);
    };
    hop();
    return () => clearTimeout(id);
  }, [active]);
  return lit;
}

function headline(phase, players, step) {
  const connected = players.filter(p => p.connected);
  const answered = players.filter(p => p.answered).length;
  if (phase === 'QuestionOpen') return answered === 0 ? 'Valendo!' : `${answered} de ${players.length} já ${answered === 1 ? 'respondeu' : 'responderam'}`;
  if (phase === 'Suspense') {
    if (step >= 2) return 'E a resposta certa é…';
    if (answered === 0) return 'Ninguém respondeu!';
    return connected.every(p => p.answered) ? 'Todo mundo respondeu!' : 'Tempo esgotado!';
  }
  const winners = players.filter(p => p.correct);
  if (winners.length === 0) return 'Ninguém acertou!';
  if (winners.length === players.length && players.length > 1) return 'Todo mundo acertou!';
  if (winners.length === 1) return players.length === 1 ? `${winners[0].name} acertou!` : `Só ${winners[0].name} acertou!`;
  return winners.length === 2 ? `${winners[0].name} e ${winners[1].name} acertaram!` : `${winners.length} acertaram!`;
}

const Check = () => <svg viewBox="0 0 24 24" aria-label="Resposta certa"><path d="M5 13l5 5 9-11" fill="none" stroke="currentColor" strokeWidth="4.5" strokeLinecap="round" strokeLinejoin="round" /></svg>;

function Timer({ remainingMs }) {
  const seconds = useCountdown(remainingMs);
  return <span className="timer" data-urgent={seconds <= 5 || undefined} role="timer"><b key={seconds}>{seconds}</b></span>;
}

/** Uma bolinha por pergunta; quando não cabem, só o número. */
function Progress({ number, total }) {
  if (total > 20) return <p className="pips"><b>{number}</b> de {total}</p>;
  return (
    <ol className="pips" aria-label={`Pergunta ${number} de ${total}`}>
      {Array.from({ length: total }, (_, i) => <li key={i} data-state={i + 1 < number ? 'done' : i + 1 === number ? 'now' : 'next'}>{i + 1 === number && number}</li>)}
    </ol>
  );
}

export function QuestionStage({ state }) {
  const { phase, players, options, correctOption } = state;
  const step = useTimeline([1100, 2000], phase === 'Suspense');
  const revealed = phase === 'Reveal';
  const votesOut = revealed || (phase === 'Suspense' && step >= 1);
  const lit = useSpotlight(phase === 'Suspense' && step >= 2);
  const text = headline(phase, players, step);
  const rows = players.length <= 8 ? 1 : players.length <= 20 ? 2 : 3;

  return (
    <LayoutGroup>
      <div className="question-stage" data-lights={phase === 'Suspense' ? 'off' : 'on'} data-revealed={revealed || undefined}>
        <header className="topbar">
          <Progress number={state.questionNumber} total={state.totalQuestions} />
          {state.prize > 0 && <strong className="prize">Vale {tiebreakOf(state).format(state.prize)}</strong>}
          {phase === 'QuestionOpen' ? <Timer remainingMs={state.remainingMs} /> : <span className="timer" data-hidden />}
        </header>

        <motion.h1 className="question" style={{ fontSize: `${questionSize(state.question)}rem` }} initial={{ y: 40, opacity: 0 }} animate={{ y: 0, opacity: 1 }} transition={{ duration: .45, ease: 'easeOut' }}>
          {state.question}
        </motion.h1>

        <ol className="options">
          {options.map((option, index) => {
            const right = revealed && index === correctOption;
            const voters = votesOut ? players.filter(p => p.selectedOption === index) : [];
            return (
              <motion.li key={index} className="option" data-lit={lit === index || undefined} data-result={revealed ? (right ? 'right' : 'wrong') : undefined} style={{ zIndex: right ? 5 : 4 - index }}
                initial={{ scale: .6, opacity: 0 }}
                animate={{ scale: right ? [1, 1.14, 1.05] : revealed ? .95 : 1, opacity: 1 }}
                transition={revealed ? { duration: .55 } : { ...jump, delay: .3 + index * .1 }}>
                <b className="letter">{right ? <Check /> : letters[index]}</b>
                <span className="option-text" data-long={option.length > 24 || undefined}>{option}</span>
                <span className="voters" data-crowded={voters.length > 5 || undefined}>
                  {voters.map(p => (
                    <motion.i key={p.id} layoutId={`face-${p.id}`} transition={{ type: 'spring', stiffness: 130, damping: 17, delay: (p.seat % 12) * .05 }}>
                      <Face seat={p.seat} mood={moodOf(p, phase)} />
                    </motion.i>
                  ))}
                </span>
              </motion.li>
            );
          })}
        </ol>

        <div className="headline" aria-live="polite">
          <AnimatePresence mode="popLayout" initial={false}>
            <motion.p key={text} initial={{ y: '70%', opacity: 0, scale: .8 }} animate={{ y: 0, opacity: 1, scale: 1 }} exit={{ y: '-70%', opacity: 0 }} transition={jump}>{text}</motion.p>
          </AnimatePresence>
        </div>

        <ul className="desks" data-rows={rows} style={{ gridTemplateColumns: `repeat(${Math.ceil(players.length / rows)}, minmax(0, 14rem))` }}>
          {players.map(player => (
            <motion.li key={player.id} className="desk" style={{ '--cor': seatColor(player.seat) }}
              data-answered={player.answered || undefined}
              data-result={revealed ? (player.correct ? 'right' : 'wrong') : undefined}
              animate={player.answered && !revealed ? { y: [0, '-28%', 0] } : { y: 0 }} transition={{ duration: .5, ease: 'easeOut' }}>
              <span className="desk-face">
                {(!votesOut || !player.answered) && (
                  <motion.i layoutId={`face-${player.id}`}><Face seat={player.seat} mood={moodOf(player, phase)} /></motion.i>
                )}
              </span>
              <span className="desk-name">{player.name}</span>
              <span className="desk-status">
                {revealed ? (player.correct ? tiebreakOf(state).gain(state, player) : player.answered ? 'Errou' : 'Não respondeu')
                  : player.answered ? 'Respondeu!' : !player.connected ? 'Sem conexão' : phase === 'QuestionOpen' ? 'Pensando…' : 'Não respondeu'}
              </span>
            </motion.li>
          ))}
        </ul>
      </div>
    </LayoutGroup>
  );
}
