import { describe, expect, it } from 'vitest'
import { byGroup, canReplay, channelLabel, codesOf, deliverySentence, flipTo, isOn, outcomesByKind, prettyJson, sourceLabel, switchState, toggleCode, totalFor } from './consoleModel'

const item = (code: string, value: string, group = 'WINSTON') => ({ code, value, group }) as never

describe('settings', () => {
  it('says where a value comes from', () => {
    expect(sourceLabel('DATABASE')).toBe('Changed here')
    expect(sourceLabel('DEFAULT')).toBe('Built-in default')
    expect(sourceLabel('X')).toBe('X')
  })
  it('reads a boolean in any case', () => {
    expect(isOn(' True ')).toBe(true)
    expect(isOn('false')).toBe(false)
  })
  it('words a pause differently from a master switch', () => {
    expect(switchState(item('mycroft.pause.planner', 'true'))).toEqual({ label: 'Paused', tone: 'bad' })
    expect(switchState(item('mycroft.pause.planner', 'false')).label).toBe('Running')
    expect(switchState(item('winston.enabled', 'false'))).toEqual({ label: 'Off', tone: 'bad' })
    expect(flipTo(item('winston.enabled', 'true'))).toEqual({ value: 'false', button: 'Switch off' })
    expect(flipTo(item('mycroft.pause.capture', 'false'))).toEqual({ value: 'true', button: 'Pause' })
    expect(flipTo(item('mycroft.pause.capture', 'true'))).toEqual({ value: 'false', button: 'Resume' })
  })
  it('adds and removes a code and keeps the text sorted', () => {
    expect(toggleCode('', 'B')).toBe('B')
    expect(toggleCode('B', 'A')).toBe('A,B')
    expect(toggleCode('A,B', 'A')).toBe('B')
    expect(codesOf(' A, ,B ')).toEqual(['A', 'B'])
  })
  it('groups by group', () => {
    expect(byGroup([item('a', '1', 'X'), item('b', '2', 'Y')] as never, 'Y').map((i) => i.code)).toEqual(['b'])
  })
})

describe('delivery', () => {
  const counts = [{ channelCode: 'BELL', statusCode: 'DELIVERED', total: 4 }, { channelCode: 'BELL', statusCode: 'FAILED', total: 1 }, { channelCode: 'BRIEFING', statusCode: 'PENDING', total: 2 }]
  it('totals one state', () => expect(totalFor(counts, 'DELIVERED')).toBe(4))
  it('answers first: failures, then waiting, then healthy', () => {
    expect(deliverySentence([], null, 0)).toEqual({ text: 'Nothing has been sent in this window.', tone: 'neutral' })
    expect(deliverySentence(counts, null, 0).text).toBe('1 delivery failed.')
    const waiting = counts.filter((c) => c.statusCode !== 'FAILED')
    const now = new Date('2026-12-14T12:00:00Z').getTime()
    expect(deliverySentence(waiting, '2026-12-14T11:55:00Z', now).text).toBe('2 deliveries are waiting, the oldest for 5 minutes.')
    expect(deliverySentence([counts[0]!], null, 0).tone).toBe('good')
  })
  it('names channels', () => expect(channelLabel('BELL')).toBe('Bell and Alerts'))
})

describe('replay and detail', () => {
  it('replays only what the planner has handled', () => {
    for (const s of ['PLANNED', 'SKIPPED', 'FAILED', 'POISON']) expect(canReplay(s)).toBe(true)
    for (const s of ['PENDING', 'CLAIMED', '']) expect(canReplay(s)).toBe(false)
  })
  it('pretty-prints JSON and leaves other text alone', () => {
    expect(prettyJson('{"a":1}')).toBe('{\n  "a": 1\n}')
    expect(prettyJson('not json')).toBe('not json')
  })
})

describe('outcomes', () => {
  it('groups by kind, most used first', () => {
    const rows = [
      { kindCode: 'B', title: 'B step', outcomeCode: 'CONFIRMED', total: 1 },
      { kindCode: 'A', title: 'A step', outcomeCode: 'CONFIRMED', total: 2 },
      { kindCode: 'A', title: 'A step', outcomeCode: 'DISMISSED', total: 3 },
      { kindCode: 'A', title: 'A step', outcomeCode: 'OFFERED', total: 1 },
    ]
    expect(outcomesByKind(rows)).toEqual([
      { kind: 'A', title: 'A step', confirmed: 2, dismissed: 3, other: 1 },
      { kind: 'B', title: 'B step', confirmed: 1, dismissed: 0, other: 0 },
    ])
  })
})
