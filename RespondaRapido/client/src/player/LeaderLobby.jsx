import React from 'react';
import { Face } from '../shared/Face.jsx';
import { CharacterPicker } from './CharacterPicker.jsx';
import { Stepper } from './Stepper.jsx';

const steps = [
  { field: 'countdownSeconds', label: 'Contagem inicial', step: 1, min: 3, max: 15 },
  { field: 'answerSeconds', label: 'Responder', step: 5, min: 5, max: 180 },
  { field: 'suspenseSeconds', label: 'Suspense', step: 1, min: 0, max: 30 },
  { field: 'revealSeconds', label: 'Resposta certa', step: 1, min: 1, max: 60 },
  { field: 'rankingSeconds', label: 'Placar', step: 1, min: 5, max: 60 },
];

/** Controles de quem lidera. As escolhas ficam no servidor, para sobreviver se a liderança trocar de mãos. */
export function LeaderLobby({ state, notice, send }) {
  const { settings, playerCount, seat, takenSeats } = state;
  const { modules, module, subjects, selectedSubjects, questionCount, timings } = settings;
  const configure = change => send({ type: 'configure', module, questionCount: questionCount?.value ?? 10, subjects: selectedSubjects, timings, ...change });
  const toggle = code => configure({ subjects: selectedSubjects.includes(code) ? selectedSubjects.filter(c => c !== code) : [...selectedSubjects, code] });
  const needsSubject = subjects.length > 0 && !selectedSubjects.length;

  return (
    <section className="leader">
      <h1>Você lidera a sala</h1>
      <div className="panel own-character">
        <i><Face seat={seat} /></i><span>Seu personagem</span>
        <CharacterPicker compact seat={seat} takenSeats={takenSeats} notice={notice} send={send} />
      </div>
      {modules.length > 1 && (
        <fieldset className="modules">
          <legend>Escolha as perguntas</legend>
          {modules.map(name => (
            <label key={name}><input type="radio" name="modulo" checked={name === module} onChange={() => configure({ module: name })} />{name}</label>
          ))}
        </fieldset>
      )}
      {questionCount && (
        <div className="panel">
          <Stepper label="Perguntas" value={questionCount.value} min={questionCount.min} max={questionCount.max} step={5} onChange={value => configure({ questionCount: value })} />
        </div>
      )}
      {subjects.length > 0 && (
        <fieldset className="subjects">
          <legend>Escolha os temas</legend>
          {subjects.map(({ code, name }) => (
            <label key={code}><input type="checkbox" checked={selectedSubjects.includes(code)} onChange={() => toggle(code)} />{name}</label>
          ))}
        </fieldset>
      )}
      <details className="panel">
        <summary>Tempos</summary>
        {steps.map(({ field, ...item }) => (
          <Stepper key={field} {...item} unit=" s" value={timings[field]} onChange={value => configure({ timings: { ...timings, [field]: value } })} />
        ))}
      </details>
      {notice && <p className="error" role="alert">{notice}</p>}
      <button className="action" disabled={needsSubject} onClick={() => send({ type: 'start' })}>
        {needsSubject ? 'Escolha um tema' : `Começar com ${playerCount} ${playerCount === 1 ? 'jogador' : 'jogadores'}`}
      </button>
    </section>
  );
}
