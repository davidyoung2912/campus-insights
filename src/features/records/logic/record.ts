
export const RECORD_KINDS = ['property', 'building', 'unit', 'lease', 'vendor', 'equipment', 'project', 'campus', 'deal'] as const
export type RecordKind = (typeof RECORD_KINDS)[number]

export const isRecordKind = (value: string | undefined): value is RecordKind => (RECORD_KINDS as readonly string[]).includes(value ?? '')

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
export const isRecordId = (value: string | undefined): value is string => !!value && GUID.test(value)

export { recordColumns, recordRows, recordText } from '../../../shared/widgets/logic/recordTable'
