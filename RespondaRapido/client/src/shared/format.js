const currency = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL', maximumFractionDigits: 0 });
export const money = value => currency.format(value || 0);
export const hits = count => `${count} ${count === 1 ? 'acerto' : 'acertos'}`;
export const letters = ['A', 'B', 'C', 'D'];

const seatColors = ['#ffd32a', '#ff7a59', '#5fe3a1', '#6fd0ff', '#ff8ad1', '#c3a2ff', '#c8f04b', '#ffad33', '#3fe0d0', '#fff0d6', '#ff6b81', '#a9b8ff'];
export const colorNames = ['Amarelo', 'Laranja', 'Verde', 'Azul', 'Rosa', 'Roxo', 'Limão', 'Âmbar', 'Turquesa', 'Creme', 'Coral', 'Lavanda'];
export const seatColor = seat => seatColors[seat % seatColors.length];
