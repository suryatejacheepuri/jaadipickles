import { formatPackLabel } from './staff-pack-label';

describe('formatPackLabel', () => {
  it('formats grams and kilograms', () => {
    expect(formatPackLabel(300, '300 g jar')).toBe('300 g');
    expect(formatPackLabel(1000, '1000 g jar')).toBe('1 kg');
    expect(formatPackLabel(2000, '2 kg')).toBe('2 kg');
    expect(formatPackLabel(null, 'Default')).toBe('Default');
  });
});