import type { ProfileDef } from './types'

/**
 * The words one persona needs, in one call, for the five proposed apps (docs/CampusOne_Extended_Enterprise_Applications_Functional_Requirements.md). `pageAccess` narrows a tab to
 * some of its pages; `lockedNote` is what a tab the persona does not reach says.
 */
export function persona(
  code: string, name: string, story: string, tabs: readonly string[], intro: string, firstSteps: readonly [string, string, string], goals: readonly string[],
  includes: readonly string[], excludes: readonly string[], lockedNote = '', pageAccess?: Readonly<Record<string, readonly string[]>>,
): ProfileDef {
  return { code, name, story, tabs, welcome: { intro, firstSteps }, goals, includes, excludes, lockedNote, ...(pageAccess ? { pageAccess } : {}) }
}

export const PREVIEW_TODAY = 'Campus One is exploring this app. Every page is a placeholder that shows where it will sit. Nothing is saved, sent or connected to a real system, and every person and figure in the demonstration is fictional.'
