// Chargement de Google Identity Services.
const SCRIPT_URL = 'https://accounts.google.com/gsi/client';
let loading = null;

export function loadGoogleIdentity() {
  if (window.google?.accounts?.id) return Promise.resolve(window.google);
  if (!loading) {
    loading = new Promise((resolve, reject) => {
      const script = document.createElement('script');
      script.src = SCRIPT_URL;
      script.async = true;
      script.defer = true;
      script.onload = () => (window.google?.accounts?.id ? resolve(window.google) : reject(new Error('Google Identity Services')));
      script.onerror = () => {
        loading = null;
        reject(new Error('Google Identity Services'));
      };
      document.head.appendChild(script);
    });
  }
  return loading;
}
