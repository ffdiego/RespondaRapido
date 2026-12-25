import { money } from './format.js';

const seconds = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
export const duration = ms => `${seconds.format((ms ?? 0) / 1000)} s`;

/** O que cada critério de desempate mostra. A conta é do servidor; aqui só muda a apresentação. */
const styles = {
  Money: {
    format: money, total: p => p.balance, previous: p => p.previousBalance,
    single: 'Jogador mais rico', shared: 'Jogadores mais ricos', phoneTitle: 'Mais dinheiro!',
    rule: 'Mais acertos vence. No empate, vale o dinheiro.',
    gain: state => `+${money(state.prize)}`,
  },
  Time: {
    format: duration, total: p => p.totalMs, previous: p => p.previousTotalMs,
    single: 'Jogador mais rápido', shared: 'Jogadores mais rápidos', phoneTitle: 'Mais rapidez!',
    rule: 'Mais acertos vence. No empate, vale quem respondeu em menos tempo.',
    gain: (_, player) => `em ${duration(player.answerMs)}`,
  },
};
export const tiebreakOf = state => styles[state.tiebreak];
