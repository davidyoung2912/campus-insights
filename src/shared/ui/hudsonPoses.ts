/**
 * Hudson's poses (`src/assets/hudson/*.webp`, 320 px square, transparent). `campus-living.webp` is the round logo, not a pose. Add a pose by dropping a WebP in the
 * folder and listing it here with when it suits; `hudsonPoses.test.ts` fails if the folder and this list disagree. Poses are decorative: use `Companion` with no alt text.
 */
export const HUDSON_POSES = {
  calendar: 'A date or a deadline: a countdown, an arrival slot, a renewal deadline',
  celebrating: 'A win: a phase finished, everything done, a farewell',
  checklist: 'Tasks and progress: readiness, inspection, move-out checklist',
  delivery: 'Something arriving: packages, a repair following its stages',
  hudson: 'The default mark: neutral, front-facing; use when no pose fits',
  idea: 'A tip or suggestion: help, "did you know" notes, events',
  keys: 'Keys and access: key pick-up, door access, key return',
  maintenance: 'Repairs and fixing things: a maintenance request',
  'moving-box': 'Moving in or out: packing, arrival, move-out',
  notification: 'A message for you: updates, notices, things that need you',
  relaxed: 'All is well: nothing needs you, a quiet empty state',
  sorry: 'Something went wrong or fell short: an error, a service-recovery note',
  thinking: 'Waiting or deciding: pending states, comparing an offer',
  'thumbs-up': 'Success: a save went through, a tip dismissed, a check passed',
  waving: 'Greeting: sign-in page, welcome back, first introduction',
} as const

export type HudsonPose = keyof typeof HUDSON_POSES

/** Files in the folder that are not poses. */
export const HUDSON_NON_POSES: readonly string[] = ['campus-living']
