import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'leaveDuration',
  standalone: true
})
export class LeaveDurationPipe implements PipeTransform {
  transform(startDate: string, endDate: string): string {
    const start = new Date(startDate);
    const end = new Date(endDate);
    const diffMs = end.getTime() - start.getTime();
    const days = Math.round(diffMs / (1000 * 60 * 60 * 24)) + 1;
    return days === 1 ? '1 day' : `${days} days`;
  }
}
