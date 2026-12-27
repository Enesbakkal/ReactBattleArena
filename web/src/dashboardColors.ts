export const rankColors = [
  '#f4c95d',
  '#ff8a5b',
  '#4ecdc4',
  '#7aa2ff',
  '#c792ea',
  '#5dade2',
  '#58d68d',
  '#f0b429',
  '#ef7a7a',
  '#9aa4d0',
]

export const outcomeColors: Record<string, string> = {
  InitiatorWin: '#4ecdc4',
  OpponentWin: '#ff8a5b',
  Draw: '#9aa4d0',
}

export const rarityColors: Record<number, string> = {
  1: '#6979c9',
  2: '#7aa2ff',
  3: '#4ecdc4',
  4: '#f4c95d',
  5: '#ff8a5b',
}

export function rankColor(index: number) {
  return rankColors[index] ?? rankColors[rankColors.length - 1]
}