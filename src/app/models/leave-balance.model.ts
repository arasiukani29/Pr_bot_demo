import { LeaveRequest, LeaveType } from './leave-request.model';

export interface LeaveBalance {
  employeeId: string;
  leaveType: LeaveType;
  year: number;
  entitledDays: number;
  usedDays: number;
  pendingDays: number;
  remainingDays: number;
}

export interface LeavePolicy {
  leaveType: LeaveType;
  maxConsecutiveDays: number;
  minAdvanceNoticeDays: number;
  requiresDocumentation: boolean;
  allowHalfDay: boolean;
}

export interface TeamLeaveSummary {
  department: string;
  totalEmployees: number;
  pendingCount: number;
  approvedTodayCount: number;
  upcomingLeaves: LeaveRequest[];
}
