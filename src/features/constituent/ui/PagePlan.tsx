import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import type { PageDef } from '../domain/apps'

/** A page's purpose and what a person can do there. Used by every page without its own screen. */
export function PagePlan({ page }: { page: PageDef }) {
  return (
    <>
      <Card labelledBy={`plan-${page.key}-h`}>
        <div className="constituent-hello">
          <Companion pose={page.pose} size={96} />
          <div>
            <h2 id={`plan-${page.key}-h`}>{page.label}</h2>
            <p>{page.intro}</p>
          </div>
        </div>
        <h3>What you can do</h3>
        <ul>{page.willDo.map((w) => <li key={w}>{w}</li>)}</ul>
      </Card>
    </>
  )
}
