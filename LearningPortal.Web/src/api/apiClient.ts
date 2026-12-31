import { InteractionRequiredAuthError, type IPublicClientApplication } from '@azure/msal-browser'
import { apiScope as staffApiScope } from '../auth/staffAuthConfig.ts'
import { apiScope as studentApiScope } from '../auth/studentAuthConfig.ts'
import { isStaff, msalInstance } from '../main.tsx'

// The API's address: .env.development on our machines, and the pipeline's value for each environment.
const apiBaseUrl: string = import.meta.env.VITE_API_BASE_URL ?? 'https://localhost:5081'

// Sends one request to the API, and reads its JSON answer, if it has one.
// Every page calls the API through this function.
async function apiFetch<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  headers.set('Accept', 'application/json')
  const token = await getApiToken(msalInstance, [isStaff ? staffApiScope : studentApiScope])
  if (token !== null) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  const response = await fetch(`${apiBaseUrl}${path}`, { ...init, headers })
  if (!response.ok) {
    throw new ApiError(response.status, await readProblem(response))
  }

  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

// Our getApiToken function, from Section 20: a token for the signed-in user, with the right scope.
// Nobody signed in means no token, which is fine for the catalog.
async function getApiToken(instance: IPublicClientApplication, scopes: string[]): Promise<string | null> {
  const account = instance.getActiveAccount()
  if (!account) {
    return null
  }

  try {
    const result = await instance.acquireTokenSilent({ scopes, account })
    return result.accessToken
  } catch (error) {
    if (error instanceof InteractionRequiredAuthError) {
      await instance.acquireTokenRedirect({ scopes, account })
    }
    throw error
  }
}

export function getJson<T>(path: string): Promise<T> {
  return apiFetch<T>(path)
}

export function postJson<T>(path: string, body?: unknown, headers: Record<string, string> = {}): Promise<T> {
  return apiFetch<T>(path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...headers },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
}

export function putJson<T>(path: string, body: unknown): Promise<T> {
  return apiFetch<T>(path, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
}

// The API's message for a failed request: the detail of a problem response, or the message of an EnrollmentProblem.
async function readProblem(response: Response): Promise<string | null> {
  try {
    const problem = (await response.json()) as { detail?: string; message?: string }
    return problem.detail ?? problem.message ?? null
  } catch {
    return null
  }
}

// Carries the API's status code, such as 403 when the user's role isn't allowed, and its message, if it sent one.
export class ApiError extends Error {
  readonly status: number
  readonly detail: string | null

  constructor(status: number, detail: string | null = null) {
    super(`The API answered with status ${status}.`)
    this.status = status
    this.detail = detail
  }
}

// The text of an error banner: what failed, and the API's status code when there is one.
export function errorText(what: string, error: unknown): string {
  if (error instanceof ApiError) {
    return `${what} ${error.message}${error.detail ? ` ${error.detail}` : ''}`
  }
  if (error instanceof Error) {
    return `${what} ${error.message}`
  }
  return what
}
