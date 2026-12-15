import { Card } from '../../../shared/ui/Card'
import { ListChecks, Settings } from '../../../shared/ui/icons'
import { LinkList } from '../../../shared/ui/LinkList'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { pagesFor, tabRoute, tabsFor } from '../domain/apps'
import { isLivePage } from '../domain/familyTasks'
import { useConstituent } from '../hooks/constituentContext'
import { constituentTabIcon } from '../shell/constituentIcons'

/** Every page this relationship may open, grouped by tab, with whether it works yet, so nothing is out of reach. */
export default function ConstituentSections() {
  const { app, profile } = useConstituent()
  return (
    <>
      <PageHeader title="All sections" subtext={`Every page open to ${profile.name}`} icon={ListChecks} back />
      <div className="page">
        {tabsFor(app, profile).map((tab) => (
          <Card key={tab.key} labelledBy={`cs-sect-${tab.key}`}>
            <h2 id={`cs-sect-${tab.key}`}>{tab.label}</h2>
            <LinkList listKey={`${app.id}-sections-${tab.key}`} label={tab.label} items={[
              ...pagesFor(profile, tab).map((p) => ({
                code: `${tab.key}/${p.key}`,
                to: tabRoute(app, tab, p.key),
                label: p.label,
                icon: constituentTabIcon(app.id, tab.key),
                text: p.intro,
                badge: isLivePage(app.id, tab.key, p.key) ? undefined : <span className="badge badge--neutral">{p.status}</span>,
              })),
              ...(tab.key === 'me' ? [{ code: 'settings', to: `/${app.id}/me/settings`, label: 'Display settings', icon: Settings, text: 'Text size, colours and motion on this device.' }] : []),
            ]} />
          </Card>
        ))}
      </div>
    </>
  )
}
