import { useEffect, useRef, useState } from 'react';

/**
 * Conexão com o servidor. `hello` é a primeira mensagem; enquanto for nulo, nada é aberto.
 * A conexão volta sozinha sempre que cair: a da tela grande, sempre; a de um celular, depois que o
 * servidor lhe entrega uma sessão.
 */
export function useGameSocket(hello, onSession) {
  const [data, setData] = useState(null);
  const [status, setStatus] = useState('idle');
  const [notice, setNotice] = useState('');
  const socket = useRef(null);

  useEffect(() => {
    if (!hello) return;
    let finished = false;
    const isHost = hello.type === 'host';
    let token = hello.type === 'resume' ? hello.token : null;
    let retry;
    let hiddenAt = 0;
    setData(null);
    setNotice('');
    setStatus('connecting');

    function connect() {
      clearTimeout(retry);
      const previous = socket.current;
      const ws = new WebSocket(`${location.protocol === 'https:' ? 'wss:' : 'ws:'}//${location.host}/ws`);
      socket.current = ws;
      previous?.close();
      const isCurrent = () => !finished && socket.current === ws;
      ws.onopen = () => ws.send(JSON.stringify(token ? { type: 'resume', token } : hello));
      ws.onmessage = event => {
        if (!isCurrent()) return;
        const message = JSON.parse(event.data);
        if (message.type === 'session') { token = message.token; onSession?.({ token, name: message.name }); }
        if (message.type === 'state' && message.state) { setNotice(''); setData(message); setStatus('open'); }
        if (message.type === 'notice') setNotice(message.message);
        if (message.type === 'rejected' && isHost) setNotice(message.message);
        else if (message.type === 'rejected') { finished = true; setNotice(message.message); setStatus('rejected'); }
      };
      ws.onclose = () => {
        if (!isCurrent()) return;
        if (!token && !isHost) { setStatus('closed'); return; }
        setStatus('reconnecting');
        retry = setTimeout(connect, 1000);
      };
    }

    // Ao desbloquear o celular, a conexão antiga pode parecer aberta sem estar: troca por uma nova.
    const onVisibility = () => {
      if (document.hidden) { hiddenAt = Date.now(); return; }
      if (!finished && token && (Date.now() - hiddenAt > 3000 || socket.current.readyState > WebSocket.OPEN)) connect();
    };
    const onOnline = () => { if (!finished && token) connect(); };
    document.addEventListener('visibilitychange', onVisibility);
    addEventListener('online', onOnline);
    connect();
    return () => {
      finished = true;
      clearTimeout(retry);
      document.removeEventListener('visibilitychange', onVisibility);
      removeEventListener('online', onOnline);
      socket.current.close();
    };
  }, [hello]);

  const send = message => {
    if (socket.current?.readyState !== WebSocket.OPEN) return;
    setNotice('');
    socket.current.send(JSON.stringify(message));
  };
  return { data, status, notice, send };
}

/** Segundos restantes. Usa a duração informada pelo servidor, então não depende do relógio do aparelho. */
export function useCountdown(remainingMs) {
  const [seconds, setSeconds] = useState(() => Math.ceil((remainingMs ?? 0) / 1000));
  useEffect(() => {
    if (remainingMs == null) return;
    const end = performance.now() + remainingMs;
    const tick = () => setSeconds(Math.max(0, Math.ceil((end - performance.now()) / 1000)));
    tick();
    const id = setInterval(tick, 100);
    return () => clearInterval(id);
  }, [remainingMs]);
  return seconds;
}

/** Conta quantos dos instantes (ms) já passaram desde que `active` ficou verdadeiro. */
export function useTimeline(times, active = true) {
  const [step, setStep] = useState(0);
  useEffect(() => {
    setStep(0);
    if (!active) return;
    const ids = times.map((time, index) => setTimeout(() => setStep(index + 1), time));
    return () => ids.forEach(clearTimeout);
  }, [active]);
  return step;
}
