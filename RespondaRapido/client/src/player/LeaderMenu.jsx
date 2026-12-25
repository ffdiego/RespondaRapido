import React, { useRef } from 'react';

/** Saídas de emergência de quem lidera. Ficam atrás de um toque, para ninguém acabar com o jogo sem querer. */
export function LeaderMenu({ canFinish, questionPending, send }) {
  const dialog = useRef(null);
  const choose = type => { send({ type }); dialog.current.close(); };
  return (
    <>
      <button className="menu-button" aria-label="Opções da partida" onClick={() => dialog.current.showModal()}>●●●</button>
      <dialog ref={dialog} className="menu" aria-label="Opções da partida">
        <button onClick={() => choose('restart')}>
          <b>Reiniciar</b><span>Volta à sala com tudo zerado. Quem ficou de fora pode entrar.</span>
        </button>
        {canFinish && (
          <button onClick={() => choose('finish')}>
            <b>Encerrar agora</b><span>Mostra quem venceu com os pontos até aqui.{questionPending && ' Esta pergunta não conta.'}</span>
          </button>
        )}
        <button className="action" autoFocus onClick={() => dialog.current.close()}>Continuar jogando</button>
      </dialog>
    </>
  );
}
