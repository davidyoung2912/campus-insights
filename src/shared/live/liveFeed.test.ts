import { describe, expect, it } from 'vitest'
import { liveHubUrl } from './liveFeed'

describe('live hub address', () => {
  it('sits beside the REST routes', () => {
    expect(liveHubUrl('/api/v1')).toBe('/hubs/live')
    expect(liveHubUrl('https://api.example.test/api/v1/')).toBe('https://api.example.test/hubs/live')
  })
})
