/**
 * Mycroft's artwork (`src/assets/mycroft/*.webp`, a badger in glasses, about 320 px on the long side, transparent). Mycroft is the backend intelligence behind Winston and appears
 * only in the data administrator's Mycroft area and the About pages, never as a second companion on business screens. The "-together" pictures show Winston (the owl) and
 * Mycroft side by side. Add a picture by dropping a WebP in the folder and listing it here with when it suits; `mycroftPoses.test.ts` fails if the folder and this list disagree.
 * Pictures are decorative: use `MycroftArt` with no alt text unless the picture carries meaning.
 */
export const MYCROFT_POSES = {
  'analyzing-together': 'Winston and Mycroft going through charts and papers side by side: a digest, a review of several findings',
  'celebrate-together': 'A shared win: a finding recovered, a reset finished, a scenario completed',
  'mycroft-checklist': 'Mycroft with a list: rules, checks and monitors',
  'mycroft-database': 'Mycroft at the data tape machine: capture, sources and events',
  'mycroft-error': 'Something went wrong: capture stalled, a worker failed, a quarantined event',
  'mycroft-graphs': 'Charts and trends: baselines and movements',
  'mycroft-presenting': 'Mycroft briefing: a digest, an introduction to the Mycroft area',
  'mycroft-sherlock': 'A closer look: investigating a finding and its evidence',
  'mycroft-thumbs-up': 'Success: a rule activated, a check passed, everything healthy',
  'mycroft-wave': 'Greeting: first visit to the Mycroft area',
  mycroft: 'The default mark: neutral, front-facing; use when no picture fits',
  'presenting-together': 'Winston and Mycroft at a whiteboard of trends: the About page, a demonstration walk-through',
  'searching-together': 'Winston and Mycroft investigating: nothing found yet, a search of evidence, the Simulator before a run',
  'working-together': 'Winston and Mycroft fixing a problem on a screen: a finding being worked, a failure being diagnosed',
} as const

export type MycroftPose = keyof typeof MYCROFT_POSES
