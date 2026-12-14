import { Link, useLocation } from 'react-router'
import { LinkButton } from '../../../shared/ui/Button'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { CalendarClock, Eye, House, ListChecks } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import type { LivingPageData, LivingTabData } from '../../../shared/api/types'
import { findPage } from '../domain/livingNav'
import { PAGE_BLURBS, PLANNED_NOTE, PREVIEW_NOTE, PREVIEWS, previewFacts } from '../domain/livingCopy'
import { useLiving } from '../hooks/livingContext'
import { livingTabIcon } from '../shell/livingIcons'

function SubNav({ tab, current }: { tab: LivingTabData; current: string }) {
  if (tab.pages.length < 2) return null
  return (
    <nav aria-label={`${tab.label} pages`} className="subnav living-subnav">
      {tab.pages.map((p) => {
        const Icon = p.availability === 'PREVIEW' ? Eye : CalendarClock
        return <Link key={p.key} to={p.route} replace aria-current={p.route === current ? 'page' : undefined} className="subnav__link"><Icon aria-hidden="true" focusable="false" className="btn__icon" />{p.label}</Link>
      })}
    </nav>
  )
}

function Preview({ tab, page }: { tab: LivingTabData; page: LivingPageData }) {
  const { me } = useLiving()
  const spec = PREVIEWS[page.key]
  if (!me || !spec) return null
  const landing = page.route === tab.route
  const facts = previewFacts(spec.facts, me.profile)
  return (
    <>
      <PageHeader title={landing ? tab.label : page.label} subtext={spec.subtext} icon={livingTabIcon(tab.key)} back={!landing} />
      <div className="page">
        <SubNav tab={tab} current={page.route} />
        <Banner kind="info" title="Preview"><p>{PREVIEW_NOTE}</p></Banner>
        <Card labelledBy="lv-preview-h">
          <div className="living-hello">
            <Companion pose={spec.pose} size={96} />
            <div>
              <h2 id="lv-preview-h">{page.label}</h2>
              <p>{spec.intro}</p>
            </div>
          </div>
          <h3>What it will do</h3>
          <ul>{spec.willDo.map((w) => <li key={w}>{w}</li>)}</ul>
        </Card>
        {facts.length > 0 && (
          <Card labelledBy="lv-facts-h">
            <h2 id="lv-facts-h">From your lease</h2>
            <dl className="living-facts">{facts.map((f) => <div key={f.label}><dt>{f.label}</dt><dd>{f.value}</dd></div>)}</dl>
          </Card>
        )}
      </div>
    </>
  )
}

function Planned({ tab, page }: { tab: LivingTabData; page: LivingPageData }) {
  const landing = page.route === tab.route
  return (
    <>
      <PageHeader title={landing ? tab.label : page.label} subtext="Not built yet" icon={livingTabIcon(tab.key)} back={!landing} />
      <div className="page">
        <SubNav tab={tab} current={page.route} />
        <Banner kind="info" title="Planned"><p>{PLANNED_NOTE}</p></Banner>
        <Card labelledBy="lv-planned-h">
          <div className="living-hello">
            <Companion pose="thinking" size={96} />
            <div>
              <h2 id="lv-planned-h">{page.label}</h2>
              <p>{PAGE_BLURBS[page.key] ?? 'This page will arrive in a later release.'}</p>
            </div>
          </div>
        </Card>
      </div>
    </>
  )
}

/** A page under one of the current phase's tabs: a read-only preview, or a plain "not built yet" page. An address outside the phase says so and points the way. */
export default function LivingTabPage() {
  const { me } = useLiving()
  const { pathname } = useLocation()
  if (!me) return null
  const hit = findPage(pathname, me.tabs)
  if (!hit) {
    return (
      <>
        <PageHeader title="Not in your phase" subtext="This page is not part of your current lease phase" icon={House} back />
        <div className="page">
          <Card>
            <p>You will not find this page in the {me.stage.label} phase. Every page you can open is listed under All sections.</p>
            <div className="button-stack">
              <LinkButton icon={ListChecks} to="/living/me/sections">All sections</LinkButton>
              <LinkButton icon={House} to="/living" variant="secondary">Home</LinkButton>
            </div>
          </Card>
        </div>
      </>
    )
  }
  return hit.page.availability === 'PREVIEW' && PREVIEWS[hit.page.key] ? <Preview tab={hit.tab} page={hit.page} /> : <Planned tab={hit.tab} page={hit.page} />
}
