import { useEffect, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router'
import { errorText, getJson, putJson } from '../../api/apiClient.ts'
import type { StaffCourse } from '../../api/types.ts'
import FilesPanel from '../../components/FilesPanel.tsx'
import { statusClass } from '../../format.ts'

// One course for its instructor: the details to edit, and its files, with Upload file.
export default function StaffCoursePage() {
  const { id } = useParams()
  const courseId = Number(id)
  const [course, setCourse] = useState<StaffCourse | null>(null)
  const [title, setTitle] = useState('')
  const [summary, setSummary] = useState('')
  const [seats, setSeats] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const [message, setMessage] = useState<string | null>(null)

  useEffect(() => {
    getJson<StaffCourse[]>('/api/staff/courses')
      .then((courses) => {
        const found = courses.find((item) => item.id === courseId) ?? null
        setCourse(found)
        setTitle(found?.title ?? '')
        setSummary(found?.summary ?? '')
        setSeats(found?.seats ?? 0)
      })
      .catch((loadError) => setError(errorText("Couldn't load the course.", loadError)))
  }, [courseId])

  async function save(event: FormEvent) {
    event.preventDefault()
    setMessage(null)
    try {
      await putJson(`/api/staff/courses/${courseId}`, { title, summary, seats })
      setMessage('Saved.')
    } catch (saveError) {
      setError(errorText("Couldn't save the course.", saveError))
    }
  }

  return (
    <>
      <p>
        <Link to="/staff">Back to the courses</Link>
      </p>
      <h1>{course?.title ?? 'Course'}</h1>
      {course !== null && <span className={statusClass(course.status)}>{course.status}</span>}
      {error !== null && <p role="alert">{error}</p>}

      <section className="columns">
        <form className="panel form" onSubmit={save}>
          <h2>Details</h2>
          <label>
            <span>Title</span>
            <input value={title} maxLength={100} onChange={(event) => setTitle(event.target.value)} />
          </label>
          <label>
            <span>Summary</span>
            <textarea value={summary} maxLength={400} rows={4} onChange={(event) => setSummary(event.target.value)} />
          </label>
          <label>
            <span>Seats</span>
            <input type="number" min={1} value={seats} onChange={(event) => setSeats(Number(event.target.value))} />
          </label>
          <button type="submit" className="primary">
            Save
          </button>
          {message !== null && <p role="status">{message}</p>}
        </form>

        <FilesPanel courseId={courseId} canUpload={true} />
      </section>
    </>
  )
}
