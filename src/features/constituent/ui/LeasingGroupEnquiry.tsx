import { useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { createGroupEnquiry } from '../../../shared/api/askEndpoints'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Send } from '../../../shared/ui/icons'
import { useLeasingProperties } from '../hooks/useLeasingPublic'

/** A summer, intern or group enquiry for several beds. It goes to the leasing team; nothing is held or priced until they answer. */
export function LeasingGroupEnquiryCard() {
  const properties = useLeasingProperties()
  const [propertyId, setPropertyId] = useState('')
  const [organisation, setOrganisation] = useState('')
  const [beds, setBeds] = useState('')
  const [arrivalDate, setArrivalDate] = useState('')
  const send = useMutation({ mutationFn: () => createGroupEnquiry({ propertyId, organisation: organisation.trim(), beds: Number(beds), arrivalDate }) })
  const list = properties.data?.data.properties ?? []
  return (
    <Card labelledBy="lsg-group-h">
      <h2 id="lsg-group-h">Group or summer stay</h2>
      {send.isSuccess ? <p role="status">Sent. The leasing team will be in touch.</p> : (
        <div className="form-flow">
          <SelectField label="Property" value={propertyId} emptyLabel="Pick one" options={list.map((p) => ({ value: p.id, label: p.name }))} onChange={setPropertyId} />
          <Field label="Who is asking (organisation)" maxLength={100} value={organisation} onChange={(e) => setOrganisation(e.target.value)} />
          <Field label="Beds" type="number" min={1} max={500} value={beds} onChange={(e) => setBeds(e.target.value)} />
          <Field label="Arrives" type="date" value={arrivalDate} onChange={(e) => setArrivalDate(e.target.value)} />
          <Button icon={Send} disabled={!propertyId || !organisation.trim() || !beds || !arrivalDate || send.isPending} onClick={() => send.mutate()}>Send enquiry</Button>
          {send.isError && <p role="alert" className="field__error">That did not work and nothing was sent. Check the beds and the date.</p>}
        </div>
      )}
    </Card>
  )
}
