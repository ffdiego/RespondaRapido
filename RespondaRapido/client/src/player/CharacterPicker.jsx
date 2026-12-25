import React, { useRef } from 'react';
import { Face } from '../shared/Face.jsx';
import { colorNames, seatColor } from '../shared/format.js';
import { lookOf, seatOf, shapeNames } from '../shared/shapes.js';

/** Troca de forma e cor na sala. Cada toque já vale, e aparece na hora na tela grande. */
export function CharacterPicker({ seat, takenSeats, notice, send, compact }) {
  const dialog = useRef(null);
  const { shape, color } = lookOf(seat);
  const option = (name, target, content) => (
    <button key={name} aria-label={name} aria-pressed={target === seat} disabled={takenSeats.includes(target)}
      onClick={() => target !== seat && send({ type: 'character', seat: target })}>{content}</button>
  );
  return (
    <>
      <button className={compact ? 'change-character' : 'action'} data-secondary="" onClick={() => dialog.current.showModal()}>
        {compact ? 'Trocar' : 'Trocar personagem'}
      </button>
      <dialog ref={dialog} className="menu character" aria-label="Trocar personagem">
        <i className="character-preview" key={seat}><Face seat={seat} mood="happy" /></i>
        <div className="character-options" role="group" aria-label="Forma">
          {shapeNames.map((name, index) => option(name, seatOf(index, color), <Face seat={seatOf(index, color)} />))}
        </div>
        <div className="character-options" role="group" aria-label="Cor">
          {colorNames.map((name, index) => option(name, seatOf(shape, index), <i className="swatch" style={{ background: seatColor(index) }} />))}
        </div>
        {notice && <p role="alert">{notice}</p>}
        <button className="action" autoFocus onClick={() => dialog.current.close()}>Pronto</button>
      </dialog>
    </>
  );
}
