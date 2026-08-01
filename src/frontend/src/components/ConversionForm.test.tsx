import { act, fireEvent, render, screen } from '@testing-library/react';
import { ConversionForm } from './ConversionForm';

describe('ConversionForm', () => {
  it('debounces conversion requests instead of firing on every keystroke', async () => {
    vi.useFakeTimers();
    const onConvert = vi.fn().mockResolvedValue(undefined);

    render(<ConversionForm onConvert={onConvert} isLoading={false} />);

    const amountInput = screen.getByLabelText(/amount/i);
    act(() => {
      fireEvent.change(amountInput, { target: { value: '250.50' } });
    });

    expect(onConvert).not.toHaveBeenCalled();

    await act(async () => {
      await vi.advanceTimersByTimeAsync(401);
    });

    expect(onConvert).toHaveBeenCalled();

    expect(onConvert.mock.calls.at(-1)?.[0]).toEqual({
      amount: 250.5,
      sourceCurrency: 'USD',
      targetCurrency: 'EUR',
    });

    vi.useRealTimers();
  });
});
