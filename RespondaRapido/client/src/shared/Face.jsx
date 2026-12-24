import React from 'react';
import { seatColor } from './format.js';
import { drawingOf } from './shapes.js';

const ink = { stroke: '#0b0f3a', strokeWidth: 2.6, strokeLinecap: 'round', strokeLinejoin: 'round', fill: 'none' };
const mouths = {
  idle: <path d="M15 26q5 4 10 0" {...ink} />,
  thinking: <path d="M17 27h5" {...ink} />,
  locked: <path d="M14 25q6 5 12 0" {...ink} />,
  tense: <path d="M13 27l2.8-2 2.8 2 2.8-2 2.8 2 2.8-2" {...ink} />,
  happy: <path d="M12 23h16q-1 9-8 9t-8-9z" fill="#0b0f3a" />,
  sad: <path d="M15 29q5-5 10 0" {...ink} />,
  offline: <path d="M16 28h8" {...ink} />,
};
const round = <><circle cx="14" cy="17" r="2.7" /><circle cx="26" cy="17" r="2.7" /></>;
const eyes = {
  idle: round,
  thinking: round,
  tense: <><circle cx="14" cy="17" r="4.2" fill="#fff" /><circle cx="26" cy="17" r="4.2" fill="#fff" /><circle cx="14" cy="17" r="1.9" /><circle cx="26" cy="17" r="1.9" /></>,
  locked: <path d="M11 18q3-4 6 0M23 18q3-4 6 0" {...ink} />,
  happy: <path d="M10.5 18q3.5-5 7 0M22.5 18q3.5-5 7 0" {...ink} />,
  sad: <path d="M11.5 14.5l5 5m0-5l-5 5M23.5 14.5l5 5m0-5l-5 5" {...ink} />,
  offline: <path d="M11 18h6M23 18h6" {...ink} />,
};

/** Personagem do jogador: cor e forma são a identidade, a expressão é o estado. */
export function Face({ seat, mood = 'idle' }) {
  const { fill, lines, face } = drawingOf(seat);
  return (
    <svg className={`face face-${mood}`} viewBox="-1 -1 42 42" aria-hidden="true">
      <path d={fill} fill={mood === 'offline' ? '#8c93c4' : seatColor(seat)} />
      {lines.map((line, i) => <path key={i} className="face-line" d={line} fill="none" stroke="#0b0f3a" strokeWidth="1.7" strokeLinejoin="round" />)}
      <g transform={face}>
        <g className="face-eyes" fill="#0b0f3a">{eyes[mood]}</g>
        {mouths[mood]}
      </g>
    </svg>
  );
}
