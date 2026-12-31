import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router'
import { errorText, getJson, postJson } from '../../api/apiClient.ts'
import type { StaffCourse } from '../../api/types.ts'
import { statusClass } from '../../format.ts'

// The instructors' list: every course, drafts included, with Publish and Unpublish.
export default function StaffCoursesPage() {
  const [courses, setCourses] = useState<StaffCourse[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [message, setMessage] = useState<string | null>(null)

  const load = useCallback(async () => {
    try {
      setCourses(await getJson<StaffCourse[]>('/api/staff/courses'))
      setError(null)
    } catch (loadError) {
      setError(errorText("Couldn't load the courses.", loadError))
    }
  }, [])

  useEffect(() => {
    load()
  }, [load])

  async function changeStatus(course: StaffCourse, action: 'publish' | 'unpublish') {
    setMessage(null)
    try {
      await postJson(`/api/staff/courses/${course.id}/${action}`)
      setMessage(`${course.title} is ${action === 'publish' ? 'published' : 'a draft again'}.`)
      await load()
    } catch (changeError) {
      setError(errorText(`Couldn't ${action} ${course.title}.`, changeError))
    }
  }

  return (
    <>
      <h1>Courses</h1>
      <p className="muted">Edit a course, upload its videos and files, and publish it when it's ready.</p>

      <section className="panel">
        <h2>All courses</h2>
        {error !== null && <p role="alert">{error}</p>}
        {message !== null && <p role="status">{message}</p>}
        {courses === null && error === null && <p className="muted">Loading the courses...</p>}
        {courses !== null && (
          <table>
            <thead>
              <tr>
                <th>Course</th>
                <th>Status</th>
                <th>Lessons</th>
                <th>Seats</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {courses.map((course) => (
                <tr key={course.id}>
                  <td>
                    <Link to={`/staff/courses/${course.id}`}>{course.title}</Link>
                  </td>
                  <td>
                    <span className={statusClass(course.status)}>{course.status}</span>
                  </td>
                  <td>{course.lessonCount}</td>
                  <td>{course.seats}</td>
                  <td className="actions">
                    {course.status === 'Draft' ? (
                      <button type="button" className="primary" onClick={() => changeStatus(course, 'publish')}>
                        Publish
                      </button>
                    ) : (
                      <button type="button" onClick={() => changeStatus(course, 'unpublish')}>
                        Unpublish
                      </button>
                    )}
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
