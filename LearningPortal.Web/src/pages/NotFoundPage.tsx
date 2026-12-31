import { Link } from 'react-router'

export default function NotFoundPage() {
  return (
    <>
      <h1>Page not found</h1>
      <p className="muted">This page doesn't exist.</p>
      <p>
        <Link to="/">Back to the catalog</Link>
      </p>
    </>
  )
}
