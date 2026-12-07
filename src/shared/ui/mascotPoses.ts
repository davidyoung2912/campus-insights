/**
 * The owl mascot poses (`src/assets/mascot/*.webp`, 320 px square, transparent background, converted from 1024 px PNG originals). Add a pose by
 * dropping a WebP in that folder and listing it here with when it suits; `mascot.test.ts` fails if the folder and this list disagree.
 * Poses are decorative: use `Mascot` with no alt text unless the picture itself carries meaning.
 */
export const MASCOT_POSES = {
  analyzing: 'Working through data: loading a dashboard or a long query',
  calculating: 'Numbers being worked out: metric calculation in progress',
  celebration: 'A win: all actions complete, a target met, onboarding finished',
  checklist: 'Tasks and follow-ups: the Work tab, an empty action list',
  computer: 'General screen or app help: about page, settings',
  graphs: 'Charts and trends: an empty chart, an analysis intro',
  idea: 'A tip or suggestion: help sheets, "did you know" notes',
  permissions: 'Access explained: "not available to you" and scope messages',
  presenting: 'Briefing or demo: welcome tour, the demo walk-through',
  reading: 'Definitions and documents: metric definitions, data classification',
  searching: 'Nothing found: empty search or filter results',
  security: 'Sign-in, sessions and data protection',
  surprised: 'Something unexpected: a large movement, a new exception',
  thinking: 'Waiting or deciding: pending states, confirmations',
  'thumbs-up': 'Success: a save went through, a check passed',
  'upward-trend': 'Improvement: a positive movement or good news',
  wave: 'Greeting: sign-in page, welcome back',
  winston: 'The default mark: neutral, front-facing; use when no pose fits',
} as const

export type MascotPose = keyof typeof MASCOT_POSES
