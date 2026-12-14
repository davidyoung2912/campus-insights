import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import type { PageDef } from '../domain/apps'

/** What a placeholder page says: what it is for, what it will let a person do, and which phase and proposal section deliver it. Used by every unbuilt page. */
export function PagePlan({ page }: { page: PageDef }) {
  const note = page.status === 'Planned'
    ? 'Planned. This is not in the first version. It is shown so you can see where it would sit.'
    : 'Preview. This page shows where the feature will sit. It does nothing yet, and nothing here is saved or sent.'
  return (
    <>
      <Banner kind="info" title={page.status}><p>{note}</p></Banner>
      <Card labelledBy={`plan-${page.key}-h`}>
        <div className="constituent-hello">
          <Companion pose={page.pose} size={96} />
          <div>
            <h2 id={`plan-${page.key}-h`}>{page.label}</h2>
            <p>{page.intro}</p>
          </div>
        </div>
        <h3>It will let you</h3>
        <ul>{page.willDo.map((w) => <li key={w}>{w}</li>)}</ul>
        <dl className="constituent-facts">
          <div><dt>Built in</dt><dd>{page.phase}</dd></div>
          <div><dt>From the proposal</dt><dd>Section {page.source}</dd></div>
        </dl>
      </Card>
    </>
  )
}
