import type { Configuration } from '@azure/msal-browser'

// Students sign in at the school's external tenant, as in Section 21.
export const msalConfig: Configuration = {
  auth: {
    clientId: import.meta.env.VITE_STUDENT_CLIENT_ID,
    authority: import.meta.env.VITE_STUDENT_AUTHORITY,
    redirectUri: '/redirect.html',
    postLogoutRedirectUri: '/redirect.html',
  },
  cache: {
    cacheLocation: 'sessionStorage',
  },
}

// The scope of Learning Portal Student API.
export const apiScope: string = import.meta.env.VITE_STUDENT_API_SCOPE
