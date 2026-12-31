import { EventType, PublicClientApplication, type AccountInfo } from '@azure/msal-browser'
import { MsalProvider } from '@azure/msal-react'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import App from './App.tsx'
import { msalConfig as staffMsalConfig } from './auth/staffAuthConfig.ts'
import { msalConfig as studentMsalConfig } from './auth/studentAuthConfig.ts'
import './styles.css'

// One MSAL instance talks to one authority: the staff pages use the staff tenant, every other page the students' tenant.
export const isStaff = window.location.pathname.startsWith('/staff')

export const msalInstance = new PublicClientApplication(isStaff ? staffMsalConfig : studentMsalConfig)

msalInstance.initialize().then(() => {
  const accounts = msalInstance.getAllAccounts()
  if (accounts.length > 0) {
    msalInstance.setActiveAccount(accounts[0])
  }

  msalInstance.addEventCallback((event) => {
    if (event.eventType === EventType.LOGIN_SUCCESS) {
      msalInstance.setActiveAccount(event.payload as AccountInfo)
    }
  })

  createRoot(document.getElementById('root')!).render(
    <StrictMode>
      <MsalProvider instance={msalInstance}>
        <BrowserRouter>
          <App />
        </BrowserRouter>
      </MsalProvider>
    </StrictMode>,
  )
})
