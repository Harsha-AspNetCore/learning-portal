import { describe, expect, it } from 'vitest'
import { countText, formatSize, statusClass } from './format.ts'

describe('formatSize', () => {
  it('shows megabytes with one decimal place', () => {
    expect(formatSize(3 * 1024 * 1024)).toBe('3.0 MB')
  })

  it('shows kilobytes below one megabyte', () => {
    expect(formatSize(50 * 1024)).toBe('50 KB')
  })

  it('never shows zero kilobytes', () => {
    expect(formatSize(10)).toBe('1 KB')
  })
})

describe('statusClass', () => {
  it('turns a status into its class names', () => {
    expect(statusClass('Confirmed')).toBe('status status-confirmed')
  })
})

describe('countText', () => {
  it('uses the plural for every count but one', () => {
    expect([countText(1, 'lesson'), countText(8, 'lesson')]).toEqual(['1 lesson', '8 lessons'])
  })
})
