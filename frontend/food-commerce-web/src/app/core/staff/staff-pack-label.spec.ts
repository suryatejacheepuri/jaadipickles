import { formatPackLabel, formatPackLabelReadable } from './staff-pack-label';

describe('formatPackLabel', () => {
  it('formats grams and kilograms', () => {
    expect(formatPackLabel(300, '300 g jar')).toBe('300 g');
    expect(formatPackLabel(1000, '1000 g jar')).toBe('1 kg');
    expect(formatPackLabel(2000, '2 kg')).toBe('2 kg');
    expect(formatPackLabel(null, 'Default')).toBe('Default');
    expect(formatPackLabel(null, 'Wheat Halwa500 g')).toBe('Wheat Halwa (500 g)');
  });
});

describe('formatPackLabelReadable', () => {
  it('splits glued product names and weights', () => {
    expect(formatPackLabelReadable('Wheat Halwa500 g')).toBe('Wheat Halwa (500 g)');
    expect(formatPackLabelReadable('500 g')).toBe('500 g');
  });
});