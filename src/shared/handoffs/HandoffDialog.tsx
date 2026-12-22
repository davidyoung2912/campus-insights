import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { isApiError } from '../api/errors'
import type { DutyHandoffRequest, HandoffOptions } from '../api/types'
import { Banner } from '../ui/Banner'
import { Button } from '../ui/Button'
import { Dialog } from '../ui/Dialog'
import { Field, SelectField } from '../ui/Field'
import { Send } from '../ui/icons'
import { handoffProblem, handoffReady } from './handoff'

interface Props {
  queryKey: readonly unknown[]
  load: (signal: AbortSignal) => Promise<{ data: HandoffOptions }>
  send: (body: DutyHandoffRequest) => Promise<unknown>
  onSent: () => void
  onClose: () => void
}

/** Pass something to a team at one of my properties (RSP-08). The server picks the person from who answers for that team there. */
export function HandoffDialog({ queryKey, load, send, onSent, onClose }: Props) {
  const options = useQuery({ queryKey, queryFn: ({ signal }) => load(signal) })
  const [property, setProperty] = useState('')
  const [duty, setDuty] = useState('')
  const [text, setText] = useState('')
  const properties = options.data?.data.properties ?? []
  const propertyId = property || (properties.length === 1 ? properties[0]!.propertyId : '')
  const body = { propertyId, dutyCode: duty, text: text.trim() }
  const save = useMutation({ mutationFn: send, onSuccess: () => { onSent(); onClose() } })
  return (
    <Dialog title="Pass to a team" subtext="You will see where it has got to" icon={Send} onClose={onClose}>
      {options.isError && <Banner kind="warning" title="The teams could not load"><p>Close this and try again.</p></Banner>}
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (handoffReady(body)) save.mutate(body) }}>
        <SelectField label="Property" value={propertyId} emptyLabel="Choose a property" options={properties.map((p) => ({ value: p.propertyId, label: p.name }))} onChange={setProperty} />
        <SelectField label="Team" value={duty} emptyLabel="Choose a team" options={(options.data?.data.duties ?? []).map((d) => ({ value: d.dutyCode, label: d.label }))} onChange={setDuty} />
        <Field label="What needs doing" hint="At least 10 characters. No resident names." maxLength={300} value={text} onChange={(e) => setText(e.target.value)} />
        <Button icon={Send} type="submit" disabled={!handoffReady(body) || save.isPending}>Send</Button>
      </form>
      {save.isError && <Banner kind="danger" title="Not sent"><p>{handoffProblem(isApiError(save.error) ? save.error.code : 'server')}</p></Banner>}
    </Dialog>
  )
}
