import React from 'react';

const steps = [
  { field: 'countdownSeconds', label: 'Contagem inicial', step: 1, min: 3, max: 15 },
  { field: 'answerSeconds', label: 'Responder', step: 5, min: 5, max: 180 },
  { field: 'suspenseSeconds', label: 'Suspense', step: 1, min: 0, max: 30 },
  { field: 'revealSeconds', label: 'Resposta certa', step: 1, min: 1, max: 60 },
  { field: 'rankingSeconds', label: 'Placar', step: 1, min: 5, max: 60 },
];

/** Controles de quem lidera. As escolhas ficam no servidor, para sobreviver se a liderança trocar de mãos. */
export function LeaderLobby({ settings, playerCount, notice, send }) {
  const { subjects, selectedSubjects, timings } = settings;
  const configure = change => send({ type: 'configure', subjects: selectedSubjects, timings, ...change });
  const toggle = code => configure({ subjects: selectedSubjects.includes(code) ? selectedSubjects.filter(c => c !== code) : [...selectedSubjects, code] });
  const adjust = ({ field, min, max }, delta) => configure({ timings: { ...timings, [field]: Math.min(max, Math.max(min, timings[field] + delta)) } });

  return (
    <section className="leader">
      <h1>Você lidera a sala</h1>
      <fieldset className="subjects">
        <legend>Escolha os temas</legend>
        {subjects.map(({ code, name }) => (
          <label key={code}><input type="checkbox" checked={selectedSubjects.includes(code)} onChange={() => toggle(code)} />{name}</label>
        ))}
      </fieldset>
      <details className="pace">
        <summary>Tempos</summary>
        {steps.map(item => (
          <div key={item.field}>
            <span>{item.label}</span>
            <button aria-label={`Diminuir ${item.label}`} disabled={timings[item.field] <= item.min} onClick={() => adjust(item, -item.step)}>−</button>
            <output>{timings[item.field].toLocaleString('pt-BR')} s</output>
            <button aria-label={`Aumentar ${item.label}`} disabled={timings[item.field] >= item.max} onClick={() => adjust(item, item.step)}>+</button>
          </div>
        ))}
      </details>
      {notice && <p className="error" role="alert">{notice}</p>}
      <button className="action" disabled={!selectedSubjects.length} onClick={() => send({ type: 'start' })}>
        {!selectedSubjects.length ? 'Escolha um tema' : `Começar com ${playerCount} ${playerCount === 1 ? 'jogador' : 'jogadores'}`}
      </button>
    </section>
  );
}
