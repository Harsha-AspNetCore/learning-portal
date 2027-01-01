import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { errorText, getJson, putJson } from '../api/apiClient.ts'
import type { Review } from '../api/types.ts'
import { formatDate } from '../format.ts'

interface ReviewsPanelProps {
  courseId: number
  signedIn: boolean
  onRated: () => void
}

// A course's latest reviews, and, for a signed-in student, a star rating with an optional comment.
export default function ReviewsPanel({ courseId, signedIn, onRated }: ReviewsPanelProps) {
  const [reviews, setReviews] = useState<Review[] | null>(null)
  const [listError, setListError] = useState<string | null>(null)
  const [rating, setRating] = useState(0)
  const [comment, setComment] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [message, setMessage] = useState<string | null>(null)

  const load = useCallback(async () => {
    try {
      setReviews(await getJson<Review[]>(`/api/courses/${courseId}/reviews`))
      setListError(null)
    } catch (loadError) {
      setListError(errorText("Couldn't load the reviews.", loadError))
    }
  }, [courseId])

  useEffect(() => {
    load()
  }, [load])

  async function submit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    setMessage(null)
    try {
      await putJson(`/api/my/courses/${courseId}/review`, { rating, comment: comment.trim() || null })
      setMessage('Thank you. Your rating is saved.')
      onRated()
      await load()
    } catch (saveError) {
      setError(errorText("Couldn't save your rating.", saveError))
    }
  }

  return (
    <div className="panel reviews-panel">
      <h2>Reviews</h2>
      {signedIn && (
        <form className="form" onSubmit={submit}>
          <div className="stars" role="radiogroup" aria-label="Your rating">
            {[1, 2, 3, 4, 5].map((star) => (
              <button
                key={star}
                type="button"
                role="radio"
                aria-checked={star === rating}
                aria-label={`${star} stars`}
                className={star <= rating ? 'star chosen' : 'star'}
                onClick={() => setRating(star)}
              >
                ★
              </button>
            ))}
          </div>
          <label>
            <span>Comment, optional</span>
            <textarea rows={3} maxLength={500} value={comment} onChange={(event) => setComment(event.target.value)} />
          </label>
          <button type="submit" className="primary" disabled={rating === 0}>
            Submit rating
          </button>
          {error !== null && <p role="alert">{error}</p>}
          {message !== null && <p role="status">{message}</p>}
        </form>
      )}
      {listError !== null && <p role="alert">{listError}</p>}
      {reviews !== null && reviews.length === 0 && <p className="muted">No reviews yet.</p>}
      {reviews !== null && reviews.length > 0 && (
        <ul className="review-list">
          {reviews.map((review) => (
            <li key={review.id}>
              <span className="stars-text" aria-label={`${review.rating} stars`}>
                {'★'.repeat(review.rating)}
                {'☆'.repeat(5 - review.rating)}
              </span>
              {review.comment && <p>{review.comment}</p>}
              <small className="muted">{formatDate(review.createdAt)}</small>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
