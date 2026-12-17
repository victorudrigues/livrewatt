import { addDays, formatCalendarDate } from './format';

describe('format', () => {
  it('mostra a data de calendário sem deslocar o dia pelo fuso', () => {
    expect(formatCalendarDate('2027-06-30')).toBe('30/06/2027');
  });

  it('soma dias no calendário local', () => {
    expect(addDays(new Date(2026, 11, 17), 90)).toBe('2027-03-17');
  });
});
