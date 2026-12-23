import { Link } from 'react-router'
import { LinkButton } from '../../../../shared/ui/Button'
import { Compass, DoorOpen, Layers, Users, Wrench, Building2, Receipt, CalendarCheck, type LucideIcon } from '../../../../shared/ui/icons'
import type { SitePage } from '../../domain/content'
import { Band, Checklist, Hero, StepList } from '../../ui/Blocks'
import { Tabs } from '../../ui/Tabs'
import { HERO_LOGOS } from '../../ui/heroLogos'
import { SUITE_NAME } from '../domain/content'
import { JOURNEYS, JOURNEYS_NOTE } from '../domain/journeys'

const ICONS: Readonly<Record<string, LucideIcon>> = { arrival: CalendarCheck, fee: Receipt, treatment: Wrench, opening: Building2, lockout: DoorOpen, accommodation: Users, enquiry: Compass }

export function SuiteJourneys({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="presenting" kicker={SUITE_NAME} art={<img src={HERO_LOGOS.architecture} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" />}>
        <p className="mk-hero__body">One thing happens in one app and becomes work in another. Choose a story and follow it. Each step names the app and says only what it does today.</p>
        <div className="row"><LinkButton icon={Layers} to="/one/work" className="mk-hero__btn">What you can do with it</LinkButton></div>
      </Hero>
      <Tabs page label="Stories across the apps" tabs={JOURNEYS.map((j) => ({ label: j.label, icon: ICONS[j.id] ?? Compass, content: (
        <>
          <Band id={'j-' + j.id} title={j.title} lead={j.lead}>
            <StepList steps={j.steps.map((s) => ({ title: s.app + ': ' + s.title, text: s.text }))} />
          </Band>
          <Band id={'j-' + j.id + '-not'} tone="warm" title="What it does not do">
            <Checklist items={j.limits} />
            <p className="muted">{JOURNEYS_NOTE}</p>
            <p><Link to="/one/next">What is still ahead</Link></p>
          </Band>
        </>
      ) }))} />
    </>
  )
}
