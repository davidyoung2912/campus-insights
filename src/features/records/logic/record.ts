
import type { RecordData } from '../../../shared/api/types'
import type { PageSubject } from '../../../shared/tools/pageSubject'

export const RECORD_KINDS = ['property', 'building', 'unit', 'lease', 'vendor', 'equipment', 'project', 'campus', 'deal'] as const
export type RecordKind = (typeof RECORD_KINDS)[number]

export const isRecordKind = (value: string | undefined): value is RecordKind => (RECORD_KINDS as readonly string[]).includes(value ?? '')

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
export const isRecordId = (value: string | undefined): value is string => !!value && GUID.test(value)

export { recordColumns, recordRows, recordText } from '../../../shared/widgets/logic/recordTable'

/**
 * The record as the tool drawer's subject, where a tool can start on it: equipment (repair or replace), a vendor (review sheet) and a deal (price at a cap rate). A vendor and a deal
 * are picked by their business code, which leads the record's subtitle. Other kinds keep the subject the address names.
 */
export function recordSubject(data: Pick<RecordData, 'kind' | 'recordId' | 'title' | 'subtitle' | 'propertyId'>): PageSubject | null {
  const code = data.subtitle?.split(',')[0]
  const id = data.kind === 'equipment' ? data.recordId : data.kind === 'vendor' || data.kind === 'deal' ? code : undefined
  if (!id) return null
  return {
    type: data.kind as 'equipment' | 'vendor' | 'deal', id, label: data.title,
    choices: { record: data.recordId, kind: data.kind, ...(data.kind === 'equipment' && data.propertyId ? { property: data.propertyId } : {}) },
  }
}
