import { buildApiUrl } from '../lib/runtimeConfig';
import type { ApiProblemDetails, ConversionAuditRecord } from '../types';

async function parseJson<T>(response: Response): Promise<T> {
  return response.json() as Promise<T>;
}

async function handleResponse<T>(response: Response): Promise<T> {
  if (response.ok) {
    return parseJson<T>(response);
  }

  const problem = await response.json().catch(() => ({} as ApiProblemDetails));
  const error = new Error(problem.detail || problem.title || 'Request failed');
  (error as Error & { code?: string }).code = problem.code;
  throw error;
}

export async function convertCurrency(payload: {
  amount: number;
  sourceCurrency: string;
  targetCurrency: string;
}): Promise<ConversionAuditRecord> {
  const response = await fetch(buildApiUrl('/api/conversions'), {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(payload),
  });

  return handleResponse<ConversionAuditRecord>(response);
}

export async function getRecentConversions(limit = 10): Promise<ConversionAuditRecord[]> {
  const response = await fetch(buildApiUrl(`/api/conversions?limit=${limit}`));
  return handleResponse<ConversionAuditRecord[]>(response);
}

export async function getConversionById(auditId: string): Promise<ConversionAuditRecord> {
  const response = await fetch(buildApiUrl(`/api/conversions/${auditId}`));
  return handleResponse<ConversionAuditRecord>(response);
}
