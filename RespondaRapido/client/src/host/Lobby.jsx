import React, { useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { QRCodeSVG } from 'qrcode.react';
import { Pace } from './Pace.jsx';
import { Face } from '../shared/Face.jsx';

function joinAddress(joinHost) {
  const isLocal = ['localhost', '127.0.0.1', '0.0.0.0', '[::1]'].includes(location.hostname);
  const hostname = isLocal && joinHost ? joinHost : location.hostname;
  return `${location.protocol}//${hostname}${location.port ? `:${location.port}` : ''}/jogar`;
}

export function Lobby({ state, joinHost, onStart }) {
  const [excluded, setExcluded] = useState([]);
  const [timings, setTimings] = useState(state.timings);
  const url = joinAddress(joinHost);
  const chosen = state.subjects.map(s => s.code).filter(code => !excluded.includes(code));
  const toggle = code => setExcluded(list => list.includes(code) ? list.filter(c => c !== code) : [...list, code]);
  const { players } = state;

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
                <Face seat={player.seat} /><b>{player.name}</b>
              </motion.li>
            ))}
          </AnimatePresence>
          {players.length === 0 && <li className="nobody">Quem chega primeiro?</li>}
        </ul>
        <fieldset className="subjects">
          <legend>Matérias</legend>
          {state.subjects.map(subject => (
            <label key={subject.code}>
              <input type="checkbox" checked={!excluded.includes(subject.code)} onChange={() => toggle(subject.code)} />{subject.name}
            </label>
          ))}
        </fieldset>
        <div className="launch">
          <button className="action" disabled={!players.length || !chosen.length} onClick={() => onStart(chosen, timings)}>
            {!players.length ? 'Esperando jogadores' : !chosen.length ? 'Escolha uma matéria' : `Começar com ${players.length} ${players.length === 1 ? 'jogador' : 'jogadores'}`}
          </button>
          <Pace timings={timings} onChange={setTimings} />
        </div>
      </section>
    </div>
  );
}
