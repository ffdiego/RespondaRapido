import React from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { QRCodeSVG } from 'qrcode.react';
import { Crown } from '../shared/Crown.jsx';
import { tiebreakOf } from '../shared/tiebreak.js';
import { Face } from '../shared/Face.jsx';

function joinAddress(joinHost) {
  const isLocal = ['localhost', '127.0.0.1', '0.0.0.0', '[::1]'].includes(location.hostname);
  const hostname = isLocal && joinHost ? joinHost : location.hostname;
  return `${location.protocol}//${hostname}${location.port ? `:${location.port}` : ''}/jogar`;
}

const maxThemes = 9;

export function Lobby({ state, joinHost }) {
  const url = joinAddress(joinHost);
  const { players, leaderId, selectedSubjects } = state;
  const leader = players.find(p => p.id === leaderId);

  return (
    <div className="lobby">
      <section className="ticket">
        <h2>Aponte a câmera para entrar</h2>
        <QRCodeSVG value={url} bgColor="#ffffff" fgColor="#0b0f3a" level="M" />
        <p>{url.replace(/^https?:\/\//, '')}</p>
      </section>
      <section className="crowd">
        <h1 className="title">Responda <span>Rápido!</span></h1>
        <ul className="arrivals" data-size={players.length <= 5 ? 'large' : players.length <= 14 ? 'medium' : 'small'}>
          <AnimatePresence>
            {players.map(player => (
              <motion.li key={player.id} layout initial={{ scale: 0, y: 60, rotate: -25 }} animate={{ scale: 1, y: 0, rotate: 0 }} exit={{ scale: 0, opacity: 0 }}
                transition={{ type: 'spring', stiffness: 320, damping: 16 }}>
                <span className="arrival-face"><motion.i key={player.seat} initial={{ scale: .3, rotate: -40 }} animate={{ scale: 1, rotate: 0 }} transition={{ type: 'spring', stiffness: 380, damping: 14 }}><Face seat={player.seat} /></motion.i>{player.id === leaderId && <Crown />}</span><b>{player.name}</b>
              </motion.li>
            ))}
          </AnimatePresence>
          {players.length === 0 && <li className="nobody">Quem entrar primeiro escolhe as perguntas</li>}
        </ul>
        <div className="themes">
          <h2><b>{state.module}</b> {state.totalQuestions} perguntas</h2>
          <p>{tiebreakOf(state).rule}</p>
          <ul>
            <AnimatePresence mode="popLayout">
              {selectedSubjects.slice(0, maxThemes).map(subject => (
                <motion.li key={subject.code} layout initial={{ scale: 0 }} animate={{ scale: 1 }} exit={{ scale: 0 }} transition={{ type: 'spring', stiffness: 400, damping: 22 }}>{subject.name}</motion.li>
              ))}
              {selectedSubjects.length > maxThemes && <motion.li key="mais" layout>+{selectedSubjects.length - maxThemes} temas</motion.li>}
            </AnimatePresence>
          </ul>
        </div>
        {leader && <p className="leader-note"><b>{leader.name}</b> escolhe as perguntas e começa o jogo pelo celular</p>}
      </section>
    </div>
  );
}
