import { describe, expect, it } from 'vitest'
import type { ReviewList, ReviewListRow } from '../../../shared/api/types'
import { bulkActions, pickable, queueCounts, shownRows } from './reviewModel'

const action = (actionCode: string, bulk: boolean) => ({ actionCode, label: actionCode, fields: [], bulk })
const row = (rowRef: string, name: string, queues: string[], actions = [action('renew', true)]): ReviewListRow => ({ rowRef, cells: { c0: name }, actions, queues })
const list = (rows: ReviewListRow[]): ReviewList => ({ key: 'l', title: 'L', columns: [], rows, emptyMessage: '', totalRows: rows.length })
const rows = [row('1', 'Harborstone', ['MINE', 'APPROVAL']), row('2', 'Riverbend', ['NOTHING_OPEN']), row('3', 'Maple Row', [], [action('renew', true), action('approve', false)])]

describe('the review workbench', () => {
  it('counts only the queues that hold something', () => {
    expect(queueCounts([list(rows)]).map((q) => [q.code, q.count])).toEqual([['MINE', 1], ['APPROVAL', 1], ['NOTHING_OPEN', 1]])
  })

  it('narrows by queue and by what was picked, and leaves a list alone that never names the pick', () => {
    expect(shownRows(list(rows), 'MINE', null).rows.map((r) => r.rowRef)).toEqual(['1'])
    expect(shownRows(list(rows), null, 'riverbend')).toMatchObject({ byLabel: true, rows: [{ rowRef: '2' }] })
    expect(shownRows(list(rows), null, 'Elsewhere')).toMatchObject({ byLabel: false })
    expect(shownRows(list(rows), null, 'Elsewhere').rows).toHaveLength(3)
    expect(pickable([list(rows)], ['Riverbend', 'July', 'Riverbend', 'Harborstone'])).toEqual(['Harborstone', 'Riverbend'])
  })

  it('offers across rows only what every selected row offers in bulk', () => {
    expect(bulkActions(rows, new Set(['1', '3'])).map((a) => a.actionCode)).toEqual(['renew'])
    expect(bulkActions(rows, new Set(['3'])).map((a) => a.actionCode)).toEqual(['renew'])
    expect(bulkActions(rows, new Set())).toEqual([])
  })
})
