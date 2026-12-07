import { describe, expect, it } from 'vitest'
import { noticeKind, runbookLabel, sortNotices } from './notices'

describe('service notices', () => {
  it('maps severity to a banner kind', () => {
    expect(noticeKind('INCIDENT')).toBe('danger')
    expect(noticeKind('WARNING')).toBe('warning')
    expect(noticeKind('INFO')).toBe('info')
    expect(noticeKind('SOMETHING')).toBe('info')
  })
  it('puts the most serious first and keeps the given order within a severity', () => {
    const sorted = sortNotices([{ severityCode: 'INFO', title: 'a' }, { severityCode: 'INCIDENT', title: 'b' }, { severityCode: 'INFO', title: 'c' }, { severityCode: 'WARNING', title: 'd' }])
    expect(sorted.map((n) => n.title)).toEqual(['b', 'd', 'a', 'c'])
  })
  it('words a runbook code', () => {
    expect(runbookLabel('data-feed-failure')).toBe('Data feed failure')
  })
})
