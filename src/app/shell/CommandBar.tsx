import { useState } from 'react'
import { useNavigate } from 'react-router'
import { useQuery } from '@tanstack/react-query'
import { listActions } from '../../shared/api/endpoints'
import { queryKeys } from '../../shared/api/queryKeys'
import { Button } from '../../shared/ui/Button'
import { Dialog } from '../../shared/ui/Dialog'
import { Field } from '../../shared/ui/Field'
import { ArrowRight, Search } from '../../shared/ui/icons'
import { useWorkspace } from '../../shared/workspace/useWorkspace'
import { matchCommands, matchRecords, type CommandRecord } from '../routes/commandBar'
import { useWinstonPages } from '../../features/assistant/hooks/useAssistant'
import { matchPlaces } from '../../shared/winston/destinations'

/** Ctrl+K: type part of a page's name and go there, or search the records for what was typed. Enter takes the first. */
export function CommandBar({ onClose }: { onClose: () => void }) {
  const { user, owner, filters } = useWorkspace()
  const seesRecords = user?.permissions.includes('PORTFOLIO.READ') ?? false
  const actions = useQuery({ queryKey: queryKeys.work(owner, 'command'), queryFn: ({ signal }) => listActions({ pageSize: 100 }, signal), enabled: seesRecords })
  const navigate = useNavigate()
  const [text, setText] = useState('')
  // Sections of pages (the server's list, already limited to what this person may open).
  const places = useWinstonPages(!!user).data?.data.destinations ?? []
  const found = matchCommands(text, user?.permissions ?? [])
  const records: CommandRecord[] = seesRecords
    ? [
        ...(filters?.properties ?? []).map((p) => ({ id: p.propertyId, label: p.propertyName, to: `/performance/properties/${p.propertyId}` })),
        ...(actions.data?.data.items ?? []).map((a) => ({ id: a.actionId, label: a.title, to: `/work/actions/${a.actionId}` })),
      ]
    : []
  const matched = matchRecords(text, records)
  const sectionHits = matchPlaces(text, places, 5).filter((d) => !found.some((f) => f.to === d.route))
  const go = (to: string, state?: Readonly<Record<string, unknown>>) => { onClose(); void navigate(to, { state }) }
  const search = () => go('/search', { q: text })
  return (
    <Dialog title="Go to" subtext="Pages, sections, properties and actions" icon={Search} onClose={onClose} compact>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); const first = found[0]; if (first) go(first.to, first.state); else if (sectionHits[0]) go(sectionHits[0].route); else if (matched[0]) go(matched[0].to); else search() }}>
        <Field label="Page or record" value={text} autoComplete="off" onChange={(e) => setText(e.target.value)} />
      </form>
      <ul className="plain command-list">
        {found.map((t) => <li key={t.code}><Button icon={ArrowRight} variant="secondary" onClick={() => go(t.to, t.state)}>{t.label}</Button></li>)}
        {sectionHits.map((d) => <li key={d.code}><Button icon={ArrowRight} variant="secondary" onClick={() => go(d.route)}>{d.label}</Button></li>)}
        {matched.map((r) => <li key={r.id}><Button icon={ArrowRight} variant="tertiary" onClick={() => go(r.to)}>{r.label}</Button></li>)}
      </ul>
      {text.trim().length >= 2 && <Button icon={Search} onClick={search}>Search records</Button>}
    </Dialog>
  )
}
