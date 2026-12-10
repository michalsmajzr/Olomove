export type FacebookLoginResponse = {
  authResponse?: { accessToken: string }
}

export type FacebookSdk = {
  init: (options: { appId: string, version: string, cookie: boolean, xfbml: boolean }) => void
  login: (callback: (response: FacebookLoginResponse) => void, options: { scope: string }) => void
}

let scriptPromise: Promise<FacebookSdk> | undefined
let initializedSettings: string | undefined

export async function loadFacebookIdentity(appId: string, version: string): Promise<FacebookSdk> {
  const facebookWindow = window as Window & { FB?: FacebookSdk, fbAsyncInit?: () => void }
  if (!scriptPromise) {
    scriptPromise = new Promise<FacebookSdk>((resolve, reject) => {
      if (facebookWindow.FB) {
        resolve(facebookWindow.FB)
        return
      }
      const script = document.createElement('script')
      script.src = 'https://connect.facebook.net/cs_CZ/sdk.js'
      script.async = true
      script.defer = true
      const timeout = window.setTimeout(() => fail(), 15000)
      function fail() {
        window.clearTimeout(timeout)
        script.remove()
        facebookWindow.fbAsyncInit = undefined
        reject(new Error('Facebook SDK se nepodařilo načíst.'))
      }
      facebookWindow.fbAsyncInit = () => {
        if (!facebookWindow.FB) {
          fail()
          return
        }
        window.clearTimeout(timeout)
        resolve(facebookWindow.FB)
      }
      script.onerror = fail
      document.head.appendChild(script)
    }).catch((error: unknown) => {
      scriptPromise = undefined
      throw error
    })
  }
  const sdk = await scriptPromise
  const settings = `${appId}:${version}`
  if (initializedSettings !== settings) {
    sdk.init({ appId, version, cookie: false, xfbml: false })
    initializedSettings = settings
  }
  return sdk
}
