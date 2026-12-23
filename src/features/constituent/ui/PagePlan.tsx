import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import type { PageDef } from '../domain/apps'
import { CONNECT_FLOWS } from '../domain/connectPictures'
import { CREW_FLOWS } from '../domain/crewMorePictures'
import { planFlow } from '../domain/homePictures'
import { Visual } from './Visual'

/** A page's purpose and what a person can do there. Used by every page without its own screen. */
export function PagePlan({ app, page }: { app: string; page: PageDef }) {
  // Crew and Connect already draw their own path above some plan pages.
  const drawn = (app === 'crew' && page.key in CREW_FLOWS) || (app === 'connect' && page.key in CONNECT_FLOWS)
  return (
    <>
      {!drawn && <Visual id={`${app}-plan-${page.key}`} data={planFlow(page)} />}
      <Card labelledBy={`plan-${page.key}-h`}>
        <div className="constituent-hello">
          <Companion pose={page.pose} size={96} />
          <div>
            <h2 id={`plan-${page.key}-h`}>{page.label}</h2>
            <p>{page.intro}</p>
          </div>
        </div>
        <h3>{page.key === 'datascope' ? 'Questions it would answer' : 'What you can do'}</h3>
        <ul>{page.willDo.map((w) => <li key={w}>{w}</li>)}</ul>
      </Card>
    </>
  )
}
