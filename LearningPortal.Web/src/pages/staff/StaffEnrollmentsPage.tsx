import { useCallback, useEffect, useState } from 'react'
import { errorText, getJson, postJson } from '../../api/apiClient.ts'
import type { PendingEnrollment } from '../../api/types.ts'
import { formatDate } from '../../format.ts'

// The admins' list: every enrollment still at Pending, with Resend for a stuck one.
export default function StaffEnrollmentsPage() {
  const [pending, setPending] = useState<PendingEnrollment[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [message, setMessage] = useState<string | null>(null)

  const load = useCallback(async () => {
    try {
      setPending(await getJson<PendingEnrollment[]>('/api/staff/enrollments'))
      setError(null)
    } catch (loadError) {
      setError(errorText("Couldn't load the enrollments.", loadError))
    }
  }, [])

  useEffect(() => {
    load()
  }, [load])

  async function resend(enrollment: PendingEnrollment) {
    setMessage(null)
    try {
      await postJson(`/api/staff/enrollments/${enrollment.id}/resend`)
      setMessage(`Enrollment ${enrollment.id} was sent again.`)
    } catch (resendError) {
      setError(errorText(`Couldn't resend enrollment ${enrollment.id}.`, resendError))
    }
  }

  return (
    <>
      <h1>Enrollments</h1>
      <p className="muted">An enrollment that stays Pending for more than a few minutes is stuck. Resend it once.</p>

      <section className="panel">
        <div className="panel-head">
          <h2>Pending enrollments</h2>
          <button type="button" onClick={load}>
            Refresh
          </button>
        </div>
        {error !== null && <p role="alert">{error}</p>}
        {message !== null && <p role="status">{message}</p>}
        {pending !== null && pending.length === 0 && <p className="muted">Nothing is stuck.</p>}
        {pending !== null && pending.length > 0 && (
          <table>
            <thead>
              <tr>
                <th>Enrollment number</th>
                <th>Student</th>
                <th>Course</th>
                <th>Enrolled</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {pending.map((enrollment) => (
                <tr key={enrollment.id}>
                  <td>{enrollment.id}</td>
                  <td>{enrollment.studentName}</td>
                  <td>{enrollment.courseTitle}</td>
                  <td>{formatDate(enrollment.createdAt)}</td>
                  <td className="actions">
                    <button type="button" onClick={() => resend(enrollment)}>
                      Resend
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
    </>
  )
}
