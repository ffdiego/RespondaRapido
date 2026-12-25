import React, { useEffect, useState } from 'react';
import { Face } from '../shared/Face.jsx';
import { hits, letters, seatColor } from '../shared/format.js';
import { useCountdown, useGameSocket } from '../shared/hooks.js';
import { tiebreakOf } from '../shared/tiebreak.js';
import { Crown } from '../shared/Crown.jsx';
import { CharacterPicker } from './CharacterPicker.jsx';
import { LeaderLobby } from './LeaderLobby.jsx';
import { LeaderMenu } from './LeaderMenu.jsx';
import { deviceSession, leaveTab, saveSession, tabSession } from './session.js';
import './phone.css';

export function PlayerApp() {
  const [name, setName] = useState('');
  const [hello, setHello] = useState(() => { const session = tabSession(); return session && { type: 'resume', token: session.token }; });
  const { data, status, notice, send } = useGameSocket(hello, saveSession);
  useEffect(() => { if (status === 'rejected') leaveTab(); }, [status]);
  const state = data?.state;

  if (!state || status === 'rejected') return <Join name={name} setName={setName} busy={status === 'connecting' || status === 'reconnecting'} error={status === 'closed' ? 'Não foi possível conectar. Confira o Wi-Fi e tente de novo.' : notice} onJoin={() => setHello({ type: 'join', name: name.trim() })}
    onReturn={token => setHello({ type: 'resume', token })} />;

  const answering = state.phase === 'QuestionOpen';
  const waiting = state.phase === 'Suspense';
  // Durante a partida, o botão de opções ocupa o lugar da coroa: em celular pequeno não cabem os dois com o nome e o saldo.
  const hasMenu = state.isLeader && !['Lobby', 'Countdown', 'Finished'].includes(state.phase);
  return (
    <main className="phone" style={{ '--cor': seatColor(state.seat) }} data-dark={waiting || undefined}
      data-result={state.phase === 'Reveal' ? (state.correct ? 'right' : 'wrong') : undefined}>
      <header>
        <i><Face seat={state.seat} /></i><b>{state.name}</b>{state.isLeader && !hasMenu && <Crown />}
        {!['Lobby', 'Countdown', 'Ranking', 'Finished'].includes(state.phase) && <span>{state.tiebreak === 'Money' ? tiebreakOf(state).format(state.balance) : hits(state.correctCount)}</span>}
        {hasMenu && <LeaderMenu canFinish={state.canFinish} questionPending={answering || waiting} send={send} />}
      </header>
      {status === 'reconnecting' && <p className="lost" role="status">Sem conexão. Voltando ao jogo…</p>}
      {answering || waiting ? <Answer key={state.questionNumber} state={state} waiting={waiting} onAnswer={option => send({ type: 'answer', option })} /> : state.settings ? <LeaderLobby state={state} notice={notice} send={send} />
        : <Message state={state} notice={notice} send={send} />}
    </main>
  );
}

function Join({ name, setName, busy, error, onJoin, onReturn }) {
  const saved = deviceSession();
  return (
    <main className="phone">
      <form className="join" onSubmit={event => { event.preventDefault(); onJoin(); }}>
        <h1>Responda <span>Rápido!</span></h1>
        {saved && <button type="button" className="action" disabled={busy} onClick={() => onReturn(saved.token)}>Voltar como {saved.name}</button>}
        <label htmlFor="nome">Como você quer aparecer na tela?</label>
        <input id="nome" value={name} maxLength="24" autoComplete="nickname" autoFocus={!saved} onChange={event => setName(event.target.value)} placeholder="Seu nome" />
        <button className="action" data-secondary={saved ? '' : undefined} disabled={busy || name.trim().length < 2}>{busy ? 'Entrando…' : 'Entrar'}</button>
        {error && <p className="error" role="alert">{error}</p>}
      </form>
    </main>
  );
}

function Answer({ state, waiting, onAnswer }) {
  const seconds = useCountdown(state.remainingMs);
  const chosen = state.selectedOption;
  const locked = chosen !== null || waiting;
  return (
    <section className="answer" data-locked={locked || undefined}>
      <h1 data-long={state.question.length > 90 || undefined}>{state.question}</h1>
      <div className="choices">
        {state.options.map((option, index) => (
          <button key={index} disabled={locked} data-chosen={chosen === index || undefined} onClick={() => onAnswer(index)}><b>{letters[index]}</b><span>{option}</span></button>
        ))}
      </div>
      <p className="status" aria-live="polite">
        {waiting ? (chosen === null ? 'O tempo acabou. Olhe para a tela!' : 'Olhe para a tela!') : locked ? 'Resposta travada. Esperando os outros…' : `${seconds} s para responder`}
      </p>
    </section>
  );
}

function LeaderAction({ phase, send }) {
  const [label, message] = {
    Countdown: ['Cancelar', { type: 'restart' }],
    Reveal: ['Ver placar', { type: 'next', phase }],
    Ranking: ['Pular espera', { type: 'next', phase }],
    Finished: ['Nova partida', { type: 'restart' }],
  }[phase] ?? [];
  return label ? <button className="action" data-secondary={phase === 'Finished' ? undefined : ''} onClick={() => send(message)}>{label}</button> : null;
}

function Message({ state, notice, send }) {
  const { phase, correct, rank, playerCount, correctCount, bestTiebreak } = state;
  const tiebreak = tiebreakOf(state);
  const champion = rank === 1 && correctCount > 0;
  const score = `${hits(correctCount)} · ${tiebreak.format(tiebreak.total(state))}`;
  const view = {
    Lobby: { mood: 'idle', title: 'Você está dentro!', text: `${state.leaderName} escolhe as perguntas e começa o jogo.` },
    Countdown: { mood: 'happy', title: 'Vai começar!', text: 'Olhe para a tela grande.' },
    Reveal: correct
      ? { mood: 'happy', title: 'Acertou!', text: tiebreak.gain(state, state) }
      : { mood: 'sad', title: state.selectedOption === null ? 'Sem resposta' : 'Errou!', text: `Era ${letters[state.correctOption]}: ${state.options?.[state.correctOption]}` },
    Ranking: { mood: 'idle', title: `${rank}º de ${playerCount}`, text: score },
    Finished: {
      mood: champion || bestTiebreak ? 'happy' : 'idle',
      title: champion && bestTiebreak ? 'Você levou tudo!' : champion ? 'Você venceu!' : bestTiebreak ? tiebreak.phoneTitle : `${rank}º de ${playerCount}`,
      text: score,
    },
  }[phase];
  return (
    <>
      <section key={phase} className="message" data-phase={phase}>
        <i><Face seat={state.seat} mood={view.mood} /></i><h1>{view.title}</h1><p>{view.text}</p>
      </section>
      {state.takenSeats && <CharacterPicker seat={state.seat} takenSeats={state.takenSeats} notice={notice} send={send} />}
      {state.isLeader && <LeaderAction phase={phase} send={send} />}
    </>
  );
}
