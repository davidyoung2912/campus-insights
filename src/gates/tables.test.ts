import { readFileSync, readdirSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

/** A plain table must sit in `TableWrap`, which stacks it on a phone. The two that draw their own cards on a narrow screen are the exception. */
// TableWrap only names the table in its comment.
const OWN_CARDS = new Set(['src/shared/widgets/ui/DataTable.tsx', 'src/features/reviews/ui/ReviewListCard.tsx', 'src/shared/ui/TableWrap.tsx'])
const files = (dir: string): string[] => readdirSync(dir, { withFileTypes: true }).flatMap((e) => (e.isDirectory() ? files(join(dir, e.name)) : e.name.endsWith('.tsx') ? [join(dir, e.name)] : []))

describe('tables on a phone', () => {
  it('wraps every plain table', () => {
    const bare = files('src').filter((f) => !OWN_CARDS.has(f)).filter((f) => {
      const text = readFileSync(f, 'utf8')
      return (text.match(/<table className="table[ "]/g)?.length ?? 0) > (text.match(/<TableWrap[ >]/g)?.length ?? 0)
    })
    expect(bare).toEqual([])
  })
})
