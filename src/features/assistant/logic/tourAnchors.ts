/**
 * Which part of the page a walk-through step is talking about (Winston everywhere, X6), from the step's own words. A selector is only a hint: nothing is highlighted when the page has no
 * such element. Framework-free.
 */
const ANCHORS: readonly [RegExp, string][] = [
  [/\branking\b/i, '.ranking'],
  [/\bpictures?\b|\bskyline\b|\bterrain\b|\btimeline picture\b/i, '.vis'],
  [/\bcharts?\b|\bbridge\b|\bsunburst\b/i, '.chart'],
  [/\bexport/i, '.export-bar'],
  [/\bcards?\b|\bfigures?\b|\bmeasures?\b/i, '.kpi'],
]

export const anchorFor = (step: string): string | null => ANCHORS.find(([words]) => words.test(step))?.[1] ?? null
