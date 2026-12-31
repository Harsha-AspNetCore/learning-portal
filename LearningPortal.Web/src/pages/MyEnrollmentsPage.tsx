import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router'
import { errorText, getJson } from '../api/apiClient.ts'
import type { MyEnrollment } from '../api/types.ts'
import { formatDate, statusClass } from '../format.ts'

// The signed-in student's enrollments. While one is still Pending, the page checks again every three seconds.
export default function MyEnrollmentsPage() {
  const [enrollments, setEnrollments] = useState<MyEnrollment[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  const load = useCallback(async () => {
    try {
      setEnrollments(await getJson<MyEnrollment[]>('/api/my/enrollments'))
      setError(null)
    } catch (loadError) {
      setError(errorText("Couldn't load your enrollments.", loadError))
    }
  }, [])

  useEffect(() => {
    load()
  }, [load])

  const anyPending = enrollments?.some((enrollment) => enrollment.status === 'Pending') ?? false
  useEffect(() => {
    if (!anyPending) {
      return
    }
    const timer = setInterval(load, 3000)
    return () => clearInterval(timer)
  }, [anyPending, load])

  return (
    <>
      <h1>My enrollments</h1>
      <p className="muted">A new enrollment is Pending until the portal confirms your seat, usually within seconds.</p>

      <section className="panel">
        <div className="panel-head">
          <h2>Enrollments</h2>
          <button type="button" onClick={load}>
            Refresh
          </button>
        </div>

        {error !== null && <p role="alert">{error}</p>}
        {enrollments !== null && enrollments.length === 0 && (
          <p className="muted">
            No enrollments yet. <Link to="/">Browse the catalog</Link>
          </p>
        )}

        {enrollments !== null && enrollments.length > 0 && (
          <table>
            <thead>
              <tr>
                <th>Course</th>
                <th>Status</th>
                <th>Enrollment number</th>
                <th>Enrolled</th>
              </tr>
            </thead>
            <tbody>
              {enrollments.map((enrollment) => (
                <tr key={enrollment.id}>
                  <td>
                    <Link to={`/courses/${enrollment.courseId}`}>{enrollment.courseTitle}</Link>
                  </td>
                  <td>
                    <span className={statusClass(enrollment.status)}>{enrollment.status}</span>
                  </td>
                  <td>{enrollment.id}</td>
                  <td>{formatDate(enrollment.createdAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
    </>
  )
}
