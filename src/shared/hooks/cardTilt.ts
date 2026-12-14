/** Framework-free maths for the card tilt: where the pointer is on a card, as a small rotation and a light position. */
export const MAX_TILT_DEG = 3

export interface Tilt { rx: number; ry: number; mx: number; my: number }

/** x and y are the pointer offset inside the card; w and h its size. The card turns toward the pointer by at most MAX_TILT_DEG. */
export function tiltFor(x: number, y: number, w: number, h: number): Tilt {
  if (w <= 0 || h <= 0) return { rx: 0, ry: 0, mx: 50, my: 50 }
  const px = Math.min(1, Math.max(0, x / w))
  const py = Math.min(1, Math.max(0, y / h))
  const round = (n: number) => Math.round(n * 100) / 100
  return { rx: round((0.5 - py) * 2 * MAX_TILT_DEG), ry: round((px - 0.5) * 2 * MAX_TILT_DEG), mx: round(px * 100), my: round(py * 100) }
}
