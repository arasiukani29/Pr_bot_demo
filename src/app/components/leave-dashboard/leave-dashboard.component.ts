import { AuthSession } from '../../services/auth-session';
import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, Subscription, interval } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { LeaveRequestService } from '../../services/leave-request.service';
import { LeaveBalance, TeamLeaveSummary } from '../../models/leave-balance.model';
import { LeaveRequest, LeaveRequestFilter, LeaveStatus, LeaveType } from '../../models/leave-request.model';
import { LeaveDurationPipe } from '../../pipes/leave-duration.pipe';
import { LeaveRequestFormComponent } from '../leave-request-form/leave-request-form.component';

@Component({
  selector: 'app-leave-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, LeaveDurationPipe, LeaveRequestFormComponent],
  templateUrl: './leave-dashboard.component.html',
  styleUrls: ['./leave-dashboard.component.css']
})
export class LeaveDashboardComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();
  private requestsSubscription?: Subscription;
  private activeRequestsLoadId = 0;

  get currentEmployeeId(): string { return this.session.user?.employeeId ?? ''; }
  get currentDepartment(): string { return this.session.user?.department ?? ''; }
  approverId = '';

  requests: LeaveRequest[] = [];
  balances: LeaveBalance[] = [];
  teamSummary: TeamLeaveSummary | null = null;

  filter: LeaveRequestFilter = {
    status: '',
    leaveType: ''
  };

  isLoading = false;
  errorMessage = '';
  showRequestModal = false;

  readonly statuses: (LeaveStatus | '')[] = ['', 'Pending', 'Approved', 'Rejected', 'Cancelled'];
  readonly leaveTypes: (LeaveType | '')[] = ['', 'Annual', 'Sick', 'Personal', 'Parental', 'Unpaid'];

  constructor(private leaveService: LeaveRequestService, private session: AuthSession) {}

  ngOnInit(): void {
    this.loadDashboardData();

    interval(30000)
      .pipe(takeUntil(this.destroy$))
      .subscribe(() => {
        this.loadRequests(false);
        this.loadBalances();
        this.loadTeamSummary();
      });
  }

  ngOnDestroy(): void {
    this.requestsSubscription?.unsubscribe();
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadDashboardData(): void {
    this.loadRequests();
    this.loadBalances();
    this.loadTeamSummary();
  }

  loadRequests(cancelPrevious = true): void {
    if (!cancelPrevious && this.isLoading) {
      return;
    }

    if (cancelPrevious) {
      this.requestsSubscription?.unsubscribe();
    }

    const loadId = ++this.activeRequestsLoadId;
    this.isLoading = true;
    this.errorMessage = '';

    this.requestsSubscription = this.leaveService
      .getRequests(this.filter)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => {
          if (loadId !== this.activeRequestsLoadId) {
            return;
          }
          this.requests = data;
          this.isLoading = false;
        },
        error: () => {
          if (loadId !== this.activeRequestsLoadId) {
            return;
          }
          this.errorMessage = 'Failed to load leave requests.';
          this.isLoading = false;
        }
      });
  }

  loadBalances(): void {
    this.leaveService
      .getMyBalances()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => {
          this.balances = data;
        },
        error: () => {
          this.errorMessage = 'Failed to load leave balances.';
        }
      });
  }

  loadTeamSummary(): void {
    if (!['Manager', 'Admin'].includes(this.session.user?.role ?? '')) return;
    this.leaveService.getTeamSummary(this.currentDepartment).subscribe({
      next: (summary) => {
        this.teamSummary = summary;
      }
    });
  }

  onFilterChange(): void {
    this.loadRequests();
  }

  onApprove(request: LeaveRequest): void {
    this.leaveService
      .reviewRequest(request.id, {
        approverId: this.approverId,
        approve: true,
        comment: 'Approved via dashboard'
      })
      .subscribe({
        next: () => {
          this.loadDashboardData();
        },
        error: () => {
          this.errorMessage = 'Unable to approve leave request.';
        }
      });
  }

  onReject(request: LeaveRequest): void {
    this.leaveService
      .reviewRequest(request.id, {
        approverId: this.approverId,
        approve: false,
        comment: 'Rejected due to team capacity'
      })
      .subscribe({
        next: () => {
          this.loadDashboardData();
        },
        error: () => {
          this.errorMessage = 'Unable to reject leave request.';
        }
      });
  }

  onCancel(request: LeaveRequest): void {
    this.leaveService.cancelRequest(request.id, request.employeeId).subscribe({
      next: () => {
        this.loadDashboardData();
      },
      error: () => {
        this.errorMessage = 'Unable to cancel leave request.';
      }
    });
  }

  onRequestCreated(): void {
    this.showRequestModal = false;
    this.loadDashboardData();
  }
}
