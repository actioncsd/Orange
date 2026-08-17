import { renderHook, act } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { useDebouncedValue } from './useDebouncedValue';

describe('useDebouncedValue', () => {
  it('should return the debounced value after the delay', () => {
    vi.useFakeTimers();
    const { result, rerender } = renderHook(({ valor }) => useDebouncedValue(valor, 300), {
      initialProps: { valor: 'a' },
    });

    expect(result.current).toBe('a');

    rerender({ valor: 'ab' });
    expect(result.current).toBe('a');

    act(() => vi.advanceTimersByTime(300));

    expect(result.current).toBe('ab');
    vi.useRealTimers();
  });
});
