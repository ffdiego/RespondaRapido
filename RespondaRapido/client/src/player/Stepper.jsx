import React from 'react';

export function Stepper({ label, value, unit = '', step = 1, min, max, onChange }) {
  const set = next => onChange(Math.min(max, Math.max(min, next)));
  return (
    <div className="stepper">
      <span>{label}</span>
      <button aria-label={`Diminuir ${label}`} disabled={value <= min} onClick={() => set(value - step)}>−</button>
      <output>{value.toLocaleString('pt-BR')}{unit}</output>
      <button aria-label={`Aumentar ${label}`} disabled={value >= max} onClick={() => set(value + step)}>+</button>
    </div>
  );
}
