const key = 'responda-rapido';
const read = storage => { try { return JSON.parse(storage.getItem(key)); } catch { return null; } };

/** Sessão desta aba: uma recarga volta direto ao jogo. */
export const tabSession = () => read(sessionStorage);
/** Sessão deste aparelho: numa aba nova, a volta é oferecida, porque outra pessoa pode estar com o celular. */
export const deviceSession = () => read(localStorage);

export function saveSession(session) {
  // Em navegação privada o armazenamento pode falhar; o jogo segue, só sem sobreviver a recargas.
  try { sessionStorage.setItem(key, JSON.stringify(session)); localStorage.setItem(key, JSON.stringify(session)); } catch { /* segue sem salvar */ }
}
export function leaveTab() { try { sessionStorage.removeItem(key); } catch { /* nada a limpar */ } }
