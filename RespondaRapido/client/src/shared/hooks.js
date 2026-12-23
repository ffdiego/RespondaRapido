import { useEffect, useRef, useState } from 'react';

/** Conexão com o servidor. `hello` é a primeira mensagem; enquanto for nulo, nada é aberto. */
export function useGameSocket(hello) {
  const [data, setData] = useState(null);
  const [status, setStatus] = useState('idle');
  const [notice, setNotice] = useState('');
  const socket = useRef(null);

  useEffect(() => {
    if (!hello) return;
    let disposed = false;
    let rejected = false;
    const ws = new WebSocket(`${location.protocol === 'https:' ? 'wss:' : 'ws:'}//${location.host}/ws`);
    socket.current = ws;
    setData(null);
    setNotice('');
    setStatus('connecting');
    ws.onopen = () => ws.send(JSON.stringify(hello));
    ws.onmessage = event => {
      if (disposed) return;
      const message = JSON.parse(event.data);
      if (message.type === 'state' && message.state) { setData(message); setStatus('open'); }
      if (message.type === 'notice') setNotice(message.message);
      if (message.type === 'rejected') { rejected = true; setNotice(message.message); setStatus('rejected'); }
    };
    ws.onclose = () => { if (!disposed && !rejected) setStatus('closed'); };
    return () => { disposed = true; ws.close(); };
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
