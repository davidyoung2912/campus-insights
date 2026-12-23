// Guard (docs/bundle-size-plan.md, BS2): the constituent apps' page modules are only ever loaded on demand, or by another page module. One static import from anywhere else puts a
// module, and what it imports, back into the apps' shared chunk.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

const PAGE_MODULE = /^(Leasing(Application|Ask|Browse|Compare|Desk|Handover|Manager|Marketing|Party|Prospect|Share|Support|Tour|TourDay)|Family(Delegate|Documents|Guaranty|Money|MoveIn|Payer|Sharing|Supporter)|Crew(Batches|Company|Jobs)|FamilyNotifications|LeasingGroupEnquiry|Living\w+Pages|TeamCoordination|HomePictures)$/

function files(dir: string): string[] {
  return readdirSync(dir).flatMap((name) => { const p = join(dir, name); return statSync(p).isDirectory() ? files(p) : [p] })
}

describe('the constituent page modules', () => {
  const sources = files('src').filter((f) => /\.tsx?$/.test(f) && !/\.test\.tsx?$/.test(f))
  const names = files('src/features/constituent/ui').map((f) => /([^/\\]+)\.tsx$/.exec(f)?.[1]).filter((n): n is string => !!n && PAGE_MODULE.test(n))
  it('are found', () => expect(names.length).toBeGreaterThan(25))
  it('are imported only on demand', () => {
    for (const file of sources) {
      if (names.includes(/([^/\\]+)\.tsx?$/.exec(file)![1]!)) continue
      // A type import is erased, so it loads nothing.
      for (const [, from] of readFileSync(file, 'utf8').matchAll(/^import (?!type )[^\n]*?(?:\n[^'\n]*?)*?from '([^']+)'/gm)) {
        const name = from!.split('/').pop()!
        const ours = file.includes('features/constituent/') && from!.startsWith('./') || from!.includes('constituent/ui/')
        expect(ours && names.includes(name), `${file} imports ${from}`).toBe(false)
      }
    }
  })
})
