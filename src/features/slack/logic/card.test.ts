import { describe, expect, it } from 'vitest'
import { cardView, linkPath, threads } from './card'

describe('cardView', () => {
  it('reads the header, fields, note and in-app link of a card', () => {
    const blocks = JSON.stringify([
      { type: 'header', text: { type: 'plain_text', text: 'Campus One | Mycroft has a finding.' } },
      { type: 'section', text: { type: 'mrkdwn', text: '*Property:* Harbor &amp; Co (E-001)\n*Severity:* HIGH' } },
      { type: 'context', elements: [{ type: 'mrkdwn', text: 'As of 2026-12-22 10:00 UTC.' }] },
      { type: 'actions', elements: [{ type: 'button', text: { type: 'plain_text', text: 'Open' }, url: 'https://app.example/findings/abc' }] },
    ])
    expect(cardView(blocks)).toEqual({
      header: 'Campus One | Mycroft has a finding.',
      lines: [{ label: 'Property', value: 'Harbor & Co (E-001)' }, { label: 'Severity', value: 'HIGH' }],
      notes: ['As of 2026-12-22 10:00 UTC.'],
      links: [{ label: 'Open', to: '/findings/abc' }],
      actions: [],
    })
  })

  it('tells a button that acts from a link', () => {
    const blocks = JSON.stringify([{ type: 'actions', elements: [
      { type: 'button', action_id: 'exception_assign_to_me', value: 'abc', text: { type: 'plain_text', text: 'Assign to me' } },
      { type: 'button', action_id: 'open_record', text: { type: 'plain_text', text: 'Open' }, url: '//evil.test/x' },
    ] }])
    expect(cardView(blocks).actions).toEqual([{ label: 'Assign to me', actionId: 'exception_assign_to_me' }])
    expect(cardView(blocks).links).toEqual([])
  })

  it('puts replies under their message, oldest first', () => {
    const all = [{ messageId: 'r2', replyTo: 'a' }, { messageId: 'b' }, { messageId: 'r1', replyTo: 'a' }, { messageId: 'a' }, { messageId: 'x', replyTo: 'gone' }]
    expect(threads(all).map((t) => [t.message.messageId, t.replies.map((r) => r.messageId)])).toEqual([['b', []], ['a', ['r1', 'r2']], ['x', []]])
  })

  it('draws nothing from what it cannot read and follows no outside link', () => {
    expect(cardView('not json').header).toBe('')
    expect(linkPath('//evil.test/x')).toBeNull()
    expect(linkPath('javascript:alert(1)')).toBeNull()
  })
})
