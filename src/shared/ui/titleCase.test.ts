import { describe, expect, it } from 'vitest'
import { titleCase } from './titleCase'

describe('header title case', () => {
  it('capitalises the words and keeps joining words small', () => {
    expect(titleCase('Finance workspace')).toBe('Finance Workspace')
    expect(titleCase('Glossary and assumptions')).toBe('Glossary and Assumptions')
    expect(titleCase('Page not found')).toBe('Page Not Found')
    expect(titleCase('Welcome to Campus Insights')).toBe('Welcome to Campus Insights')
  })
  it('capitalises a joining word that begins or ends the title', () => {
    expect(titleCase('The week ahead')).toBe('The Week Ahead')
    expect(titleCase('Sign in')).toBe('Sign In')
  })
  it('leaves a word with a capital of its own', () => {
    expect(titleCase('NOI by property')).toBe('NOI by Property')
    expect(titleCase('Finance: CFO, Controller and FP&A')).toBe('Finance: CFO, Controller and FP&A')
  })
})
