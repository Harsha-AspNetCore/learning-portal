import { useMsal } from '@azure/msal-react'
import { useLocation } from 'react-router'

// The bar at the top of every page, with the signed-in user, or the Sign in button.
export default function Header() {
  const { instance, accounts } = useMsal()
  const account = accounts[0]
  const { pathname } = useLocation()

  return (
    <header className="topbar">
      <span className="eyebrow">{pathname.startsWith('/staff') ? 'SCHOOL STAFF' : 'ONLINE SCHOOL'}</span>
      <div className="topbar-actions">
        {account ? (
          <>
            <span className="welcome">Welcome, {account.name}</span>
            <button type="button" onClick={() => instance.logoutRedirect()}>
              Sign out
            </button>
          </>
        ) : (
          <button type="button" className="primary" onClick={() => instance.loginRedirect()}>
            Sign in
          </button>
        )}
      </div>
    </header>
  )
}
