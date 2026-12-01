import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { LeaveRequestService } from '../../services/leave-request.service';
import { LeaveBalance } from '../../models/leave-balance.model';
import { CreateLeaveRequestPayload, LeaveType } from '../../models/leave-request.model';
import { LeaveDurationPipe } from '../../pipes/leave-duration.pipe';

@Component({
  selector: 'app-leave-request-form',
  standalone: true,
  imports: [CommonModule, FormsModule, LeaveDurationPipe],
  templateUrl: './leave-request-form.component.html',
  styleUrls: ['./leave-request-form.component.css']
})
export class LeaveRequestFormComponent {
  @Input() employeeId = '';
  @Input() department = '';
  @Input() balances: LeaveBalance[] = [];

  @Output() submitted = new EventEmitter<void>();
  @Output() cancelled = new EventEmitter<void>();

  employeeName = 'Aarav Mehta';
  leaveType: LeaveType = 'Annual';
  startDate = '';
  endDate = '';
  reason = '';

  isSubmitting = false;
  errorMessages: string[] = [];

  readonly leaveTypes: LeaveType[] = ['Annual', 'Sick', 'Personal', 'Parental', 'Unpaid'];

  constructor(
    private leaveService: LeaveRequestService,
    private sanitizer: DomSanitizer
  ) {}

  get formattedReasonPreview(): SafeHtml {
    const formatted = this.reason.replace(/\n/g, '<br/>');
    return this.sanitizer.bypassSecurityTrustHtml(formatted);
  }

  get selectedBalance(): LeaveBalance | undefined {
    return this.balances.find((b) => b.leaveType === this.leaveType);
  }

  onSubmit(): void {
    this.errorMessages = [];

    if (!this.startDate || !this.endDate || !this.reason.trim()) {
      this.errorMessages.push('Start date, end date, and reason are required.');
      return;
    }

    const start = new Date(this.startDate);
    const end = new Date(this.endDate);
    const requestedDays = Math.round((end.getTime() - start.getTime()) / (1000 * 60 * 60 * 24)) + 1;

    if (this.selectedBalance) {
      this.selectedBalance.pendingDays += requestedDays;
      this.selectedBalance.remainingDays -= requestedDays;
    }

    const payload: CreateLeaveRequestPayload = {
      employeeId: this.employeeId,
      employeeName: this.employeeName,
      department: this.department,
      leaveType: this.leaveType,
      startDate: this.startDate,
      endDate: this.endDate,
      reason: this.reason
    };

    this.isSubmitting = true;

    this.leaveService.createRequest(payload).subscribe({
      next: () => {
        this.isSubmitting = false;
        this.submitted.emit();
      },
      error: (err) => {
        this.isSubmitting = false;
        const apiErrors = err?.error?.errors;
        if (Array.isArray(apiErrors) && apiErrors.length > 0) {
          this.errorMessages = apiErrors;
        } else {
          this.errorMessages = ['Could not submit leave request. Please try again.'];
        }
      }
    });
  }

  onCancel(): void {
    this.cancelled.emit();
  }
}
