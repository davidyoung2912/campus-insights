/** Rules for the full-screen presentation of a page's widgets: which slide comes next, and whether it may advance by itself. Pure. */

/** Seconds each slide stays up when advancing automatically. */
export const SLIDE_SECONDS = 12

/** The next slide index in a direction, wrapping at both ends. */
export const stepSlide = (index: number, count: number, direction: 1 | -1): number => (count < 1 ? 0 : (index + direction + count) % count)

/** Auto-advance only when the person has not paused it and has not asked for reduced motion; a slide never changes by itself for someone who asked for less movement. */
export const mayAutoAdvance = (paused: boolean, reducedMotion: boolean, count: number): boolean => !paused && !reducedMotion && count > 1

/** "3 of 7" for the position readout. */
export const slidePosition = (index: number, count: number): string => `${Math.min(count, index + 1)} of ${count}`
