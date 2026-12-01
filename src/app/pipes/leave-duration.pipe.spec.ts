import { LeaveDurationPipe } from './leave-duration.pipe';

describe('LeaveDurationPipe', () => {
  const pipe = new LeaveDurationPipe();
  const start = '2026-12-01';
  const end = '2026-12-03';

  it('returns a placeholder when both dates are empty', () => {
    expect(pipe.transform('', '')).toBe('—');
  });

  it('returns a placeholder when the start date is missing', () => {
    expect(pipe.transform('', end)).toBe('—');
    expect(pipe.transform(null, end)).toBe('—');
    expect(pipe.transform(undefined, end)).toBe('—');
  });

  it('returns a placeholder when the end date is missing', () => {
    expect(pipe.transform(start, '')).toBe('—');
    expect(pipe.transform(start, null)).toBe('—');
    expect(pipe.transform(start, undefined)).toBe('—');
  });

  it('returns a placeholder when either date has an invalid timestamp', () => {
    expect(pipe.transform('not-a-date', end)).toBe('—');
    expect(pipe.transform(start, '2026-13-01')).toBe('—');
  });

  it('returns a placeholder for a reversed range', () => {
    expect(pipe.transform(end, start)).toBe('—');
  });

  it('formats a same-day range as 1 day', () => {
    expect(pipe.transform(start, start)).toBe('1 day');
  });

  it('counts both dates in a multi-day range and uses the plural', () => {
    expect(pipe.transform(start, end)).toBe('3 days');
  });
});
