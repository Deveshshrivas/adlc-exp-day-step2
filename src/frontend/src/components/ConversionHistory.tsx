import { useState } from 'react';
import type { ConversionAuditRecord } from '../types';

type ConversionHistoryProps = {
  history: ConversionAuditRecord[];
  selectedRecord: ConversionAuditRecord | null;
  onLookup: (auditId: string) => Promise<void>;
  onSelect: (record: ConversionAuditRecord) => void;
};

export function ConversionHistory({ history, selectedRecord, onLookup, onSelect }: ConversionHistoryProps) {
  const [auditId, setAuditId] = useState('');

  return (
    <section className="card history-layout">
      <div>
        <div className="card-header">
          <h2>Recent audit trail</h2>
          <p>Newest records first for fast auditor lookup.</p>
        </div>

        <div className="lookup-row">
          <input
            value={auditId}
            onChange={(event) => setAuditId(event.target.value)}
            placeholder="Enter an audit ID"
          />
          <button type="button" onClick={() => void onLookup(auditId.trim())} disabled={!auditId.trim()}>
            Find by ID
          </button>
        </div>

        <ul className="history-list">
          {history.map((record) => (
            <li key={record.id}>
              <button type="button" className="history-item" onClick={() => onSelect(record)}>
                <strong>
                  {record.amount.toFixed(2)} {record.sourceCurrency} → {record.targetCurrency}
                </strong>
                <span>{record.convertedAmount.toFixed(2)} at rate {record.exchangeRate}</span>
                <span>{new Date(record.executedAtUtc).toISOString()}</span>
              </button>
            </li>
          ))}
        </ul>
      </div>

      <div className="detail-panel">
        <h3>Selected audit record</h3>
        {selectedRecord ? (
          <dl>
            <div>
              <dt>Audit ID</dt>
              <dd>{selectedRecord.id}</dd>
            </div>
            <div>
              <dt>Conversion</dt>
              <dd>
                {selectedRecord.amount.toFixed(2)} {selectedRecord.sourceCurrency} → {selectedRecord.convertedAmount.toFixed(2)} {selectedRecord.targetCurrency}
              </dd>
            </div>
            <div>
              <dt>Exchange rate</dt>
              <dd>{selectedRecord.exchangeRate}</dd>
            </div>
            <div>
              <dt>Provider date</dt>
              <dd>{selectedRecord.providerDate || 'Not supplied by provider'}</dd>
            </div>
            <div>
              <dt>Provider marker</dt>
              <dd>{selectedRecord.providerSequenceMarker || 'Not supplied by provider'}</dd>
            </div>
            <div>
              <dt>Executed at (UTC)</dt>
              <dd>{new Date(selectedRecord.executedAtUtc).toISOString()}</dd>
            </div>
          </dl>
        ) : (
          <p>Select a recent conversion or load one by audit ID.</p>
        )}
      </div>
    </section>
  );
}
