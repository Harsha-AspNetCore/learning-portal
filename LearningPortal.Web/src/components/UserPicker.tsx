import { useState } from 'react'
import { readTestUser, saveTestUser, testUsers } from '../testUser.ts'

// Stands in for sign-in until the sign-in lecture: choose who is using the portal.
// The page reloads, so that every panel loads again as the new user.
export default function UserPicker() {
  const [key, setKey] = useState(() => readTestUser().key)

  function change(next: string) {
    saveTestUser(next)
    setKey(next)
    window.location.reload()
  }

  return (
    <label className="picker">
      <span>User</span>
      <select value={key} onChange={(event) => change(event.target.value)}>
        {testUsers.map((user) => (
          <option key={user.key} value={user.key}>
            {user.name}
          </option>
        ))}
      </select>
    </label>
  )
}
