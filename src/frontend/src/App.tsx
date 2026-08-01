import { useCallback, useEffect, useMemo, useState } from 'react';
import { convertCurrency, getConversionById, getRecentConversions } from './api/conversions';
import { ConversionForm } from './components/ConversionForm';
import { ConversionHistory } from './components/ConversionHistory';
import type { ConversionAuditRecord } from './types';

function formatResult(record: ConversionAuditRecord | null): string | null {
  if (!record) {
    return null;
  }

  return `${record.amount.toFixed(2)} ${record.sourceCurrency} = ${record.convertedAmount.toFixed(2)} ${record.targetCurrency} at ${record.exchangeRate}`;
}

export default function App() {
  const [history, setHistory] = useState<ConversionAuditRecord[]>([]);
  const [selectedRecord, setSelectedRecord] = useState<ConversionAuditRecord | null>(null);
  const [latestRecord, setLatestRecord] = useState<ConversionAuditRecord | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);

  const refreshHistory = useCallback(async () => {
    const records = await getRecentConversions(10);
    setHistory(records);
    setSelectedRecord((current) => current ?? records[0] ?? null);
  }, []);

  useEffect(() => {
    void refreshHistory().catch((error: Error) => {
      setErrorMessage(error.message);
    });
  }, [refreshHistory]);

  const handleConvert = useCallback(async (payload: { amount: number; sourceCurrency: string; targetCurrency: string }) => {
    setIsLoading(true);
    setErrorMessage(null);

    try {
      const record = await convertCurrency(payload);
      setLatestRecord(record);
      setSelectedRecord(record);
      await refreshHistory();
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Conversion failed');
    } finally {
      setIsLoading(false);
    }
  }, [refreshHistory]);

  const handleLookup = useCallback(async (auditId: string) => {
    if (!auditId) {
      return;
    }

    setErrorMessage(null);

    try {
      const record = await getConversionById(auditId);
      setSelectedRecord(record);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Lookup failed');
    }
  }, []);

  const summaryText = useMemo(() => formatResult(latestRecord), [latestRecord]);

  return (
    <main className="app-shell">
      <header className="page-header">
        <p className="eyebrow">Treasury operations</p>
        <h1>Real-time currency conversion with audit trail</h1>
        <p>
          Enter an amount and currencies to retrieve a live conversion, persist an audit record, and reopen the same record on demand.
        </p>
      </header>

      <ConversionForm onConvert={handleConvert} isLoading={isLoading} />

      <section className="card result-card">
        <div className="card-header">
          <h2>Latest result</h2>
          <p>Every successful conversion includes an audit ID and backend execution timestamp.</p>
        </div>

        {summaryText ? (
          <>
            <p className="result-text">{summaryText}</p>
            <p className="meta-text">Audit ID: {latestRecord?.id}</p>
            <p className="meta-text">Provider date: {latestRecord?.providerDate || 'Not supplied by provider'}</p>
            <p className="meta-text">Executed at UTC: {latestRecord ? new Date(latestRecord.executedAtUtc).toISOString() : ''}</p>
          </>
        ) : (
          <p>Run a conversion to see the latest auditable response.</p>
        )}

        {errorMessage ? <p className="error-banner">{errorMessage}</p> : null}
      </section>

      <ConversionHistory
        history={history}
        selectedRecord={selectedRecord}
        onLookup={handleLookup}
        onSelect={setSelectedRecord}
      />
    </main>
  );
}
