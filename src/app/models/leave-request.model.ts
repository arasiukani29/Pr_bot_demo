export type LeaveType = 'Annual' | 'Sick' | 'Personal' | 'Parental' | 'Unpaid';

export type LeaveStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';

export interface LeaveRequest {
  id: string;
  employeeId: string;
  employeeName: string;
  department: string;
  leaveType: LeaveType;
  startDate: string;
  endDate: string;
  totalDays: number;
  reason: string;
  status: LeaveStatus;
  approverId?: string;
  reviewerComment?: string;
  createdAt: string;
  reviewedAt?: string;
}

export interface CreateLeaveRequestPayload {
  employeeId: string;
  employeeName: string;
  department: string;
  leaveType: LeaveType;
  startDate: string;
  endDate: string;
  reason: string;
}

export interface ReviewLeaveRequestPayload {
  approverId: string;
  approve: boolean;
  comment?: string;
}

export interface LeaveRequestFilter {
  employeeId?: string;
  department?: string;
  status?: LeaveStatus | '';
  leaveType?: LeaveType | '';
}
