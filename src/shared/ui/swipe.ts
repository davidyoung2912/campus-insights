/** Starting values, untuned: how far a finger must travel, and how long Undo stays. */
export const SWIPE_DISTANCE = 96
export const UNDO_MS = 5000

/** A swipe counts when it goes far enough to the right and is clearly more sideways than up or down, so scrolling never completes anything. */
export const isSwipe = (dx: number, dy: number): boolean => dx >= SWIPE_DISTANCE && Math.abs(dx) > Math.abs(dy) * 2
