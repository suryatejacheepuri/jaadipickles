import { defaultDashboardPeriod, toIsoDate } from './admin-dashboard-period';

describe('admin dashboard period', () => {
  it('defaults to first of month through today', () => {
    const now = new Date(2026, 0, 15, 12, 0, 0);
    vi.useFakeTimers();
    vi.setSystemTime(now);
    const { from, to } = defaultDashboardPeriod();
    expect(from).toBe('2026-01-01');
    expect(to).toBe('2026-01-15');
    vi.useRealTimers();
  });

  it('formats ISO dates', () => {
    expect(toIsoDate(new Date(2026, 11, 5))).toBe('2026-12-05');
  });
});