import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError, errorText, getJson, postJson } from '../api/apiClient.ts'
import type { CourseDetails, Enrollment } from '../api/types.ts'
import FilesPanel from '../components/FilesPanel.tsx'
import { countText } from '../format.ts'
import { readTestUser } from '../testUser.ts'

// One course: its lessons, the Enroll button and its files.
export default function CoursePage() {
  const { id } = useParams()
  const [course, setCourse] = useState<CourseDetails | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [enrollment, setEnrollment] = useState<Enrollment | null>(null)
  const [enrollError, setEnrollError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  // One Idempotency-Key for the enrollment that the student intends to make; a new one only after an enrollment succeeds.
  const [idempotencyKey, setIdempotencyKey] = useState(() => crypto.randomUUID())

  useEffect(() => {
    getJson<CourseDetails>(`/api/courses/${id}`)
      .then(setCourse)
      .catch((error) => setLoadError(errorText("Couldn't load the course.", error)))
  }, [id])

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
              </tr>
            </thead>
            <tbody>
              {course.lessons.map((lesson) => (
                <tr key={lesson.id}>
                  <td>{lesson.number}</td>
                  <td>{lesson.title}</td>
                  <td>{lesson.minutes}</td>
                </tr>
              ))}
            </tbody>
          </table>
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
        </div>
      </section>
    </>
  )
}
