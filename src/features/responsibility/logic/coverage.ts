import type { ResponsibilityOverview } from '../../../shared/api/types'

export interface DutyCover { dutyCode: string; label: string; nobody: string[]; noBackup: string[] }

/** The gaps grouped by duty, with the properties named, worst first. The server decides what a gap is. */
export function groupGaps(o: ResponsibilityOverview): DutyCover[] {
  return o.duties
    .map((d) => {
      const mine = o.gaps.filter((g) => g.dutyCode === d.dutyCode)
      return { dutyCode: d.dutyCode, label: d.label, nobody: mine.filter((g) => g.noPrimary).map((g) => g.propertyName), noBackup: mine.filter((g) => !g.noPrimary).map((g) => g.propertyName) }
    })
    .filter((d) => d.nobody.length + d.noBackup.length > 0)
    .sort((a, b) => b.nobody.length - a.nobody.length || b.noBackup.length - a.noBackup.length)
}

/** Every duty at one place, with who is named there (not inherited from a wider place). */
export const rowsFor = (o: ResponsibilityOverview, scopeId: string) =>
  o.duties.map((d) => ({ ...d, assignment: o.assignments.find((a) => a.scopeId === scopeId && a.dutyCode === d.dutyCode) }))

const SHOWN = 4

export const nameList = (names: string[]): string => (names.length <= SHOWN ? names.join(', ') : `${names.slice(0, SHOWN).join(', ')} and ${names.length - SHOWN} more`)
