import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { errorText, getJson } from '../api/apiClient.ts'
import type { CourseSummary } from '../api/types.ts'
import { countText, ratingText } from '../format.ts'

// The public catalog: every published course. Anyone can open it, without signing in.
export default function CatalogPage() {
  const [courses, setCourses] = useState<CourseSummary[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    getJson<CourseSummary[]>('/api/courses')
      .then(setCourses)
      .catch((loadError) => setError(errorText("Couldn't load the catalog.", loadError)))
  }, [])

  return (
    <>
      <h1>Course catalog</h1>
      <p className="muted">Choose a course, read its lessons, and enroll. Every course is free this term.</p>

      {error !== null && <p role="alert">{error}</p>}
      {courses === null && error === null && <p className="muted">Loading the catalog...</p>}

      {courses !== null && (
        <section className="course-grid" aria-label="Courses">
          {courses.map((course) => (
            <article key={course.id} className="course-card">
              <div className="card-tags">
                <span className="badge">{countText(course.lessonCount, 'lesson')}</span>
                <span className="badge rating">{ratingText(course.averageRating, course.reviewCount)}</span>
              </div>
              <h2>{course.title}</h2>
              <p className="muted">{course.summary}</p>
              <p className="instructor">{course.instructorName ?? 'Instructor to be announced'}</p>
              <Link to={`/courses/${course.id}`} className="button primary">
                View course
              </Link>
            </article>
          ))}
        </section>
      )}
    </>
  )
}
