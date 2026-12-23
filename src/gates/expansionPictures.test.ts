import { describe, expect, it } from 'vitest'
import { checklistRing } from '../domain/pictures'
import { automationMap } from '../features/automations/logic/pictures'
import { missGauges } from '../features/predictions/logic/pictures'
import { processMap } from '../features/process/logic/pictures'
import { linkMap, momentRiver } from '../features/records/logic/pictures'
import { historyRiver, reviewTiles } from '../features/reviews/logic/pictures'
import { propertyBars, weekTrack } from '../features/season/logic/pictures'
import type { PredictionData, ProcessView, SeasonRunData } from '../shared/api/types'
import { compatibleKinds } from '../shared/widgets/logic/chartViews'
import { formInsights } from '../shared/widgets/logic/formInsights'
import { asBuilding, pictureFor } from '../shared/widgets/logic/pictureForms'

const floor = (n: number) => ({ id: `f${n}`, name: `Floor ${n}`, unit: 'COUNT', points: [{ x: `${n}01`, y: 0, label: 'Poor', group: 'North' }, { x: `${n}02`, y: 2, label: 'Good', group: 'North' }] })

describe('Industry-expansion pictures', () => {
  it('offers a stack plan as a building, floors in one block of rooms', () => {
    expect(compatibleKinds('STACK', [floor(1), floor(2)])).toEqual(['STACK', 'BUILDING'])
    const p = pictureFor('BUILDING', 't', asBuilding([floor(1)]))
    expect(p.marks.map((m) => [m.label, m.lane, m.group])).toEqual([['101, Poor, North', 'Floor 1', undefined], ['102, Good, North', 'Floor 1', undefined]])
  })
  it('walks the problems of a state form in words, and stays quiet on a form with no honest reading', () => {
    expect(formInsights('STACK', [floor(1), floor(2)]).map((i) => i.text)).toEqual(['Floor 1, 101: Poor.', 'Floor 2, 201: Poor.'])
    expect(formInsights('BUMP', [floor(1)])).toEqual([])
  })
  it('draws no history or moments from a single date', () => {
    expect(historyRiver({ title: 'r', history: [{ status: 'OPEN', label: 'Opened', byName: 'A', date: '2026-12-01' }] }).marks).toEqual([])
    expect(momentRiver({ timeline: [] }).marks).toEqual([])
    expect(linkMap({ title: 'r', kindLabel: 'Unit', links: [] }).marks).toEqual([])
  })
  it('tiles each review under its area', () => {
    expect(reviewTiles([{ title: 'Money', reviews: [{ reviewCode: 'tax', title: 'Tax', subtitle: 's' }] }]).marks[0]).toMatchObject({ group: 'Money', href: '/reviews/tax' })
  })
  it('leads each step to every team of the next', () => {
    const step = (name: string, team: string) => ({ step: name, team, completed: 1, waiting: 0, returns: 0 })
    const p = processMap({ title: 'T', steps: [step('A', 'X'), step('B', 'X'), step('B', 'Y')] } as ProcessView)
    expect(p.marks.map((m) => m.to)).toEqual([['step-1', 'step-2'], [], []])
  })
  it('gauges a miss only on the scale of its limit, and says when one is withheld', () => {
    const base = { code: 'c', title: 'P', unit: 'COUNT', tests: 4, typicalMiss: 3, limit: 0.1, relativeLimit: true }
    expect(missGauges([base as PredictionData]).marks).toEqual([])
    expect(missGauges([{ ...base, relativeMiss: 0.2, withheldReason: 'Too far off' } as PredictionData]).marks[0]).toMatchObject({ value: 0.2, target: 0.1, stateText: 'Withheld' })
  })
  it('puts decisions on their week and sets each property against its path', () => {
    const run = { weekNo: 2, totalWeeks: 3, decisions: [{ weekNo: 2, propertyName: 'P', leverCode: 'RENT', value: 3, byName: 'A' }], properties: [{ propertyId: 'p', propertyName: 'P', simulatedLeases: 5, seededLeases: 4, workDone: 1, workOpened: 2 }] } as unknown as SeasonRunData
    expect(weekTrack(run).marks.map((m) => [m.state, m.valueText])).toEqual([['done', undefined], ['current', 'Decided'], ['later', undefined]])
    expect(propertyBars(run, false).marks[0]).toMatchObject({ value: 5, target: 4 })
    expect(propertyBars(run, true).marks[0]).toMatchObject({ value: 1, target: 2 })
  })
  it('shares trigger and role nodes, and fills a checklist ring by answer', () => {
    const item = (id: string) => ({ id, title: id, triggerLabel: 'T', actionTitle: id, checklist: [], notifyRoleLabel: 'R', state: 'ON', createdByName: 'A', canSwitchOn: false, canSwitchOff: false })
    expect(automationMap([item('a'), item('b')]).marks.map((m) => m.id)).toEqual(['when-0', 'a', 'b', 'tell-0'])
    expect(checklistRing([{ code: 'a', label: 'A' }, { code: 'b', label: 'B' }], (c) => c === 'a').marks.map((m) => m.state)).toEqual(['done', 'later'])
  })
})
