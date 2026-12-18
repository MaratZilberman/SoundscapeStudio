async function requestJson(url, options = {}) {
  const response = await fetch(url, {
    headers: { 'Content-Type': 'application/json', ...(options.headers || {}) },
    ...options
  });

  if (response.status === 204) {
    return null;
  }

  const contentType = response.headers.get('content-type') || '';
  const payload = contentType.includes('json') ? await response.json() : null;

  if (!response.ok) {
    const detail = payload?.detail || payload?.title || `HTTP ${response.status}`;
    throw new Error(detail);
  }

  return payload;
}

export const presetApi = {
  getAll: () => requestJson('/api/presets'),

  create: (name, channels) =>
    requestJson('/api/presets', {
      method: 'POST',
      body: JSON.stringify({ name, channels })
    }),

  update: (id, name, channels) =>
    requestJson(`/api/presets/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify({ name, channels })
    }),

  remove: (id) =>
    requestJson(`/api/presets/${encodeURIComponent(id)}`, {
      method: 'DELETE'
    })
};
