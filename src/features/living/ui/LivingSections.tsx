import { Card } from '../../../shared/ui/Card'
import { Bell, BookOpen, CircleUser, FileText, ShieldCheck, House, ListChecks, Settings, Users, type LucideIcon } from '../../../shared/ui/icons'
import { LinkList } from '../../../shared/ui/LinkList'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { allSections } from '../domain/livingNav'
import { PAGE_BLURBS } from '../domain/livingCopy'
import { livingTabIcon } from '../shell/livingIcons'
import { useLiving } from '../hooks/livingContext'

const STATUS = { LIVE: null, PREVIEW: null, PLANNED: { badge: 'neutral', label: 'Planned' } } as const

/** What the pages that are not tab pages are for, by route. */
const FIXED: Readonly<Record<string, { icon: LucideIcon; text: string }>> = {
  '/living': { icon: House, text: 'Your home page: what needs you now and what comes next.' },
  '/living/updates': { icon: Bell, text: 'Notices, status updates and requests from your building, with what needs an answer.' },
  '/living/me': { icon: CircleUser, text: 'Your details and lease dates, and the way into everything else.' },
  '/living/me/settings': { icon: Settings, text: 'Text size, colours and motion on this device.' },
  '/living/me/notifications': { icon: Bell, text: 'Choose how and when you are told about things.' },
  '/living/me/records': { icon: FileText, text: 'Your lease, confirmations, move-in record and repairs, ready to print.' },
  '/living/me/privacy': { icon: ShieldCheck, text: 'What is kept about you, who sees it and a copy to download.' },
  '/living/me/family': { icon: Users, text: 'Who helps you, what they can see, and who has looked.' },
  '/living/me/words': { icon: BookOpen, text: 'What the words in Campus Living mean.' },
  '/living/me/sections': { icon: ListChecks, text: 'Every page you can open in this phase, and whether it works yet.' },
}

/** Every page the resident may open, grouped by where it lives, so nothing is ever out of reach. */
export default function LivingSections() {
  const { me } = useLiving()
  if (!me) return null
  return (
    <>
      <PageHeader title="All sections" subtext={`Every page in the ${me.stage.label} phase`} icon={ListChecks} back />
      <div className="page">
        {allSections(me).map((g, i) => (
          <Card key={g.label} labelledBy={`lv-sect-${i}`}>
            <h2 id={`lv-sect-${i}`}>{g.label}</h2>
            <LinkList listKey={`living-sections-${g.tabKey ?? g.label}`} label={g.label} items={g.items.map((it) => {
              const s = STATUS[it.status]
              const fixed = FIXED[it.route]
              return {
                code: it.route,
                to: it.route,
                label: it.label,
                icon: fixed?.icon ?? (g.tabKey ? livingTabIcon(g.tabKey) : House),
                text: fixed?.text ?? (it.key ? PAGE_BLURBS[it.key] : undefined) ?? 'A page in your home.',
                badge: s ? <span className={`badge badge--${s.badge}`}>{s.label}</span> : undefined,
              }
            })} />
          </Card>
        ))}
      </div>
    </>
  )
}
