import { describe, expect, it } from 'vitest'
import { canEdit, canExport, canSubmit, exportBlocker, failureWord, hasActiveJob, jobFileName, statusWord } from './reportsModel'
import type { ExportJob, ReportDefinition } from '../../../shared/api/types'

const r = (audienceCode: string, approvalStatusCode: string) => ({ reportId: 'x', reportName: 'n', moduleCode: 'FINANCE', definition: {}, audienceCode, approvalStatusCode }) as ReportDefinition
const j = (status: string, exportType = 'CSV') => ({ jobId: 'j', exportType, status }) as ExportJob

describe('reportsModel', () => {
  it('lets internal reports export and outside ones only when approved', () => {
    expect(canExport(r('INTERNAL', 'DRAFT'))).toBe(true)
    expect(canExport(r('INVESTOR', 'DRAFT'))).toBe(false)
    expect(canExport(r('INVESTOR', 'APPROVED'))).toBe(true)
  })
  it('lets only draft or rejected outside reports be submitted', () => {
    expect(canEdit(r('PARTNER', 'DRAFT'))).toBe(true)
    expect(canEdit(r('PARTNER', 'PENDING_APPROVAL'))).toBe(false)
    expect(canEdit(r('INVESTOR', 'APPROVED'))).toBe(false)
    expect(canEdit(r('INTERNAL', 'APPROVED'))).toBe(true)
    expect(canSubmit(r('PARTNER', 'DRAFT'))).toBe(true)
    expect(canSubmit(r('PARTNER', 'REJECTED'))).toBe(true)
    expect(canSubmit(r('PARTNER', 'PENDING_APPROVAL'))).toBe(false)
    expect(canSubmit(r('INTERNAL', 'DRAFT'))).toBe(false)
  })
  it('says why an export is blocked', () => {
    expect(exportBlocker(r('INTERNAL', 'DRAFT'))).toBeNull()
    expect(exportBlocker(r('INVESTOR', 'PENDING_APPROVAL'))).toMatch(/waiting/i)
    expect(exportBlocker(r('INVESTOR', 'DRAFT'))).toMatch(/submit/i)
  })
  it('keeps refreshing while a job is active', () => {
    expect(hasActiveJob([j('SUCCEEDED'), j('RUNNING')])).toBe(true)
    expect(hasActiveJob([j('SUCCEEDED'), j('FAILED')])).toBe(false)
  })
  it('names files and states in words', () => {
    expect(jobFileName(j('SUCCEEDED', 'XLSX'))).toBe('campus-insights-export.xlsx')
    expect(statusWord('PENDING_APPROVAL')).toBe('Waiting for approval')
    expect(failureWord('NOT_FOUND')).toMatch(/scope/)
    expect(failureWord(undefined)).toBe('')
  })
})
