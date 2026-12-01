import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  CreateLeaveRequestPayload,
  LeaveRequest,
  LeaveRequestFilter,
  ReviewLeaveRequestPayload
} from '../models/leave-request.model';
import { LeaveBalance, LeavePolicy, TeamLeaveSummary } from '../models/leave-balance.model';

@Injectable({
  providedIn: 'root'
})
export class LeaveRequestService {
  private readonly baseUrl = '/api';

  constructor(private http: HttpClient) {}

  getRequests(filter: LeaveRequestFilter = {}): Observable<LeaveRequest[]> {
    let params = new HttpParams();

    if (filter.employeeId) {
      params = params.set('employeeId', filter.employeeId);
    }
    if (filter.department) {
      params = params.set('department', filter.department);
    }
    if (filter.status) {
      params = params.set('status', filter.status);
    }
    if (filter.leaveType) {
      params = params.set('leaveType', filter.leaveType);
    }

    return this.http.get<LeaveRequest[]>(`${this.baseUrl}/leaverequests`, { params });
  }

  createRequest(payload: CreateLeaveRequestPayload): Observable<LeaveRequest> {
    return this.http.post<LeaveRequest>(`${this.baseUrl}/leaverequests`, payload);
  }

  reviewRequest(id: string, payload: ReviewLeaveRequestPayload): Observable<LeaveRequest> {
    return this.http.post<LeaveRequest>(`${this.baseUrl}/leaverequests/${id}/review`, payload);
  }

  cancelRequest(id: string, employeeId: string): Observable<void> {
    const params = new HttpParams().set('employeeId', employeeId);
    return this.http.delete<void>(`${this.baseUrl}/leaverequests/${id}`, { params });
  }

  getTeamSummary(department: string): Observable<TeamLeaveSummary> {
    const params = new HttpParams().set('department', department);
    return this.http.get<TeamLeaveSummary>(`${this.baseUrl}/leaverequests/team-summary`, { params });
  }

  getMyBalances(year?: number): Observable<LeaveBalance[]> {
    let params = new HttpParams();
    if (year) {
      params = params.set('year', year.toString());
    }
    return this.http.get<LeaveBalance[]>(`${this.baseUrl}/leavebalances/me`, { params });
  }

  getEmployeeBalances(employeeId: string, year?: number): Observable<LeaveBalance[]> {
    let params = new HttpParams();
    if (year) {
      params = params.set('year', year.toString());
    }
    return this.http.get<LeaveBalance[]>(`${this.baseUrl}/leavebalances/${employeeId}`, { params });
  }

  getPolicies(): Observable<LeavePolicy[]> {
    return this.http.get<LeavePolicy[]>(`${this.baseUrl}/leavebalances/policies`);
  }
}
