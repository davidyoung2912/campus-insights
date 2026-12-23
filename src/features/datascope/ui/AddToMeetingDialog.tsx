import { useState } from 'react'
import { Link } from 'react-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { listMeetingPacks, updateMeetingPack } from '../../../shared/api/endpoints'
import type { DataScopeSaved } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { SelectField } from '../../../shared/ui/Field'
import { CalendarPlus } from '../../../shared/ui/icons'
import { MAX_AGENDA_ITEMS, savedRoute } from '../logic/saved'

/** Puts a saved analysis on a meeting pack's agenda, as a link each reader opens with their own access. */
export function AddToMeetingDialog({ saved, onClose }: { saved: DataScopeSaved; onClose: () => void }) {
  const client = useQueryClient()
  const packs = useQuery({ queryKey: ['datascope', 'meeting-packs'], queryFn: ({ signal }) => listMeetingPacks(signal), staleTime: 0, gcTime: 0, retry: false })
  const open = (packs.data?.data.items ?? []).filter((p) => p.isActive && p.items.length < MAX_AGENDA_ITEMS)
  const [packId, setPackId] = useState('')
  const add = useMutation({
    mutationFn: () => {
      const p = open.find((x) => x.packId === packId)!
      return updateMeetingPack(p.packId, {
        title: p.title, cadenceCode: p.cadenceCode, nextMeetingDate: p.nextMeetingDate, isActive: p.isActive,
        items: [...p.items.map((i) => ({ title: i.title, viewRoute: i.viewRoute ?? undefined, reportId: i.reportId ?? undefined })), { title: saved.name.slice(0, 160), viewRoute: savedRoute(saved.analysisId) }],
      })
    },
    onSuccess: () => client.invalidateQueries(),
  })
  return (
    <Dialog title="Add to a meeting pack" subtext="The agenda holds a link, not the figures." icon={CalendarPlus} onClose={onClose}>
      {saved.visibility === 'PERSONAL' && <p className="muted">Only you can open this one. Change who can open it so that others at the meeting can.</p>}
      {add.isSuccess ? <Banner kind="success" title="Added to the agenda" /> : (
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (packId) add.mutate() }}>
          {packs.isSuccess && open.length === 0 && <p>You have no meeting pack with room. <Link to="/me/meetings">Meeting packs</Link></p>}
          <SelectField label="Meeting pack" value={packId} emptyLabel="Choose a pack" options={open.map((p) => ({ value: p.packId, label: p.title }))} onChange={setPackId} />
          {(packs.isError || add.isError) && <Banner kind="danger" title="It was not added"><p>{saveProblem(packs.error ?? add.error)}</p></Banner>}
          <div className="work-actions"><Button icon={CalendarPlus} type="submit" disabled={!packId || add.isPending}>Add to the agenda</Button></div>
        </form>
      )}
    </Dialog>
  )
}
