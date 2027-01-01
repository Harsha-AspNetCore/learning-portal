import { useMsal } from '@azure/msal-react'
import { useCallback, useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError, errorText, getJson, postJson } from '../api/apiClient.ts'
import type { CourseDetails, Enrollment, Progress } from '../api/types.ts'
import FilesPanel from '../components/FilesPanel.tsx'
import ReviewsPanel from '../components/ReviewsPanel.tsx'
import { countText, ratingText } from '../format.ts'
import { readTestUser } from '../testUser.ts'

// One course: its lessons, the Enroll button and its files.
// A student with a confirmed enrollment marks each lesson as complete.
export default function CoursePage() {
  const { id } = useParams()
  const { accounts } = useMsal()
  const signedIn = accounts.length > 0
  const [course, setCourse] = useState<CourseDetails | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [enrollment, setEnrollment] = useState<Enrollment | null>(null)
  const [enrollError, setEnrollError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  // One Idempotency-Key for the enrollment that the student intends to make; a new one only after an enrollment succeeds.
  const [idempotencyKey, setIdempotencyKey] = useState(() => crypto.randomUUID())
  const [progress, setProgress] = useState<Progress | null>(null)
  const [progressError, setProgressError] = useState<string | null>(null)
  // After a rating, the page loads the course again every two seconds, ten times, for the new average.
  const [refreshesLeft, setRefreshesLeft] = useState(0)

  useEffect(() => {
    getJson<CourseDetails>(`/api/courses/${id}`)
      .then(setCourse)
      .catch((error) => setLoadError(errorText("Couldn't load the course.", error)))
  }, [id])

  useEffect(() => {
    if (refreshesLeft === 0) {
      return
    }
    const timer = setTimeout(() => {
      getJson<CourseDetails>(`/api/courses/${id}`)
        .then(setCourse)
        .catch(() => undefined)
        .finally(() => setRefreshesLeft((left) => left - 1))
    }, 2000)
    return () => clearTimeout(timer)
  }, [id, refreshesLeft])

  const loadProgress = useCallback(async () => {
    if (!signedIn) {
      return
    }
    try {
      setProgress(await getJson<Progress>(`/api/my/courses/${id}/progress`))
    } catch (error) {
      setProgressError(errorText("Couldn't load your progress.", error))
    }
  }, [id, signedIn])

  useEffect(() => {
    loadProgress()
  }, [loadProgress])

  // After an enrollment, the page checks every three seconds until the seat is confirmed.
  const waitingForSeat = enrollment !== null && progress !== null && !progress.enrolled
  useEffect(() => {
    if (!waitingForSeat) {
      return
    }
    const timer = setInterval(loadProgress, 3000)
    return () => clearInterval(timer)
  }, [waitingForSeat, loadProgress])

  async function completeLesson(lessonId: number) {
    setProgressError(null)
    try {
      setProgress(await postJson<Progress>(`/api/my/courses/${id}/lessons/${lessonId}/complete`))
    } catch (error) {
      setProgressError(errorText("Couldn't mark the lesson as complete.", error))
    }
  }

  async function enroll() {
    setBusy(true)
    setEnrollment(null)
    setEnrollError(null)
    try {
      const created = await postJson<Enrollment>(
        '/api/enrollments',
        { studentId: readTestUser().studentId, courseId: Number(id) },
        { 'Idempotency-Key': idempotencyKey },
      )
      setEnrollment(created)
      setIdempotencyKey(crypto.randomUUID())
    } catch (error) {
      // The API's own message when it sent one, otherwise the status code.
      const detail = error instanceof ApiError ? error.detail : null
      setEnrollError(detail ?? errorText("Couldn't enroll.", error))
    } finally {
      setBusy(false)
    }
  }

  if (loadError !== null) {
    return (
      <>
        <h1>Course</h1>
        <p role="alert">{loadError}</p>
        <p>
          <Link to="/">Back to the catalog</Link>
        </p>
      </>
    )
  }

  if (course === null) {
    return <p className="muted">Loading the course...</p>
  }

  const totalMinutes = course.lessons.reduce((sum, lesson) => sum + lesson.minutes, 0)

  return (
    <>
      <h1>{course.title}</h1>
      <p className="muted">{course.summary}</p>

      <section className="columns">
        <div className="panel">
          <h2>Lessons</h2>
          <table>
            <thead>
              <tr>
                <th>#</th>
                <th>Lesson</th>
                <th>Minutes</th>
                {progress?.enrolled && <th></th>}
              </tr>
            </thead>
            <tbody>
              {course.lessons.map((lesson) => (
                <tr key={lesson.id}>
                  <td>{lesson.number}</td>
                  <td>{lesson.title}</td>
                  <td>{lesson.minutes}</td>
                  {progress?.enrolled && (
                    <td className="actions">
                      {progress.completedLessonIds.includes(lesson.id) ? (
                        <span className="status status-confirmed">Complete</span>
                      ) : (
                        <button type="button" onClick={() => completeLesson(lesson.id)}>
                          Mark complete
                        </button>
                      )}
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
          {progressError !== null && <p role="alert">{progressError}</p>}
          {progress?.completedAt && <p role="status">Course completed. Your certificate is on its way to your inbox.</p>}
        </div>

        <div className="side-stack">
          <div className="panel enroll-panel">
            <h2>Enroll</h2>
            <dl>
              <div>
                <dt>Instructor</dt>
                <dd>{course.instructorName ?? 'To be announced'}</dd>
              </div>
              <div>
                <dt>Lessons</dt>
                <dd>
                  {countText(course.lessons.length, 'lesson')}, {totalMinutes} minutes
                </dd>
              </div>
              <div>
                <dt>Free seats</dt>
                <dd>
                  {course.freeSeats} of {course.seats}
                </dd>
              </div>
              <div>
                <dt>Price</dt>
                <dd>Free this term</dd>
              </div>
              <div>
                <dt>Rating</dt>
                <dd>{ratingText(course.averageRating, course.reviewCount)}</dd>
              </div>
            </dl>
            <button type="button" className="primary" onClick={enroll}>
              {busy ? 'Enrolling...' : 'Enroll'}
            </button>
            {enrollError !== null && <p role="alert">{enrollError}</p>}
            {enrollment !== null && (
              <p role="status">
                Enrollment number {enrollment.id} is {enrollment.status}. <Link to="/enrollments">See My enrollments</Link>
              </p>
            )}
          </div>

          <FilesPanel courseId={course.id} canUpload={false} />

          <ReviewsPanel courseId={course.id} signedIn={signedIn} onRated={() => setRefreshesLeft(10)} />
        </div>
      </section>
    </>
  )
}
