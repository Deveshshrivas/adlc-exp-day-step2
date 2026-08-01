import { useEffect, useMemo, useState } from 'react';
import { useDebouncedValue } from '../hooks/useDebouncedValue';

type ConversionInput = {
  amount: string;
  sourceCurrency: string;
  targetCurrency: string;
};

type ConversionFormProps = {
  onConvert: (payload: { amount: number; sourceCurrency: string; targetCurrency: string }) => Promise<void>;
  isLoading: boolean;
};

const initialState: ConversionInput = {
  amount: '100.00',
  sourceCurrency: 'USD',
  targetCurrency: 'EUR',
};

export function ConversionForm({ onConvert, isLoading }: ConversionFormProps) {
  const [formState, setFormState] = useState<ConversionInput>(initialState);
  const debouncedFormState = useDebouncedValue(formState, 400);
  const [lastSubmittedSignature, setLastSubmittedSignature] = useState('');
  const [hasUserInteracted, setHasUserInteracted] = useState(false);
  const rawFormSignature = JSON.stringify(formState);
  const debouncedFormSignature = JSON.stringify(debouncedFormState);

  const normalizedPayload = useMemo(() => {
    const amount = Number.parseFloat(debouncedFormState.amount);
    const sourceCurrency = debouncedFormState.sourceCurrency.trim().toUpperCase();
    const targetCurrency = debouncedFormState.targetCurrency.trim().toUpperCase();

    if (!Number.isFinite(amount) || amount <= 0) {
      return null;
    }

    if (!/^[A-Z]{3}$/.test(sourceCurrency) || !/^[A-Z]{3}$/.test(targetCurrency)) {
      return null;
    }

    return {
      amount,
      sourceCurrency,
      targetCurrency,
    };
  }, [debouncedFormState]);

  useEffect(() => {
    const run = async () => {
      if (!normalizedPayload || !hasUserInteracted || rawFormSignature !== debouncedFormSignature) {
        return;
      }

      const signature = JSON.stringify(normalizedPayload);

      if (signature === lastSubmittedSignature) {
        return;
      }

      setLastSubmittedSignature(signature);
      await onConvert(normalizedPayload);
    };

    void run();
  }, [debouncedFormSignature, hasUserInteracted, lastSubmittedSignature, normalizedPayload, onConvert, rawFormSignature]);

  return (
    <section className="card">
      <div className="card-header">
        <h2>Live conversion</h2>
        <p>Updates automatically after a short debounce to avoid a request on every keystroke.</p>
      </div>

      <div className="form-grid">
        <label>
          Amount
          <input
            name="amount"
            value={formState.amount}
            onChange={(event) => {
              setHasUserInteracted(true);
              setFormState((current) => ({ ...current, amount: event.target.value }));
            }}
            inputMode="decimal"
          />
        </label>

        <label>
          Source currency
          <input
            name="sourceCurrency"
            maxLength={3}
            value={formState.sourceCurrency}
            onChange={(event) => {
              setHasUserInteracted(true);
              setFormState((current) => ({ ...current, sourceCurrency: event.target.value }));
            }}
          />
        </label>

        <label>
          Target currency
          <input
            name="targetCurrency"
            maxLength={3}
            value={formState.targetCurrency}
            onChange={(event) => {
              setHasUserInteracted(true);
              setFormState((current) => ({ ...current, targetCurrency: event.target.value }));
            }}
          />
        </label>
      </div>

      <button
        type="button"
        className="primary-button"
        disabled={!normalizedPayload || isLoading}
        onClick={() => normalizedPayload && void onConvert(normalizedPayload)}
      >
        {isLoading ? 'Converting…' : 'Convert now'}
      </button>
    </section>
  );
}
