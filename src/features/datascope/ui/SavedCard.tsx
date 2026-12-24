import { use, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getDataScopeAnalysis } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeLimits } from '../../../shared/api/types'
import { ScheduleAnalysisContext } from '../../../shared/datascope/scheduleAnalysis'
import { ShareDialog } from '../../../shared/share/ShareButton'
import { ShareToSlack } from '../../../shared/slack/ShareToSlack'
import { ThreadToggle } from '../../../shared/threads/ui/ThreadPanel'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { CalendarClock, CalendarPlus, History, Presentation, SquarePen, Send, Trash2 } from '../../../shared/ui/icons'
import { PresentationMode } from '../../../shared/widgets/ui/PresentationMode'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { savedRoute, scheduleBlocker, visibilityText } from '../logic/saved'
import type { Dataset } from '../logic/types'
import { AddToMeetingDialog } from './AddToMeetingDialog'
import { SaveDialog } from './SaveDialog'
import { StorySlide } from './StorySlide'
import { useSaved } from './useSaved'
import { VersionsDialog } from './VersionsDialog'

type Open = 'edit' | 'send' | 'meeting' | 'schedule' | 'history' | 'present' | 'remove' | null

/** What was opened from a saved link, with what can be done with it. */
export function SavedCard({ id, datasets, limits, removed, restored }: { id: string; datasets: Dataset[]; limits: DataScopeLimits; removed: () => void; restored: (address: string) => void }) {
  const { owner, user } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope-opened', id), queryFn: ({ signal }) => getDataScopeAnalysis(id, signal), retry: false })
  const { remove } = useSaved()
  const scheduleDialog = use(ScheduleAnalysisContext)
  const [open, setOpen] = useState<Open>(null)
  const saved = query.data?.data
  if (!saved) return null
  const story = saved.kind === 'STORY'
  const others = saved.visibility !== 'PERSONAL'
  const close = () => setOpen(null)
  return (
    <Card labelledBy="ds-saved">
      <h2 id="ds-saved">{story ? 'Story' : 'Saved'}: {saved.name}</h2>
      <p className="muted">{saved.mine ? `Yours. ${visibilityText(saved)}.` : `Saved by ${saved.ownerName}.`} You see it with your own access.</p>
      {saved.description && <p>{saved.description}</p>}
      {saved.intendedUse && <p><strong>Intended use:</strong> {saved.intendedUse}</p>}
      {saved.notes && <p><strong>Notes:</strong> {saved.notes}</p>}
      <div className="work-actions">
        {story && <Button icon={Presentation} onClick={() => setOpen('present')}>Present the story</Button>}
        {others && <Button icon={Send} variant="secondary" onClick={() => setOpen('send')}>Send to a colleague</Button>}
        <Button icon={CalendarPlus} variant="secondary" onClick={() => setOpen('meeting')}>Add to a meeting</Button>
        {scheduleDialog && user?.permissions.includes('REPORTS.EXPORT') && !scheduleBlocker(saved) && <Button icon={CalendarClock} variant="secondary" onClick={() => setOpen('schedule')}>Schedule</Button>}
        {saved.mine && <Button icon={SquarePen} variant="secondary" onClick={() => setOpen('edit')}>Details and sharing</Button>}
        {saved.mine && <Button icon={History} variant="secondary" onClick={() => setOpen('history')}>History</Button>}
        {saved.mine && <Button icon={Trash2} variant="secondary" onClick={() => setOpen(open === 'remove' ? null : 'remove')} aria-expanded={open === 'remove'}>Remove</Button>}
      </div>
      {open === 'remove' && (
        <div className="work-actions">
          <Button icon={Trash2} disabled={remove.isPending} onClick={() => remove.mutate(id, { onSuccess: removed })}>Yes, remove it</Button>
        </div>
      )}
      {remove.isError && <Banner kind="danger" title="It was not removed" />}
      {others && <ThreadToggle subjectType="ANALYSIS" subjectId={id} label="Discuss" />}
      {others && <ShareToSlack subjectType="ANALYSIS" subjectId={id} />}
      {open === 'edit' && <SaveDialog existing={saved} address="" suggested="" saved={() => {}} onClose={close} />}
      {open === 'history' && <VersionsDialog existing={saved} datasets={datasets} restored={restored} onClose={close} />}
      {open === 'send' && <ShareDialog route={savedRoute(id)} onClose={close} />}
      {open === 'meeting' && <AddToMeetingDialog saved={saved} onClose={close} />}
      {open === 'schedule' && scheduleDialog?.(saved, close)}
      {open === 'present' && (
        <PresentationMode onClose={close} slides={saved.steps.map((s, i) => ({ key: `${i}`, title: `${saved.name}, step ${i + 1}`, node: <StorySlide address={s.address} caption={s.caption} datasets={datasets} limits={limits} /> }))} />
      )}
    </Card>
  )
}
