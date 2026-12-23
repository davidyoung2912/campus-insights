import { Card } from '../../../shared/ui/Card'
import { ListChecks, Settings } from '../../../shared/ui/icons'
import { LinkList } from '../../../shared/ui/LinkList'
import { tipKey } from '../../../domain/constituentApps/tipKey'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { appBase, pagesFor, tabRoute, tabsFor } from '../domain/apps'
import { useConstituent } from '../hooks/constituentContext'
import { constituentTabIcon } from '../shell/constituentIcons'
import { sectionTiles } from '../domain/homePictures'
import { Visual } from './Visual'

/** Every page this relationship may open, grouped by tab, with whether it works yet, so nothing is out of reach. */
export default function ConstituentSections() {
  const { app, profile } = useConstituent()
  return (
    <>
      <PageHeader title="All sections" subtext={`Every page open to ${profile.name}`} icon={ListChecks} back tipId={tipKey(app, profile.code, 'me', 'sections')} />
      <div className="page">
        <Visual id="sections-pages" data={sectionTiles(app, profile)} />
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
              })),
              ...(tab.key === 'me' ? [{ code: 'settings', to: `${appBase(app)}/me/settings`, label: 'Display settings', icon: Settings, text: 'Text size, colours and motion on this device.' }] : []),
            ]} />
          </Card>
        ))}
      </div>
    </>
  )
}
