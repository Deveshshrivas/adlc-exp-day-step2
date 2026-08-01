import { buildApiUrl, getApiBaseUrl } from './runtimeConfig';

describe('runtimeConfig', () => {
  afterEach(() => {
    window.__APP_CONFIG__ = undefined;
  });

  it('falls back to same-origin relative API paths when config is empty', () => {
    window.__APP_CONFIG__ = { apiUrl: '' };

    expect(getApiBaseUrl()).toBe('');
    expect(buildApiUrl('/api/conversions')).toBe('/api/conversions');
  });

  it('uses the runtime configured API URL when present', () => {
    window.__APP_CONFIG__ = { apiUrl: 'https://example.test/' };

    expect(getApiBaseUrl()).toBe('https://example.test');
    expect(buildApiUrl('/api/conversions')).toBe('https://example.test/api/conversions');
  });
});
