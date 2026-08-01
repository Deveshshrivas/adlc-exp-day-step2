export type ConversionAuditRecord = {
  id: string;
  sourceCurrency: string;
  targetCurrency: string;
  amount: number;
  exchangeRate: number;
  convertedAmount: number;
  providerDate?: string | null;
  providerSequenceMarker?: string | null;
  executedAtUtc: string;
};

export type ApiProblemDetails = {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
};
