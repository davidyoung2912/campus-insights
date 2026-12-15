import { Link } from 'react-router'
import { Card } from '../../../shared/ui/Card'
import { Lock } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { canReachTab, pagesFor, tabRoute } from '../domain/apps'
import { useConstituent } from '../hooks/constituentContext'
import { constituentTabIcon } from '../shell/constituentIcons'
import { isLivePage } from '../domain/familyTasks'
import { LeasingPropertyPage, LeasingSearchPage } from './LeasingBrowse'
import { PagePlan } from './PagePlan'
import { SubNav } from './SubNav'

/**
 * Home: the person's relationship, then one card for every tab (a tab the relationship does not include is shown locked, so the difference between relationships is
 * visible). When the app's Home has more than one page (Campus Leasing's Browse, Campus Connect's Overview) its sub-navigation and the current page's plan follow.
 */
export default function ConstituentHome({ pageKey }: { pageKey?: string }) {
  const { app, profile } = useConstituent()
  const home = app.tabs.find((t) => t.key === 'home')!
  const pages = pagesFor(profile, home)
  const current = pages.find((p) => p.key === pageKey) ?? pages[0]
  const showPlan = home.pages.length > 1 && current
  const others = app.tabs.filter((t) => t.key !== 'home' && t.key !== 'me')
  return (
    <>
      <PageHeader title={home.label} subtext={app.homeIntro} icon={constituentTabIcon(app.id, 'home')} />
      <div className="page">
        <Card labelledBy="cs-rel-h">
          <h2 id="cs-rel-h">{profile.name}</h2>
          <p>{profile.story}</p>
          <h3>Included</h3>
          <ul>{profile.includes.map((x) => <li key={x}>{x}</li>)}</ul>
          <h3>Not included</h3>
          <ul>{profile.excludes.map((x) => <li key={x}>{x}</li>)}</ul>
        </Card>
        <ul className="constituent-cards" aria-label="Sections">
          {others.map((t) => {
            const Icon = constituentTabIcon(app.id, t.key)
            return canReachTab(profile, t.key) ? (
              <li key={t.key}>
                <Link className="constituent-card" to={tabRoute(app, t)}>
                  <Icon aria-hidden="true" />
                  <span className="constituent-card__name">{t.label}</span>
                  <span className="constituent-card__blurb">{t.blurb}</span>
                </Link>
              </li>
            ) : (
              <li key={t.key}>
                <div className="constituent-card constituent-card--locked">
                  <Lock aria-hidden="true" />
                  <span className="constituent-card__name">{t.label}</span>
                  <span className="constituent-card__blurb">Not part of your relationship.</span>
                </div>
              </li>
            )
          })}
        </ul>
        {showPlan && (
          <>
            <SubNav app={app} tab={home} pages={pages} current={current.key} />
            {isLivePage(app.id, 'home', current.key) ? (current.key === 'property' ? <LeasingPropertyPage /> : <LeasingSearchPage />) : <PagePlan page={current} />}
          </>
        )}
      </div>
    </>
  )
}
