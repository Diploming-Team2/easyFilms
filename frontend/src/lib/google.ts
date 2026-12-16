let scriptLoading: Promise<void> | null = null

export function loadGoogleScript() {
  if (!scriptLoading) {
    scriptLoading = new Promise((resolve, reject) => {
      const script = document.createElement('script')
      script.src = 'https://accounts.google.com/gsi/client'
      script.onload = () => resolve()
      script.onerror = () => reject(new Error('Google script failed to load'))
      document.head.appendChild(script)
    })
  }
  return scriptLoading
}
