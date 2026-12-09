type CredentialResponse = { credential: string }
type GoogleId = {
  initialize: (options: { client_id: string, callback: (response: CredentialResponse) => void, auto_select: boolean }) => void
  renderButton: (element: HTMLElement, options: { theme: string, size: string, text: string, locale: string, width: number }) => void
}

let scriptPromise: Promise<GoogleId> | undefined
let initializedClientId: string | undefined
let credentialHandler: ((response: CredentialResponse) => void) | undefined

export function loadGoogleIdentity(): Promise<GoogleId> {
  if (scriptPromise) return scriptPromise
  scriptPromise = new Promise((resolve, reject) => {
    const script = document.createElement('script')
    script.src = 'https://accounts.google.com/gsi/client'
    script.async = true
    script.onload = () => {
      const google = (window as Window & { google?: { accounts: { id: GoogleId } } }).google
      if (google) resolve(google.accounts.id)
      else reject(new Error('Google Identity Services se nepodařilo načíst.'))
    }
    script.onerror = () => {
      script.remove()
      scriptPromise = undefined
      reject(new Error('Google Identity Services se nepodařilo načíst.'))
    }
    document.head.appendChild(script)
  })
  return scriptPromise
}

export function renderGoogleButton(id: GoogleId, element: HTMLElement, clientId: string, signup: boolean, callback: (response: CredentialResponse) => void) {
  credentialHandler = callback
  if (initializedClientId !== clientId) {
    id.initialize({ client_id: clientId, callback: response => credentialHandler?.(response), auto_select: false })
    initializedClientId = clientId
  }
  id.renderButton(element, {
    theme: 'outline', size: 'large', text: signup ? 'signup_with' : 'signin_with', locale: 'cs',
    width: Math.min(400, element.clientWidth || 320)
  })
}
