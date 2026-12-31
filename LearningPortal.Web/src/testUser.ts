// The user picker stands in for sign-in until the sign-in lecture.
// Ethan Johnson is student 1; Laura Thompson is the instructor; Ben Carter is an admin.
// The API accepts the picker's X-Test-User header only in Development.
export interface TestUser {
  key: string
  name: string
  studentId: number | null
}

export const testUsers: TestUser[] = [
  { key: 'ethan', name: 'Ethan Johnson', studentId: 1 },
  { key: 'laura', name: 'Laura Thompson', studentId: null },
  { key: 'ben', name: 'Ben Carter', studentId: null },
]

const storageKey = 'learning-portal-test-user'

export function readTestUser(): TestUser {
  const saved = localStorage.getItem(storageKey)
  return testUsers.find((user) => user.key === saved) ?? testUsers[0]
}

export function saveTestUser(key: string): void {
  localStorage.setItem(storageKey, key)
}
