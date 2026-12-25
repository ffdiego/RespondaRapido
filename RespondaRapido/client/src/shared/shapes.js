/**
 * Formas dos personagens, traçadas como se fossem à mão: cada uma parte de um desenho simples
 * e ganha tremor nos cantos e nas bordas. O sorteio tem semente fixa, então a forma nunca muda sozinha.
 */
function randomFrom(seed) {
  let a = seed;
  return () => {
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}
const n = value => value.toFixed(2);
const mix = (a, b, k) => [a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k];

/** Polígono de cantos arredondados e lados levemente curvos. */
const polygon = (corners, round = .22, shake = 1) => random => {
  const wobble = size => (random() - .5) * 2 * size * shake;
  const points = corners.map(([x, y]) => [x + wobble(1.1), y + wobble(1.1)]);
  const sides = points.map((corner, i) => {
    const next = points[(i + 1) % points.length];
    const middle = mix(corner, next, .5);
    return { from: mix(corner, next, round), bow: [middle[0] + wobble(1), middle[1] + wobble(1)], to: mix(next, corner, round), next };
  });
  const start = sides[0].from;
  return `M${n(start[0])} ${n(start[1])}` + sides.map((side, i) => {
    const after = sides[(i + 1) % sides.length].from;
    return `Q${side.bow.map(n)} ${side.to.map(n)}Q${side.next.map(n)} ${after.map(n)}`;
  }).join('') + 'Z';
};

/** Contorno fechado e macio, definido pelo raio em cada direção. */
const round = radius => random => {
  const phases = [random(), random(), random()].map(v => v * Math.PI * 2);
  const count = 90;
  const points = Array.from({ length: count }, (_, i) => {
    const angle = i / count * Math.PI * 2;
    const r = radius(angle) + Math.sin(angle * 2 + phases[0]) * .55 + Math.sin(angle * 3 + phases[1]) * .4 + Math.sin(angle * 5 + phases[2]) * .2;
    return [20 + Math.sin(angle) * r, 20 - Math.cos(angle) * r];
  });
  return `M${points[0].map(n)}` + points.map((point, i) => {
    const before = points[(i + count - 1) % count], next = points[(i + 1) % count], after = points[(i + 2) % count];
    const c1 = [point[0] + (next[0] - before[0]) / 6, point[1] + (next[1] - before[1]) / 6];
    const c2 = [next[0] - (after[0] - point[0]) / 6, next[1] - (after[1] - point[1]) / 6];
    return `C${c1.map(n)} ${c2.map(n)} ${next.map(n)}`;
  }).join('') + 'Z';
};

/** Traçado pronto, com cada ponto um pouco fora do lugar. */
const traced = path => random => path.replace(/-?\d+(\.\d+)?/g, value => n(+value + (random() - .5) * 1.1));

const ring = (count, radius, turn = 0) => Array.from({ length: count }, (_, i) => {
  const angle = (i / count) * Math.PI * 2 + turn;
  const r = typeof radius === 'function' ? radius(i) : radius;
  return [20 + Math.sin(angle) * r, 20 - Math.cos(angle) * r];
});

// `face` posiciona olhos e boca dentro de cada forma: [deslocamento x, deslocamento y, escala].
const shapes = [
  { draw: round(() => 18.6), face: [0, 0, 1] },
  { draw: polygon([[2.5, 3], [37.5, 2.5], [37, 37.5], [3, 37]], .2, 1.3), face: [0, 0, 1] },
  { draw: polygon(ring(10, i => (i % 2 ? 12.6 : 21.5)), .24), face: [0, .5, .8] },
  { draw: polygon([[20, -1.5], [41, 36.5], [-1, 37]], .17, 1.2), face: [0, 5.5, .82] },
  { draw: traced('M20 38C10 31 0 24 0.5 13C1 3 14 -1 20 8C26 -1 39 3 39.5 13C40 24 30 31 20 38Z'), face: [0, -2.5, .92] },
  { draw: round(angle => 14 + 6 * Math.sqrt(Math.abs(Math.cos(angle * 2.5)))), face: [0, 0, .86] },
  { draw: polygon(ring(6, 20.5, Math.PI / 6), .2), face: [0, 0, .98] },
  { draw: traced('M20 -1C24 8 37 15 37 26C37 35 29 39.5 20 39.5C11 39.5 3 35 3 26C3 15 16 8 20 -1Z'), face: [0, 5, .92] },
  { draw: traced('M9 35C-1 35 -2 22 6 20C4 9 16 3 23 9C31 4 40 11 36 19C43 23 41 35 31 35Z'), face: [0, 1.5, .92] },
  { draw: polygon([[20, -2], [41, 20], [20, 42], [-1, 20]], .16), face: [0, 0, .84] },
  { draw: traced('M3 39C2 32 2 26 3 18C4 7 11 1 20 1C29 1 36 7 37 18C38 26 38 32 37 39C35 38 33 35 31 34C29 35 27 38 26 39C24 38 22 35 20 34C18 35 16 38 14 39C12 38 11 35 9 34C7 35 5 38 3 39Z'), face: [0, -2, 1] },
  { draw: polygon([[12, 1], [28, 1], [28, 12], [39.5, 12], [39.5, 28], [28, 28], [28, 39], [12, 39], [12, 28], [.5, 28], [.5, 12], [12, 12]], .26, .8), face: [0, 0, .95] },
];

/** Pintura e dois contornos que se revezam, como quadros de uma animação desenhada. */
const drawings = shapes.map(({ draw, face }, index) => ({
  fill: draw(randomFrom(index * 97 + 11)),
  lines: [draw(randomFrom(index * 97 + 23)), draw(randomFrom(index * 97 + 41))],
  face: `translate(${20 + face[0]} ${20 + face[1]}) scale(${face[2]}) translate(-20 -21)`,
}));

export const shapeNames = ['Círculo', 'Quadrado', 'Estrela', 'Triângulo', 'Coração', 'Flor', 'Hexágono', 'Gota', 'Nuvem', 'Losango', 'Fantasma', 'Cruz'];

/**
 * Um número de 0 a 143 diz a forma e a cor. Os 12 primeiros têm tudo diferente; depois disso as cores
 * se repetem, com outra forma. `seatOf` desfaz a conta (5 é o próprio inverso na divisão por 12).
 */
export const lookOf = seat => ({ shape: (seat + Math.floor(seat / 12) * 5) % 12, color: seat % 12 });
export const seatOf = (shape, color) => ((shape - color + 12) * 5 % 12) * 12 + color;
export const drawingOf = seat => drawings[lookOf(seat).shape];
