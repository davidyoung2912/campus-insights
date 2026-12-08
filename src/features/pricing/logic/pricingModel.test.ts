import { describe, expect, it } from 'vitest'
import type { PricingData } from '../../../shared/api/types'
import { positionChart, positionLabel, rateChart, sellOutText } from './pricingModel'

const data = {
  nextYearName: '2027-28',
  floorPlans: [
    { floorPlanName: 'One', premiumPercent: 8, nextYearSignedPercent: 20, nextRate: 1200, compAverage: 1100 },
    { floorPlanName: 'Two', nextYearSignedPercent: 30, nextRate: 1000 },
  ],
} as unknown as PricingData

describe('pricing model', () => {
  it('leaves a plan with a missing number off the charts instead of drawing zero', () => {
    expect(positionChart(data).series[0]!.points).toEqual([{ x: 0.08, y: 0.2, label: 'One' }])
    expect(rateChart(data).series[1]!.points).toHaveLength(1)
  })
  it('names each position, and anything unknown honestly', () => {
    expect(positionLabel('ABOVE_AND_SLOW').tone).toBe('bad')
    expect(positionLabel('??').text).toBe('Not enough data')
  })
  it('words a projection without inventing one', () => {
    expect(sellOutText({ soldOutDate: '2027-05-12' })).toContain('Sold out about')
    expect(sellOutText({ projectedFillPercent: 82 })).toBe('About 82.0% by move-in')
    expect(sellOutText({})).toBe('Too early to say')
  })
})
