export function getPosition() {
  return new Promise((resolve) => {
    if (!navigator.geolocation) {
      resolve({ ok: false, error: 'This browser has no location support' });
      return;
    }
    navigator.geolocation.getCurrentPosition(
      (p) => resolve({ ok: true, latitude: p.coords.latitude, longitude: p.coords.longitude }),
      (e) => resolve({
        ok: false,
        error: e.code === 1 ? 'Location permission denied' : e.code === 3 ? 'Location timed out' : 'Location unavailable'
      }),
      { enableHighAccuracy: false, timeout: 10000, maximumAge: 300000 });
  });
}

// Storage can be blocked or full; the app works without it.
export function load(key) {
  try { return localStorage.getItem(key); } catch { return null; }
}

export function save(key, value) {
  try { localStorage.setItem(key, value); } catch { /* ignore */ }
}
