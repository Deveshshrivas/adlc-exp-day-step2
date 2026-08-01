declare global {
  interface Window {
    __APP_CONFIG__?: {
      apiUrl?: string;
    };
  }
}

export function getApiBaseUrl(): string {
  const configuredValue = window.__APP_CONFIG__?.apiUrl?.trim();

  if (!configuredValue || configuredValue === '__VITE_API_URL__') {
    return '';
  }

  return configuredValue.replace(/\/$/, '');
}

export function buildApiUrl(path: string): string {
  const normalizedPath = path.startsWith('/') ? path : `/${path}`;
  return `${getApiBaseUrl()}${normalizedPath}`;
}
