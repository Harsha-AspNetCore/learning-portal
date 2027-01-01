export function formatDate(value: string): string {
  return new Date(value).toLocaleString('en-US', {
    month: 'short',
    day: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
  })
}

export function statusClass(status: string): string {
  return `status status-${status.toLowerCase()}`
}

export function formatSize(bytes: number): string {
  if (bytes >= 1024 * 1024) {
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
  }
  return `${Math.max(1, Math.round(bytes / 1024))} KB`
}

// "1 lesson", "8 lessons".
export function countText(count: number, noun: string): string {
  return `${count} ${noun}${count === 1 ? '' : 's'}`
}

// "4.0, from 2 reviews", or "No reviews yet".
export function ratingText(averageRating: number | null, reviewCount: number): string {
  if (averageRating === null || reviewCount === 0) {
    return 'No reviews yet'
  }
  return `${averageRating.toFixed(1)}, from ${countText(reviewCount, 'review')}`
}
