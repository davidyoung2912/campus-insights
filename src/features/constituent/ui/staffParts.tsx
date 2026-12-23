import type { ReactNode } from 'react'
import { isApiError } from '../../../shared/api/errors'
import { Card } from '../../../shared/ui/Card'

/** Small pieces shared by the Campus Living staff pages (front desk and community assistant). */

export function Failed({ error }: { error: unknown }) {
  if (!error) return null
  const first = isApiError(error) ? Object.values(error.fieldErrors ?? {})[0]?.[0] : undefined
  return <p role="alert" className="field__error">{first ?? (isApiError(error) ? error.message : 'That did not work. Nothing was changed.')}</p>
}

export function Section({ title, children }: { title: string; children: ReactNode }) {
  return <Card><h2>{title}</h2>{children}</Card>
}

export function List<T>({ items, empty, row }: { items: readonly T[]; empty: string; row: (item: T) => { key: string; id?: string; node: ReactNode } }) {
  if (items.length === 0) return <p>{empty}</p>
  return <ul className="family-tasks">{items.map((i) => { const r = row(i); return <li key={r.key} id={r.id}>{r.node}</li> })}</ul>
}

export const Line = ({ title, detail }: { title: string; detail: string }) => <p><strong>{title}</strong><br />{detail}</p>
