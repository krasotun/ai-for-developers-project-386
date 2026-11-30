import type { Slot } from '../../api/models';

export function calendarDates(fromDate: string, throughDate: string): string[] {
  const dates: string[] = [];
  const through = new Date(throughDate);
  // Treat date-only strings as UTC while enumerating days so device offsets never change them.
  for (const day = new Date(fromDate); day <= through; day.setUTCDate(day.getUTCDate() + 1)) {
    dates.push(day.toISOString().slice(0, 10));
  }
  return dates;
}

export function slotsOnDate(slots: Slot[], date: string | undefined): Slot[] {
  return slots.filter((slot) => slot.startsAt.slice(0, 10) === date);
}
