import React from 'react';

const steps = [
  { field: 'answerSeconds', label: 'Responder', step: 5, min: 5, max: 180 },
  { field: 'suspenseSeconds', label: 'Suspense', step: 1, min: 0, max: 30 },
  { field: 'revealSeconds', label: 'Resposta certa', step: 1, min: 1, max: 60 },
  { field: 'rankingSeconds', label: 'Placar', step: 1, min: 5, max: 60 },
];

/** Tempos da próxima partida. Começa com os do servidor, que também confere os limites. */
export function Pace({ timings, onChange }) {
  const change = ({ field, min, max }, delta) => onChange({ ...timings, [field]: Math.min(max, Math.max(min, timings[field] + delta)) });
  return (
    <details className="pace">
      <summary>Tempos</summary>
      <div className="pace-panel">
        {steps.map(item => (
          <div key={item.field}>
            {item.label}
            <button aria-label={`Diminuir ${item.label}`} disabled={timings[item.field] <= item.min} onClick={() => change(item, -item.step)}>−</button>
            <output>{timings[item.field].toLocaleString('pt-BR')} s</output>
            <button aria-label={`Aumentar ${item.label}`} disabled={timings[item.field] >= item.max} onClick={() => change(item, item.step)}>+</button>
          </div>
        ))}
      </div>
    </details>
  );
}
