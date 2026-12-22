import { Link } from 'react-router'
import { BadgeCheck, Gauge, Lightbulb } from '../../../../shared/ui/icons'
import type { LucideIcon } from '../../../../shared/ui/icons'
import { Band, Checklist, Hero } from '../../ui/Blocks'
import { PRODUCTS } from '../../../../shared/product/product'
import { VisionLadder } from '../../suite/ui/VisionLadder'
import { isVisionApp, VISION_PATH } from '../../suite/domain/vision'
import type { SitePage } from '../../domain/content'
import { HERO_LOGOS } from '../../ui/heroLogos'
import { BUILD_LABELS, buildCounts, NEXT_PLANS, type Build, type NextProduct } from '../domain/next'

const ICON: Record<Build, LucideIcon> = { Built: BadgeCheck, 'Partly built': Gauge, Proposed: Lightbulb }
const CLASS: Record<Build, string> = { Built: 'built', 'Partly built': 'partly', Proposed: 'proposed' }

/** A label that says how much of something exists: icon and words, never colour alone. */
function BuildBadge({ status }: { status: Build }) {
  const Icon = ICON[status]
  return <span className={`mk-build mk-build--${CLASS[status]}`}><Icon aria-hidden="true" className="mk-build__icon" />{status}</span>
}

/** What's Next for one app (Living, Family, Crew, Leasing or Connect): every item labelled Built, Partly built or Proposed against what the demonstration does today. */
export function NextPlanPage({ id, page, statusPath }: { id: NextProduct; page: SitePage; statusPath: string }) {
  const plan = NEXT_PLANS[id]
  const n = buildCounts(plan)
  return (
    <>
      <Hero page={page} pose="idea" kicker="What's Next" logo={HERO_LOGOS.next}>
        <p className="mk-hero__body">{plan.summary}</p>
      </Hero>
      {isVisionApp(id) && <VisionLadder here="next" links={{ today: PRODUCTS[id].aboutPath, vision: PRODUCTS[id].aboutPath + '/' + VISION_PATH }} />}
      <Band id="key" title="How to read this page" lead={plan.principle}>
        <dl className="mk-key">
          <div><dt><BuildBadge status="Built" /></dt><dd>You can open it in the demonstration today, on synthetic data.</dd></div>
          <div><dt><BuildBadge status="Partly built" /></dt><dd>Part of it works today. The note says which part and what is missing.</dd></div>
          <div><dt><BuildBadge status="Proposed" /></dt><dd>An idea. Nothing of it exists yet.</dd></div>
        </dl>
        <ul className="mk-counts" aria-label="Items by build status">
          {BUILD_LABELS.map((l) => <li key={l} className={`mk-counts__item mk-build--${CLASS[l]}`}><strong>{n[l]}</strong> {l}</li>)}
        </ul>
      </Band>
      {plan.horizons.map((h, i) => (
        <Band key={h.id} id={h.id} tone={i === 1 ? 'warm' : undefined} title={h.title} lead={h.lead}>
          <ul className="mk-grid">
            {h.items.map((it) => (
              <li key={it.title} className="mk-tile">
                <BuildBadge status={it.status} />
                <h3>{it.title}</h3>
                <p>{it.text}</p>
                {it.today && <p><strong>Today:</strong> {it.today}</p>}
                {it.missing && <p><strong>Missing:</strong> {it.missing}</p>}
              </li>
            ))}
          </ul>
        </Band>
      ))}
      <Band id="boundaries" title="Whatever the order, it will not">
        <Checklist items={plan.boundaries} />
        <p>For the full list of what works today, see <Link to={statusPath}>Status</Link>.</p>
      </Band>
    </>
  )
}
