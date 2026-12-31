import { Link, NavLink, Route, Routes, useLocation } from 'react-router'
import Header from './components/Header.tsx'
import CatalogPage from './pages/CatalogPage.tsx'
import CoursePage from './pages/CoursePage.tsx'
import MyEnrollmentsPage from './pages/MyEnrollmentsPage.tsx'
import NotFoundPage from './pages/NotFoundPage.tsx'
import StaffCoursePage from './pages/staff/StaffCoursePage.tsx'
import StaffCoursesPage from './pages/staff/StaffCoursesPage.tsx'
import StaffEnrollmentsPage from './pages/staff/StaffEnrollmentsPage.tsx'

// Two areas in one app: the students' pages, and the staff area under /staff.
export default function App() {
  const { pathname } = useLocation()
  const inStaffArea = pathname.startsWith('/staff')

  return (
    <div className="shell">
      <aside>
        <Link to={inStaffArea ? '/staff' : '/'} className="brand">
          <b>LP</b>
          <span>Learning Portal</span>
        </Link>
        {inStaffArea ? (
          <>
            <p className="eyebrow">STAFF</p>
            <nav aria-label="Staff menu">
              <NavLink to="/staff" end>
                Courses
              </NavLink>
              <NavLink to="/staff/enrollments">Enrollments</NavLink>
            </nav>
            <p className="aside-note">Instructors edit, publish and upload. Admins resend stuck enrollments.</p>
          </>
        ) : (
          <>
            <p className="eyebrow">LEARN</p>
            <nav aria-label="Main menu">
              <NavLink to="/" end>
                Catalog
              </NavLink>
              <NavLink to="/enrollments">My enrollments</NavLink>
            </nav>
            <p className="aside-note">Short programming courses, taught by Dr. Laura Thompson.</p>
          </>
        )}
      </aside>
      <main>
        <Header />
        <Routes>
          <Route path="/" element={<CatalogPage />} />
          <Route path="/courses/:id" element={<CoursePage />} />
          <Route path="/enrollments" element={<MyEnrollmentsPage />} />
          <Route path="/staff" element={<StaffCoursesPage />} />
          <Route path="/staff/courses/:id" element={<StaffCoursePage />} />
          <Route path="/staff/enrollments" element={<StaffEnrollmentsPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Routes>
      </main>
    </div>
  )
}
