import type { Configuration } from '@azure/msal-browser'

// Instructors and admins sign in at the school's staff tenant, as in Section 22.
export const msalConfig: Configuration = {
  auth: {
    clientId: import.meta.env.VITE_STAFF_CLIENT_ID,
    authority: `https://login.microsoftonline.com/${import.meta.env.VITE_STAFF_TENANT_ID}`,
    redirectUri: '/redirect.html',
    postLogoutRedirectUri: '/redirect.html',
  },
  cache: {
    cacheLocation: 'sessionStorage',
  },
}

// The scope of Learning Portal API.
export const apiScope: string = import.meta.env.VITE_STAFF_API_SCOPE
