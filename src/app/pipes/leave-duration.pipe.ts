import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'leaveDuration',
  standalone: true
})
export class LeaveDurationPipe implements PipeTransform {
  transform(startDate: string | null | undefined, endDate: string | null | undefined): string {
    if (!startDate || !endDate) {
      return '—';
    }

    const start = new Date(startDate).getTime();
    const end = new Date(endDate).getTime();
    if (Number.isNaN(start) || Number.isNaN(end) || end < start) {
      return '—';
    }

    const diffMs = end - start;
    const days = Math.round(diffMs / (1000 * 60 * 60 * 24)) + 1;
    return days === 1 ? '1 day' : `${days} days`;
  }
}
